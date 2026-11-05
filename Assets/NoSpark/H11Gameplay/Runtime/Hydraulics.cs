using NoSpark.Operation;
using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.H11Gameplay
{
    public enum FlowPhase { Warning, Active, Recovery }

    public static class Hydraulics
    {
        public const float WarningTime = 1;
        public const float ActiveTime = 2;
        public const float CycleTime = 5.2f;
        public const float FlowSpeedPixels = 25;
        public static FlowPhase Phase(float time) =>
            time < WarningTime ? FlowPhase.Warning : time < WarningTime + ActiveTime ? FlowPhase.Active : FlowPhase.Recovery;
        public static float Advance(float clock, float delta) => Mathf.Repeat(clock + delta, CycleTime);

        public static readonly Vector2 Entry = new Vector2(-8.55f, 0);
        public static readonly Vector2[] Stations =
        {
            new Vector2(-7.2f, 1.3f), new Vector2(-7.2f, -1.3f),
            new Vector2(.5f, 1.4f), new Vector2(.5f, -1.4f), new Vector2(8.35f, 0)
        };
        public static readonly Vector2[] Service =
        {
            new Vector2(7.6f, 2.5f), new Vector2(7.6f, -2.8f), new Vector2(8.65f, 0)
        };

        public const float NorthY = 2.05f;
        public const float SouthY = -2.05f;
        public const float FirstX = -4.65f;
        public const float SecondX = 3.2f;
        public const float HalfLane = .72f;

        public static bool FirstOpen(ReservoirProgress progress, WaterRoute route) => route != WaterRoute.None && progress.intake == route;
        public static bool SecondOpen(ReservoirProgress progress, WaterRoute route) => route != WaterRoute.None && progress.crossing == route;

        public static Vector2 Displacement(Rect field, Vector2 player, Vector2 direction, float time, float dt) =>
            Phase(time) == FlowPhase.Active && field.Contains(player) ? direction * StageRules.U(FlowSpeedPixels) * dt : Vector2.zero;
    }

    internal sealed class HydraulicSector
    {
        private readonly StageASession session;
        private readonly Transform root;
        private readonly H11Art art;
        private readonly Bridge firstNorth, firstSouth, secondNorth, secondSouth;
        private readonly SpriteRenderer firstFlow, secondFlow;
        private readonly GameObject gateOpen, gateClosed;
        private readonly Rect firstField = new Rect(-5.85f, -2.72f, 2.4f, 1.34f);
        private readonly Rect secondField = new Rect(2.0f, 1.38f, 2.4f, 1.34f);
        private float firstClock, secondClock;

        public HydraulicSector(StageASession session, H11Art art, bool restored)
        {
            this.session = session;
            this.art = art;
            root = new GameObject("H11 · Entrada hidráulica").transform;
            root.SetParent(session.transform, false);
            var v = session.Visuals;
            art.Draw(v, root, "reservoir_dark_water", Vector2.zero, new Vector2(19.2f, 7.6f), H11Art.DarkWater, -20);
            Island(-7.5f, 4);
            Island(-.7f, 5.9f);
            Island(6.8f, 5.4f);
            Wall("Pretil oeste", new Vector2(-9.7f, 0), new Vector2(.3f, 8.2f));
            Wall("Pretil este", new Vector2(9.7f, 0), new Vector2(.3f, 8.2f));
            Wall("Pretil norte", new Vector2(0, 3.85f), new Vector2(20, .3f));
            Wall("Pretil sur", new Vector2(0, -3.85f), new Vector2(20, .3f));
            if (restored)
                for (int i = -8; i <= 8; i += 2)
                    v.MakeSprite("Baliza restaurada", root, new Vector2(i, 3.48f), new Vector2(.35f, .14f), StageVisuals.Amber, 2);
            Gap(Hydraulics.FirstX);
            Gap(Hydraulics.SecondX);
            firstNorth = new Bridge(this, Hydraulics.FirstX, Hydraulics.NorthY);
            firstSouth = new Bridge(this, Hydraulics.FirstX, Hydraulics.SouthY);
            secondNorth = new Bridge(this, Hydraulics.SecondX, Hydraulics.NorthY);
            secondSouth = new Bridge(this, Hydraulics.SecondX, Hydraulics.SouthY);
            Wall("Contrafuerte · rodeo norte", new Vector2(-6.3f, 1.12f), new Vector2(.46f, 1.46f));
            Wall("Contrafuerte · rodeo sur", new Vector2(1.28f, -.94f), new Vector2(.52f, 1.55f));
            firstFlow = Current(firstField, Vector2.left);
            secondFlow = Current(secondField, Vector2.right);
            foreach (var p in Hydraulics.Stations)
                v.Ring("Mecanismo · E", root, p, .43f, .07f, StageVisuals.Amber, 21, 6);
            v.Ring("Regreso seguro · Esc", root, Hydraulics.Entry, .52f, .07f, StageVisuals.Copper, 21, 4);
            gateClosed = art.Draw(v, root, "gate_closed", new Vector2(9.02f, 0), new Vector2(.8f, 1.25f), H11Art.Stone, 5).gameObject;
            gateOpen = art.Draw(v, root, "gate_open", new Vector2(9.02f, 0), new Vector2(.8f, 1.25f), H11Art.Flow, 5).gameObject;
        }

        public GameObject Root => root.gameObject;

        public void Apply(ReservoirProgress progress)
        {
            firstNorth.Open(Hydraulics.FirstOpen(progress, WaterRoute.North));
            firstSouth.Open(Hydraulics.FirstOpen(progress, WaterRoute.South));
            secondNorth.Open(Hydraulics.SecondOpen(progress, WaterRoute.North));
            secondSouth.Open(Hydraulics.SecondOpen(progress, WaterRoute.South));
            gateClosed.SetActive(progress.crossing == WaterRoute.None);
            gateOpen.SetActive(progress.crossing != WaterRoute.None);
            firstFlow.gameObject.SetActive(progress.intake == WaterRoute.South);
            secondFlow.gameObject.SetActive(progress.crossing == WaterRoute.North);
            Repaint(firstFlow, firstClock);
            Repaint(secondFlow, secondClock);
            Physics2D.SyncTransforms();
        }

        public void Tick(float dt)
        {
            TickCurrent(firstFlow, firstField, Vector2.left, ref firstClock, dt);
            TickCurrent(secondFlow, secondField, Vector2.right, ref secondClock, dt);
        }

        private void TickCurrent(SpriteRenderer renderer, Rect field, Vector2 direction, ref float clock, float dt)
        {
            if (!renderer.gameObject.activeSelf) return;
            clock = Hydraulics.Advance(clock, dt);
            Repaint(renderer, clock);
            var delta = Hydraulics.Displacement(field, session.Player.Position, direction, clock, dt);
            if (delta != Vector2.zero) session.Player.ApplyCurrent(delta);
        }

        private static void Repaint(SpriteRenderer renderer, float time)
        {
            switch (Hydraulics.Phase(time))
            {
                case FlowPhase.Warning: renderer.color = new Color(1f, .69f, .28f, .62f); break;
                case FlowPhase.Active: renderer.color = new Color(.53f, .94f, 1f, .84f); break;
                default: renderer.color = new Color(.42f, .56f, .67f, .22f); break;
            }
        }

        private SpriteRenderer Current(Rect field, Vector2 direction)
        {
            var renderer = art.Draw(session.Visuals, root, "reservoir_flowing_water", field.center, field.size,
                H11Art.Flow, 4);
            var arrows = new GameObject("Flechas de corriente").transform;
            arrows.SetParent(renderer.transform, false);
            for (int i = -1; i <= 1; i++)
            {
                Vector2 point = new Vector2(i * .26f, 0);
                Vector2 tip = point + direction * .08f;
                session.Visuals.Line("Flecha", arrows, tip, point + Vector2.up * .15f, .04f, Color.white, 5);
                session.Visuals.Line("Flecha", arrows, tip, point + Vector2.down * .15f, .04f, Color.white, 5);
            }
            return renderer;
        }

        private void Island(float x, float width)
        {
            session.Visuals.MakeSprite("Isla de contrafuertes", root, new Vector2(x, 0), new Vector2(width, 7.3f), H11Art.Stone, -10);
            for (int i = -3; i <= 3; i++)
                session.Visuals.Line("Junta de isla", root, new Vector2(x - width / 2, i), new Vector2(x + width / 2, i), .025f, H11Art.DarkWater, -9);
        }

        private void Gap(float x)
        {
            Barrier(x, -3.92f, Hydraulics.SouthY - Hydraulics.HalfLane);
            Barrier(x, Hydraulics.SouthY + Hydraulics.HalfLane, Hydraulics.NorthY - Hydraulics.HalfLane);
            Barrier(x, Hydraulics.NorthY + Hydraulics.HalfLane, 3.92f);
        }

        private void Barrier(float x, float low, float high)
        {
            Wall("Vacío protegido por baranda", new Vector2(x, (low + high) * .5f), new Vector2(1.72f, high - low), H11Art.DarkWater);
            foreach (int side in new[] { -1, 1 })
                session.Visuals.Line("Baranda", root, new Vector2(x + side * .83f, low), new Vector2(x + side * .83f, high), .075f, H11Art.Stone, 2);
        }

        private GameObject Wall(string name, Vector2 p, Vector2 size, Color? color = null)
        {
            var go = session.Visuals.MakeSprite(name, root, p, size, color ?? H11Art.Stone, 1).gameObject;
            go.AddComponent<SolidWall>();
            go.AddComponent<BoxCollider2D>().size = Vector2.one;
            return go;
        }

        private sealed class Bridge
        {
            private readonly GameObject intact, broken, wall;
            public Bridge(HydraulicSector sector, float x, float y)
            {
                var p = new Vector2(x, y);
                var v = sector.session.Visuals;
                var size = new Vector2(1.75f, Hydraulics.HalfLane * 2);
                intact = sector.art.Draw(v, sector.root, "service_bridge_active", p, size, H11Art.Stone, 2).gameObject;
                broken = sector.art.Draw(v, sector.root, "service_bridge_broken", p, size, H11Art.DarkWater, 2).gameObject;
                wall = sector.Wall("Paso cerrado", p, new Vector2(1.72f, size.y + .02f), H11Art.DarkWater);
            }
            public void Open(bool open)
            {
                wall.SetActive(!open);
                broken.SetActive(!open);
                intact.SetActive(open);
            }
        }
    }
}
