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
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class MechanismDefenseSceneTests : ReviewTestScope
    {
        const string Atlas = "NoSpark.Fundicion.Expedition.C08Atlas";
        const float Step = MechanismDefenseTests.Tick;
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly V SetUpByEast = new V(7.65f, -1.15f);

        [UnityTest]
        public IEnumerator OrdinaryEAndInitialNeedleWinOnBancalesWithBothMotionModes()
        {
            using (var repo = new FixtureRepository(MechanismDefenseTests.Folder))
                repo.Commit(MechanismDefenseTests.Seed(78), 0);
            bool previousAtlas = SessionState.GetBool(Atlas, false), reduced = ReviewProfiles.ReducedMotion;
            R01Host host = null;
            Keyboard keyboard = null;
            InputSettings isolatedInput = null, previousInput = null;
            float timeScale = Time.timeScale;
            try
            {
                SessionState.SetBool(Atlas, true);
                R01Host.FixtureOverride = MechanismDefenseTests.Folder;
                EditorSceneManager.OpenScene(R01Host.ScenePath, OpenSceneMode.Single);
                yield return new EnterPlayMode(false);
                double deadline = EditorApplication.timeSinceStartup + 40;
                while (((host = Object.FindAnyObjectByType<R01Host>()) == null || !host.Ready) &&
                    EditorApplication.timeSinceStartup < deadline) yield return null;
                Assert.That(host && host.Ready, Is.True, host ? host.Error : "R01Host");
                host.enabled = false;
                host.ResumeFromUI();
                var s = host.Session;
                var c = s.Combat;
                var physics = (IWorldPhysics)typeof(R01Host).GetField("physics", Private).GetValue(host);
                Assert.That(s.State.Temporary.Space, Is.EqualTo(WorldGraph.Beds));
                Assert.That(c.Enemies.Select(e => e.Role), Is.EqualTo(new[] { EnemyRole.CableWinch }));
                Assert.That(c.Needle.Kind, Is.EqualTo(NeedleKind.Thrown));
                Assert.That(s.DefenseVisible && !s.State.DefenseAttemptUsed, Is.True);
                Assert.That(physics.SolidEntry(CombatWorld.DefensePosition, CombatWorld.DefensePosition + V.right * .10f, .42f), Is.Null);
                Walk(s, new V(2.15f, .05f));
                Assert.That(s.AtDoor && s.DefenseInteractionAvailable, Is.True);
                Capture(host, "01-activacion-disponible");

                // Deliver the real E to the existing input map with the combat clock stopped.
                previousInput = InputSystem.settings;
                isolatedInput = Object.Instantiate(previousInput);
                isolatedInput.hideFlags = HideFlags.HideAndDontSave;
                isolatedInput.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                isolatedInput.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings = isolatedInput;
                keyboard = InputSystem.AddDevice<Keyboard>();
                host.Input.Map.devices = new InputDevice[] { keyboard };
                Time.timeScale = 0;
                host.enabled = true;
                host.ResumeFromUI();
                for (int i = 0; i < 6; i++) yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                for (int i = 0; i < 15 && !s.State.DefenseAttemptUsed; i++) yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                host.enabled = false;
                host.ResumeFromUI();
                Assert.That(s.State.DefenseAttemptUsed, Is.True, "E debe activar el evento por R01Host");
                Assert.That(c.DefenseWaveNumber, Is.EqualTo(1));
                Assert.That(c.Enemies.Where(e => e.Id.StartsWith("p06.")).All(e =>
                    !physics.SolidEntry(e.Position, e.Position + V.right * .02f, e.Radius).HasValue), Is.True);

                var waves = new List<int> { 1 };
                var hits = new List<float>();
                float reward = -1;
                s.Changed += fact =>
                {
                    if (fact.Kind == "defense.wave") waves.Add((int)fact.Amount);
                    if (fact.Kind == "defense.hit") hits.Add(fact.Amount);
                    if (fact.Kind == "defense.victory") reward = fact.Amount;
                };
                MechanismDefenseTests.Until(s, () => c.DefenseAttacker.AttackState == 1, 155, "Aviso dirigido");
                for (int n = 0; n < 2; n++)
                {
                    ReviewProfiles.ReducedMotion = n != 0;
                    Capture(host, n == 0 ? "02-aviso-normal" : "03-aviso-reducido");
                    Assert.That(R04Presentation.DefenseStatus(s), Does.Contain("Ataque al distribuidor"));
                    Assert.That(host.GetComponentsInChildren<SpriteRenderer>().Count(r =>
                        r.enabled && r.name == "Aviso dirigido al distribuidor"), Is.EqualTo(6));
                }

                // Observe one confirmed attack, then win by ordinary movement and needle input.
                int previousCues = host.Presentation.Audio.AcceptedCues;
                MechanismDefenseTests.Until(s, () => c.DefenseIntegrity == 2, 80, "Impacto");
                Assert.That(host.Presentation.Audio.AcceptedCues, Is.GreaterThan(previousCues));
                Capture(host, "04-impacto");
                float beforeReward = c.Integrity.Value;
                for (int i = 0; i < 5500 && c.DefenseActive && !s.Defeated; i++)
                {
                    beforeReward = c.Integrity.Value;
                    s.Step(Step, DefenseInput(c, physics));
                }
                Assert.That(s.State.DefenseVictory, Is.True,
                    c.Defense + " ola " + c.DefenseWaveNumber + ", mecanismo " + c.DefenseIntegrity +
                    ", Miga " + c.Integrity.Value + " en " + c.Player.Position.x + "," + c.Player.Position.y +
                    " | " + string.Join(", ", c.Enemies.Where(e => e.Alive).Select(e =>
                        e.Id + ":" + e.Health + " en " + e.Position.x + "," + e.Position.y)));
                Assert.That(waves, Is.EqualTo(new[] { 1, 2, 3, 4 }));
                Assert.That(c.DefenseIntegrity, Is.GreaterThan(0));
                Assert.That(reward, Is.EqualTo(N.Min(30, 100 - beforeReward)).Within(.01f));
                Assert.That(R04Presentation.DefenseStatus(s), Does.StartWith("Victoria"));
                Capture(host, "05-victoria");
                TestContext.WriteLine($"P06_GAMEPLAY wave={c.DefenseWaveNumber} mechanism={c.DefenseIntegrity} " +
                    $"player={c.Integrity.Value} reward={reward} hits={string.Join(",", hits)} revision={s.State.Revision}");
                var west = s.Connections.Single(e => e.From == WorldGraph.Beds && e.To == WorldGraph.Delivery);
                Walk(s, new V(c.Player.Position.x, 0));
                Walk(s, WorldGraph.DoorArrival(west));
                MechanismDefenseTests.Until(s, () => c.ClocksReady, 60, "Aguja lista para salir");
                Assert.That(s.Interact(), Is.True);
                Assert.That(s.State.Temporary.Space, Is.EqualTo(WorldGraph.Delivery));
            }
            finally
            {
                if (host) host.ReleaseForReview();
                if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
                if (previousInput) InputSystem.settings = previousInput;
                if (isolatedInput) Object.DestroyImmediate(isolatedInput);
                ReviewProfiles.ReducedMotion = reduced;
                SessionState.SetBool(Atlas, previousAtlas);
                R01Host.FixtureOverride = null;
                Time.timeScale = timeScale;
            }
            yield return new ExitPlayMode();
            ReopenEnvironmentAfterPlay();
            using var reopened = new FixtureRepository(MechanismDefenseTests.Folder);
            var persisted = reopened.Load();
            Assert.That(persisted.Schema, Is.EqualTo(2));
            Assert.That(persisted.Temporary.Space, Is.EqualTo(WorldGraph.Delivery));
            Assert.That(persisted.DefenseVictory, Is.True);
        }

        static FrameInput DefenseInput(CombatWorld c, IWorldPhysics physics)
        {
            V player = c.Player.Position;
            if (c.Defense == DefensePhase.Rest)
            {
                V shift = SetUpByEast - player;
                return new FrameInput { Move = shift.magnitude > .12f ? shift.normalized : V.zero };
            }
            var attacker = c.DefenseAttacker;
            var target = attacker.Alive ? attacker : c.Enemies.Where(e => e.Alive)
                .OrderBy(e => V.Distance(player, e.Position) + (e.Role == EnemyRole.Picket ? -.5f : 0)).FirstOrDefault();
            if (target == null) return default;
            var delta = target.Position - player;
            V move = delta.magnitude > 4f ? delta.normalized : V.zero;
            bool fire = delta.magnitude < 4.2f && physics.Visible(player, target.Position);
            if (target.Role == EnemyRole.Porter && target.AttackState != 3 &&
                V.Dot(-delta.normalized, target.Aim) > .22f && delta.magnitude < 4f)
            {
                fire = false;
                move = -V.Perpendicular(delta.normalized);
            }
            var danger = c.Enemies.Find(e => e != attacker && e.Alive && e.AttackState == 1 &&
                (e.Role == EnemyRole.Picket || e.Role == EnemyRole.SootRondador || e.Role == EnemyRole.Closer) &&
                V.Distance(player, e.Position) < 1.85f);
            if (danger != null)
            {
                V away = (player - danger.Position).normalized;
                move = away.sqrMagnitude > .01f ? away : new V(0, 1);
            }
            if (move.sqrMagnitude > .01f && V.Distance(physics.Move(player, c.Player.Radius, move * .1f), player) < .035f)
                move = V.Perpendicular(move) * (player.y > 0 ? -1 : 1);
            return new FrameInput { Move = move, Aim = delta.normalized, Fire = fire };
        }

        static void Walk(GameSession s, V target)
        {
            var c = s.Combat;
            for (int i = 0; i < 270 && V.Distance(c.Player.Position, target) > .13f; i++)
                s.Step(Step, new FrameInput { Move = (target - c.Player.Position).normalized });
            Assert.That(V.Distance(c.Player.Position, target), Is.LessThanOrEqualTo(.14f), "Paso hacia " + target.x);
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
                string file = EvidenceFile("P06-" + name + ".png");
                File.WriteAllBytes(file, bitmap.EncodeToPNG());
                TestContext.WriteLine("P06_CAPTURE " + file);
                TestContext.WriteLine($"P06_FRAME {name} | {R04Presentation.DefenseStatus(host.Session)}" +
                    $" | wave={host.Session.Combat.DefenseWaveNumber} | integrity={host.Session.Combat.DefenseIntegrity}");
            }
            finally
            {
                view.targetTexture = previousTarget;
                view.aspect = aspect;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(frame);
                Object.DestroyImmediate(bitmap);
            }
        }
    }
}
