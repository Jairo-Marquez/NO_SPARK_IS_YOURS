using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class CampanaSceneTests : ReviewTestScope
    {
        const string Atlas = "NoSpark.Fundicion.Expedition.C08Atlas";
        const float Step = .02f;
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly V FiringStance = new V(3.4f, 0);

        [UnityTest]
        public IEnumerator DefeatAllThreePhasesWithInitialNeedleAndReopenTheReturn()
        {
            string fixture = Path.Combine(FixtureRepository.AllowedRoot, "p07");
            using (var repo = new FixtureRepository(fixture)) repo.Commit(Seed(), 0);
            bool previousAtlas = SessionState.GetBool(Atlas, false), reduced = ReviewProfiles.ReducedMotion;
            R01Host host = null;
            long exitRevision = -1;
            try
            {
                SessionState.SetBool(Atlas, true);
                R01Host.FixtureOverride = fixture;
                EditorSceneManager.OpenScene(R01Host.ScenePath, OpenSceneMode.Single);
                yield return new EnterPlayMode(false);
                double deadline = EditorApplication.timeSinceStartup + 40;
                while (((host = UnityEngine.Object.FindAnyObjectByType<R01Host>()) == null || !host.Ready) &&
                    EditorApplication.timeSinceStartup < deadline) yield return null;
                Assert.That(host && host.Ready, Is.True, host ? host.Error : "R01Host");
                host.enabled = false;
                host.ResumeFromUI();
                ReviewProfiles.ReducedMotion = false;
                var s = host.Session;
                Assert.That(s.State.Temporary.Space, Is.EqualTo(WorldGraph.FoundryRegulation));
                var entry = s.Connections.Single(e => e.From == WorldGraph.FoundryRegulation && e.To == WorldGraph.FoundryMain);
                Walk(s, new V(s.Combat.Player.Position.x, 0));
                Walk(s, WorldGraph.DoorArrival(entry));
                Assert.That(s.Interact(), Is.True);
                Assert.That(s.State.Temporary.Space, Is.EqualTo(WorldGraph.FoundryMain));
                typeof(R01Host).GetMethod("Rebuild", Private).Invoke(host, new object[] { true });
                var physics = (IWorldPhysics)typeof(R01Host).GetField("physics", Private).GetValue(host);
                var c = s.Combat;
                var bell = c.RedesignedCampana;
                Assert.That(bell, Is.Not.Null);
                Assert.That(bell.Health, Is.EqualTo(3));
                Assert.That(c.Needle.Kind, Is.EqualTo(NeedleKind.Thrown));
                var exit = s.Connections.Single(e => e.From == WorldGraph.FoundryMain && e.To == StableIds.Bank);
                Assert.That(s.RouteOpen(exit), Is.False);

                var facts = new List<Fact>();
                var closures = new List<float> { bell.Health };
                var documented = new HashSet<string>();
                V? escape = null;
                s.Changed += facts.Add;
                for (int i = 0; i < 4500 && !c.Completed && !s.Defeated; i++)
                {
                    DocumentState(host, documented);
                    float previous = bell.Health;
                    s.Step(Step, CombatInput(c, physics, ref escape));
                    if (bell.Health < previous) closures.Add(bell.Health);
                }
                Assert.That(c.Completed && !s.Defeated, Is.True,
                    $"Miga {c.Integrity.Value} en {c.Player.Position.x},{c.Player.Position.y} | " +
                    $"Campana fase {bell.PatternStep + 1}, estado {bell.AttackState}, cierres {bell.Health} | " +
                    string.Join(", ", c.Enemies.Where(e => e.Alive).Select(e => $"{e.Id} {e.Health}")));
                Assert.That(documented, Is.EquivalentTo(new[] { "I-corredor", "II-doble-corredor",
                    "III-aviso-vapor", "III-vapor-activo", "apertura", "auxiliar" }));
                Assert.That(closures, Is.EqualTo(new[] { 3f, 2f, 1f, 0f }));
                Assert.That(facts.Where(f => f.Kind == "enemy.damage" && f.Detail == bell.Id).Select(f => f.Amount),
                    Is.EqualTo(new[] { 1f, 1f, 1f }));
                Assert.That(facts.Count(f => f.Kind == "guardian.auxiliary"), Is.EqualTo(1));
                var damage = facts.Where(f => f.Kind == "player.damage").Select(f => $"{f.Tick} (-{f.Amount})").ToArray();
                Assert.That(damage, Is.Empty, "Ruta de evasión con movimiento normal");
                Assert.That(facts.Count(f => f.Kind == "expedition.reward" && f.Detail == WorldGraph.Heat), Is.EqualTo(1));
                Assert.That(s.RouteOpen(exit), Is.True);
                Assert.That(WorldGraph.Has(s.State.Restorations, WorldGraph.ExpeditionCeramic), Is.True);
                Assert.That(WorldGraph.Has(s.State.ClearedSpaces, WorldGraph.FoundryMain), Is.True);
                Assert.That(R04Presentation.CampanaHud(c).state, Is.EqualTo("Cámara despejada"));
                Capture(host, "derrota-y-despeje");
                TestContext.WriteLine($"P07_GAMEPLAY cierres={string.Join(",", closures)} Miga={c.Integrity.Value} " +
                    $"tiempo={c.Elapsed:F2} revisión_despeje={s.State.Revision} avisos_sonoros={host.Presentation.Audio.AcceptedCues}");
                Walk(s, new V(c.Player.Position.x, 0));
                Walk(s, V.zero);
                Walk(s, WorldGraph.DoorArrival(exit));
                for (int i = 0; i < 80 && !c.ClocksReady; i++) s.Step(Step, default);
                Assert.That(s.Interact(), Is.True);
                Assert.That(s.State.Temporary.Space, Is.EqualTo(StableIds.Bank));
                exitRevision = s.State.Revision;
            }
            finally
            {
                if (host) host.ReleaseForReview();
                ReviewProfiles.ReducedMotion = reduced;
                SessionState.SetBool(Atlas, previousAtlas);
                R01Host.FixtureOverride = null;
            }
            yield return new ExitPlayMode();
            ReopenEnvironmentAfterPlay();
            using var reopened = new FixtureRepository(fixture);
            var persisted = reopened.Load();
            Assert.That(persisted.Schema, Is.EqualTo(2));
            Assert.That(persisted.Revision, Is.EqualTo(exitRevision));
            Assert.That(persisted.Temporary.Space, Is.EqualTo(StableIds.Bank));
            Assert.That(WorldGraph.Has(persisted.Restorations, WorldGraph.Heat), Is.True);
            Assert.That(WorldGraph.Has(persisted.Restorations, WorldGraph.ExpeditionCeramic), Is.True);
            Assert.That(WorldGraph.Has(persisted.Restorations, WorldGraph.TesaRepair), Is.True);
            Assert.That(WorldGraph.Has(persisted.UnlockedRoutes, WorldGraph.FoundryShortcut), Is.True);
            TestContext.WriteLine($"P07_CONTINUAR schema={persisted.Schema} revisión={exitRevision} sala={persisted.Temporary.Space}");
        }

        static SaveData Seed()
        {
            var seed = FoundryExpeditionReview.InitialSnapshot(trama: true, airRestored: true);
            seed.ExpeditionCount = 1;
            foreach (string room in new[] { StableIds.Encounter, WorldGraph.FoundryStore, WorldGraph.FoundryPressure,
                WorldGraph.FoundryOvens, WorldGraph.FoundryRegulation })
            {
                seed.DiscoveredSpaces = WorldGraph.Add(seed.DiscoveredSpaces, room);
                seed.ClearedSpaces = WorldGraph.Add(seed.ClearedSpaces, room);
            }
            foreach (string restoration in new[] { WorldGraph.Draft, WorldGraph.Circuit })
                seed.Restorations = WorldGraph.Add(seed.Restorations, restoration);
            foreach (string route in new[] { WorldGraph.OvenRoute, WorldGraph.MainRoute, WorldGraph.InternalShortcut })
                seed.UnlockedRoutes = WorldGraph.Add(seed.UnlockedRoutes, route);
            seed.Temporary.Space = seed.Checkpoint = WorldGraph.FoundryRegulation;
            seed.Temporary.EncounterCleared = true;
            return seed;
        }

        internal static FrameInput CombatInput(CombatWorld c, IWorldPhysics physics, ref V? escape)
        {
            var bell = c.RedesignedCampana;
            var reserve = c.Enemies.Single(e => e.Role == EnemyRole.Closer);
            V player = c.Player.Position;
            V move = V.Distance(player, FiringStance) > .15f ? (FiringStance - player).normalized : V.zero;
            if (escape.HasValue && (V.Distance(player, escape.Value) < .14f ||
                Threatened(c, reserve, physics, escape.Value))) escape = null;
            if (!escape.HasValue && Threatened(c, reserve, physics, player))
            {
                V destination = player;
                float preferred = float.NegativeInfinity;
                for (int i = 0; i < 16; i++)
                {
                    V direction = V.Rotate(V.right, i * 22.5f);
                    V possible = physics.Move(player, c.Player.Radius, direction * 2.4f);
                    if (V.Distance(possible, player) < .16f || !physics.Visible(player, possible)) continue;
                    float score = V.Distance(player, possible) - .08f * V.Distance(possible, FiringStance);
                    if (!Threatened(c, reserve, physics, possible)) score += 4;
                    if (score <= preferred) continue;
                    destination = possible;
                    preferred = score;
                }
                escape = destination;
            }
            bool flee = escape.HasValue;
            if (flee) move = (escape.Value - player).normalized;
            else if (Threatened(c, reserve, physics, player + move * .16f)) move = V.zero;
            if (!bell.Alive && reserve.Alive && !flee && V.Distance(player, reserve.Position) > 3.8f)
            {
                V towards = (reserve.Position - player).normalized;
                if (V.Distance(physics.Move(player, c.Player.Radius, towards * .12f), player) < .04f)
                    towards = V.Perpendicular(towards);
                move = towards;
            }
            var target = bell.Alive && bell.AttackState == 3 ? bell : reserve;
            V delta = target.Position - player;
            bool fire = target.Alive && delta.magnitude < 4.1f && physics.Visible(player, target.Position);
            if (fire && !flee && target == bell) move = V.zero;
            return new FrameInput { Move = move, Aim = delta.normalized, Fire = fire };
        }

        static bool Threatened(CombatWorld c, Combatant reserve, IWorldPhysics physics, V point)
        {
            if (reserve.Alive && (reserve.AttackState == 1 || reserve.AttackState == 2) &&
                new Influence(reserve.Position, reserve.Aim, 2.65f, 2.35f).Contains(point, c.Player.Radius) &&
                physics.Visible(reserve.Position, point))
                return true;
            var bell = c.RedesignedCampana;
            if (!bell.Alive) return false;
            if ((c.CampanaSteamWarning || c.CampanaSteamActive) &&
                (V.Distance(point, c.CampanaSteamFirst) < 1.73f || V.Distance(point, c.CampanaSteamSecond) < 1.73f))
                return true;
            bool corridor = (c.CampanaPrimaryWarning &&
                new Influence(bell.Position, bell.Aim, 18, CombatWorld.CampanaCorridorWidth).Contains(point, c.Player.Radius + .22f)) ||
                (c.CampanaSecondaryWarning &&
                new Influence(bell.Position, c.CampanaSecondaryAim, 18, CombatWorld.CampanaCorridorWidth)
                    .Contains(point, c.Player.Radius + .22f));
            return corridor && physics.Visible(bell.Position, point);
        }

        static void Walk(GameSession s, V target)
        {
            var c = s.Combat;
            for (int i = 0; i < 350 && V.Distance(c.Player.Position, target) > .13f; i++)
                s.Step(Step, new FrameInput { Move = (target - c.Player.Position).normalized });
            Assert.That(V.Distance(c.Player.Position, target), Is.LessThanOrEqualTo(.14f),
                $"Ruta física a {target.x},{target.y} desde {c.Player.Position.x},{c.Player.Position.y}");
        }

        static void DocumentState(R01Host host, HashSet<string> documented)
        {
            var c = host.Session.Combat;
            var bell = c.RedesignedCampana;
            if (bell.PatternStep == 0 && c.CampanaPrimaryWarning)
                CaptureBoth(host, documented, "I-corredor", "corredor 1 continuo", 3);
            if (c.CampanaPrimaryWarning && c.CampanaSecondaryWarning)
                CaptureBoth(host, documented, "II-doble-corredor", "corredor 2 discontinuo", 32);
            if (c.CampanaSteamWarning)
                CaptureBoth(host, documented, "III-aviso-vapor", "círculo de vapor", 40);
            if (c.CampanaSteamActive)
                CaptureBoth(host, documented, "III-vapor-activo", "círculo de vapor", 80);
            if (bell.AttackState == 3)
                CaptureBoth(host, documented, "apertura", "flanco abierto", 2);
            if (bell.PatternStep == 1 && c.Enemies.Any(e => e.Role == EnemyRole.Closer && e.Alive))
                documented.Add("auxiliar");
        }

        static void CaptureBoth(R01Host host, HashSet<string> documented, string name, string marker, int count)
        {
            if (!documented.Add(name)) return;
            foreach (bool reduced in new[] { false, true })
            {
                ReviewProfiles.ReducedMotion = reduced;
                Capture(host, name + (reduced ? "-reducido" : "-normal"));
                var sprites = host.GetComponentsInChildren<SpriteRenderer>();
                Assert.That(sprites.Count(r => r.enabled && r.name == "Campana · " + marker), Is.EqualTo(count));
                if (name == "II-doble-corredor")
                    Assert.That(sprites.Count(r => r.enabled && r.name == "Campana · corredor 1 continuo"), Is.EqualTo(3));
            }
            ReviewProfiles.ReducedMotion = false;
        }

        static void Capture(R01Host host, string name)
        {
            typeof(R01Host).GetMethod("Paint", Private).Invoke(host, null);
            host.Presentation.Tick(0);
            const int width = 1280, height = 720;
            var view = host.View;
            var frame = RenderTexture.GetTemporary(width, height, 24);
            var bitmap = new Texture2D(width, height, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            var previousTarget = view.targetTexture;
            float aspect = view.aspect;
            try
            {
                view.aspect = (float)width / height;
                view.targetTexture = frame;
                view.Render();
                RenderTexture.active = frame;
                bitmap.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                bitmap.Apply();
                Assert.That(bitmap.GetPixels32().Where((_, i) => i % 911 == 0).Distinct().Count(), Is.GreaterThan(20));
                string file = EvidenceFile("P07-" + name + ".png");
                File.WriteAllBytes(file, bitmap.EncodeToPNG());
                var hud = R04Presentation.CampanaHud(host.Session.Combat);
                TestContext.WriteLine("P07_CAPTURE " + file);
                TestContext.WriteLine($"P07_FRAME {name} | {hud.title} | {hud.state}");
            }
            finally
            {
                view.targetTexture = previousTarget;
                view.aspect = aspect;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(frame);
                UnityEngine.Object.DestroyImmediate(bitmap);
            }
        }
    }
}
