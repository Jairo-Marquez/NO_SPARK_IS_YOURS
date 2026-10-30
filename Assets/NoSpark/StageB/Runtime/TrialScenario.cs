using UnityEngine;

namespace NoSpark.StageA
{
    // Optional profile: null in the original A config preserves its three-room flow.
    [CreateAssetMenu(menuName = "NO SPARK IS YOURS/Ensayo/Escenario de comparación")]
    public sealed class TrialScenario : ComparisonScenario
    {
        public string stableId = "b1-comparison-v1";
        public string displayName = "B1 · Sala de comparación";
        public Rect[] cover;
        public Vector2[] enemies;
        public EnemyKind[] enemyKinds;
        public Vector2[] cruceConductors, bordeConductors;
        public Vector2[] cruceValves, bordeValves;
        public override string StableId => stableId;
        public override string DisplayName => displayName;
        public override Rect[] Cover => cover;
        public override Vector2[] Enemies => enemies;
        public override EnemyKind[] EnemyKinds => enemyKinds;
        public override bool Validate(out string error)
        {
            error = null;
            if (string.IsNullOrWhiteSpace(stableId) || cover == null || enemies == null || enemyKinds == null ||
                enemies.Length == 0 || enemies.Length != enemyKinds.Length || cruceConductors == null || bordeConductors == null ||
                cruceConductors.Length != 4 || bordeConductors.Length != 4 || cruceValves == null || bordeValves == null ||
                cruceValves.Length != 2 || bordeValves.Length != 2)
            { error = "B1 necesita identidad, enemigos y dos aparatos por trazado."; return false; }
            return true;
        }
        public override Vector2[] Conductors(LayoutKind layout) => layout == LayoutKind.Cruce ? cruceConductors : bordeConductors;
        public override Vector2[] Valves(LayoutKind layout) => layout == LayoutKind.Cruce ? cruceValves : bordeValves;
    }
}
