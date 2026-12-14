using System;
using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        sealed class PilotVisual
        {
            public Combatant Enemy;
            public SpriteRenderer Body;
            public SpriteRenderer[] Marks;
            public V LastPosition;
            public float Travel, PoseTime;
            public int Pose = -1, Direction;
            public bool WasAlive;
        }

        static readonly Color PilotWarningShade = new Color(.16f, .09f, .13f, .98f);
        static readonly Color PilotRopeColor = new Color(.69f, .95f, .81f, 1f);
        readonly List<PilotVisual> pilotVisuals = new List<PilotVisual>();
        Sprite[,] pilotScreenSprites, pilotRegulatorSprites;
        float pilotConfirmationAt = -10, pilotCancellationAt = -10, pilotPushAt = -10;

        void BuildPilotVisuals(CombatWorld combat)
        {
            pilotVisuals.Clear();
            pilotConfirmationAt = pilotCancellationAt = pilotPushAt = -10;
            foreach (var enemy in combat.Enemies)
            {
                if (!CombatWorld.IsPilotEnemy(enemy.Role)) continue;
                bool screen = enemy.Role == EnemyRole.RollingScreen;
                if (screen && pilotScreenSprites == null)
                    pilotScreenSprites = LoadEnemyAtlas("r03a_biombo", 4, 17);
                if (!screen && pilotRegulatorSprites == null)
                    pilotRegulatorSprites = LoadEnemyAtlas("r03a_regulador", 1, 15);
                var view = new PilotVisual
                {
                    Enemy = enemy, WasAlive = enemy.Alive, LastPosition = enemy.Position,
                    Body = Image(screen ? "Biombo rodante" : "Regulador de cuerda", null,
                        enemy.Position, new V(1, 1), 13),
                    Marks = screen ? System.Array.Empty<SpriteRenderer>() : new SpriteRenderer[30]
                };
                view.Body.sprite = screen ? pilotScreenSprites[0, 0] : pilotRegulatorSprites[0, 0];
                view.Body.transform.localScale = Vector3.one;
                for (int i = 0; i < view.Marks.Length; i++)
                {
                    var mark = Image("Fibra del vínculo", null,
                        V.zero, new V(1, 1), i % 2 == 0 ? 8 : 9);
                    mark.enabled = false;
                    view.Marks[i] = mark;
                }
                pilotVisuals.Add(view);
            }
        }

        static Sprite[,] LoadEnemyAtlas(string name, int rows, int columns)
        {
            var texture = Resources.Load<Texture2D>("NoSpark/Renacimiento/Art/Enemies/" + name);
            const int size = 64;
            if (!texture || texture.width != size * columns || texture.height != size * rows)
                throw new InvalidOperationException("Atlas de enemigo ausente o con retícula inválida: " + name);
            texture.filterMode = FilterMode.Point;
            var frames = new Sprite[rows, columns];
            for (int row = 0; row < rows; row++)
                for (int col = 0; col < columns; col++)
                {
                    var frame = Sprite.Create(texture, new Rect(col * size, (rows - row - 1) * size, size, size),
                        new Vector2(.5f, .5f), 48, 0, SpriteMeshType.FullRect);
                    frame.name = name + "." + row + "." + col;
                    frames[row, col] = frame;
                }
            return frames;
        }

        void ReleasePilotVisuals()
        {
            if (pilotScreenSprites != null) foreach (var sprite in pilotScreenSprites) UnityEngine.Object.Destroy(sprite);
            if (pilotRegulatorSprites != null) foreach (var sprite in pilotRegulatorSprites) UnityEngine.Object.Destroy(sprite);
        }

        void PilotFact(Fact fact)
        {
            if (fact.Kind == "r03a.regulator.confirmed") pilotConfirmationAt = clock;
            if (fact.Kind == "r03a.regulator.cancelled") pilotCancellationAt = clock;
            if (fact.Kind == "r03a.screen.push") pilotPushAt = clock;
        }

        void TickPilotVisuals(CombatWorld combat, float dt)
        {
            foreach (var view in pilotVisuals)
            {
                var enemy = view.Enemy;
                bool screen = enemy.Role == EnemyRole.RollingScreen;
                bool moving = V.Distance(view.LastPosition, enemy.Position) > .0001f;
                if (moving) view.Travel += V.Distance(view.LastPosition, enemy.Position);
                view.LastPosition = enemy.Position;
                if (screen && enemy.Alive) view.Direction = ActorReview.Direction4(enemy.Aim);
                int pose = enemy.Alive ? screen && enemy.AttackState == 0 && moving ? 6 : enemy.AttackState : -2;
                if (view.Pose != pose) { view.Pose = pose; view.PoseTime = 0; }
                else view.PoseTime += dt;
                bool impact = hit.TryGetValue(enemy.Id, out float left) && left > 0;
                if (impact) hit[enemy.Id] = Mathf.Max(0, left - dt);
                view.Body.enabled = enemy.Alive || view.WasAlive && view.PoseTime < .36f;
                view.Body.transform.position = UnityPhysics.ToUnity(enemy.Position);
                bool reduced = ReviewProfiles.ReducedMotion;
                view.Body.sprite = screen ? pilotScreenSprites[view.Direction, ScreenFrame(view, impact, reduced)] :
                    pilotRegulatorSprites[0, RegulatorFrame(view, impact, reduced)];
                foreach (var mark in view.Marks) mark.enabled = false;
                if (!enemy.Alive || combat.Defeated) continue;
                if (!screen && (enemy.AttackState == 1 || combat.PilotTensorHasPriority))
                    DrawRegulatorLink(view, combat.PilotTensor, combat.PilotTensorHasPriority);
            }
        }

        int ScreenFrame(PilotVisual view, bool impact, bool reduced)
        {
            var e = view.Enemy;
            if (!e.Alive) return reduced || view.PoseTime >= .18f ? 16 : 15;
            if (e.AttackState == 1) return !reduced && e.AttackRemaining > CombatWorld.ScreenWarning * .5f ? 8 : 9;
            if (e.AttackState == CombatWorld.ScreenGuard) return reduced ? 7 : 5 + Mathf.Min(2, (int)(view.PoseTime * 3));
            if (impact) return 14;
            if (e.AttackState == 3)
            {
                float sincePush = clock - pilotPushAt;
                if (sincePush < .18f) return !reduced && sincePush < .09f ? 10 : 11;
                return !reduced && e.Recovery > .75f ? 12 : 13;
            }
            return view.Pose == 6 && !reduced ? 1 + (int)(view.Travel / .207f) % 4 : 0;
        }

        int RegulatorFrame(PilotVisual view, bool impact, bool reduced)
        {
            var e = view.Enemy;
            if (!e.Alive) return reduced || view.PoseTime >= .18f ? 14 : 13;
            if (e.AttackState == 1)
                return reduced ? 4 : 2 + Mathf.Clamp((int)((CombatWorld.RegulatorWarning - e.AttackRemaining) / .25f), 0, 2);
            if (clock - pilotConfirmationAt < .24f) return reduced || clock - pilotConfirmationAt >= .12f ? 6 : 5;
            if (clock - pilotCancellationAt < .26f) return reduced || clock - pilotCancellationAt >= .13f ? 8 : 7;
            if (impact) return 12;
            if (e.AttackState == 3) return reduced ? 11 : 9 + Mathf.Clamp((int)(view.PoseTime / .533f), 0, 2);
            return !reduced && ((int)(view.PoseTime / .45f) & 1) == 1 ? 1 : 0;
        }

        static void DrawRegulatorLink(PilotVisual view, Combatant tensor, bool priority)
        {
            var from = view.Enemy.Position + new V(0, .30f);
            var to = tensor.Position + new V(0, .35f);
            if (!priority)
                for (int i = 0; i < 7; i++)
                    DrawPilotLine(view, i, V.Lerp(from, to, i / 7f), V.Lerp(from, to, (i + .55f) / 7f), PilotRopeColor);
            float size = priority ? .13f : .09f;
            for (int i = 0; i < 2; i++)
            {
                V p = to + new V((i * 2 - 1) * (size + .025f), .22f);
                V top = p + new V(0, size), down = p - new V(0, size);
                V left = p - new V(size, 0), right = p + new V(size, 0);
                int slot = (!priority ? 7 : 0) + i * 4;
                DrawPilotLine(view, slot, left, top, PilotRopeColor);
                DrawPilotLine(view, slot + 1, top, right, PilotRopeColor);
                DrawPilotLine(view, slot + 2, right, down, PilotRopeColor);
                DrawPilotLine(view, slot + 3, down, left, PilotRopeColor);
            }
        }

        static void DrawPilotLine(PilotVisual view, int slot, V from, V to, Color color)
        {
            V delta = to - from;
            for (int i = 0; i < 2; i++)
            {
                var mark = view.Marks[slot * 2 + i];
                mark.enabled = true;
                mark.color = i == 0 ? PilotWarningShade : color;
                mark.transform.SetPositionAndRotation(UnityPhysics.ToUnity((from + to) * .5f),
                    Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg));
                mark.transform.localScale = new Vector3(delta.magnitude + .016f, i == 0 ? .085f : .043f, 1);
            }
        }
    }
}
