using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.Renacimiento.Geometry5E
{
    public sealed class CorridorGeometry
    {
        public const float Opening = 1.7f;
        const float WallThickness = .4f;
        const float LandingInset = .76f;
        const float VestibuleDepth = 1.8f;

        public readonly Box Floor = new Box(V.zero, new V(26, 7));
        public IReadOnlyList<Entrance> Entrances { get; }
        public IReadOnlyList<Box> Floors { get; }
        public IReadOnlyList<Box> Walls { get; }
        public Box Bounds { get; }

        public readonly struct Entrance
        {
            public readonly V Threshold, Inward, Arrival;
            public Entrance(V threshold, V inward)
            {
                Threshold = threshold;
                Inward = inward;
                Arrival = threshold + inward * LandingInset;
            }
        }

        public CorridorGeometry()
        {
            var west = new Entrance(new V(Floor.xMin, 0), V.right);
            var east = new Entrance(new V(Floor.xMax, 0), -V.right);
            Entrances = new[] { west, east };
            var floors = new List<Box> { Floor };
            var walls = new List<Box>();
            float halfWall = WallThickness * .5f;
            float width = Floor.xMax - Floor.xMin;
            float halfOpening = Opening * .5f;

            foreach (int side in new[] { -1, 1 })
                walls.Add(new Box(new V(0, side * (Floor.yMax + halfWall)),
                    new V(width + 2 * WallThickness, WallThickness)));

            foreach (Entrance entrance in Entrances)
            {
                float outward = -entrance.Inward.x;
                float mouth = entrance.Threshold.x;
                float end = mouth + outward * VestibuleDepth;
                float middle = (mouth + end) * .5f;
                floors.Add(new Box(new V(middle, 0), new V(VestibuleDepth, Opening)));
                foreach (int side in new[] { -1, 1 })
                {
                    walls.Add(new Box(new V(mouth + outward * halfWall, side * (Floor.yMax + halfOpening) * .5f),
                        new V(WallThickness, Floor.yMax - halfOpening)));
                    walls.Add(new Box(new V(middle, side * (halfOpening + halfWall)),
                        new V(VestibuleDepth, WallThickness)));
                }
                walls.Add(new Box(new V(end + outward * halfWall, 0),
                    new V(WallThickness, Opening + 2 * WallThickness)));
            }
            Floors = floors.AsReadOnly();
            Walls = walls.AsReadOnly();
            Bounds = new Box(V.zero, new V(width + 2 * (VestibuleDepth + WallThickness),
                2 * (Floor.yMax + WallThickness)));
        }

        public Vector2 MapPoint(Rect panel, V point)
        {
            float scale = Mathf.Min(panel.width / (Bounds.xMax - Bounds.xMin),
                panel.height / (Bounds.yMax - Bounds.yMin));
            return panel.center + new Vector2(point.x, -point.y) * scale;
        }

        public Rect MapBox(Rect panel, Box box)
        {
            Vector2 top = MapPoint(panel, new V(box.xMin, box.yMax));
            Vector2 bottom = MapPoint(panel, new V(box.xMax, box.yMin));
            return Rect.MinMaxRect(top.x, top.y, bottom.x, bottom.y);
        }

        public float CameraSize(float aspect) =>
            Mathf.Max(Bounds.yMax / .61f, Bounds.xMax / (.94f * aspect));

        public static V Center(Box box) => new V((box.xMax + box.xMin) * .5f, (box.yMax + box.yMin) * .5f);
        public static V Size(Box box) => new V(box.xMax - box.xMin, box.yMax - box.yMin);
    }
}
