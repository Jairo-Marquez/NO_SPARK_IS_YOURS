using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.H11Gameplay
{
    public sealed class H11ReservoirArena : ComparisonScenario
    {
        public static readonly Vector2[] Docks =
        {
            new Vector2(5.5f, 0), new Vector2(2.55f, 1.75f), new Vector2(2.55f, -1.75f)
        };

        private static readonly Rect[] Buttresses =
        {
            new Rect(-4.75f, 1.1f, .9f, 1.05f), new Rect(-4.75f, -2.15f, .9f, 1.05f),
            new Rect(.1f, -.5f, .85f, 1f), new Rect(6.9f, -2.45f, .8f, .95f)
        };

        public override string StableId => "h11.embalse.bomba_madre";
        public override string DisplayName => "Embalse · Bomba madre";
        public override Rect[] Cover => Buttresses;
        public override Vector2[] Enemies => new[] { Docks[0] };
        public override EnemyKind[] EnemyKinds => new[] { EnemyKind.BombaMadre };
        public override Vector2[] Conductors(LayoutKind layout) => layout == LayoutKind.Cruce
            ? new[] { new Vector2(-5, -2.8f), new Vector2(-1, .9f), new Vector2(1, -1.25f), new Vector2(5.4f, 2.7f) }
            : new[] { new Vector2(-6.1f, 2.85f), new Vector2(-1, 2.8f), new Vector2(1.55f, -2.9f), new Vector2(6.4f, -2.85f) };
        public override Vector2[] Valves(LayoutKind layout) => layout == LayoutKind.Cruce
            ? new[] { new Vector2(-4, 0), new Vector2(4, 1.1f) }
            : new[] { new Vector2(-2, 2.8f), new Vector2(2, -2.8f) };

        public override bool Validate(out string error)
        {
            foreach (var dock in Docks)
            foreach (var cover in Buttresses)
                if (new Rect(cover.xMin - .7f, cover.yMin - .7f, cover.width + 1.4f, cover.height + 1.4f).Contains(dock))
                { error = "Un atraque de Bomba madre invade un contrafuerte."; return false; }
            error = null;
            return true;
        }
    }
}
