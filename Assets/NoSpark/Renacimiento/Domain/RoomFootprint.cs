using System;
using System.Collections.Generic;
using System.Linq;

namespace NoSpark.Renacimiento
{
    // A simple orthogonal polygon, authored counterclockwise. All projections use
    // the same boundary and its disjoint floor strips.
    public sealed class RoomFootprint
    {
        public readonly struct Boundary
        {
            public readonly V Start, End, Inward;
            public readonly Box Wall;

            internal Boundary(V start, V end, V previous)
            {
                const float thickness = .4f;
                Start = start;
                End = end;
                V tangent = (end - start).normalized;
                Inward = V.Perpendicular(tangent);
                // Extend the start at convex corners to close the exterior gap.
                // At a concave corner the adjacent walls already overlap outside the floor.
                V exteriorStart = V.Dot(start - previous, Inward) < 0
                    ? start - tangent * thickness : start;
                V exteriorEnd = end - Inward * thickness;
                V min = V.Min(exteriorStart, exteriorEnd);
                V max = V.Max(exteriorStart, exteriorEnd);
                Wall = Box.MinMaxRect(min.x, min.y, max.x, max.y);
            }
        }

        public Box Bounds { get; }
        public V Entry { get; }
        public IReadOnlyList<Box> Floors { get; }
        public IReadOnlyList<Boundary> Perimeter { get; }

        internal RoomFootprint(V entry, params V[] outline)
        {
            if (outline.Length < 4)
                throw new ArgumentException("A room needs at least four corners.", nameof(outline));
            var perimeter = new Boundary[outline.Length];
            float area = 0;
            for (int i = 0; i < outline.Length; i++)
            {
                V start = outline[i], end = outline[(i + 1) % outline.Length];
                if ((start.x == end.x) == (start.y == end.y))
                    throw new ArgumentException("Room edges must be horizontal or vertical.", nameof(outline));
                for (int j = 0; j < i - 1; j++)
                {
                    if (j == 0 && i == outline.Length - 1) continue;
                    V min = V.Max(V.Min(start, end), V.Min(outline[j], outline[j + 1]));
                    V max = V.Min(V.Max(start, end), V.Max(outline[j], outline[j + 1]));
                    if (min.x <= max.x && min.y <= max.y)
                        throw new ArgumentException("Room edges cannot intersect.", nameof(outline));
                }
                area += V.Dot(V.Perpendicular(start), end);
                perimeter[i] = new Boundary(start, end, outline[(i + outline.Length - 1) % outline.Length]);
            }
            if (area <= 0)
                throw new ArgumentException("The room outline must be counterclockwise.", nameof(outline));

            var rows = outline.Select(p => p.y).Distinct().OrderBy(y => y).ToArray();
            var floors = new List<Box>();
            for (int row = 1; row < rows.Length; row++)
            {
                float bottom = rows[row - 1], top = rows[row];
                var crossings = perimeter.Where(edge => edge.Start.x == edge.End.x &&
                    N.Min(edge.Start.y, edge.End.y) <= bottom && N.Max(edge.Start.y, edge.End.y) >= top)
                    .Select(edge => edge.Start.x).OrderBy(x => x).ToArray();
                for (int i = 0; i < crossings.Length; i += 2)
                    floors.Add(Box.MinMaxRect(crossings[i], bottom, crossings[i + 1], top));
            }
            Bounds = Box.MinMaxRect(outline.Min(p => p.x), rows[0], outline.Max(p => p.x), rows[rows.Length - 1]);
            Floors = floors.AsReadOnly();
            Perimeter = Array.AsReadOnly(perimeter);
            Entry = entry;
            if (!Contains(entry, .34f))
                throw new ArgumentException("The room entry needs clear floor.", nameof(entry));
        }

        public bool Contains(V point, float radius = 0) =>
            Floors.Any(tile => tile.Contains(point)) &&
            (radius <= 0 || !Perimeter.Any(edge => edge.Wall.Contains(point, radius)));

        internal (V anchor, V inward) ThresholdAt(V marker)
        {
            float best = float.PositiveInfinity;
            (V anchor, V inward) threshold = default;
            foreach (var edge in Perimeter)
            {
                float depth = V.Dot(marker - edge.Start, edge.Inward);
                if (depth < 0 || depth >= best) continue;
                V anchor = marker - edge.Inward * depth;
                V along = edge.End - edge.Start;
                float offset = V.Dot(anchor - edge.Start, along.normalized);
                if (offset < .85f || offset > along.magnitude - .85f) continue;
                best = depth;
                threshold = (anchor, edge.Inward);
            }
            if (best > 1.5f || !Contains(marker, .34f))
                throw new ArgumentException("The door marker must face a nearby boundary from inside the room.", nameof(marker));
            return threshold;
        }
    }
}
