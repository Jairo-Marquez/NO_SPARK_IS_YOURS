using System.Collections;
using System.Linq;
using NoSpark.StageA;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NoSpark.StageB.Tests
{
    // Run from EditMode Test Runner. This test explicitly enters/exits Play Mode;
    // it does not register scenes in Build Settings or save any project settings.
    public sealed class StageB1IntegrationTests
    {
        [UnityTest]
        public IEnumerator LanceStopsAtFourTargetsAndWallsAndNeedleActivatesBothChannelsOnce()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/NoSpark/StageB/Scenes/NoSpark_EtapaB1.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var session = Object.FindAnyObjectByType<StageASession>();
            Assert.AreEqual(1, session.gameObject.scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<StageASession>()).Count());
            // Runtime-only fixture copies; the imported profile and its serialized references stay untouched.
            var config = Object.Instantiate(session.config);
            var fixture = (TrialScenario)Object.Instantiate(config.comparison); config.comparison = fixture; session.config = config;
            fixture.cover = new Rect[0];
            fixture.enemies = new[] { Vector2.right, Vector2.right * 2, Vector2.right * 3, Vector2.right * 4, Vector2.right * 5 };
            fixture.enemyKinds = new[] { EnemyKind.Podador, EnemyKind.Podador, EnemyKind.Podador, EnemyKind.Podador, EnemyKind.Podador };
            session.NewTrial(); session.ConfirmAndStart(); session.TogglePause();
            session.Player.Teleport(Vector2.zero); Vector2 direction = session.Player.Aim;
            for (int i = 0; i < 5; i++) session.Enemies[i].GetComponent<Rigidbody2D>().position = direction * (i + 1);
            Physics2D.SyncTransforms();
            var c = session.Channels[0]; c.Shape = ShapeKind.Lanza; c.Effect = EffectKind.Neutro; c.Restore();
            Assert.IsTrue(AbilityCaster.Cast(session, 0));
            for (int i = 0; i < 5; i++) Assert.AreEqual(i < 4 ? 38 : 56, session.Enemies[i].Health);
            var wall = new GameObject("Test wall"); wall.transform.SetParent(session.RoomRoot, false);
            wall.transform.position = direction * 2.5f;
            wall.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            wall.AddComponent<SolidWall>(); var collider = wall.AddComponent<BoxCollider2D>(); collider.size = new Vector2(.1f, 6);
            Physics2D.SyncTransforms(); c.Restore();
            Assert.IsTrue(AbilityCaster.Cast(session, 0));
            Assert.AreEqual(20, session.Enemies[0].Health); Assert.AreEqual(20, session.Enemies[1].Health);
            Assert.AreEqual(38, session.Enemies[2].Health); Assert.AreEqual(38, session.Enemies[3].Health); Assert.AreEqual(56, session.Enemies[4].Health);
            foreach (var channel in session.Channels)
            { channel.Trigger = TriggerKind.Aguja; channel.Shape = ShapeKind.Dardo; channel.Effect = EffectKind.Neutro; channel.Restore(); }
            long original = session.NextExecution();
            session.SpawnShot(Vector2.zero, direction, StageRules.U(420), StageRules.U(330), new HitInfo(original, Team.Player, HitSource.Needle, 8));
            var needle = session.GetComponentsInChildren<ProjectileActor>().Single(p => p.Active);
            needle.ResolveContact(collider); // The first real contact retires the needle before pool reuse.
            Assert.AreEqual(38, session.Channels[0].Charge); Assert.AreEqual(38, session.Channels[1].Charge);
            var shots = session.GetComponentsInChildren<ProjectileActor>().Where(p => p.Active).ToArray();
            Assert.AreEqual(2, shots.Length); Assert.AreNotEqual(shots[0].Execution, shots[1].Execution);
            foreach (var shot in shots) shot.ResolveContact(collider); // Channel projectiles cannot reactivate Aguja.
            Assert.AreEqual(38, session.Channels[0].Charge); Assert.AreEqual(38, session.Channels[1].Charge);
            Assert.AreEqual(0, session.GetComponentsInChildren<ProjectileActor>().Count(p => p.Active));
            Object.Destroy(fixture); Object.Destroy(config);
            LogAssert.NoUnexpectedReceived();
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator BothScenesStartRestartAndBPreviewIsIsolated()
        {
            yield return new EnterPlayMode();
            foreach (string path in new[] {
                "Assets/NoSpark/StageA/Scenes/NoSpark_EtapaA.unity",
                "Assets/NoSpark/StageB/Scenes/NoSpark_EtapaB1.unity" })
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
                yield return null;
                var session = Object.FindAnyObjectByType<StageASession>();
            Assert.AreEqual(1, session.gameObject.scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<StageASession>()).Count());
                Assert.IsNotNull(session); Assert.IsNotNull(session.Input); Assert.IsNotNull(session.Player);
                Assert.AreEqual(TrialPhase.Entry, session.Phase); Assert.IsTrue(session.PanelOpen);
                var before = session.Channels[0]; float charge = before.Charge;
                session.SelectLaw(EffectKind.Chispa, LayoutKind.Borde);
                Assert.IsFalse(session.Donation.Active); Assert.IsFalse(before.Sealed);
                session.ResetPreview();
                Assert.AreEqual(EffectKind.Neutro, session.PreviewLaw); Assert.AreSame(before, session.Channels[0]);
                Assert.AreEqual(charge, before.Charge);
                if (session.IsComparison)
                {
                    session.CycleDraft(0, 0); session.CycleDraft(0, 1); session.CycleDraft(0, 2);
                    Assert.AreEqual(TriggerKind.Manual, session.Channels[0].Trigger);
                    Assert.AreEqual(ShapeKind.Dardo, session.Channels[0].Shape);
                    Assert.AreEqual(EffectKind.Chispa, session.Channels[0].Effect);
                    session.ResetPreview();
                    session.SelectLaw(EffectKind.Resina, LayoutKind.Cruce);
                }
                session.ConfirmAndStart(); session.TogglePause();
                Assert.AreEqual(TrialPhase.Combat, session.Phase); Assert.AreEqual(3, session.Enemies.Count);
                if (session.IsComparison)
                {
                    Assert.AreEqual(2, session.Valves.Count); Assert.AreEqual(0, session.Pairs.Count);
                    Assert.IsTrue(session.Channels[1].Sealed); Assert.AreEqual(20, session.Channels[1].Cost);
                    var valve = session.Valves[0];
                    valve.Receive(new HitInfo(session.NextExecution(), Team.Player, HitSource.Needle, 8));
                    session.Player.Teleport(valve.Position);
                    Assert.AreEqual(.75f, session.PlayerSpeedMultiplier);
                    Assert.AreEqual(ValvePhase.Active, valve.State.Phase);
                }
                session.NewTrial(); yield return null;
                Assert.AreEqual(TrialPhase.Entry, session.Phase); Assert.IsTrue(session.PanelOpen);
                Assert.AreEqual(100, session.Player.Integrity.Value); Assert.AreEqual(50, session.Channels[0].Charge);
                if (!session.IsComparison)
                {
                    Assert.AreEqual(EffectKind.Escarcha, session.Channels[1].Effect);
                    Assert.AreEqual(TriggerKind.Paso, session.Channels[1].Trigger);
                    Assert.IsFalse(session.Donation.Active);
                }
                else
                {
                    // Recovered slot can be configured after a confirmed conserve trial.
                    session.SelectLaw(EffectKind.Neutro, LayoutKind.Cruce); session.ConfirmAndStart(); session.TogglePause();
                    var first = session.Enemies[0]; var second = session.Enemies[1]; var third = session.Enemies[2];
                    first.GetComponent<Rigidbody2D>().position = new Vector2(0, 0);
                    second.GetComponent<Rigidbody2D>().position = new Vector2(1, 0);
                    third.GetComponent<Rigidbody2D>().position = new Vector2(8, 0);
                    Physics2D.SyncTransforms();
                    first.ApplyResin(); first.ApplyFrost(); float hp = first.Health, otherHP = second.Health;
                    long execution = session.NextExecution();
                    session.ResolveHit(first, new HitInfo(execution, Team.Player, HitSource.Channel, 10, EffectKind.Chispa));
                    Assert.AreEqual(hp - 10, first.Health); Assert.AreEqual(otherHP, second.Health);
                    Assert.IsFalse(first.Marked); Assert.AreEqual(0, first.Status.ResinRemaining);
                    Assert.AreEqual(.30f, first.Status.Slow); Assert.AreEqual(.30f, second.Status.Slow);
                    Assert.AreEqual(2, first.Status.FrostRemaining);
                    first.ApplyResin();
                    session.ResolveHit(first, new HitInfo(execution, Team.Player, HitSource.Channel, 0, EffectKind.Chispa));
                    Assert.AreEqual(4, first.Status.ResinRemaining); Assert.IsFalse(first.Marked);
                    // Arc/discharge inputs cannot apply personal states or invoke a reaction.
                    session.ResolveHit(third, new HitInfo(session.NextExecution(), Team.Environment, HitSource.Arc, 0, EffectKind.Chispa));
                    Assert.IsFalse(third.Marked);
                    third.Mark();
                    session.ResolveHit(third, new HitInfo(session.NextExecution(), Team.Player, HitSource.Needle, 0));
                    Assert.IsTrue(third.Marked); // no secondary within 70 px
                    var channel = session.Channels[0]; channel.Shape = ShapeKind.Abanico; channel.Effect = EffectKind.Neutro; channel.Restore();
                    Assert.IsTrue(AbilityCaster.Cast(session, 0));
                    var shots = session.GetComponentsInChildren<ProjectileActor>().Where(p => p.Active).ToArray();
                    Assert.AreEqual(3, shots.Length); Assert.AreEqual(1, shots.Select(p => p.Execution).Distinct().Count());
                    foreach (var shot in shots) shot.Despawn();
                    channel.Shape = ShapeKind.Lanza; channel.Restore();
                    session.Player.Teleport(new Vector2(-7, -2.9f));
                    // Aim remains the last sampled direction while paused. Arrange along it, clear of walls.
                    session.Player.Teleport(Vector2.zero);
                    Vector2 direction = session.Player.Aim;
                    first.GetComponent<Rigidbody2D>().position = direction;
                    second.GetComponent<Rigidbody2D>().position = direction * 2;
                    third.GetComponent<Rigidbody2D>().position = direction * 3;
                    Physics2D.SyncTransforms();
                    third.TryConsumeMark(true);
                    hp = first.Health; otherHP = second.Health; float thirdHP = third.Health;
                    Assert.IsTrue(AbilityCaster.Cast(session, 0));
                    Assert.AreEqual(hp - 18, first.Health); Assert.AreEqual(otherHP - 18, second.Health);
                    Assert.AreEqual(thirdHP - 18, third.Health);
                    first.Mark(); second.Mark(); otherHP = second.Health;
                    session.ResolveHit(first, new HitInfo(session.NextExecution(), Team.Player, HitSource.Needle, 0));
                    Assert.AreEqual(otherHP - 8, second.Health); Assert.IsTrue(second.Marked);
                    // Secondary damage never consumes the recipient's own mark or starts a channel.
                }
                LogAssert.NoUnexpectedReceived();
            }
            yield return new ExitPlayMode();
        }
    }
}
