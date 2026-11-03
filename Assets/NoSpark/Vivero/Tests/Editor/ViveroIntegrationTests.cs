using System.Collections;
using System.Linq;
using NoSpark.StageA;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NoSpark.Vivero.Tests
{
    // EditMode tests that explicitly enter/exit Play, like the existing B1 suite.
    // Combat is cleared through real hit resolution to test flow, not player skill.
    public sealed class ViveroIntegrationTests
    {
        const string ScenePath = "Assets/NoSpark/Vivero/Scenes/NoSpark_Vivero_VS0.unity";
        static StageASession Session() => Object.FindAnyObjectByType<StageASession>();
        static IEnumerator Open()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            Assert.IsNotNull(Session()); Assert.IsTrue(Session().IsJourney);
            Assert.IsNotNull(Session().Input); Assert.IsNotNull(Session().Player);
        }
        static IEnumerator Clear(StageASession s)
        {
            Assert.AreEqual(TrialPhase.Combat, s.Phase);
            foreach (var enemy in s.Enemies)
                s.ResolveHit(enemy, new HitInfo(s.NextExecution(), Team.Player, HitSource.Needle, 10000));
            if (s.Paused) s.TogglePause();
            // Bound the wait: a frozen Play session must fail, not hang the Test Runner.
            for (int frame = 0; frame < 120 && s.Phase == TrialPhase.Combat; frame++) yield return null;
            Assert.AreEqual(TrialPhase.Cleared, s.Phase);
            Assert.IsTrue(s.Enemies.All(e => !e.Alive));
            Assert.AreEqual(0, s.GetComponentsInChildren<ProjectileActor>().Count(p => p.Active));
            Assert.IsTrue(s.Pairs.All(p => p.Charge.Phase == ConductorPhase.Off));
        }
        static void Exit(StageASession s)
        {
            s.Player.Teleport(RoomLayout.Spawn); Assert.IsFalse(s.TryAdvanceAtExit());
            s.Player.Teleport(RoomLayout.Exit); Assert.IsTrue(s.TryAdvanceAtExit());
        }

        [UnityTest] public IEnumerator FourEncountersWorkshopAtomicPreviewFinalExitAndRestart()
        {
            yield return new EnterPlayMode(); yield return Open();
            var s = Session(); var player = s.Player;
            Assert.AreEqual(TrialPhase.Entry, s.Phase); Assert.IsTrue(s.PanelOpen);
            s.SelectPlan(true, LayoutKind.Cruce); s.ConfirmAndStart(); s.TogglePause();
            Assert.IsTrue(s.Channels[0].Sealed); Assert.AreEqual(12, s.Channels[0].Cost);
            s.Player.Hit(new HitInfo(s.NextExecution(), Team.Enemy, HitSource.EnemyMelee, 10));
            Assert.AreEqual(90, s.Player.Integrity.Value);
            for (int room = 0; room < 4; room++)
            {
                Assert.AreEqual(room, s.RoomIndex); Assert.AreSame(player, s.Player);
                Assert.AreEqual(s.Scenario(room).Enemies.Length, s.Enemies.Count);
                var root = s.RoomRoot;
                // Paused/consultation exits and skipping an active encounter are rejected.
                s.Player.Teleport(RoomLayout.Exit); Assert.IsFalse(s.TryAdvanceAtExit());
                yield return Clear(s);
                Assert.AreEqual(room + 1, s.Progress.ResolvedCount);
                Assert.AreEqual(90, s.Player.Integrity.Value, "Ni la transición ni el taller deben curar.");
                foreach (var c in s.Channels) { Assert.AreEqual(50, c.Charge); Assert.AreEqual(0, c.Remaining); }
                Exit(s);
                if (room == 1)
                {
                    Assert.AreEqual(TrialPhase.Workshop, s.Phase); Assert.IsTrue(s.PanelOpen);
                    Assert.AreEqual(0, s.Enemies.Count); Assert.AreEqual(0, s.Pairs.Count); Assert.AreEqual(0, s.Valves.Count);
                    Assert.AreEqual(2, s.PreviewRoomIndex); Assert.IsFalse(root.gameObject.activeSelf);
                    var confirmed = s.Channels[0];
                    s.SelectPlan(false, LayoutKind.Borde); s.SwapDraft(0); s.ResetPreview();
                    Assert.AreSame(confirmed, s.Channels[0]); Assert.IsTrue(confirmed.Sealed);
                    Assert.AreEqual(LayoutKind.Cruce, s.Donation.Layout); Assert.IsFalse(s.Donation.RevisionUsed);
                    s.SelectPlan(true, LayoutKind.Borde); s.ConfirmAndStart();
                    Assert.IsTrue(s.Donation.RevisionUsed); Assert.AreEqual(LayoutKind.Borde, s.Donation.Layout);
                    Assert.AreEqual(2, s.RoomIndex); s.ConfirmAndStart(); Assert.AreEqual(2, s.RoomIndex);
                }
                if (room < 3)
                {
                    Assert.AreEqual(TrialPhase.Combat, s.Phase); Assert.IsFalse(root.gameObject.activeSelf);
                    Assert.AreEqual(room >= 1 ? LayoutKind.Borde : LayoutKind.Cruce, s.Donation.Layout);
                    s.TogglePause();
                }
            }
            Assert.AreEqual(TrialPhase.Finished, s.Phase); Assert.IsFalse(s.Donation.Active);
            Assert.IsTrue(s.Channels.All(c => !c.Sealed)); Assert.AreEqual(4, s.Progress.ResolvedCount);
            Assert.IsFalse(s.TryAdvanceAtExit());
            s.NewTrial(); yield return null;
            Assert.AreEqual(TrialPhase.Entry, s.Phase); Assert.AreEqual(0, s.Progress.ResolvedCount);
            Assert.AreEqual(100, s.Player.Integrity.Value); Assert.IsFalse(s.Donation.RevisionUsed);
            Assert.AreEqual(EffectKind.Neutro, s.PreviewLaw); Assert.IsTrue(s.PanelOpen);
            Assert.AreEqual(1, s.GetComponentsInChildren<Camera>().Length);
            Assert.AreEqual(1, s.GetComponentsInChildren<StageHUD>().Length);
            LogAssert.NoUnexpectedReceived(); yield return new ExitPlayMode();
        }

        [UnityTest] public IEnumerator ConserveCompletesWithoutDonationOrWorkshopRevision()
        {
            yield return new EnterPlayMode(); yield return Open();
            var s = Session(); s.ConfirmAndStart(); s.TogglePause();
            for (int room = 0; room < 4; room++)
            {
                Assert.IsFalse(s.Donation.Active); yield return Clear(s); Exit(s);
                if (s.Phase == TrialPhase.Workshop)
                {
                    s.ConfirmAndStart(); Assert.IsFalse(s.Donation.RevisionUsed);
                }
                if (s.InCombat) s.TogglePause();
            }
            Assert.AreEqual(TrialPhase.Finished, s.Phase); Assert.AreEqual(4, s.Progress.ResolvedCount);
            Assert.IsFalse(s.Donation.Active); Assert.IsFalse(s.Donation.RevisionUsed);
            LogAssert.NoUnexpectedReceived(); yield return new ExitPlayMode();
        }

        [UnityTest] public IEnumerator DefeatAndRepeatedRestartDoNotLeakSceneObjectsOrDecisions()
        {
            yield return new EnterPlayMode(); yield return Open(); var s = Session();
            s.SelectPlan(true, LayoutKind.Borde); s.ConfirmAndStart(); s.TogglePause();
            for (int i = 0; i < 4; i++)
            {
                s.Player.Integrity.Tick(1);
                s.Player.Hit(new HitInfo(s.NextExecution(), Team.Enemy, HitSource.EnemyMelee, 25));
            }
            Assert.AreEqual(TrialPhase.Defeated, s.Phase); Assert.IsFalse(s.Donation.Active);
            Assert.IsFalse(s.TryAdvanceAtExit()); Assert.IsTrue(s.Pairs.All(p => p.Charge.Phase == ConductorPhase.Off));
            for (int i = 0; i < 3; i++)
            {
                s.NewTrial(); yield return null;
                Assert.AreEqual(TrialPhase.Entry, s.Phase); Assert.IsFalse(s.Paused);
                Assert.AreEqual(100, s.Player.Integrity.Value); Assert.AreEqual(50, s.Channels[0].Charge);
                Assert.IsFalse(s.Donation.Active); Assert.AreEqual(0, s.Progress.ResolvedCount);
                Assert.AreEqual(1, s.GetComponentsInChildren<PlayerActor>().Length);
                Assert.AreEqual(1, s.GetComponentsInChildren<StageHUD>().Length);
                Assert.AreEqual(1, s.GetComponentsInChildren<Camera>().Length);
                Assert.AreEqual(1, s.GetComponentsInChildren<AudioListener>().Length);
                Assert.AreEqual(1, s.GetComponentsInChildren<EventSystem>().Length);
                Assert.AreEqual(1, s.transform.Cast<Transform>().Count(t => t == s.RoomRoot));
            }
            LogAssert.NoUnexpectedReceived(); yield return new ExitPlayMode();
        }
    }
}
