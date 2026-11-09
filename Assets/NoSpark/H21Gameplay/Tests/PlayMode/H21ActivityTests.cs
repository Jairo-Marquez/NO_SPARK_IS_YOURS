using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NoSpark.Core;
using NoSpark.ViveroBeta;
using NoSpark.H13Gameplay;
using NoSpark.H17Gameplay;
using NoSpark.H19Gameplay;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using NoSpark.H24Presentation;
using NoSpark.H25Presentation;
using NoSpark.H26Presentation;
using NoSpark.H28Presentation;
using NoSpark.H29Presentation;
using NoSpark.H18Audio;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
namespace NoSpark.H21Gameplay.Tests
{
    public sealed class H21ActivityTests
    {
        H19DemoFixtures data;H21Experience h;StageASession original;OperationDirector d;TramaRefuge refuge;
        float oldTime,oldScale;bool oldReduced;
        [UnitySetUp] public IEnumerator Setup()
        {oldTime=Time.timeScale;oldScale=ReadableUI.TextScale;oldReduced=ReadableUI.ReduceFlashes;Time.timeScale=1;data=new H19DemoFixtures();yield break;}
        [UnityTearDown] public IEnumerator Cleanup()
        {
            var empty=SceneManager.CreateScene("H21 fixture cleanup "+Guid.NewGuid().ToString("N"));SceneManager.SetActiveScene(empty);
            var scene=SceneManager.GetSceneByPath(AlphaState.CampaignScene);if(scene.IsValid() && scene.isLoaded)yield return SceneManager.UnloadSceneAsync(scene);
            data?.Dispose();Time.timeScale=oldTime;ReadableUI.TextScale=oldScale;ReadableUI.ReduceFlashes=oldReduced;
        }
        static IEnumerator Until(Func<bool> check,string message)
        {float end=Time.realtimeSinceStartup+30;while(!check()){if(Time.realtimeSinceStartup>end)Assert.Fail("Timeout: "+message);yield return null;}}
        static OperationSave Ready(OperationSave model=null)
        {model=model??H19DemoFixtures.Profile(15);model.profile.viveroClue=model.profile.foundryClue=true;model.profile.h21.version=1;model.profile.h21.clueMask=4;return model;}
        IEnumerator Load(OperationSave save)
        {
            if(original){original.enabled=false;d.enabled=false;}
            if(save!=null)data.Store.Write(save);
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(AlphaState.CampaignScene,new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync(AlphaState.CampaignScene,LoadSceneMode.Single);
#endif
            yield return Until(()=>{h=Object.FindAnyObjectByType<H21Experience>();original=Object.FindAnyObjectByType<StageASession>();if(!h || !h.IsBound || !original)return false;d=original.GetComponent<OperationDirector>();refuge=original.GetComponent<TramaRefuge>();return d && refuge && refuge.Active;},"campaign and H21 bound");
        }
        IEnumerator Begin(string id)
        {
            Assert.IsTrue(h.TryBegin(id));yield return Until(()=>h.ActivityReady && d.Save.h21Attempt!=null,"safe start");
            Assert.IsTrue(h.GetSnapshot().loanActive);Assert.IsFalse(original.gameObject.activeSelf);
            var listeners=Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Where(x=>x.enabled).ToArray();
            Assert.AreEqual(1,listeners.Length,string.Join("; ",listeners.Select(x=>x.name+" in "+x.gameObject.scene.path)));
            Assert.AreSame(h.ActivitySession.GameCamera.GetComponent<AudioListener>(),listeners[0]);
        }
        static void At(StageASession s,Vector2 p){s.Player.GetComponent<Rigidbody2D>().position=p;Physics2D.SyncTransforms();}
        static void ClearEnemies(StageASession s){foreach(var actor in s.Enemies.ToArray())if(actor.Alive)actor.Damage(99999);}
        H24PresentationCoordinator Presentation=>h?h.GetComponent<H24PresentationCoordinator>():null;
        IEnumerator PresentationReady()
        {yield return Until(()=>Presentation && Presentation.Adapter && Presentation.Adapter.Current.Campaign!=null && Presentation.Signals,"actual H24/H29 runtime connection");}
        static HitInfo Needle(StageASession s)=>new HitInfo(s.NextExecution(),Team.Player,HitSource.Needle,8);
        IEnumerator ToChamber()
        {
            Assert.IsTrue(h.ConfirmRoom());var s=h.ActivitySession;
            for(int room=0;room<2;room++)
            {Assert.AreEqual(room,s.RoomIndex);ClearEnemies(s);yield return Until(()=>s.Phase==TrialPhase.Cleared,"finite combat");At(s,RoomLayout.Exit);Assert.IsTrue(s.TryAdvanceAtExit());}
            Assert.AreEqual(TrialPhase.Workshop,s.Phase);Assert.IsTrue(h.ConfirmRoom());Assert.AreEqual(2,s.RoomIndex);
        }
        IEnumerator SolveResearch(string id)
        {
            yield return Begin(id);Assert.IsFalse(h.RevealSolution());Assert.IsTrue(h.RevealPrinciple());Assert.IsTrue(h.RevealSolution());
            yield return ToChamber();var s=h.ActivitySession;ClearEnemies(s);yield return new WaitForFixedUpdate();
            Assert.IsTrue(s.InCombat,"elimination is not the mechanism");Assert.IsFalse(h.ConfirmReward());
            if(id==H21Ids.Vivero){var pair=s.Pairs[0];for(int i=0;i<3;i++)pair.Receive(Needle(s));}
            else if(id==H21Ids.Foundry)s.Devices[0].Receive(Needle(s));
            else s.Valves[0].Receive(Needle(s));
            yield return Until(()=>s.Phase==TrialPhase.Cleared,"canonical mechanism and chamber");
        }
        [UnityTest] public IEnumerator ViveroArcAndLoanLeaveSuspendedCampaignUnchanged()
        {
            // H25 supersedes H21's former coexistence rule. Use a real final safe point
            // so the same suspended attempt can be resumed and completed before borrowing.
            var model=Ready(H19DemoFixtures.HeartCheckpoint(19,TrialPhase.Cleared));
            model.run.economy.reserve=new[]{new PieceSnapshot{role=(int)PieceRole.Shape,value=(int)ShapeKind.Dardo,real=true}};
            Assert.IsTrue(model.Validate());Assert.Greater(model.run.economy.money,0);
            yield return Load(model);
            string before=JsonUtility.ToJson(d.Save.run),saveBefore=JsonUtility.ToJson(d.Save);
            string idleEconomy=JsonUtility.ToJson(d.State.Capture());
            byte[] bytes=File.ReadAllBytes(data.Path);
            byte[] backup=File.Exists(data.Path+".bak")?File.ReadAllBytes(data.Path+".bak"):null;
            for(int request=0;request<3;request++)
            {
                Assert.IsFalse(d.H21Available(H21Ids.Vivero));Assert.IsFalse(h.TryBegin(H21Ids.Vivero));
                yield return null; // Include deferred initialization/presentation effects.
                Assert.AreEqual(before,JsonUtility.ToJson(d.Save.run));
                Assert.AreEqual(saveBefore,JsonUtility.ToJson(d.Save));
                Assert.AreEqual(idleEconomy,JsonUtility.ToJson(d.State.Capture()));
                CollectionAssert.AreEqual(bytes,File.ReadAllBytes(data.Path));
                Assert.AreEqual(backup!=null,File.Exists(data.Path+".bak"));
                if(backup!=null)CollectionAssert.AreEqual(backup,File.ReadAllBytes(data.Path+".bak"));
                Assert.IsNull(d.Save.h21Attempt);Assert.IsNull(h.ActivitySession);Assert.IsFalse(h.ActivityReady);
                Assert.IsFalse(h.GetSnapshot().loanActive);Assert.IsTrue(original.gameObject.activeSelf);
                Assert.AreEqual(1,Object.FindObjectsByType<StageASession>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length);
                var listeners=Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Where(x=>x.enabled).ToArray();
                Assert.AreEqual(1,listeners.Length);Assert.AreSame(original.GameCamera.GetComponent<AudioListener>(),listeners[0]);
            }
            Assert.IsTrue(refuge.RequestResume(),d.Message);
            Assert.AreEqual(19,original.RoomIndex);Assert.AreEqual(TrialPhase.Cleared,original.Phase);
            Assert.AreEqual(before,JsonUtility.ToJson(d.Save.run));
            Assert.AreEqual(JsonUtility.ToJson(model.run.economy),JsonUtility.ToJson(d.State.Capture()));
            Assert.IsFalse(h.TryBegin(H21Ids.Vivero));CollectionAssert.AreEqual(bytes,File.ReadAllBytes(data.Path));
            Assert.IsTrue(d.Continue(),d.Message);At(original,RoomLayout.Exit);
            Assert.IsTrue(original.journey.TryRoomInteraction(original));
            Assert.IsTrue(d.ChooseEnding(EndingChoice.Circulation),d.Message);
            yield return Until(()=>d.InRefuge && refuge.Active,"completed campaign returns to refuge");
            Assert.IsNull(d.Save.run);Assert.IsNull(data.Store.Read(out _).run);Assert.IsTrue(d.H21Available(H21Ids.Vivero));
            string completedEconomy=JsonUtility.ToJson(d.State.Capture());
            yield return SolveResearch(H21Ids.Vivero);
            Assert.IsTrue(h.ConfirmReward());Assert.IsTrue(data.Store.Read(out _).profile.viveroResearch);
            Assert.IsFalse(h.ConfirmReward());
            Assert.AreEqual(1,data.Store.Read(out _).profile.h21.completed.Count(id=>id==H21Ids.Vivero));
            Assert.AreEqual(completedEconomy,JsonUtility.ToJson(d.State.Capture()));Assert.IsNull(d.Save.run);
            Assert.IsTrue(h.Suspend());yield return null;
            Assert.IsTrue(original.gameObject.activeSelf);Assert.IsFalse(h.GetSnapshot().loanActive);Assert.IsNull(d.Save.h21Attempt);
            Assert.AreEqual(1,Object.FindObjectsByType<StageASession>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length);
        }
        [UnityTest] public IEnumerator FoundryFourRealPulsesAllowTheResearchCommit()
        {yield return Load(Ready());yield return SolveResearch(H21Ids.Foundry);Assert.IsTrue(h.ConfirmReward());Assert.IsTrue(data.Store.Read(out _).profile.foundryResearch);}
        [UnityTest] public IEnumerator ReservoirPrototypeUsesActualResinValve()
        {yield return Load(Ready());yield return SolveResearch(H21Ids.Reservoir);Assert.IsTrue(h.ConfirmReward());Assert.IsTrue(data.Store.Read(out _).profile.H21Completed(H21Ids.Reservoir));}
        [UnityTest] public IEnumerator FourGridsMustBeDistinctAcrossBothRooms()
        {
            yield return Load(Ready());yield return Begin(H21Ids.Furnace);Assert.IsTrue(h.ConfirmRoom());var s=h.ActivitySession;
            for(int room=0;room<2;room++)
            {
                ClearEnemies(s);Assert.AreEqual(2,s.Devices.Count);s.Devices[0].Receive(Needle(s));
                yield return Until(()=>h.GetSnapshot().progress==room*2+1,"one real grid");s.Devices[0].Tick(6);s.Devices[0].Receive(Needle(s));
                yield return new WaitForFixedUpdate();Assert.AreEqual(room*2+1,h.GetSnapshot().progress);
                Assert.IsTrue(s.InCombat);Assert.IsFalse(h.ConfirmReward());
                s.Devices[1].Receive(Needle(s));yield return Until(()=>s.Phase==TrialPhase.Cleared,"two distinct grids");
                if(room==0){At(s,RoomLayout.Exit);Assert.IsTrue(s.TryAdvanceAtExit());Assert.IsTrue(h.ConfirmRoom());}
            }
            Assert.IsTrue(h.ConfirmReward());Assert.IsTrue(d.Save.profile.H21Completed(H21Ids.Furnace));
        }
        [UnityTest] public IEnumerator WinterRequiresTwoActualRescueExtractionsWithPasoAndEscarcha()
        {
            yield return Load(Ready());yield return Begin(H21Ids.Winter);Assert.IsTrue(h.ConfirmRoom());var s=h.ActivitySession;
            for(int room=0;room<2;room++)
            {
                Assert.AreEqual(TriggerKind.Paso,s.Channels[0].Trigger);Assert.AreEqual(EffectKind.Escarcha,s.Channels[0].Effect);
                At(s,RoomLayout.Exit);Assert.IsFalse(s.TryAdvanceAtExit());
                foreach(var point in s.ObjectiveDefinition.interactions){At(s,point);Assert.IsTrue(s.TryInteractObjective());}
                At(s,RoomLayout.Exit);s.TryAdvanceAtExit();
                if(room==0){Assert.AreEqual(TrialPhase.Workshop,s.Phase);Assert.IsTrue(h.ConfirmRoom());}
            }
            Assert.AreEqual(TrialPhase.Cleared,s.Phase);Assert.IsTrue(h.ConfirmReward());Assert.IsTrue(d.Save.profile.H21Completed(H21Ids.Winter));
        }
        [UnityTest] public IEnumerator FailedRewardWriteCanRetryExactlyOnce()
        {
            yield return Load(Ready());yield return SolveResearch(H21Ids.Vivero);Assert.IsTrue(h.PersistSafe());
            byte[] good=File.ReadAllBytes(data.Path);File.Delete(data.Path+".bak");File.WriteAllText(data.Path,"{interrupted");
            Assert.IsFalse(h.ConfirmReward());Assert.IsFalse(d.Save.profile.viveroResearch);Assert.IsNotNull(d.Save.h21Attempt);Assert.AreEqual("failed",h.GetSnapshot().phaseId);
            File.WriteAllBytes(data.Path,good);Assert.IsTrue(h.ConfirmReward());Assert.IsFalse(h.ConfirmReward());Assert.AreEqual(1,d.Save.profile.h21.completed.Count(x=>x==H21Ids.Vivero));
        }
        [UnityTest] public IEnumerator LegacyPilotReceiptIsNotPaidAgain()
        {
            var save=Ready();save.profile.viveroResearch=true;yield return Load(save);yield return SolveResearch(H21Ids.Vivero);
            Assert.IsTrue(h.ConfirmReward());Assert.IsEmpty(d.Save.profile.h21.completed);Assert.IsTrue(d.Save.profile.viveroResearch);
        }
        [UnityTest] public IEnumerator DeathAndResumePreserveLastSafePointWithoutRewards()
        {
            yield return Load(Ready());yield return Begin(H21Ids.Vivero);string key=d.Save.h21Attempt.key;Assert.IsTrue(h.ConfirmRoom());
            h.ActivitySession.Defeat();Assert.IsTrue(h.Suspend());Assert.IsFalse(d.Save.profile.viveroResearch);
            yield return Load(null);yield return Begin(H21Ids.Vivero);Assert.AreEqual(key,d.Save.h21Attempt.key);Assert.AreEqual(TrialPhase.Entry,h.ActivitySession.Phase);
        }
        [UnityTest] public IEnumerator GatesBlockUnavailableIdsAndKeepOriginalCampaignUsable()
        {
            yield return Load(H19DemoFixtures.Profile());Assert.IsFalse(h.TryBegin(H21Ids.Vivero));Assert.IsFalse(h.TryBegin(H21Ids.Furnace));Assert.IsFalse(h.StartPrecision());
            yield return Load(Ready());foreach(var id in new[]{H21Ids.Archive,H21Ids.Guard})Assert.IsFalse(h.TryBegin(id));
            Assert.IsTrue(refuge.RequestVivero(),d.Message);Assert.IsTrue(string.IsNullOrEmpty(d.H21Protocol));
        }
        [UnityTest] public IEnumerator PrecisionSelectionIsPostCampaignAndNeverReplacesSuspendedRun()
        {
            var save=Ready();save.profile.quietudDefeated=true;save.profile.ending=EndingChoice.Circulation;yield return Load(save);
            Assert.IsTrue(h.StartPrecision(),d.Message);Assert.AreEqual(H21Ids.Precision,data.Store.Read(out _).run.h21Protocol);string key=d.Save.run.id;
            Assert.IsTrue(d.ReturnToRefuge());Assert.IsFalse(h.StartPrecision());Assert.AreEqual(key,d.Save.run.id);
        }
        static OperationSave PrecisionWorkshop(int room,int cures)
        {
            var save=Ready(H19DemoFixtures.HeartCheckpoint(room,TrialPhase.Workshop));save.profile.quietudDefeated=true;save.profile.ending=EndingChoice.Conservation;
            save.run.operation=CampaignOperation.Foundry;save.run.h21Protocol=H21Ids.Precision;save.run.h21Cures=cures;save.run.session.integrity=50;
            Assert.IsTrue(save.Validate());return save;
        }
        [UnityTest] public IEnumerator PrecisionUsesExistingPriceAndHealAndPersistsAcrossDistricts()
        {
            yield return Load(PrecisionWorkshop(3,0));Assert.IsTrue(refuge.RequestResume());int money=d.State.Money;
            Assert.IsTrue(d.BuyWorkshopHeal(),d.Message);Assert.AreEqual(money-25,d.State.Money);Assert.AreEqual(80,original.Player.Integrity.Value);
            Assert.AreEqual(1,data.Store.Read(out _).run.h21Cures);
            yield return Load(PrecisionWorkshop(11,1));Assert.IsTrue(refuge.RequestResume());Assert.IsFalse(d.State.HealUsed);Assert.IsFalse(d.BuyWorkshopHeal());
        }
        [UnityTest] public IEnumerator NoReplayOnLoadAndNoDuplicateBootstrap()
        {
            yield return Load(Ready());Assert.AreSame(h,H21Bootstrap.Install(SceneManager.GetActiveScene()));
            Assert.AreEqual(1,Object.FindObjectsByType<H21Experience>(FindObjectsSortMode.None).Length);
            var cues=new List<string>();h.SnapshotChanged+=snapshot=>{if(!string.IsNullOrEmpty(snapshot.AudioCueId))cues.Add(snapshot.AudioCueId);};
            yield return Begin(H21Ids.Vivero);Assert.IsEmpty(cues);Assert.IsEmpty(h.GetSnapshot().AudioCueId);
            Assert.IsTrue(h.Suspend());Assert.IsFalse(h.GetSnapshot().loanActive);
            // Repeated loans restore the same campaign camera; no title camera survives.
            for(int i=0;i<3;i++)
            {
                yield return Begin(H21Ids.Vivero);Assert.IsTrue(h.Suspend());yield return null;
                var listeners=Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Where(x=>x.enabled).ToArray();
                Assert.AreEqual(1,listeners.Length);Assert.AreSame(original.GameCamera.GetComponent<AudioListener>(),listeners[0]);
                var app=Object.FindAnyObjectByType<AlphaApplication>();Assert.IsTrue(app.Ready);Assert.IsFalse(app.MenuOpen);
                Assert.IsEmpty(Object.FindObjectsByType<CinematicTitleAudio>(FindObjectsSortMode.None));
            }
        }
        [UnityTest] public IEnumerator ConductorReportsOnlyActuallyDamagedDistinctVictims()
        {
            yield return Load(Ready());yield return Begin(H21Ids.Circuit);Assert.IsTrue(h.ConfirmRoom());var s=h.ActivitySession;
            var pair=s.Pairs[0];var reports=new List<ArcResolvedFact>();s.Facts.ArcResolved+=reports.Add;
            for(int i=0;i<s.Enemies.Count;i++)s.Enemies[i].GetComponent<Rigidbody2D>().position=i<2?Vector2.Lerp(pair.A,pair.B,.3f+i*.4f):new Vector2(7,-3);
            float health=s.Enemies[0].Health;Physics2D.SyncTransforms();for(int i=0;i<3;i++)pair.Receive(Needle(s));
            pair.Tick(.02f);Assert.IsEmpty(reports);pair.Tick(.79f);Assert.IsEmpty(reports);pair.Tick(.02f);
            Assert.AreEqual(1,reports.Count);Assert.AreEqual(2,reports[0].Victims.Count);Assert.AreEqual(health-18,s.Enemies[0].Health,.001f);
            pair.Tick(.1f);Assert.AreEqual(1,reports.Count);Assert.IsFalse(h.ConfirmReward());
        }
        [UnityTest] public IEnumerator RealEchoCopiesAfterWarningAndRejectsCopies()
        {
            var model=Ready();model.profile.h21.clueMask=12;yield return Load(model);yield return Begin(H21Ids.Archive);yield return ToChamber();var s=h.ActivitySession;
            var plate=s.EchoPlates[0];var originalHit=Needle(s);Vector2 from=plate.Position-Vector2.right,to=plate.Position+Vector2.right;
            Assert.IsTrue(plate.Observe(from,to,Vector2.right,10,8,originalHit));Assert.IsFalse(plate.Observe(from,to,Vector2.right,10,8,originalHit));
            plate.Tick(.99f);Assert.AreEqual(0,plate.Copies);plate.Tick(.02f);Assert.AreEqual(1,plate.Copies);
            plate.Tick(2);Assert.IsFalse(plate.Observe(from,to,Vector2.right,10,8,new HitInfo(s.NextExecution(),Team.Player,HitSource.EchoCopy,8)));
            ClearEnemies(s);yield return Until(()=>s.Phase==TrialPhase.Cleared,"Echo chamber");Assert.IsTrue(h.ConfirmReward());
        }
        [UnityTest] public IEnumerator ReturnProducerEmitsNoOutboundSegment()
        {
            yield return Load(Ready());yield return Begin(H21Ids.Return);Assert.IsTrue(h.ConfirmRoom());var s=h.ActivitySession;
            var facts=new List<ReturnSegmentFact>();s.Facts.ReturnTravelled+=facts.Add;
            At(s,new Vector2(-7,-2.7f));var travel=new TravelForm(s,s.Player.Position,Vector2.right,new ShapeSpec(12,18,1.5f,32,32),new HitInfo(s.NextExecution(),Team.Player,HitSource.Channel,12,shape:ShapeKind.Retorno));
            try{Assert.IsTrue(travel.Tick(.5f));Assert.IsEmpty(facts);Assert.IsTrue(travel.Tick(.5f));Assert.IsEmpty(facts);travel.Tick(.25f);Assert.AreEqual(1,facts.Count);Assert.Greater(facts[0].From.x,facts[0].To.x);}
            finally{travel.Stop();}
        }
        [UnityTest] public IEnumerator RhythmsRequiresBothRealChannelCastsInEachRoom()
        {
            yield return Load(Ready());yield return Begin(H21Ids.Rhythms);Assert.IsTrue(h.ConfirmRoom());var s=h.ActivitySession;
            ClearEnemies(s);yield return new WaitForFixedUpdate();Assert.IsTrue(s.InCombat);
            Assert.IsTrue(AbilityCaster.Cast(s,0));yield return new WaitForFixedUpdate();Assert.IsTrue(s.InCombat);
            // Combat resolves in FixedUpdate; the presentation snapshot follows in LateUpdate.
            Assert.IsTrue(AbilityCaster.Cast(s,1));yield return Until(()=>s.Phase==TrialPhase.Cleared && h.GetSnapshot().progress==1,"both channel casts and published progress");
            Assert.AreEqual(1,h.GetSnapshot().progress);Assert.IsFalse(h.ConfirmReward());
        }
        [UnityTest] public IEnumerator ProtocolsCannotEnterBeforeQuietudOrStack()
        {
            yield return Load(Ready());foreach(var id in new[]{H21Ids.Guard,H21Ids.Cross,H21Ids.Repair})Assert.IsFalse(h.StartProtocol(id));
            var model=Ready();model.profile.quietudDefeated=true;model.profile.ending=EndingChoice.Circulation;yield return Load(model);
            Assert.IsTrue(h.StartProtocol(H21Ids.Cross));Assert.IsFalse(h.StartProtocol(H21Ids.Repair));Assert.AreEqual(H21Ids.Cross,d.Save.run.h21Protocol);
        }
        [UnityTest] public IEnumerator NormalWorkshopHealRollsBackWhenDiskWriteFails()
        {
            var model=PrecisionWorkshop(3,0);model.run.h21Protocol=null;yield return Load(model);Assert.IsTrue(refuge.RequestResume());
            int money=d.State.Money;float hp=original.Player.Integrity.Value;byte[] good=File.ReadAllBytes(data.Path);
            File.Delete(data.Path+".bak");File.WriteAllText(data.Path,"{broken");
            Assert.IsFalse(d.BuyWorkshopHeal());Assert.AreEqual(money,d.State.Money);Assert.AreEqual(hp,original.Player.Integrity.Value);
            File.WriteAllBytes(data.Path,good);Assert.IsTrue(d.BuyWorkshopHeal());Assert.AreEqual(money-25,d.State.Money);
        }

        [UnityTest] public IEnumerator SecondFoundryNeedsBothCompleteGrateCycles()
        {
            yield return Load(Ready());yield return Begin(H21Ids.Foundry2);yield return ToChamber();var s=h.ActivitySession;ClearEnemies(s);
            s.Devices[0].Receive(Needle(s));s.Devices[0].Tick(3);yield return new WaitForFixedUpdate();Assert.IsTrue(s.InCombat);Assert.IsFalse(h.ConfirmReward());
            s.Devices[1].Receive(Needle(s));s.Devices[1].Tick(3);yield return Until(()=>s.Phase==TrialPhase.Cleared,"both grate cycles");Assert.IsTrue(h.ConfirmReward());Assert.IsFalse(d.Save.profile.H21Completed(H21Ids.Foundry));
        }
        [UnityTest] public IEnumerator SecondReservoirNeedsValveAndRealExtraction()
        {
            yield return Load(Ready());yield return Begin(H21Ids.Reservoir2);yield return ToChamber();var s=h.ActivitySession;
            foreach(var point in s.ObjectiveDefinition.interactions){At(s,point);Assert.IsTrue(s.TryInteractObjective());}
            At(s,RoomLayout.Exit);Assert.IsFalse(s.TryAdvanceAtExit());Assert.IsFalse(h.ConfirmReward());
            s.Valves[0].Receive(Needle(s));yield return new WaitForFixedUpdate();At(s,RoomLayout.Exit);s.TryAdvanceAtExit();
            Assert.AreEqual(TrialPhase.Cleared,s.Phase);Assert.IsTrue(h.ConfirmReward());
        }
        [UnityTest] public IEnumerator SecondArchiveRejectsPlayerCopyAsEnemySolution()
        {
            var model=Ready();model.profile.h21.clueMask=12;yield return Load(model);yield return Begin(H21Ids.Archive2);yield return ToChamber();var s=h.ActivitySession;var plate=s.EchoPlates[0];
            Vector2 from=plate.Position-Vector2.right,to=plate.Position+Vector2.right;
            Assert.IsTrue(plate.Observe(from,to,Vector2.right,10,8,Needle(s)));plate.Tick(1);plate.Tick(2);
            yield return new WaitForFixedUpdate();Assert.AreEqual(0,h.GetSnapshot().progress);
            Assert.IsTrue(plate.Observe(from,to,Vector2.right,10,8,new HitInfo(s.NextExecution(),Team.Enemy,HitSource.EnemyProjectile,8)));plate.Tick(1);
            Assert.AreEqual(1,plate.EnemyCopies);ClearEnemies(s);yield return Until(()=>s.Phase==TrialPhase.Cleared,"hostile copy and clear");Assert.IsTrue(h.ConfirmReward());
        }
        [UnityTest] public IEnumerator SecondViveroNeedsActualBellowDisplacement()
        {
            yield return Load(Ready());yield return Begin(H21Ids.Vivero2);yield return ToChamber();var s=h.ActivitySession;
            var bellows=s.RoomRoot.GetComponentsInChildren<ImpulseBellows>();Assert.AreEqual(2,bellows.Length);Assert.IsFalse(h.ConfirmReward());
            s.Enemies[0].GetComponent<Rigidbody2D>().position=new Vector2(-3,0);Physics2D.SyncTransforms();Vector2 before=s.Enemies[0].Position;
            bellows[0].Tick(1.5f);Assert.AreEqual(before,s.Enemies[0].Position);bellows[0].Tick(.8f);
            Assert.Greater(bellows[0].DisplacedEnemies,0);Assert.AreNotEqual(before,s.Enemies[0].Position);
            ClearEnemies(s);yield return Until(()=>s.Phase==TrialPhase.Cleared,"real displacement");Assert.IsTrue(h.ConfirmReward());
        }
        [UnityTest] public IEnumerator BothEpiloguesRemainSelectableWithoutAnotherCampaign()
        {
            var model=Ready();model.profile.quietudDefeated=true;model.profile.ending=EndingChoice.Circulation;yield return Load(model);
            Assert.IsTrue(d.ChooseEnding(EndingChoice.Conservation));Assert.AreEqual(EndingChoice.Conservation,data.Store.Read(out _).profile.ending);
            Assert.IsTrue(d.ChooseEnding(EndingChoice.Circulation));Assert.AreEqual(EndingChoice.Circulation,data.Store.Read(out _).profile.ending);Assert.IsNull(d.Save.run);
        }

        [UnityTest]
        public IEnumerator ReserveRejectsAThirdPieceAndKeepsOneStageAndOneRun()
        {
            yield return Load(Ready());
            Assert.IsTrue(h.TryBegin(H21Ids.Reserve));
            yield return Until(() => !refuge.Active, "entrada del contrato");
            Assert.AreSame(original, d.Session);
            Assert.AreEqual(1, Object.FindObjectsByType<StageASession>(FindObjectsSortMode.None).Length);
            Assert.IsFalse(h.TryBegin(H21Ids.Common));
            Assert.AreEqual(H21Ids.Reserve, data.Store.Read(out _).run.contractId);
            Assert.IsTrue(d.TakeCurrentPiece(0));
            Assert.IsTrue(d.State.ChooseRoute(0, 0));
            Assert.IsTrue(d.Continue());
            original.ConfirmAndStart();
            ClearEnemies(original);
            yield return Until(() => original.Phase == TrialPhase.Cleared, "primera oferta");
            Assert.IsTrue(d.TakeCurrentPiece(0));
            Assert.IsTrue(d.State.ChooseRoute(1, 0));
            Assert.IsTrue(d.Continue());
            At(original, RoomLayout.Exit);
            Assert.IsTrue(original.TryAdvanceAtExit());
            if(original.Objective!=null && original.Objective.Kind!=EncounterKind.Combat)
            {
                foreach(var point in original.ObjectiveDefinition.interactions)
                {At(original,point);Assert.IsTrue(original.TryInteractObjective());}
                Assert.AreEqual(3,original.Objective.Count);
                At(original,RoomLayout.Exit);
                bool advanced=original.TryAdvanceAtExit();
                Assert.IsFalse(advanced,$"The contract offer should hold the cleared room. phase={original.Phase}; overlay={d.Overlay}; paused={original.Paused}; panel={original.PanelOpen}; extracted={original.Objective.Extracted}");
                Assert.AreEqual(TrialPhase.Cleared,original.Phase,$"Extraction did not commit. overlay={d.Overlay}; paused={original.Paused}; panel={original.PanelOpen}; ready={original.Objective.Ready}; extracted={original.Objective.Extracted}");
            }
            else ClearEnemies(original);
            yield return Until(() => original.Phase == TrialPhase.Cleared, "segunda oferta");
            Assert.IsTrue(d.State.OfferPending);
            Assert.IsFalse(d.TakeCurrentPiece(0));
            Assert.AreEqual(2, d.State.Reserve.Count);
            Assert.IsTrue(d.State.RecycleReserve(0));
            Assert.IsTrue(d.TakeCurrentPiece(0));
            Assert.IsTrue(d.SaveSafe());
            Assert.AreEqual(2, data.Store.Read(out _).run.economy.reserve.Length);
        }

        [UnityTest]
        public IEnumerator CustodianRequiresPurchasedHealBeforeThirdExtraction()
        {
            yield return Load(Ready());
            Assert.IsTrue(h.TryBegin(H21Ids.Custodian));
            yield return Until(() => !refuge.Active, "entrada con Custodia");
            Assert.AreEqual(120f, original.Player.Integrity.Maximum);
            Assert.AreEqual(3, original.journey.RoomCount);
            Assert.IsTrue(d.State.ResolveOffer(false));
            Assert.IsTrue(d.Continue());
            original.ConfirmAndStart();
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(EncounterKind.Disconnect, original.Objective.Kind);
                foreach (var point in original.ObjectiveDefinition.interactions)
                {
                    At(original, point);
                    Assert.IsTrue(original.TryInteractObjective());
                }
                At(original, RoomLayout.Exit);
                original.TryAdvanceAtExit();
                Assert.AreEqual(TrialPhase.Cleared, original.Phase);
                Assert.AreEqual(i + 1, d.H21ContractProgress);
                Assert.IsTrue(d.State.ResolveOffer(false));
                if (i == 2) break;
                Assert.IsTrue(d.Continue());
                At(original, RoomLayout.Exit);
                Assert.IsTrue(original.TryAdvanceAtExit());
                if (i != 1) continue;
                Assert.AreEqual(TrialPhase.Workshop, original.Phase);
                Assert.IsFalse(d.Continue());
                original.Player.ConfigureIntegrity(120, 75);
                int money = d.State.Money;
                Assert.IsTrue(d.BuyWorkshopHeal());
                Assert.AreEqual(money - 25, d.State.Money);
                Assert.AreEqual(105f, original.Player.Integrity.Value);
                Assert.IsTrue(data.Store.Read(out _).run.economy.healUsed);
                Assert.IsTrue(d.Continue());
                original.ConfirmAndStart();
            }
            Assert.IsTrue(d.ConfirmAdvancedContract());
            Assert.IsFalse(d.ConfirmAdvancedContract());
            Assert.IsTrue(data.Store.Read(out _).profile.H21Completed(H21Ids.Custodian));
        }

