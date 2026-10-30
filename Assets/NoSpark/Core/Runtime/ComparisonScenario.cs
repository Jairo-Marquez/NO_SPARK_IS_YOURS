using UnityEngine;

namespace NoSpark.StageA
{
    // Shared contract: Core never references StageB's concrete profile.
    public abstract class ComparisonScenario : ScriptableObject
    {
        public abstract string StableId { get; }
        public abstract string DisplayName { get; }
        public abstract Rect[] Cover { get; }
        public abstract Vector2[] Enemies { get; }
        public abstract EnemyKind[] EnemyKinds { get; }
        public abstract Vector2[] Conductors(LayoutKind layout);
        public abstract Vector2[] Valves(LayoutKind layout);
        public abstract bool Validate(out string error);
    }
}
