using System.Collections.Generic;
using NoSpark.Core;
using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.Operation
{
    public sealed partial class OperationJourney
    {
        readonly Dictionary<string, ResonanceScenario> resonantRooms = new Dictionary<string, ResonanceScenario>();

        ComparisonScenario ResonantRoom(ComparisonScenario source, int room, int choice)
        {
            // The two Vivero interceptions are authored for both original branches.
            if (room != 0 && room != 3) return source;
            if (resonantRooms.TryGetValue(source.StableId, out var existing)) return existing;
            var replacement = CreateInstance<ResonanceScenario>();
            replacement.Bind(source);
            if (!replacement.ValidateFor(PreviewObjective(room, choice), out string error))
            {
                Destroy(replacement);
                throw new System.InvalidOperationException("Resonancia: " + error);
            }
            resonantRooms.Add(source.StableId, replacement);
            return replacement;
        }

        void ReleaseResonanceRooms()
        {
            foreach (var room in resonantRooms.Values) if (room) Destroy(room);
            resonantRooms.Clear();
        }
    }

    public sealed class ResonanceScenario : ComparisonScenario
    {
        static readonly Vector2[] Cross =
        {
            new Vector2(-1.25f, -1.85f), new Vector2(-1.25f, 1.85f),
            new Vector2(.75f, 1.85f), new Vector2(.75f, -1.85f)
        };
        static readonly Vector2[] Edge =
        {
            new Vector2(-1.25f, 1.85f), new Vector2(-1.25f, -1.85f),
            new Vector2(.75f, -1.85f), new Vector2(.75f, 1.85f)
        };
        ComparisonScenario source;

        public void Bind(ComparisonScenario room) => source = room;
        public override string StableId => source.StableId + "-resonancia";
        public override string DisplayName => source.DisplayName + " · Resonancia";
        public override Rect[] Cover => source.Cover;
        public override Vector2[] Enemies => source.Enemies;
        public override EnemyKind[] EnemyKinds => source.EnemyKinds;
        public override Vector2[] Conductors(LayoutKind layout) =>
            (Vector2[])(layout == LayoutKind.Cruce ? Cross : Edge).Clone();

        public override Vector2[] Valves(LayoutKind layout)
        {
            var positions = Conductors(layout);
            return new[] { positions[0], positions[2] };
        }

        public override bool Validate(out string error) => ValidateFor(null, out error);
        public bool ValidateFor(EncounterDefinition objective, out string error)
        {
            error = "Plantilla de interceptación ausente.";
            if (!source || !source.Validate(out error)) return false;
            foreach (var layout in new[] { LayoutKind.Cruce, LayoutKind.Borde })
            {
                var positions = Conductors(layout);
                for (int i = 0; i < positions.Length; i += 2)
                {
                    Vector2 start = positions[i];
                    Vector2 direction = positions[i + 1] - start;
                    var lane = new BellowsLane(start.x, start.y, direction.x, direction.y);
                    if (!BellowsLayouts.Fits(lane, Cover, objective))
                    {
                        error = "Un corredor invade la cobertura o el acceso seguro.";
                        return false;
                    }
                }
            }
            error = null;
            return true;
        }
    }
}
