using System;
using System.Collections;
using System.IO;
using System.Linq;
using NoSpark.H17Gameplay;
using NoSpark.H18Gameplay;
using NoSpark.H18Audio;
using NoSpark.H19Audio;
using NoSpark.H19Gameplay;
using NoSpark.H19Presentation;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.ViveroBeta;
using NoSpark.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
namespace NoSpark.H20Gameplay.Tests
{
    public sealed class H20ExperienceTests
    {
        H19DemoFixtures data;bool reduced;float scale,time;
        StageASession S=>Object.FindAnyObjectByType<StageASession>();
        OperationDirector D=>S.GetComponent<OperationDirector>();
        TramaRefuge R=>S.GetComponent<TramaRefuge>();
        AlphaApplication A=>Object.FindAnyObjectByType<AlphaApplication>();
        H20SessionObserver O=>Object.FindAnyObjectByType<H20SessionObserver>();
        H20Feedback V=>Object.FindAnyObjectByType<H20Feedback>();
        [UnitySetUp] public IEnumerator SetUp()
        {reduced=ReadableUI.ReduceFlashes;scale=ReadableUI.TextScale;time=Time.timeScale;Time.timeScale=1;data=new H19DemoFixtures();data.Store.Write(H19DemoFixtures.Profile());yield break;}
        [UnityTearDown] public IEnumerator TearDown()
        {
            var empty=SceneManager.CreateScene("H20 cleanup "+Guid.NewGuid().ToString("N"));SceneManager.SetActiveScene(empty);
            foreach(string path in new[]{AlphaState.StartScene,AlphaState.CampaignScene})
            {var scene=SceneManager.GetSceneByPath(path);if(scene.IsValid() && scene.isLoaded)yield return Async(SceneManager.UnloadSceneAsync(scene));}
            data?.Dispose();ReadableUI.ReduceFlashes=reduced;ReadableUI.TextScale=scale;Time.timeScale=time;
        }
        static IEnumerator Wait(Func<bool> done,string reason,float seconds=30)
        {float end=Time.realtimeSinceStartup+seconds;while(!done()){if(Time.realtimeSinceStartup>end)Assert.Fail("Timeout: "+reason);yield return null;}}
        static IEnumerator Async(AsyncOperation operation){Assert.IsNotNull(operation);yield return Wait(()=>operation.isDone,"async scene");}
        static IEnumerator Load(string path)
        {
#if UNITY_EDITOR
            yield return Async(EditorSceneManager.LoadSceneAsyncInPlayMode(path,new LoadSceneParameters(LoadSceneMode.Single)));
#else
            yield return Async(SceneManager.LoadSceneAsync(path,LoadSceneMode.Single));
#endif
        }
        IEnumerator Campaign(OperationSave model=null)
        {
            if(S){S.enabled=false;D.enabled=false;}
            if(model!=null)data.Store.Write(model);yield return Load(AlphaState.CampaignScene);
            yield return Wait(()=>S && S.Player && D && R && R.Active && A && A.Ready && O && O.Session==S && V,"campaign + H20");
        }
        static void At(StageASession session,Vector2 point){session.Player.GetComponent<Rigidbody2D>().position=point;Physics2D.SyncTransforms();}
        static OperationSave DepotCheckpoint()
        {
            var model=H19DemoFixtures.Profile(1);var state=new BetaState{ExtendedCatalog=true,FoundryUnlocked=true};state.ResolveOffer(false);
            for(int i=0;i<8;i++){state.PayAndOffer(i);state.ResolveOffer(false);}for(int i=0;i<7;i++)state.ChooseRoute(i,0);
            model.run=new RunSave{id="h20-depot-fixture",operation=CampaignOperation.Vivero,economy=state.Capture(),session=new SessionCheckpoint{room=15,phase=(int)TrialPhase.Cleared,maximum=100,integrity=100,channels=new[]{new ChannelCheckpoint{effect=1,capacity=50,regen=8,charge=50},new ChannelCheckpoint{trigger=1,shape=1,effect=2,capacity=50,regen=8,charge=50}}}};
            Assert.IsTrue(model.Validate(),"Canonical Vivero fixture validation");return model;
        }
        [UnityTest] public IEnumerator TitleUsesRealCampaignCommandAndObserverChangesScene()
        {
            yield return Load(AlphaState.StartScene);yield return Wait(()=>A && A.Ready && O && O.Application==A,"title observer");
            Assert.IsNull(O.Session);Assert.IsTrue(A.EnterCampaign());yield return Wait(()=>S && R && R.Active && O && O.Session==S,"campaign transition");
            Assert.AreEqual(AlphaState.CampaignScene,O.gameObject.scene.path);
        }
        [UnityTest] public IEnumerator ReinstallationDoesNotDuplicateViewOrAudioContext()
        {
            yield return Campaign();for(int i=0;i<4;i++)H20Bootstrap.Install(SceneManager.GetActiveScene());
            Assert.AreEqual(1,Object.FindObjectsByType<H20SceneDriver>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(1,Object.FindObjectsByType<H20SessionObserver>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(1,Object.FindObjectsByType<H20Feedback>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(1,Object.FindObjectsByType<H19AudioContext>(FindObjectsSortMode.None).Length);
        }
        [UnityTest] public IEnumerator OnlyLiveDirectorModelWritesShowACommitAndLoadingDoesNotReplay()
        {
            yield return Campaign();Assert.AreEqual(SaveFeedback.None,O.State.Save);
            data.Store.Write(H19DemoFixtures.Profile(15));yield return null;Assert.AreEqual(0,O.ObservedWrites);Assert.IsFalse(O.State.Service);
            Assert.IsTrue(D.SaveWorldPreferences(1.25f,true));yield return Wait(()=>O.State.Save==SaveFeedback.Success,"actual preferences commit");
            Assert.AreEqual(1,O.ObservedWrites);Assert.AreEqual(1.25f,data.Store.Read(out _).textScale);
            yield return Campaign();Assert.AreEqual(SaveFeedback.None,O.State.Save);Assert.AreEqual(0,O.ObservedWrites);
        }
        [UnityTest] public IEnumerator FailedWriteShowsErrorAfterRollbackWithoutInventingSuccess()
        {
            yield return Campaign();File.Delete(data.Path+".bak");File.WriteAllText(data.Path,"{interrupted");float previous=D.Save.textScale;
            Assert.IsFalse(D.SaveWorldPreferences(1.5f,true));yield return Wait(()=>O.State.Save==SaveFeedback.Error,"actual failed write");
            Assert.AreEqual(previous,D.Save.textScale);Assert.AreEqual("{interrupted",File.ReadAllText(data.Path));Assert.IsFalse(O.State.Service);
        }
        [UnityTest] public IEnumerator DisableAndEnableDoNotReplayWritesOrSubscribeTwice()
        {
            yield return Campaign();var observer=O;observer.enabled=false;
            Assert.IsTrue(D.SaveWorldPreferences(1.25f,true));Assert.AreEqual(0,observer.ObservedWrites);
            observer.enabled=true;yield return null;Assert.AreEqual(SaveFeedback.None,observer.State.Save);
            Assert.IsTrue(D.SaveWorldPreferences(1.5f,true));yield return Wait(()=>observer.ObservedWrites==1,"single subscription");
        }
        [UnityTest] public IEnumerator ContinueBadgeFollowsRealSuspendedRunAndDisappearsOnResume()
        {
            yield return Campaign(H19DemoFixtures.HeartCheckpoint(16,TrialPhase.Entry));yield return Wait(()=>O.State.Continue,"resume badge");
            Assert.IsTrue(R.RequestResume(),D.Message);yield return Wait(()=>!O.State.Continue,"active run");Assert.AreEqual(16,S.RoomIndex);
        }
        [UnityTest] public IEnumerator WorkshopBadgeRequiresCanonicalWorkshopPhase()
        {
            yield return Campaign(H19DemoFixtures.HeartCheckpoint(3,TrialPhase.Workshop));Assert.IsFalse(O.State.Workshop);
            Assert.IsTrue(R.RequestResume());yield return Wait(()=>O.State.Workshop,"workshop state");Assert.AreEqual(TrialPhase.Workshop,S.Phase);
        }
        [UnityTest] public IEnumerator MissionLockReadsTheFourCommittedServicesWithoutNewUnlockRules()
        {
            yield return Campaign();yield return Wait(()=>O.State.Locked,"locked Heart");Assert.IsFalse(D.HeartAvailable);
            yield return Campaign(H19DemoFixtures.Profile(15));yield return Wait(()=>!O.State.Locked,"four services permit Heart");Assert.IsTrue(D.HeartAvailable);
        }
        [UnityTest] public IEnumerator DepotAndServiceStaySeparateUntilActualReturnCommit()
        {
            yield return Campaign(DepotCheckpoint());Assert.IsFalse(O.State.Depot);Assert.IsTrue(R.RequestResume());Assert.IsTrue(D.Continue());
            yield return Wait(()=>O.State.Depot,"real cleared depot room");Assert.IsFalse(O.State.Service);
            At(S,GardenOperation.Depot);Assert.IsTrue(D.ReleaseViveroDepot(),D.Message);Assert.IsFalse(D.Save.profile.viveroRestored);
            At(S,RoomLayout.Exit);Assert.IsTrue(D.CompleteVivero(),D.Message);yield return Wait(()=>O.State.Service && !O.State.Depot,"return committed");
            Assert.IsTrue(data.Store.Read(out _).profile.viveroRestored);
        }
        [UnityTest] public IEnumerator MissingOptionalSpritesCannotBlockOperationOrWriteProfile()
        {
            yield return Campaign();V.Loader=_=>null;byte[] before=File.ReadAllBytes(data.Path);
            foreach(var id in H20HookCatalog.Ids)Assert.IsNull(V.Sprite(id));CollectionAssert.AreEqual(before,File.ReadAllBytes(data.Path));
            Assert.IsTrue(R.RequestVivero(),D.Message);
        }
        [UnityTest] public IEnumerator StaticWorldMarksHaveNoPhysicsOrAnimationComponents()
        {
            yield return Campaign(H19DemoFixtures.Profile(15));yield return Wait(()=>Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(t=>t.name=="service_glow"),"service mark");
            var root=Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Single(t=>t.name=="H20 · marcadores estáticos sin física");
            Assert.IsNull(root.parent);Assert.IsEmpty(root.GetComponentsInChildren<Collider2D>());Assert.IsEmpty(root.GetComponentsInChildren<Rigidbody2D>());Assert.IsEmpty(root.GetComponentsInChildren<H19Motion>());
        }
        [UnityTest] public IEnumerator AlertIdsFollowExistingCoreAndGardenTelegraphs()
        {
            yield return Campaign(H19DemoFixtures.HeartCheckpoint(0,TrialPhase.Entry));Assert.IsTrue(R.RequestResume());
            if(D.State.OfferPending)D.State.ResolveOffer(false);if(D.State.Route(0)<0)D.State.ChooseRoute(0,0);Assert.IsTrue(D.Continue());S.ConfirmAndStart();Assert.IsTrue(S.InCombat);S.enabled=false;
            foreach(var enemy in S.Enemies.ToArray())enemy.Damage(99999);
            At(S,new Vector2(-6.8f,-2.65f));
            foreach(var kind in new[]{EnemyKind.Podador,EnemyKind.Corredor,EnemyKind.Sembrador})
            {
                Assert.IsTrue(S.TrySpawnEnemy(kind,new Vector2(5,0)));var actor=S.Enemies.Last();Assert.IsNull(H20Snapshot.ActorWarning(actor));
                actor.GetComponent<Rigidbody2D>().position=RoomLayout.Spawn;Physics2D.SyncTransforms();
                if(kind==EnemyKind.Sembrador)actor.GetComponent<GardenEnemy>().Tick(1.5f,1);else actor.Tick(10);
                Assert.AreEqual(kind==EnemyKind.Podador?"podador_alert":kind==EnemyKind.Corredor?"corredor_alert":"sembrador_alert",H20Snapshot.ActorWarning(actor));
                if(kind==EnemyKind.Sembrador)actor.GetComponent<GardenEnemy>().Tick(.8f,1);else actor.Tick(1);
                Assert.IsNull(H20Snapshot.ActorWarning(actor));actor.Damage(99999);
            }
            yield return null;
        }
        [UnityTest] public IEnumerator UnavailableNidoAndBroteWarningsAreNotSynthesized()
        {
            yield return Campaign(H19DemoFixtures.HeartCheckpoint(0,TrialPhase.Entry));Assert.IsTrue(R.RequestResume());
            if(D.State.OfferPending)D.State.ResolveOffer(false);D.State.ChooseRoute(0,0);Assert.IsTrue(D.Continue());S.ConfirmAndStart();S.enabled=false;
            foreach(var enemy in S.Enemies.ToArray())enemy.Damage(99999);
            Assert.IsTrue(S.TrySpawnEnemy(EnemyKind.Nido,new Vector2(5,0)));var nest=S.Enemies.Last();nest.GetComponent<GardenEnemy>().Tick(1.5f,1);
            Assert.IsNull(H20Snapshot.ActorWarning(nest));Assert.IsNotEmpty(H20HookCatalog.UnavailableReason("nido_alert"));Assert.IsNotEmpty(H20HookCatalog.UnavailableReason("brote_alert"));yield return null;
        }
        [UnityTest] public IEnumerator ReducedFlashesKeepsStaticServiceVisibleWithoutPulsing()
        {
            yield return Campaign(H19DemoFixtures.Profile(15));Assert.IsTrue(D.SaveWorldPreferences(1,true));
            yield return Wait(()=>O.State.ReduceFlashes && Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(t=>t.name=="service_glow"),"reduced static service");
            var glow=Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Single(t=>t.name=="service_glow");Vector3 position=glow.position,scaleBefore=glow.localScale;
            yield return null;Assert.AreEqual(position,glow.position);Assert.AreEqual(scaleBefore,glow.localScale);Assert.IsNull(glow.GetComponent<H19Motion>());
        }
        [UnityTest] public IEnumerator MutedAudioDoesNotSpawnASecondPresenterOrBlockCampaign()
        {
            yield return Campaign();var context=Object.FindAnyObjectByType<H19AudioContext>();Assert.IsNotNull(context);context.SetMuted(true);
            var presenter=S.GetComponent<H18AudioPresenter>();yield return Wait(()=>presenter.IsMuted,"canonical presenter mute");
            Assert.AreEqual(1,Object.FindObjectsByType<H19AudioContext>(FindObjectsSortMode.None).Length);Assert.AreEqual(1,Object.FindObjectsByType<H18AudioPresenter>(FindObjectsSortMode.None).Length);
            Assert.IsTrue(R.RequestVivero(),D.Message);
        }
        [UnityTest] public IEnumerator BothEndingsCommitThroughDirectorAndRemainAvailableAfterReload()
        {
            yield return Campaign(H19DemoFixtures.HeartCheckpoint(19,TrialPhase.Cleared));Assert.IsTrue(R.RequestResume());Assert.IsTrue(D.Continue());At(S,RoomLayout.Exit);
            Assert.IsTrue(S.GetComponent<HeartOperation>().Interact(S));Assert.IsTrue(D.ChooseEnding(EndingChoice.Circulation));yield return Wait(()=>O.State.Save==SaveFeedback.Success,"circulation save");
            Assert.IsTrue(D.ChooseEnding(EndingChoice.Conservation));Assert.AreEqual(EndingChoice.Conservation,data.Store.Read(out _).profile.ending);
            yield return Campaign();Assert.AreEqual(EndingChoice.Conservation,D.Save.profile.ending);Assert.AreEqual(SaveFeedback.None,O.State.Save);Assert.IsTrue(D.Save.profile.HeartReady);
        }
        [UnityTest] public IEnumerator DestroyedObserverIsReboundWithoutDuplicatingConsumers()
        {
            yield return Campaign();var previous=O;Object.Destroy(previous);yield return Wait(()=>O && !object.ReferenceEquals(O,previous) && O.Session==S,"observer rebind");
            Assert.AreEqual(1,Object.FindObjectsByType<H20Feedback>(FindObjectsSortMode.None).Length);Assert.AreEqual(0,O.ObservedWrites);Assert.IsTrue(D.SaveWorldPreferences(1.25f,true));yield return Wait(()=>O.ObservedWrites==1,"rebound result");
        }
        [UnityTest,Category("H20Render")] public IEnumerator NativeTitleFocusDecoratesTheActuallyFocusedControl()
        {
            string focused=null;
            Action<Rect,bool,int,string> observe=(rect,enabled,ordinal,control)=>
            {if(ordinal==1 && enabled && rect.width>0 && control=="alpha-1")focused=control;};
            ReadableUI.ButtonObserved+=observe;
            try
            {
                yield return Load(AlphaState.StartScene);yield return Wait(()=>A && A.Ready && O && V,"title bound");int start=Time.frameCount;
                yield return Wait(()=>V.FocusFrame>=start && focused=="alpha-1","native alpha focus; requires Game View repaint");Assert.IsTrue(A.MenuOpen);
            }
            finally{ReadableUI.ButtonObserved-=observe;}
        }
        [UnityTest,Category("H20Render")] public IEnumerator CorruptTitleProfileKeepsItsRealEntryButtonDisabled()
        {
            bool entryDisabled=false;
            Action<Rect,bool,int,string> observe=(rect,enabled,ordinal,control)=>
            {if(ordinal==1 && rect.width>0 && !enabled)entryDisabled=true;};
            ReadableUI.ButtonObserved+=observe;
            try
            {
                File.Delete(data.Path+".bak");File.WriteAllText(data.Path,"{interrupted");yield return Load(AlphaState.StartScene);yield return Wait(()=>A && A.Ready && O && V,"corrupt title bound");int start=Time.frameCount;
                yield return Wait(()=>V.DisabledFrame>=start && entryDisabled,"native disabled entry; requires Game View repaint");Assert.IsFalse(A.EnterCampaign());Assert.AreEqual("{interrupted",File.ReadAllText(data.Path));
            }
            finally{ReadableUI.ButtonObserved-=observe;}
        }
    }
}