        [UnityTest]
        public IEnumerator CrossedRoutesPayTheAdvertisedBranchAndExcludeTheOther()
        {
            yield return Load(Ready());
            Assert.IsTrue(h.TryBegin(H21Ids.Routes));
            yield return Until(() => !refuge.Active, "selección de ruta");
            Assert.IsTrue(d.State.ResolveOffer(false));
            Assert.IsTrue(d.State.ChooseRoute(0, 1));
            Assert.IsFalse(d.State.ChooseRoute(0, 0));
            Assert.IsTrue(d.Continue());
            original.ConfirmAndStart();
            Assert.That(original.Scenario(0).StableId, Does.Contain("flank"));
            ClearEnemies(original);
            yield return Until(() => original.Phase == TrialPhase.Cleared, "recompensa de rama");
            Assert.AreEqual((int)EffectKind.Brasa, d.CurrentPieceOffer()[0].Value);
            Assert.IsTrue(d.TakeCurrentPiece(0));
            Assert.AreEqual((int)EffectKind.Brasa, d.State.Reserve.Last().Value);
            Assert.IsTrue(d.SaveSafe());
            Assert.AreEqual(1, data.Store.Read(out _).run.economy.routes[0]);
        }

        [UnityTest]
        public IEnumerator ResonanceActuallyRelocatesConductorsWithoutChangingCover()
        {
            var save = Ready();
            save.profile.quietudDefeated = true;
            save.profile.ending = EndingChoice.Circulation;
            yield return Load(save);
            var authored = ((OperationJourney)original.journey).vivero.Preview(0, 0);
            Assert.IsTrue(h.StartProtocol(H21Ids.Resonance));
            yield return Until(() => !refuge.Active, "expedición libre Resonancia");
            Assert.IsTrue(d.State.ResolveOffer(false));
            Assert.IsTrue(d.State.ChooseRoute(0, 0));
            Assert.IsTrue(d.Continue());
            original.SelectLaw(EffectKind.Chispa, LayoutKind.Cruce);
            original.ConfirmAndStart();
            Assert.IsTrue(original.InCombat);
            var transformed = original.Scenario(0);
            CollectionAssert.AreEqual(authored.Cover, transformed.Cover);
            Assert.AreNotEqual(authored.Conductors(LayoutKind.Cruce)[0], original.Pairs[0].A);
            Assert.AreEqual(transformed.Conductors(LayoutKind.Cruce)[0], original.Pairs[0].A);
            Assert.AreEqual(2, original.Pairs.Count);
            Assert.AreEqual(H21Ids.Resonance, data.Store.Read(out _).run.h21Protocol);
        }

