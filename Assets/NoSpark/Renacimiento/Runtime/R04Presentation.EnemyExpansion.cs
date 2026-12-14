using System;
using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        sealed class ExpansionEnemyVisual
        {
            public Combatant Enemy;
            public Transform Body;
            public SpriteRenderer Shell, GateTop, GateBottom, GateInterior;
            public Color RestColor = SootShell;
            public readonly List<Transform> Claws = new List<Transform>();
            public SootPreparation SootPose;
            public SpriteRenderer PicketCore;
        }

        sealed class SootPreparation
        {
            public readonly List<(SpriteRenderer renderer, Vector3 rest, Vector3 prepared)> Jaws = new(4);
            public readonly List<(Transform part, Vector3 restCenter, Quaternion restAngle,
                Vector3 openCenter, Quaternion openAngle)> Legs = new(6);
            public bool Prepared;
        }

        readonly List<ExpansionEnemyVisual> expansionEnemyVisuals = new List<ExpansionEnemyVisual>();
        static readonly Color SootShell = new Color(.27f, .30f, .29f);
        static readonly Color Rust = new Color(.68f, .52f, .38f);
        static readonly Color PicketWarning = new Color(1f, .66f, .89f);
        static readonly Color SootWarning = new Color(1f, .75f, .37f);
        static readonly Color SootEmber = new Color32(246, 150, 90, 255);

        public static bool ExpansionWarningVisible(Combatant enemy) => enemy.Alive && enemy.AttackState == 1;

        void BuildEnemyExpansionVisuals(CombatWorld combat)
        {
            expansionEnemyVisuals.Clear();
            bool casa=combat.BrassArchive && combat.PreparedComposition==PreparedEnemyComposition.CreatureFactory;
            foreach (var enemy in combat.Enemies)
            {
                if (enemy.Role==EnemyRole.BrassIndex || !CombatWorld.IsExpansionEnemy(enemy.Role)) continue;
                var view = new ExpansionEnemyVisual { Enemy = enemy, Body = ExpansionGroup(enemy.Id, root) };
                Transform body = view.Body;
                switch (enemy.Role)
                {
                    case EnemyRole.SootRondador:
                        view.SootPose = new SootPreparation();
                        view.Shell = ExpansionRect("Carcasa de hollín", body, new V(-.10f, 0), new V(.64f, .47f), SootShell);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            for (int i = 0; i < 3; i++)
                            {
                                float x = -.34f + i * .20f;
                                var start = new V(x, .16f * side);
                                var end = new V(x - .13f, .39f * side);
                                var leg = ExpansionLine("Pata", body, start, end, .065f, Rust, 10).transform;
                                V opened = V.Rotate(end - start, -15 * side);
                                view.SootPose.Legs.Add((leg, leg.localPosition, leg.localRotation,
                                    UnityPhysics.ToUnity(start + opened * .5f), ExpansionAngle(opened)));
                            }
                            var claw = ExpansionGroup("Pinza", body);
                            claw.localPosition = UnityPhysics.ToUnity(new V(.20f, .19f * side));
                            ExpansionLine("Pinza · brazo", claw, V.zero, new V(.20f, .12f * side), .09f, Rust, 11);
                            for (int jaw = -1; jaw <= 1; jaw += 2)
                            {
                                var renderer = ExpansionLine("Pinza · mordaza", claw, new V(.20f, .12f * side),
                                    new V(.34f, .12f * side + .08f * jaw), .055f, SootWarning, 11);
                                var rest = renderer.transform.localScale;
                                var prepared = rest;
                                prepared.y = .080f / renderer.sprite.bounds.size.y;
                                view.SootPose.Jaws.Add((renderer, rest, prepared));
                            }
                            view.Claws.Add(claw);
                        }
                        break;
                    case EnemyRole.NestBuilder:
                        if (casa)
                        {
                            view.Shell=Image("Estante del nidificador",CasaArtPath+"clasificador",V.zero,new V(1.58f,1.17f),11,body);
                            view.RestColor=Color.white;
                            ExpansionRect("Pletina del estante",body,new V(0,-.39f),new V(1.45f,.11f),Rust,12);
                        }
                        else
                        {
                            view.Shell=ExpansionRect("Carcasa anclada",body,V.zero,new V(1.14f,.96f),SootShell);
                            ExpansionRect("Anclaje",body,V.zero,new V(1.20f,.12f),Rust,12);
                        }
                        view.GateInterior = ExpansionRect("Hueco de compuerta", body, V.zero, new V(.67f, .62f), PicketWarning, 13);
                        view.GateTop = ExpansionRect("Compuerta superior", body, new V(0, .155f), new V(.71f, .31f), Rust, 14);
                        view.GateBottom = ExpansionRect("Compuerta inferior", body, new V(0, -.155f), new V(.71f, .31f), Rust, 14);
                        break;
                    case EnemyRole.Picket:
                        if (casa)
                        {
                            view.Shell=Image("Ficha del Piquete",CasaArtPath+"nota",V.zero,new V(.65f,.51f),11,body);
                            view.RestColor=Color.white;
                        }
                        else
                        {
                            view.Shell = ExpansionRect("Carcasa del Piquete", body, V.zero, new V(.41f, .41f), SootShell);
                            view.Shell.transform.localRotation = Quaternion.Euler(0, 0, 45);
                        }
                        view.PicketCore = ExpansionRect("Núcleo", body, V.zero, new V(.24f, .24f), PicketWarning, 12);
                        view.PicketCore.transform.localRotation = Quaternion.Euler(0, 0, 45);
                        break;
                }

                expansionEnemyVisuals.Add(view);
            }
            TickEnemyExpansionVisuals(0);
        }

        static void ApplySootPreparation(ExpansionEnemyVisual view, bool warning)
        {
            var pose = view.SootPose;
            if (pose.Prepared == warning) return;
            pose.Prepared = warning;
            view.Claws[0].localRotation = Quaternion.Euler(0, 0, warning ? -32 : 0);
            view.Claws[1].localRotation = Quaternion.Euler(0, 0, warning ? 32 : 0);
            foreach (var (renderer, rest, prepared) in pose.Jaws)
            {
                renderer.transform.localScale = warning ? prepared : rest;
                renderer.color = warning ? SootEmber : SootWarning;
            }
            foreach (var (part, restCenter, restAngle, openCenter, openAngle) in pose.Legs)
            {
                part.localPosition = warning ? openCenter : restCenter;
                part.localRotation = warning ? openAngle : restAngle;
            }
        }

        void TickEnemyExpansionVisuals(float dt)
        {
            foreach (var view in expansionEnemyVisuals)
            {
                var enemy = view.Enemy;
                bool warning = ExpansionWarningVisible(enemy) && !host.Session.Combat.Defeated;
                if (view.SootPose != null) ApplySootPreparation(view, warning);
                view.Body.gameObject.SetActive(enemy.Alive);
                if (!enemy.Alive) continue;

                var position = UnityPhysics.ToUnity(enemy.Position);
                var rotation = Quaternion.Euler(0, 0, Mathf.Atan2(enemy.Aim.y, enemy.Aim.x) * Mathf.Rad2Deg);
                view.Body.position = position;
                if (enemy.Role == EnemyRole.SootRondador) view.Body.rotation = rotation;
                if (view.PicketCore)
                {
                    view.PicketCore.enabled = warning || view.RestColor != Color.white;
                    // The shell opens around its own core before the detonation.
                    view.PicketCore.transform.localScale = warning ? new Vector3(.50f,.19f,1) : new Vector3(.24f,.24f,1);
                    view.PicketCore.transform.localRotation = Quaternion.Euler(0,0,warning ? 0 : 45);
                    view.Shell.transform.localPosition = warning ? new Vector3(0,-.10f,0) : Vector3.zero;
                }
                view.Shell.color = hit.TryGetValue(enemy.Id, out float impact) && impact > 0 ? Color.white : view.RestColor;
                if (impact > 0) hit[enemy.Id] = Mathf.Max(0, impact - dt);
                if (view.GateInterior)
                {
                    view.GateInterior.enabled = warning;
                    view.GateTop.transform.localPosition = new Vector3(0, warning ? .40f : .155f, 0);
                    view.GateBottom.transform.localPosition = new Vector3(0, warning ? -.40f : -.155f, 0);
                }
            }
        }

        static Transform ExpansionGroup(string name, Transform owner)
        {
            var group = new GameObject(name).transform;
            group.SetParent(owner, false);
            return group;
        }

        SpriteRenderer ExpansionRect(string name, Transform parent, V position, V size, Color color, int order = 11)
        {
            var part = Image(name, null, V.zero, size, order, parent);
            part.transform.localPosition = UnityPhysics.ToUnity(position);
            part.color = color;
            return part;
        }

        SpriteRenderer ExpansionLine(string name, Transform parent, V a, V b, float width, Color color, int order)
        {
            V direction = b - a;
            var part = ExpansionRect(name, parent, (a + b) * .5f, new V(direction.magnitude + width * .35f, width), color, order);
            part.transform.localRotation = ExpansionAngle(direction);
            return part;
        }

        static Quaternion ExpansionAngle(V direction) =>
            Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
    }
}
