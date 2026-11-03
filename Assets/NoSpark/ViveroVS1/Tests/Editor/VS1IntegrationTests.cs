using System.Collections;
using System.Linq;
using NoSpark.Core;
using NoSpark.StageA;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NoSpark.ViveroVS1.Tests
{
    public sealed class VS1IntegrationTests
    {
        const string Path="Assets/NoSpark/ViveroVS1/Scenes/NoSpark_Vivero_VS1.unity";
        static StageASession Session()=>Object.FindAnyObjectByType<StageASession>();
        static IEnumerator Open()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Path,new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            Assert.IsNotNull(Session());Assert.IsNotNull(Session().Input);Assert.IsNotNull(Session().Objective);
        }
        static IEnumerator KillCombat(StageASession s)
        {
            Assert.AreEqual(EncounterKind.Combat,s.Objective.Kind);
            foreach(var e in s.Enemies)s.ResolveHit(e,new HitInfo(s.NextExecution(),Team.Player,HitSource.Needle,10000));
            if(s.Paused)s.TogglePause();
            for(int i=0;i<120 && s.InCombat;i++)yield return null;
            Assert.AreEqual(TrialPhase.Cleared,s.Phase);
        }
        static void Action(StageASession s,int i)
        {
            s.Player.Teleport(s.ObjectiveDefinition.interactions[i]);Physics2D.SyncTransforms();Assert.IsTrue(s.TryInteractObjective());
            Assert.IsFalse(s.TryInteractObjective(),"No se puede reutilizar el mismo marcador.");
        }
        static void Exit(StageASession s)
        {s.Player.Teleport(RoomLayout.Exit);Assert.IsTrue(s.TryAdvanceAtExit());}

        [UnityTest] public IEnumerator ExpeditionRescuesAndDisconnectsWithoutKillingOptionalThreats()
        {
            yield return new EnterPlayMode();yield return Open();var s=Session();
            s.SelectPlan(true,LayoutKind.Cruce);s.ConfirmAndStart();s.TogglePause();
            yield return KillCombat(s);Exit(s);
            Assert.AreEqual(EncounterKind.Rescue,s.Objective.Kind);Assert.IsTrue(s.Enemies.Any(e=>e.Alive));
            s.Player.Teleport(RoomLayout.Exit);Assert.IsFalse(s.TryAdvanceAtExit());
            s.OpenPlan();s.Player.Teleport(s.ObjectiveDefinition.interactions[0]);Assert.IsFalse(s.TryInteractObjective());s.ClosePanel();
            s.TogglePause();Assert.IsFalse(s.TryInteractObjective());s.TogglePause();
            Action(s,2);Action(s,0);Assert.IsFalse(s.Objective.Ready);Action(s,1);
            Assert.IsTrue(s.InCombat);Assert.IsTrue(s.Enemies.All(e=>e.Alive));
            s.Player.Teleport(RoomLayout.Spawn);Assert.IsFalse(s.TryAdvanceAtExit());
            Exit(s);Assert.AreEqual(TrialPhase.Workshop,s.Phase);Assert.AreEqual(0,s.Enemies.Count);
            s.SelectPlan(true,LayoutKind.Borde);s.ResetPreview();Assert.AreEqual(LayoutKind.Cruce,s.Donation.Layout);
            s.SelectPlan(true,LayoutKind.Borde);s.ConfirmAndStart();Assert.IsTrue(s.Donation.RevisionUsed);
            Assert.AreEqual(EncounterKind.Disconnect,s.Objective.Kind);Assert.AreEqual(2,s.Pairs.Count);
            int local=s.ObjectiveDefinition.localPair;Assert.IsTrue(s.Pairs[local].Enabled);
            var cover=s.CoverObjects[s.ObjectiveDefinition.removableCover];Assert.IsTrue(cover.GetComponent<Collider2D>().enabled);
            // Put a real warning on the local device, then interrupt it with switch II.
            for(int i=0;i<3;i++)s.Pairs[local].Receive(new HitInfo(s.NextExecution(),Team.Player,HitSource.Needle,0));
            Assert.AreEqual(ConductorPhase.Warning,s.Pairs[local].Charge.Phase);
            Action(s,1);Assert.IsFalse(s.Pairs[local].Enabled);Assert.IsTrue(s.Pairs[1-local].Enabled);Assert.IsTrue(s.Donation.Active);
            Action(s,0);Assert.IsFalse(cover.activeSelf);Assert.IsTrue(s.Objective.CoverOffline);
            s.Player.Teleport(RoomLayout.Exit);Assert.IsFalse(s.TryAdvanceAtExit());
            Action(s,2);Assert.IsTrue(s.Objective.CoreOffline);Assert.IsTrue(s.Enemies.All(e=>e.Alive));
            float health=s.Player.Integrity.Value;Exit(s);Assert.AreEqual(health,s.Player.Integrity.Value);
            Assert.AreEqual(EncounterKind.Combat,s.Objective.Kind);s.TogglePause();yield return KillCombat(s);Exit(s);
            Assert.AreEqual(TrialPhase.Finished,s.Phase);Assert.AreEqual(4,s.Progress.ResolvedCount);Assert.IsFalse(s.Donation.Active);
            s.NewTrial();yield return null;
            Assert.AreEqual(TrialPhase.Entry,s.Phase);Assert.AreEqual(0,s.Objective.Count);Assert.AreEqual(100,s.Player.Integrity.Value);
            Assert.AreEqual(1,s.GetComponentsInChildren<Camera>().Length);Assert.AreEqual(1,s.GetComponentsInChildren<StageHUD>().Length);
            var art=s.RoomRoot.Find("Kit piloto · decoración SIN colisiones");Assert.IsNotNull(art);
            Assert.AreEqual(0,art.GetComponentsInChildren<Collider2D>(true).Length);
            Assert.IsTrue(art.GetComponentsInChildren<SpriteRenderer>().Count()>100);
            LogAssert.NoUnexpectedReceived();yield return new ExitPlayMode();
        }
        [UnityTest] public IEnumerator ConservationCanCompleteEveryObjectiveAndMaintainingWorkshopDoesNotSpendReview()
        {
            yield return new EnterPlayMode();yield return Open();var s=Session();s.ConfirmAndStart();s.TogglePause();
            yield return KillCombat(s);Exit(s);
            Action(s,0);Action(s,1);Action(s,2);Exit(s);
            Assert.AreEqual(TrialPhase.Workshop,s.Phase);s.ConfirmAndStart();
            Assert.IsFalse(s.Donation.Active);Assert.IsFalse(s.Donation.RevisionUsed);
            int local=s.ObjectiveDefinition.localPair;Assert.IsTrue(s.Pairs[local].Enabled);Assert.IsFalse(s.Pairs[1-local].Enabled);
            Action(s,2);Action(s,0);s.Player.Teleport(RoomLayout.Exit);Assert.IsFalse(s.TryAdvanceAtExit());Action(s,1);Exit(s);
            s.TogglePause();yield return KillCombat(s);Exit(s);
            Assert.AreEqual(TrialPhase.Finished,s.Phase);Assert.AreEqual(4,s.Progress.ResolvedCount);
            Assert.IsFalse(s.Donation.Active);Assert.IsFalse(s.Donation.RevisionUsed);
            LogAssert.NoUnexpectedReceived();yield return new ExitPlayMode();
        }
        [UnityTest] public IEnumerator KillingEveryEnemyDoesNotSkipRescueAndInteractionsCannotPassThroughWalls()
        {
            yield return new EnterPlayMode();yield return Open();var s=Session();s.ConfirmAndStart();s.TogglePause();
            yield return KillCombat(s);Exit(s);
            foreach(var e in s.Enemies)s.ResolveHit(e,new HitInfo(s.NextExecution(),Team.Player,HitSource.Needle,10000));
            for(int i=0;i<5;i++)yield return new WaitForFixedUpdate();
            Assert.IsTrue(s.InCombat);Assert.AreEqual(0,s.Objective.Count);
            var point=s.ObjectiveDefinition.interactions[0];s.Player.Teleport(point+Vector2.left*.9f);
            var go=new GameObject("Test occluder");go.transform.SetParent(s.RoomRoot,false);go.transform.position=point+Vector2.left*.45f;
            go.AddComponent<SolidWall>();go.AddComponent<BoxCollider2D>().size=new Vector2(.1f,1);
            Physics2D.SyncTransforms();Assert.IsFalse(s.TryInteractObjective());
            go.SetActive(false);Physics2D.SyncTransforms();Assert.IsTrue(s.TryInteractObjective());
            s.NewTrial();yield return null;Assert.AreEqual(0,s.Objective.Count);Assert.AreEqual(TrialPhase.Entry,s.Phase);
            LogAssert.NoUnexpectedReceived();yield return new ExitPlayMode();
        }
    }
}