        [UnityTest]
        public IEnumerator PersonalEchoIsUnlockedAfterArchiveAndRepeatsOnlyOnLivingTargets()
        {
            yield return Load(Ready());
            Assert.IsTrue(d.TryStartOperation());
            yield return Until(() => !refuge.Active, "expedición con Eco desbloqueado");
            Assert.IsTrue(d.CurrentPieceOffer().Any(p => p.Role == PieceRole.Effect && p.Value == (int)EffectKind.Eco));
            Assert.IsTrue(d.State.ResolveOffer(false));
            Assert.IsTrue(d.State.ChooseRoute(0, 0));
            Assert.IsTrue(d.Continue());
            original.ConfirmAndStart();
            var target = original.Enemies[0];
            float before = target.Health;
            original.ResolveHit(target, new HitInfo(original.NextExecution(), Team.Player, HitSource.Channel, 10, EffectKind.Eco));
            Assert.AreEqual(before - 10f, target.Health);
            yield return Until(() => target.Health <= before - 13f, "repetición de Eco");
            Assert.AreEqual(before - 13f, target.Health, .001f);
            var second = original.Enemies[1];
            original.ResolveHit(second, new HitInfo(original.NextExecution(), Team.Player, HitSource.Channel, 10, EffectKind.Eco));
            second.Damage(9999);
            yield return new WaitForSeconds(.7f);
            Assert.AreEqual(0f, second.Health);
            Assert.IsFalse(d.Save.profile.H21Completed(H21Ids.Echo));
        }

