using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NoSpark.Core;
using NoSpark.H17Gameplay;
using NoSpark.H18Gameplay;
using NoSpark.H18Signals;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
namespace NoSpark.H19Gameplay.Tests
{
    public sealed class H19CampaignTests
    {
        H19DemoFixtures data;float originalScale,originalTime;bool originalFlashes;
        StageASession S=>Object.FindAnyObjectByType<StageASession>();
        OperationDirector D=>S.GetComponent<OperationDirector>();
        TramaRefuge R=>S.GetComponent<TramaRefuge>();
        AlphaApplication A=>Object.FindAnyObjectByType<AlphaApplication>();
        [UnitySetUp] public IEnumerator SetUp()
        {
            originalScale=ReadableUI.TextScale;originalFlashes=ReadableUI.ReduceFlashes;originalTime=Time.timeScale;Time.timeScale=1;
            data=new H19DemoFixtures();data.Store.Write(H19DemoFixtures.Profile());yield break;
        }
        [UnityTearDown] public IEnumerator TearDown()
        {
            // Keep the override alive until all Directors have been destroyed.
            var empty=SceneManager.CreateScene("H19 cleanup "+Guid.NewGuid().ToString("N"));SceneManager.SetActiveScene(empty);
            foreach(string path in new[]{AlphaState.StartScene,AlphaState.CampaignScene})
            {var scene=SceneManager.GetSceneByPath(path);if(scene.IsValid() && scene.isLoaded)yield return Async(SceneManager.UnloadSceneAsync(scene));}
            data?.Dispose();data=null;ReadableUI.TextScale=originalScale;ReadableUI.ReduceFlashes=originalFlashes;Time.timeScale=originalTime;
        }
        static IEnumerator Until(Func<bool> condition,string reason,float timeout=30)
        {
            float end=Time.realtimeSinceStartup+timeout;
            while(!condition()){if(Time.realtimeSinceStartup>end)Assert.Fail("Timeout: "+reason);yield return null;}
        }
        static IEnumerator Async(AsyncOperation operation)
        {Assert.IsNotNull(operation);yield return Until(()=>operation.isDone,"scene async");}
        static IEnumerator Load(string path)
        {
#if UNITY_EDITOR
            yield return Async(EditorSceneManager.LoadSceneAsyncInPlayMode(path,new LoadSceneParameters(LoadSceneMode.Single)));
#else
            yield return Async(SceneManager.LoadSceneAsync(path,LoadSceneMode.Single));
#endif
        }
        IEnumerator Campaign(OperationSave save=null)
        {
            var previous=S;
            if(previous){previous.enabled=false;var oldDirector=previous.GetComponent<OperationDirector>();if(oldDirector)oldDirector.enabled=false;}
            if(save!=null)data.Store.Write(save);
            yield return Load(AlphaState.CampaignScene);
            yield return Until(()=>S && S.Player && S.Input!=null && S.journey && D && R && R.Active && A && A.Ready,"campaign initialized");
        }
        IEnumerator StartCombat()
        {
            if(D.State.OfferPending)Assert.IsTrue(D.State.ResolveOffer(false));
            if(D.State.Route(0)<0)Assert.IsTrue(D.State.ChooseRoute(0,0));
            Assert.IsTrue(D.Continue(),D.Message);S.ConfirmAndStart();yield return Until(()=>S.InCombat,"combat start");
        }
        static void At(StageASession session,Vector2 position)
        {session.Player.GetComponent<Rigidbody2D>().position=position;Physics2D.SyncTransforms();}
        IEnumerator FinishRoom()
        {
            if(S.Objective!=null && S.Objective.Kind!=EncounterKind.Combat)
            {
                for(int i=0;i<3;i++){At(S,S.ObjectiveDefinition.interactions[i]);Assert.IsTrue(S.TryInteractObjective());}
                At(S,RoomLayout.Exit);S.TryAdvanceAtExit();
            }
            else foreach(var enemy in S.Enemies.ToArray())if(enemy.Alive)enemy.Damage(99999);
            yield return Until(()=>S.Phase==TrialPhase.Cleared,"room resolved");
        }
        [UnityTest] public IEnumerator TitleLoadsCampaignThroughItsRealCommand()
        {
            yield return Load(AlphaState.StartScene);yield return Until(()=>A && A.MenuOpen,"title menu");
            Assert.IsTrue(A.EnterCampaign());yield return Until(()=>S && D && R && R.Active,"title -> campaign");
            Assert.IsTrue(D.InRefuge);Assert.AreEqual(AlphaState.CampaignScene,SceneManager.GetActiveScene().path);
        }
        [UnityTest] public IEnumerator CampaignReturnsToTitleThroughConfirmedExit()
        {
            yield return Campaign();Assert.IsTrue(A.ConfirmExit(false));
            yield return Until(()=>SceneManager.GetActiveScene().path==AlphaState.StartScene && A && A.MenuOpen,"campaign -> title");
            Assert.IsNull(S);Assert.IsNotNull(data.Store.Read(out _));
        }
        [UnityTest] public IEnumerator RepeatedSceneCyclesDoNotDuplicateCampaignComponents()
        {
            for(int i=0;i<3;i++)
            {
                yield return Campaign();
                Assert.AreEqual(1,Object.FindObjectsByType<AlphaApplication>(FindObjectsSortMode.None).Length);
                Assert.AreEqual(1,Object.FindObjectsByType<GardenOperation>(FindObjectsSortMode.None).Length);
                Assert.AreEqual(1,Object.FindObjectsByType<HeartOperation>(FindObjectsSortMode.None).Length);
                Assert.AreEqual(1,Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(x=>x.enabled));
                Assert.IsTrue(A.ConfirmExit(false));yield return Until(()=>!S && A && A.MenuOpen,"cycle title");
                Assert.IsNull(TramaRefuge.H18Header);Assert.IsNull(TramaRefuge.H18BlocksInput);
            }
        }
        [UnityTest] public IEnumerator SessionInitializesInputPlayerCameraAndJourney()
        {
            yield return Campaign();Assert.IsNotNull(S.Channels);Assert.AreEqual(2,S.Channels.Length);
            Assert.IsNotNull(S.GameCamera);Assert.IsTrue(S.GetComponent<HeartOperation>().Ready);Assert.IsNotNull(S.RoomRoot);
        }
        [UnityTest] public IEnumerator RealEncounterAdvancesAndPersistsOneReward()
        {
            yield return Campaign();Assert.IsTrue(R.RequestVivero(),D.Message);yield return StartCombat();
            yield return FinishRoom();Assert.IsTrue(D.State.OfferPending);int paid=D.State.Capture().paid.Length;
            Assert.IsTrue(D.State.ResolveOffer(false));Assert.IsTrue(D.State.ChooseRoute(1,0));Assert.IsTrue(D.Continue(),D.Message);
            At(S,RoomLayout.Exit);Assert.IsTrue(S.TryAdvanceAtExit());Assert.AreEqual(1,S.RoomIndex);
            Assert.AreEqual(0,data.Store.Read(out _).run.session.room);Assert.Greater(paid,0);
        }
        [UnityTest] public IEnumerator DeathAndRetryRetainPermanentProfile()
        {
            yield return Campaign(H19DemoFixtures.Profile(1));Assert.IsTrue(R.RequestVivero());yield return StartCombat();
            S.Player.Hit(new HitInfo(S.NextExecution(),Team.Enemy,HitSource.EnemyMelee,99999));
            yield return Until(()=>S.Phase==TrialPhase.Defeated,"death");Assert.IsTrue(D.ReturnToRefuge(),D.Message);
            yield return Until(()=>R.Active,"return after defeat");Assert.IsTrue(D.Save.profile.foundryRestored);Assert.IsNull(data.Store.Read(out _).run);
            Assert.IsTrue(R.RequestVivero(),D.Message);Assert.AreEqual(0,S.RoomIndex);
        }
        [UnityTest] public IEnumerator SafeEntrySurvivesSceneReloadWithSameRunId()
        {
            yield return Campaign();Assert.IsTrue(R.RequestVivero());string id=D.Save.run.id;
            Assert.IsTrue(D.ReturnToRefuge());yield return Campaign();Assert.IsTrue(R.RequestResume(),D.Message);
            Assert.AreEqual(id,D.Save.run.id);Assert.AreEqual(TrialPhase.Entry,S.Phase);
        }
        [UnityTest] public IEnumerator WorkshopRestoresWithoutResettingEconomy()
        {
            var save=H19DemoFixtures.HeartCheckpoint(3,TrialPhase.Workshop);yield return Campaign(save);
            Assert.IsTrue(R.RequestResume(),D.Message);Assert.AreEqual(TrialPhase.Workshop,S.Phase);
            string economy=JsonUtility.ToJson(D.State.Capture());Assert.IsTrue(D.ReturnToRefuge());yield return Campaign();
            Assert.IsTrue(R.RequestResume());Assert.AreEqual(3,S.RoomIndex);Assert.AreEqual(economy,JsonUtility.ToJson(D.State.Capture()));
        }
        [UnityTest] public IEnumerator CorruptPrimaryRecoversValidBackupInLiveDirector()
        {
            data.Store.Write(H19DemoFixtures.Profile(1));data.Store.Write(H19DemoFixtures.Profile(15));
            File.WriteAllText(data.Path,"{interrupted");yield return Campaign();
            Assert.IsTrue(D.CanUseCampaign);Assert.IsTrue(D.Save.profile.foundryRestored);Assert.IsFalse(D.Save.profile.viveroRestored);
            StringAssert.Contains("recuperado",D.Message.ToLowerInvariant());
        }
        [UnityTest] public IEnumerator FailedWriteKeepsMenuAndCheckpointAvailable()
        {
            yield return Campaign();Assert.IsTrue(R.RequestVivero());
            File.Delete(data.Path+".bak");File.WriteAllText(data.Path,"{interrupted");
            if(D.State.OfferPending)D.State.ResolveOffer(false);D.State.ChooseRoute(0,0);
            Assert.IsFalse(D.Continue());Assert.IsTrue(D.Overlay);Assert.IsFalse(D.InRefuge);StringAssert.Contains("guardar",D.Message);
            yield return null;
        }
        [UnityTest] public IEnumerator RemovingOptionalAudioDoesNotBlockProgression()
        {
            yield return Campaign();var type=Type.GetType("NoSpark.H18Audio.H18AudioPresenter, NoSpark.H18Audio");
            Assert.IsNotNull(type);var presenter=S.GetComponent(type) as MonoBehaviour;Assert.IsNotNull(presenter);presenter.enabled=false;
            Assert.IsTrue(R.RequestVivero());yield return StartCombat();Assert.IsTrue(S.InCombat);
        }
        [UnityTest] public IEnumerator LostGardenReferenceCanBeReinstalledIdempotently()
        {
            yield return Campaign();Object.Destroy(S.GetComponent<GardenOperation>());
            yield return Until(()=>!S.GetComponent<GardenOperation>(),"garden destroyed");
            GardenBootstrap.Install(S,(OperationJourney)S.journey,D);GardenBootstrap.Install(S,(OperationJourney)S.journey,D);
            Assert.AreEqual(1,S.GetComponents<GardenOperation>().Length);Assert.IsTrue(R.RequestVivero());yield return StartCombat();
        }
        [UnityTest] public IEnumerator ClosingAndImmediatelyReopeningMenuRetainsSimulationBlock()
        {
            yield return Campaign();A.Open();Assert.IsFalse(S.enabled);A.Close();A.Open();
            yield return Until(()=>Time.frameCount>0,"frame clock");yield return null;
            Assert.IsTrue(A.MenuOpen);Assert.IsFalse(S.enabled);
            A.Close();yield return Until(()=>S.enabled,"menu releases session");Assert.IsFalse(S.Paused);
        }
        [UnityTest] public IEnumerator VictoryAndBothEndingsUseTheRealWriter()
        {
            yield return Campaign(H19DemoFixtures.HeartCheckpoint(19,TrialPhase.Cleared));Assert.IsTrue(R.RequestResume());Assert.IsTrue(D.Continue());
            At(S,RoomLayout.Exit);Assert.IsTrue(S.GetComponent<HeartOperation>().Interact(S));Assert.IsTrue(D.ChooseEnding(EndingChoice.Circulation));
            Assert.AreEqual(EndingChoice.Circulation,data.Store.Read(out _).profile.ending);Assert.IsNull(data.Store.Read(out _).run);
            Assert.IsTrue(D.ChooseEnding(EndingChoice.Conservation));Assert.AreEqual(EndingChoice.Conservation,data.Store.Read(out _).profile.ending);
        }
        [UnityTest] public IEnumerator QuietudTransitionsClearOnlyHostileProjectiles()
        {
            yield return Campaign(H19DemoFixtures.HeartCheckpoint(18,TrialPhase.Cleared));Assert.IsTrue(R.RequestResume());Assert.IsTrue(D.Continue());
            At(S,RoomLayout.Exit);Assert.IsTrue(S.TryAdvanceAtExit());S.enabled=false;
            var actor=S.Enemies.Single(e=>e.Alive);var boss=actor.GetComponent<QuietudGuardian>();
            S.SpawnShot(actor.Position,Vector2.left,5,12,new HitInfo(S.NextExecution(),Team.Enemy,HitSource.EnemyProjectile,10));
            long id=S.NextExecution();S.SpawnShot(S.Player.Position,Vector2.right,5,12,new HitInfo(id,Team.Player,HitSource.Needle,8));
            actor.Damage(2001);boss.AdvancePhase(.01f);Assert.AreEqual(1,boss.CurrentPhase);
            Assert.AreEqual(id,Object.FindObjectsByType<ProjectileActor>(FindObjectsSortMode.None).Single(p=>p.Active).Execution);yield return null;
        }
        [UnityTest] public IEnumerator LiveHitboxesMatchAuthoritativeActorRadius()
        {
            yield return Campaign();Assert.IsTrue(R.RequestVivero());yield return StartCombat();
            var rows=H19CombatAudit.Capture(S);Assert.IsNotEmpty(rows);Assert.IsTrue(rows.All(x=>x.valid));
        }
        [UnityTest] public IEnumerator UnrecoverableSaveIsNeverReplacedWithFreshProfile()
        {
            File.Delete(data.Path+".bak");File.WriteAllText(data.Path,"{broken");yield return Campaign();
            Assert.IsFalse(D.CanUseCampaign);Assert.IsFalse(R.RequestVivero());Assert.AreEqual("{broken",File.ReadAllText(data.Path));
        }
        [UnityTest] public IEnumerator MissingPresentationUsesFallbackWithoutWritingProfile()
        {
            yield return Campaign();byte[] before=File.ReadAllBytes(data.Path);var art=new GardenArt(_=>null);
            foreach(var id in GardenArt.Ids)Assert.IsNull(art.Get(id));
            CollectionAssert.AreEqual(before,File.ReadAllBytes(data.Path));Assert.IsTrue(R.RequestVivero());yield return StartCombat();
        }
        [UnityTest] public IEnumerator DiagnosticsCaptureAndExportAreReadOnly()
        {
            yield return Campaign();byte[] before=File.ReadAllBytes(data.Path);var probe=S.gameObject.AddComponent<H19Diagnostics>();
            var sample=probe.Capture();Assert.AreEqual(AlphaState.CampaignScene,sample.scene);Assert.AreEqual(1,sample.listeners);
            string path=Path.Combine(data.Root,"performance.json");probe.Export(path);Assert.IsTrue(File.Exists(path));
            CollectionAssert.AreEqual(before,File.ReadAllBytes(data.Path));yield return null;
        }
        [UnityTest] public IEnumerator PreferencesSurviveTitleCampaignAndReload()
        {
            yield return Campaign();Assert.IsTrue(D.SaveAlphaPreferences(1.5f,true,.75f,.9f));Assert.IsTrue(A.ConfirmExit(false));
            yield return Until(()=>!S && A && A.MenuOpen,"title preferences");Assert.AreEqual(1.5f,ReadableUI.TextScale);
            Assert.IsTrue(A.EnterCampaign());yield return Until(()=>S && D && R && R.Active,"reload preferences");
            Assert.AreEqual(1.5f,D.Save.textScale);Assert.IsTrue(D.Save.reduceFlashes);
        }
        [UnityTest] public IEnumerator TwentyRoomsReachQuietudWithoutChangingNormalPlayRules()
        {
            yield return Campaign(H19DemoFixtures.Profile(15));Assert.IsTrue(R.RequestHeart(),D.Message);int workshops=0;
            for(int room=0;room<20;room++)
            {
                if(S.Phase==TrialPhase.Workshop){workshops++;Assert.IsTrue(D.Continue(),D.Message);S.ConfirmAndStart();}
                if(!S.InCombat)
                {
                    if(D.State.OfferPending)Assert.IsTrue(D.State.ResolveOffer(false));
                    if(room<16 && room%8<7 && D.State.Route(room%8)<0)Assert.IsTrue(D.State.ChooseRoute(room%8,0));
                    Assert.IsTrue(D.Continue(),D.Message);S.ConfirmAndStart();
                }
                Assert.AreEqual(room,S.RoomIndex);Assert.IsTrue(S.InCombat);yield return FinishRoom();
                Assert.IsTrue(D.State.ResolveOffer(false));if(room==19)break;
                int next=(room+1)%8;if(room<16 && next<7 && D.State.Route(next)<0)Assert.IsTrue(D.State.ChooseRoute(next,0));
                Assert.IsTrue(D.Continue(),D.Message);At(S,RoomLayout.Exit);Assert.IsTrue(S.TryAdvanceAtExit());
            }
            Assert.AreEqual(2,workshops);Assert.IsTrue(D.Save.profile.quietudDefeated);Assert.IsTrue(D.Continue());
            At(S,RoomLayout.Exit);Assert.IsTrue(S.GetComponent<HeartOperation>().Interact(S));Assert.IsTrue(D.ChooseEnding(EndingChoice.Circulation));
        }
        [UnityTest] public IEnumerator SevenCanonicalActorsKeepApprovedHitboxesAndHealth()
        {
            yield return Campaign(H19DemoFixtures.HeartCheckpoint(0,TrialPhase.Entry));Assert.IsTrue(R.RequestResume());yield return StartCombat();S.enabled=false;
            foreach(var enemy in S.Enemies.ToArray())enemy.Damage(99999);
            foreach(var kind in new[]{EnemyKind.Podador,EnemyKind.Sembrador,EnemyKind.Corredor,EnemyKind.Nido,EnemyKind.Jardinero})
            {
                Assert.IsTrue(S.TrySpawnEnemy(kind,new Vector2(5,0)));var enemy=S.Enemies.Last();
                Assert.IsTrue(H19CombatAudit.Capture(S).All(x=>x.valid));if(kind==EnemyKind.Jardinero)Assert.AreEqual(3500,enemy.Health);enemy.Damage(99999);
            }
            S.enabled=true;yield return Campaign(H19DemoFixtures.HeartCheckpoint(14,TrialPhase.Cleared));Assert.IsTrue(R.RequestResume());
            Assert.IsTrue(D.Continue());At(S,RoomLayout.Exit);Assert.IsTrue(S.TryAdvanceAtExit());
            Assert.AreEqual(EnemyKind.Campana,S.Enemies.Single(e=>e.Alive).kind);Assert.IsTrue(H19CombatAudit.Capture(S).All(x=>x.valid));
            yield return Campaign(H19DemoFixtures.HeartCheckpoint(18,TrialPhase.Cleared));Assert.IsTrue(R.RequestResume());
            Assert.IsTrue(D.Continue());At(S,RoomLayout.Exit);Assert.IsTrue(S.TryAdvanceAtExit());
            Assert.AreEqual(6000,S.Enemies.Single(e=>e.Alive).Health);Assert.IsTrue(H19CombatAudit.Capture(S).All(x=>x.valid));
        }
        [UnityTest] public IEnumerator JardineroChargeDoesNotMoveAfterItsDurationExpires()
        {
            yield return Campaign(H19DemoFixtures.HeartCheckpoint(0,TrialPhase.Entry));Assert.IsTrue(R.RequestResume());yield return StartCombat();S.enabled=false;
            foreach(var enemy in S.Enemies.ToArray())enemy.Damage(99999);
            Assert.IsTrue(S.TrySpawnEnemy(EnemyKind.Jardinero,new Vector2(4,0)));var actor=S.Enemies.Last();var garden=actor.GetComponent<GardenEnemy>();
            Assert.IsNotNull(garden);actor.GetComponent<Rigidbody2D>().position=RoomLayout.Spawn;Physics2D.SyncTransforms();At(S,new Vector2(0,RoomLayout.Spawn.y));
            garden.Tick(1.5f,1);garden.Tick(.8f,1);garden.Tick(1,1);garden.Tick(.8f,1);garden.Tick(1,1);garden.Tick(.8f,1);
            // The slow diagnostic tick keeps this movement inside the known-clear spawn area.
            Vector2 before=actor.Position;garden.Tick(.72f,.01f);
            Assert.AreEqual(StageRules.U(260)*.62f*.01f,Vector2.Distance(before,actor.Position),.0001f);
            Vector2 stopped=actor.Position;garden.Tick(.1f,1);Assert.AreEqual(stopped,actor.Position);
            yield return null;
        }
        [UnityTest] public IEnumerator AudioReenableReusesItsExistingSources()
        {
            yield return Campaign();var type=Type.GetType("NoSpark.H18Audio.H18AudioPresenter, NoSpark.H18Audio");
            Assert.IsNotNull(type);var presenter=(MonoBehaviour)S.GetComponent(type);Assert.IsNotNull(presenter);
            int count=S.GetComponents<AudioSource>().Length;
            for(int i=0;i<3;i++){presenter.enabled=false;presenter.enabled=true;}
            Assert.AreEqual(count,S.GetComponents<AudioSource>().Length);yield return null;
        }
    }
}
