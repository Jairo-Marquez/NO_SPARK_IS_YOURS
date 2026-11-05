using NoSpark.H08Expedition;
using NoSpark.Operation;
using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.H10Gameplay
{
    /// <summary>Two physical passes through the H09 workshop. All coordinates are local to its root.</summary>
    public sealed class FoundryCrossing
    {
        public static readonly Vector2 PersonalStation = new Vector2(-7.55f, -2.85f);
        public static readonly Vector2 CessionStation = new Vector2(-7.7f, -.95f);
        public static readonly Vector2 PersonalPass = new Vector2(-1.1f, 1.55f);
        public static readonly Vector2 CessionPass = new Vector2(-1.1f, -2.53f);
        public const float InteractionRadius = 1.15f;

        private static readonly Color DarkCopper = new Color(.24f, .17f, .13f);
        private static readonly Color Blocked = new Color(.53f, .24f, .15f);
        private readonly GameObject personalShutter, cessionShutter;
        private readonly SpriteRenderer personalTrack, cessionTrack, conduit;
        private readonly SpriteRenderer[] personalMarks, cessionMarks;
        private readonly SpriteRenderer offArt, onArt;

        public FoundryCrossing(Transform parent, StageVisuals visuals)
        {
            var root = new GameObject("H10 · Cruce de alimentación").transform;
            root.SetParent(parent, false);
            // Continuous from boundary to boundary. The shutter strips overlap the fixed wall.
            Wall(visuals, root, "Mamparo sur", -5.10f, -3.28f, DarkCopper);
            Wall(visuals, root, "Mamparo central", -1.78f, .78f, DarkCopper);
            Wall(visuals, root, "Mamparo norte", 2.32f, 5.10f, DarkCopper);
            personalShutter = Wall(visuals, root, "Postigo norte", .77f, 2.33f, Blocked);
            cessionShutter = Wall(visuals, root, "Pasarela de conducción cerrada", -3.29f, -1.77f, Blocked);
            personalTrack = visuals.Line("Paso norte · señal de suelo", root,
                PersonalPass + Vector2.left * .85f, PersonalPass + Vector2.right * .85f, .24f, StageVisuals.Copper, 2);
            cessionTrack = visuals.Line("Pasarela sur · señal de suelo", root,
                CessionPass + Vector2.left * 1.6f, CessionPass + Vector2.right * 1.6f, .29f, StageVisuals.Copper, 2);
            conduit = visuals.Line("Conducto derivado", root, CessionPass + new Vector2(-1.6f, -.42f),
                CessionPass + new Vector2(1.6f, -.42f), .12f, StageVisuals.Copper, 3);
            personalMarks = visuals.Ring("Conservar · rombo", root, PersonalStation, .45f, .07f, StageVisuals.Amber, 26, 4).ToArray();
            cessionMarks = visuals.Ring("Ceder · hexágono", root, CessionStation, .45f, .07f, StageVisuals.Cyan, 26, 6).ToArray();
            H10Art.TryDraw(root, visuals, "decision_personal", PersonalStation, Vector2.one * .55f, 27);
            H10Art.TryDraw(root, visuals, "decision_cesion", CessionStation, Vector2.one * .55f, 27);
            H10Art.TryDraw(root, visuals, "path_personal", PersonalPass + new Vector2(.55f, -.3f), new Vector2(1.1f, .55f), 3);
            H10Art.TryDraw(root, visuals, "path_cesion", CessionPass + new Vector2(.7f, -.27f), new Vector2(1.1f, .55f), 3);
            Vector2 indicator = CessionPass + new Vector2(-.55f, -.72f);
            offArt = H10Art.TryDraw(root, visuals, "conduit_off", indicator, new Vector2(.85f, .56f), 5);
            onArt = H10Art.TryDraw(root, visuals, "conduit_on", indicator, new Vector2(.85f, .56f), 5);
            Apply(FoundryApproach.Unset);
        }

        public void Apply(FoundryApproach approach)
        {
            bool personal = approach == FoundryApproach.Personal;
            bool ceded = approach == FoundryApproach.Ceded;
            personalShutter.SetActive(!personal);
            cessionShutter.SetActive(!ceded);
            personalTrack.color = personal ? StageVisuals.Amber : DarkCopper;
            cessionTrack.color = ceded ? StageVisuals.Cyan : DarkCopper;
            conduit.color = ceded ? StageVisuals.Cyan : DarkCopper;
            foreach (var mark in personalMarks) mark.color = personal || approach == FoundryApproach.Unset ? StageVisuals.Amber : StageVisuals.Copper;
            foreach (var mark in cessionMarks) mark.color = ceded || approach == FoundryApproach.Unset ? StageVisuals.Cyan : StageVisuals.Copper;
            if (offArt) offArt.enabled = !ceded;
            if (onArt) onArt.enabled = ceded;
            Physics2D.SyncTransforms();
        }

        private static GameObject Wall(StageVisuals v, Transform root, string name, float low, float high, Color color)
        {
            var wall = v.MakeSprite(name, root, new Vector2(PersonalPass.x, (low + high) * .5f),
                new Vector2(.22f, high - low), color, 6).gameObject;
            wall.AddComponent<SolidWall>();
            wall.AddComponent<BoxCollider2D>().size = Vector2.one;
            return wall;
        }
    }
}