        [UnityTest]
        public IEnumerator SuspendedArcRestoresItsActualClockChargePositionAndObjective()
        {
            yield return Load(Ready());
            yield return Begin(H21Ids.Circuit);
            Assert.IsTrue(h.ConfirmRoom());
            var stage = h.ActivitySession;
            var position = new Vector2(-6f, -2f);
            At(stage, position);
            Assert.IsTrue(AbilityCaster.Cast(stage, 0));
            var pair = stage.Pairs[0];
            for (int i = 0; i < 3; i++) pair.Receive(Needle(stage));
            pair.Tick(.02f);
            pair.Tick(.2f);
            float time = pair.Charge.Remaining;
            float charge = stage.Channels[0].Charge;
            float enemyHealth = stage.Enemies[0].Health;
            Assert.AreEqual(ConductorPhase.Warning, pair.Charge.Phase);
            Assert.IsTrue(h.Suspend());
            var persisted = data.Store.Read(out _).h21Attempt;
            Assert.AreEqual(0, persisted.progress);
            Assert.IsNotNull(persisted.checkpoint.ArcCombat);
            Assert.That(persisted.checkpoint.ArcCombat.shots.Length, Is.GreaterThan(0));
            yield return Load(null);
            yield return Begin(H21Ids.Circuit);
            stage = h.ActivitySession;
            pair = stage.Pairs[0];
            Assert.IsTrue(stage.InCombat && stage.Paused);
            Assert.AreEqual(position, stage.Player.Position);
            Assert.AreEqual(charge, stage.Channels[0].Charge, .00001f);
            Assert.AreEqual(enemyHealth, stage.Enemies[0].Health);
            Assert.AreEqual(ConductorPhase.Warning, pair.Charge.Phase);
            Assert.AreEqual(3, pair.Charge.Count);
            Assert.AreEqual(time, pair.Charge.Remaining, .00001f);
            Assert.AreEqual(0, h.GetSnapshot().progress);
            pair.Tick(time - .05f);
            Assert.AreEqual(ConductorPhase.Warning, pair.Charge.Phase);
            pair.Tick(.06f);
            Assert.AreEqual(ConductorPhase.Cooling, pair.Charge.Phase);
        }

        [UnityTest]
        public IEnumerator CommonPartsRequiresBothGuardiansAndBlocksRelics()
        {
            yield return PlayBothDistricts(H21Ids.Common);
        }

        [UnityTest]
        public IEnumerator CityContractUsesDifferentRealCessionsInBothDistricts()
        {
            yield return PlayBothDistricts(H21Ids.City);
        }

        IEnumerator PlayBothDistricts(string contract)
        {
            yield return Load(Ready());
            Assert.IsTrue(h.TryBegin(contract));
            yield return Until(() => !refuge.Active, "ruta contractual");
            Assert.IsTrue(d.State.ResolveOffer(false));
            Assert.IsTrue(d.State.ChooseRoute(0, 0));
            Assert.IsTrue(d.Continue());
            original.ConfirmAndStart();
            for (int room = 0; room < 16; room++)
            {
                Assert.AreEqual(room, original.RoomIndex);
                Assert.IsTrue(original.InCombat);
                if (contract == H21Ids.City)
                    Assert.AreEqual(room < 8 ? EffectKind.Chispa : EffectKind.Escarcha, original.Donation.Law);
                if (original.Objective != null && original.Objective.Kind != EncounterKind.Combat)
                {
                    foreach (var point in original.ObjectiveDefinition.interactions)
                    {
                        At(original, point);
                        Assert.IsTrue(original.TryInteractObjective());
                    }
                    At(original, RoomLayout.Exit);
                    original.TryAdvanceAtExit();
                }
                else
                {
                    ClearEnemies(original);
                    yield return Until(() => original.Phase == TrialPhase.Cleared, "encuentro real resuelto");
                }
                Assert.AreEqual(TrialPhase.Cleared, original.Phase);
                if (contract == H21Ids.Common && d.State.RelicOffer)
                    Assert.IsFalse(d.TakeOfferedRelic(0, 0));
                Assert.IsTrue(d.State.ResolveOffer(false));
                if (room == 15) break;
                Assert.IsFalse(d.CanConfirmAdvancedContract);
                if (room % 8 < 6) Assert.IsTrue(d.State.ChooseRoute(room % 8 + 1, 0));
                Assert.IsTrue(d.Continue());
                At(original, RoomLayout.Exit);
                Assert.IsTrue(original.TryAdvanceAtExit());
                if (original.Phase == TrialPhase.Entry) Assert.IsTrue(d.State.ChooseRoute(0, 0));
                if (!original.CanEdit) continue;
                if (contract == H21Ids.Common && original.Phase == TrialPhase.Workshop)
                    Assert.IsFalse(d.BuyWorkshopRelic(0));
                Assert.IsTrue(d.Continue());
                original.ConfirmAndStart();
            }
            Assert.AreEqual(2, d.H21ContractProgress);
            Assert.IsTrue(d.ConfirmAdvancedContract());
            Assert.IsTrue(data.Store.Read(out _).profile.H21Completed(contract));
        }

        [UnityTest]
        public IEnumerator RelevoConsumesEchoWithoutAnAdditionalRepeat()
        {
            yield return Load(Ready());
            Assert.IsTrue(d.TryStartOperation());
            yield return Until(() => !refuge.Active, "expedición para Relevo");
            Assert.IsTrue(d.State.ResolveOffer(false));
            Assert.IsTrue(d.State.ChooseRoute(0, 0));
            Assert.IsTrue(d.Continue());
            original.ConfirmAndStart();
            At(original, new Vector2(-.5f, 0));
            var target = original.Enemies[0];
            target.GetComponent<Rigidbody2D>().position = Vector2.zero;
            Physics2D.SyncTransforms();
            float before = target.Health;
            original.ResolveHit(target, new HitInfo(original.NextExecution(), Team.Player, HitSource.Channel, 10, EffectKind.Eco));
            original.ResolveHit(target, new HitInfo(original.NextExecution(), Team.Player, HitSource.Channel, 10, EffectKind.Impulso,
                origin: Vector2.left));
            Assert.AreEqual(before - 20, target.Health, .001f);
            yield return Until(() => target.Health <= before - 28f, "pulso de Relevo");
            yield return new WaitForSeconds(.2f);
            Assert.AreEqual(before - 28f, target.Health, .001f);
        }

        [UnityTest]
        public IEnumerator BorrowedEchoRecordsThreeOriginalShotsAndRequiresTheArchivist()
        {
            var checkpoint = Ready(H19DemoFixtures.HeartCheckpoint(8, TrialPhase.Entry));
            checkpoint.profile.h21.version = 2;
            checkpoint.run.operation = CampaignOperation.Archive;
            checkpoint.run.contractId = H21Ids.Echo;
            yield return Load(checkpoint);
            Assert.IsTrue(refuge.RequestResume());
            Assert.IsTrue(d.Continue());
            original.ConfirmAndStart();
            var archive = (IArchiveGameplay)original.GetComponent(typeof(IArchiveGameplay));
            Assert.IsNotNull(archive);
            for (int room = 8; room <= 15; room++)
            {
                Assert.AreEqual(room, original.RoomIndex);
                Assert.AreEqual(EffectKind.Eco, original.Donation.Law);
                Assert.IsFalse(d.CanConfirmAdvancedContract);
                if (room == 8 || room == 9)
                {
                    int count = room == 8 ? 2 : 1;
                    for (int i = 0; i < count; i++)
                    {
                        var plate = original.EchoPlates[i];
                        original.SpawnShot(plate.Position - Vector2.right * .6f, Vector2.right, 8, 2, Needle(original));
                        yield return Until(() => plate.Recorded == 1, "proyectil original registrado en placa distinta");
                    }
                    Assert.AreEqual(room == 8 ? 2 : 3, d.H21ContractProgress);
                }
                if (room == 15)
                {
                    var guardian = original.Enemies.Single();
                    Assert.AreEqual(EnemyKind.Archivista, guardian.kind);
                    Assert.IsTrue(guardian.GetComponent<ArchivistGuardian>());
                    Assert.IsTrue(guardian.Alive);
                    guardian.Damage(9999);
                }
                else
                {
                    ClearEnemies(original);
                    var spec = ArchiveRoomSpec.Get(d.ArchiveState.TemplateAt(room - 8));
                    int[] order;
                    switch (spec.Id)
                    {
                        case ArchiveRoom.Gallery: order = new[] { 0, 1 }; break;
                        case ArchiveRoom.Labels: order = new[] { 0, 1, 3, 2, 4 }; break;
                        case ArchiveRoom.Stacks: order = new[] { 0, 1 }; break;
                        case ArchiveRoom.Crossing: order = new[] { 0, 2 }; break;
                        case ArchiveRoom.Loom: order = new[] { 0, 2, 1, 3 }; break;
                        case ArchiveRoom.Collation: order = new[] { 0, 1, 3, 4 }; break;
                        default: order = new[] { 0, 1, 2 }; break;
                    }
                    foreach (int control in order)
                    {
                        At(original, spec.Controls[control].Position);
                        Assert.IsTrue(archive.Interact(original));
                        if (spec.Id == ArchiveRoom.Stacks && control == 0)
                            for (int i = 0; i < 25; i++) archive.Tick(original, .1f);
                    }
                }
                yield return Until(() => original.Phase == TrialPhase.Cleared, "resolución del encuentro del Archivo");
                Assert.IsTrue(d.State.ResolveOffer(false));
                if (room == 15) break;
                Assert.IsTrue(d.Continue());
                At(original, RoomLayout.Exit);
                Assert.IsTrue(original.TryAdvanceAtExit());
                if (original.Phase != TrialPhase.Workshop) continue;
                Assert.IsTrue(d.Continue());
                original.ConfirmAndStart();
            }
            Assert.AreEqual(4, d.H21ContractProgress);
            Assert.IsFalse(d.CompleteArchive());
            Assert.IsTrue(d.ConfirmAdvancedContract());
            Assert.IsTrue(data.Store.Read(out _).profile.H21Completed(H21Ids.Echo));
        }

        [UnityTest,Category("H291Integration")]
        public IEnumerator CampaignPresentationTracksActualObjectiveAndExtraction()
        {
            yield return Load(Ready());yield return PresentationReady();
            Assert.AreEqual("journey",H29UnifiedPresentation.ViewFor(Presentation.Adapter.Current));
            Assert.IsTrue(d.TryStartOperation(),d.Message);yield return Until(()=>!refuge.Active,"real campaign entry");
            Assert.IsTrue(d.State.ResolveOffer(false));Assert.IsTrue(d.State.ChooseRoute(0,0));Assert.IsTrue(d.Continue());
            original.ConfirmAndStart();ClearEnemies(original);yield return Until(()=>original.Phase==TrialPhase.Cleared,"first room");
            Assert.IsTrue(d.State.ResolveOffer(false));Assert.IsTrue(d.State.ChooseRoute(1,0));Assert.IsTrue(d.Continue());
            At(original,RoomLayout.Exit);Assert.IsTrue(original.TryAdvanceAtExit());
            Assert.AreNotEqual(EncounterKind.Combat,original.Objective.Kind);
            for(int index=0;index<original.ObjectiveDefinition.interactions.Length;index++)
            {
                At(original,original.ObjectiveDefinition.interactions[index]);Assert.IsTrue(original.TryInteractObjective());
                int expected=index+1;yield return Until(()=>Presentation.Adapter.Current.Campaign.progress==expected,"unique objective activation reaches UI");
                original.TryInteractObjective();Assert.AreEqual(expected,original.Objective.Count);
                Assert.IsFalse(Presentation.Adapter.Current.Campaign.exitConfirmed);
            }
            Assert.IsTrue(original.InCombat);Assert.AreEqual("extract",H25JourneyView.Stage(Presentation.Adapter.Current));
            Assert.That(H26ObjectiveView.Detail(Presentation.Adapter.Current),Does.Contain("Falta confirmar"));
            var signals=Presentation.Signals;int before=signals.CommittedCount;var audio=new List<string>();signals.AudioCue+=audio.Add;
            At(original,RoomLayout.Exit);original.TryAdvanceAtExit();
            yield return Until(()=>Presentation.Adapter.Current.Campaign.exitConfirmed && Presentation.Adapter.Current.Campaign.rewardPending,"actual extraction and persisted reward reach UI");
            Assert.AreEqual("reward",H25JourneyView.Stage(Presentation.Adapter.Current));
            Assert.AreEqual("journey",H29UnifiedPresentation.ViewFor(Presentation.Adapter.Current));
            Assert.AreEqual(before+1,signals.CommittedCount);Assert.AreEqual(1,audio.Count(id=>id=="h21.contract.progress"));
            Assert.IsFalse(d.RetryEncounterCommit());yield return null;Assert.AreEqual(before+1,signals.CommittedCount);
            var clip=Resources.Load<AudioClip>("NoSpark/H21Audio/h21_contract_progress");Assert.IsNotNull(clip);
            Assert.IsTrue(original.GetComponents<AudioSource>().Any(voice=>voice.clip==clip && !voice.loop),"existing H18 host received the committed cue");
            int frame=Time.frameCount;yield return Until(()=>Presentation.LastDrawFrame>=frame,"campaign card actually repainted");
        }

        [UnityTest,Category("H291Integration")]
        public IEnumerator CampaignDistrictTransitionKeepsTheSameSessionAndEconomy()
        {
            var model=Ready(H19DemoFixtures.HeartCheckpoint(7,TrialPhase.Cleared));model.run.operation=CampaignOperation.Foundry;
            model.run.economy.reserve=new[]{new PieceSnapshot{role=(int)PieceRole.Shape,value=(int)ShapeKind.Dardo,real=true}};
            Assert.IsTrue(model.Validate());yield return Load(model);yield return PresentationReady();
            Assert.IsTrue(refuge.RequestResume());yield return Until(()=>Presentation.Adapter.Current.districtId=="vivero","resumed first district");
            var stage=original;var director=d;int money=d.State.Money;
            Assert.IsTrue(d.Continue(),d.Message);At(original,RoomLayout.Exit);Assert.IsTrue(original.TryAdvanceAtExit());
            yield return Until(()=>Presentation.Adapter.Current.roomIndex==8 && Presentation.Adapter.Current.districtId=="fundicion","actual district transition reaches presentation");
            Assert.AreSame(stage,original);Assert.AreSame(director,d);Assert.AreEqual(money,d.State.Money);
            Assert.AreEqual(1,d.State.Reserve.Count);Assert.AreEqual((int)ShapeKind.Dardo,d.State.Reserve[0].Value);
            Assert.AreEqual("prepare",H25JourneyView.Stage(Presentation.Adapter.Current));
            Assert.AreEqual("journey",H29UnifiedPresentation.ViewFor(Presentation.Adapter.Current));
            Assert.AreEqual(1,Object.FindObjectsByType<StageASession>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(8,data.Store.Read(out _).run.session.room);
        }

        [UnityTest,Category("H291Integration")]
        public IEnumerator CampaignSaveFailureRecoveryAndReloadReachPresentation()
        {
            yield return Load(Ready());yield return PresentationReady();
            var errors=new List<string>();Presentation.Signals.AudioCue+=errors.Add;
            byte[] good=File.ReadAllBytes(data.Path);File.Delete(data.Path+".bak");File.WriteAllText(data.Path,"{broken");
            Assert.IsFalse(d.SaveWorldPreferences(1.25f,true));
            yield return Until(()=>Presentation.Adapter.Current.Campaign.saveStatus=="write_failed","failure status reaches actual adapter");
            Assert.AreEqual("save_error",H28ContinuityView.State(Presentation.Adapter.Current));
            Assert.AreEqual("continuity",H29UnifiedPresentation.ViewFor(Presentation.Adapter.Current));
            yield return null;yield return null;Assert.AreEqual(1,errors.Count(id=>id=="h21.ui.save_error"));
            File.WriteAllBytes(data.Path,good);Assert.IsTrue(d.SaveWorldPreferences(1.25f,true));
            yield return Until(()=>Presentation.Adapter.Current.Campaign.saveStatus=="saved","confirmed recovery reaches adapter");
            Assert.AreEqual("confirmed",H28ContinuityView.State(Presentation.Adapter.Current));
            Assert.IsTrue(d.TryStartOperation());yield return Until(()=>!refuge.Active,"operation active");Assert.IsTrue(d.ReturnToRefuge());
            yield return Until(()=>Presentation.Adapter.Current.operationSuspended,"suspension reaches UI");
            string attempt=JsonUtility.ToJson(d.Save.run);byte[] saved=File.ReadAllBytes(data.Path);var old=Presentation;
            yield return Load(null);yield return PresentationReady();
            Assert.IsFalse(old);Assert.AreEqual(attempt,JsonUtility.ToJson(d.Save.run));CollectionAssert.AreEqual(saved,File.ReadAllBytes(data.Path));
            Assert.IsTrue(Presentation.Adapter.Current.operationSuspended);Assert.AreEqual(0,Presentation.Signals.CommittedCount);
            Assert.AreEqual(1,Object.FindObjectsByType<H24PresentationCoordinator>(FindObjectsSortMode.None).Length);
            Assert.IsTrue(refuge.RequestResume());yield return Until(()=>!Presentation.Adapter.Current.operationSuspended,"resumption reaches UI");
            Assert.AreEqual(original.RoomIndex,Presentation.Adapter.Current.roomIndex);Assert.IsFalse(h.TryBegin(H21Ids.Vivero));
        }

        [UnityTest,Category("H291Integration")]
        public IEnumerator LoanPresentationUsesOneActiveAudioHostAndRealCastFacts()
        {
            yield return Load(Ready());yield return PresentationReady();var originalHost=original.GetComponent<H18AudioPresenter>();Assert.IsNotNull(originalHost);
            originalHost.SetMuted(true);yield return Begin(H21Ids.Vivero);
            yield return Until(()=>h.ActivitySession.GetComponent<H18AudioPresenter>(),"loan's existing presenter type attached to its actual session");
            var temporary=h.ActivitySession.GetComponent<H18AudioPresenter>();Assert.IsTrue(temporary.IsMuted);
            Assert.AreEqual(1,Object.FindObjectsByType<H18AudioPresenter>(FindObjectsSortMode.None).Count(host=>host.isActiveAndEnabled));
            Assert.IsTrue(h.ConfirmRoom());yield return null;Assert.IsTrue(AbilityCaster.Cast(h.ActivitySession,0));
            yield return Until(()=>Presentation.Signals.Signal=="execute","real ChannelCast reaches visual signal");
            int frame=Time.frameCount;yield return Until(()=>Presentation.LastDrawFrame>=frame,"loan card actually repainted");
            var coordinator=Presentation;coordinator.enabled=false;Assert.IsFalse(coordinator.Signals);
            coordinator.enabled=true;yield return PresentationReady();Assert.IsNull(Presentation.Signals.Signal,"binding does not replay a cast");
            Assert.IsTrue(h.Suspend());yield return null;
            yield return Until(()=>originalHost.isActiveAndEnabled,"original presenter restored");Assert.IsFalse(temporary);
            Assert.IsTrue(originalHost.IsMuted);Assert.AreEqual(1,Object.FindObjectsByType<H18AudioPresenter>(FindObjectsSortMode.None).Count(host=>host.isActiveAndEnabled));
        }

        [UnityTest,Category("H291Integration")]
        public IEnumerator InputSystemNavigationSelectsActualActivityControl()
        {
            yield return Load(Ready());yield return PresentationReady();
            typeof(H21Experience).GetField("menu",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(h,true);
            int frame=Time.frameCount;yield return Until(()=>Presentation.LastDrawFrame>=frame,"native panel repaint before navigation");
            var pad=InputSystem.AddDevice<Gamepad>();
            try
            {
                InputSystem.QueueStateEvent(pad,new GamepadState{leftStick=Vector2.down});yield return null;yield return null;
                InputSystem.QueueStateEvent(pad,new GamepadState());yield return null;
                InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.South));
                yield return Until(()=>h.GetSnapshot().activityId==H21Catalog.Recipes[1].Id,"UI Navigate/Submit select the actual second recipe button");
                Assert.IsNull(h.ActivitySession);Assert.IsNull(d.Save.h21Attempt);
            }
            finally{InputSystem.RemoveDevice(pad);}
        }

        [UnityTest,Category("H291Integration")]
        public IEnumerator InputSystemSubmitAppliesActualCampaignOfferOnce()
        {
            yield return Load(Ready());yield return PresentationReady();Assert.IsTrue(d.TryStartOperation());
            yield return Until(()=>!refuge.Active,"campaign panel active");
            int frame=Time.frameCount;yield return Until(()=>Presentation.LastDrawFrame>=frame,"campaign panel actual repaint");
            Assert.IsTrue(d.State.EntryOffer);int reserve=d.State.Reserve.Count,money=d.State.Money;
            var offered=d.CurrentPieceOffer()[0];var pad=InputSystem.AddDevice<Gamepad>();
            try
            {
                InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.South));
                yield return Until(()=>!d.State.OfferPending,"UI Submit accepts actual entry offer");
                InputSystem.QueueStateEvent(pad,new GamepadState());yield return null;yield return null;
                Assert.AreEqual(reserve+1,d.State.Reserve.Count);Assert.AreEqual(money,d.State.Money);
                Assert.AreEqual(offered.Role,d.State.Reserve[reserve].Role);Assert.AreEqual(offered.Value,d.State.Reserve[reserve].Value);
                Assert.AreEqual(reserve+1,data.Store.Read(out _).run.economy.reserve.Length);
            }
            finally{InputSystem.RemoveDevice(pad);}
        }

        static int TargetListeners(object source,Type type,string eventName,object target)
        {
            var field=type.GetField(eventName,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            var callbacks=(Delegate)field.GetValue(source);return callbacks==null?0:callbacks.GetInvocationList().Count(callback=>ReferenceEquals(callback.Target,target));
        }
        [UnityTest,Category("H291Integration")]
        public IEnumerator CoordinatorDisableAndReenableKeepExactlyOneRealSubscription()
        {
            yield return Load(Ready());yield return PresentationReady();var coordinator=Presentation;
            for(int cycle=0;cycle<3;cycle++)
            {
                Assert.AreEqual(1,TargetListeners(d,typeof(OperationDirector),"PresentationSlot",coordinator));
                Assert.AreEqual(1,TargetListeners(d,typeof(OperationDirector),"CampaignCueCommitted",coordinator.Signals));
                var signals=coordinator.Signals;coordinator.enabled=false;
                Assert.AreEqual(0,TargetListeners(d,typeof(OperationDirector),"PresentationSlot",coordinator));
                Assert.AreEqual(0,TargetListeners(d,typeof(OperationDirector),"CampaignCueCommitted",signals));
                coordinator.enabled=true;yield return PresentationReady();Assert.AreEqual(0,coordinator.Signals.CommittedCount);
            }
        }

    }
}
