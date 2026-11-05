using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.World;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace NoSpark.H08Expedition.Tests
{
    // Fixtures stay in the LAPTOP test assembly, never in the CELULAR namespace or folder.
    public sealed class H08FlowTests
    {
        sealed class FixtureContent:IH08ContentSource
        {
            public int builds;public bool restored,failRead;
            public H08Catalog Read(){if(failRead)throw new InvalidOperationException("Fixture de contrato ausente o inválido.");return H08ContractTests.Valid();}
            public GameObject Build(Transform parent,bool foundryRestored)
            {builds++;restored=foundryRestored;var root=new GameObject("LAPTOP test fixture, not production content");root.transform.SetParent(parent,false);return root;}
        }
        const string ScenePath="Assets/NoSpark/H08Expedition/Scenes/NoSpark_H08_Expedicion.unity";
        [UnityTest] public IEnumerator ExistingKeyboardActionsMoveAndOpenAProximityInteraction()
        {
            yield return new EnterPlayMode();yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;
            var keyboard=InputSystem.AddDevice<Keyboard>();var s=Object.FindAnyObjectByType<StageASession>();var d=s.GetComponent<OperationDirector>();var travel=s.GetComponent<H08ExpeditionController>();
            string dir=Path.Combine(Path.GetTempPath(),"NoSpark-H08-input-"+Guid.NewGuid().ToString("N"));d.UseStore(new OperationSaveStore(Path.Combine(dir,"save.json")));travel.ContentOverride=new FixtureContent();Assert.IsTrue(travel.RequestNew());
            Vector2 start=s.Player.Position;InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.D));
            for(int f=0;f<20;f++)yield return new WaitForFixedUpdate();
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;Assert.Greater(s.Player.Position.x,start.x+.05f,"Uses StageInput and PlayerActor movement, not an additional controller.");
            s.Player.Teleport(travel.ContentRoot.transform.TransformPoint(H08ContractTests.Valid().hotspots[0].Position));Physics2D.SyncTransforms();InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));yield return null;yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());Assert.IsTrue(travel.AdvanceStory(),"E must have opened the nearby story panel.");
            InputSystem.RemoveDevice(keyboard);Object.Destroy(s.gameObject);yield return null;if(Directory.Exists(dir))Directory.Delete(dir,true);LogAssert.NoUnexpectedReceived();yield return new ExitPlayMode();
        }
        [UnityTest] public IEnumerator TraversalReturnsResumesAndDoesNotDuplicateEntryStoryOrPlayer()
        {
            yield return new EnterPlayMode();yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;
            var s=Object.FindAnyObjectByType<StageASession>();var d=s.GetComponent<OperationDirector>();var world=s.GetComponent<TramaRefuge>();var travel=s.GetComponent<H08ExpeditionController>();
            string dir=Path.Combine(Path.GetTempPath(),"NoSpark-H08-"+Guid.NewGuid().ToString("N"));d.UseStore(new OperationSaveStore(Path.Combine(dir,"save.json")));
            var fixture=new FixtureContent();travel.ContentOverride=fixture;string profile=d.Save.profile.id;
            Assert.IsTrue(world.RequestNewAttempt());Assert.IsTrue(travel.Active);Assert.IsFalse(world.Active);Assert.AreEqual(1,fixture.builds);Assert.IsFalse(world.RequestNewAttempt());Assert.IsFalse(travel.RequestNew());Assert.AreEqual(1,fixture.builds);
            string run=d.Save.run.id;Assert.IsTrue(d.Save.run.h08Exploration);Assert.AreEqual(1,Object.FindObjectsByType<StageASession>(FindObjectsSortMode.None).Length);Assert.AreEqual(1,Object.FindObjectsByType<PlayerActor>(FindObjectsSortMode.None).Length);
            Assert.IsFalse(travel.ContinueOperation(),"Exit must be physically reached.");
            var hotspot=fixture.Read().hotspots[0];s.Player.Teleport(travel.ContentRoot.transform.TransformPoint(hotspot.Position));Physics2D.SyncTransforms();
            int money=d.State.Money;Assert.IsTrue(travel.TryInteract());Assert.IsTrue(travel.AdvanceStory());int reads=d.Save.profile.worldSeen.Length;
            Assert.IsTrue(travel.TryInteract());Assert.IsTrue(travel.AdvanceStory());Assert.AreEqual(reads,d.Save.profile.worldSeen.Length);Assert.AreEqual(money,d.State.Money);Assert.IsFalse(d.Save.profile.foundryRestored);
            Assert.IsTrue(travel.ReturnToRefuge());yield return null;Assert.IsTrue(world.Active);Assert.AreEqual(run,d.Save.run.id);
            Assert.IsTrue(d.UseStore(new OperationSaveStore(Path.Combine(dir,"save.json"))),"Reload the actual file, not only the in-memory snapshot.");
            Assert.IsTrue(world.RequestResume());Assert.AreEqual(2,fixture.builds);Assert.IsTrue(travel.Active);Assert.AreEqual(run,d.Save.run.id);Assert.AreEqual(profile,d.Save.profile.id);Assert.IsTrue(WorldFacts.Seen(d.Save.profile,H08Story.SeenId(hotspot.id)));
            s.Player.Teleport(travel.ContentRoot.transform.TransformPoint(H08Navigation.Exit));Assert.IsTrue(travel.ContinueOperation());Assert.IsFalse(travel.Active);Assert.IsFalse(d.Save.run.h08Exploration);Assert.AreEqual(run,d.Save.run.id);
            d.State.ResolveOffer(false);d.State.ChooseRoute(0,0);Assert.IsTrue(d.Continue());s.ConfirmAndStart();s.Defeat();yield return null;
            Assert.IsNull(d.Save.run);Assert.IsTrue(d.ReturnToRefuge());yield return null;Assert.IsTrue(world.Active);Assert.AreEqual(profile,d.Save.profile.id);
            Object.Destroy(s.gameObject);yield return null;if(Directory.Exists(dir))Directory.Delete(dir,true);
            LogAssert.NoUnexpectedReceived();yield return new ExitPlayMode();
        }
        [UnityTest] public IEnumerator DistrictBoundaryReusesSameRunAndThenCompletesRealFoundryRestoration()
        {
            yield return new EnterPlayMode();yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;
            var s=Object.FindAnyObjectByType<StageASession>();var d=s.GetComponent<OperationDirector>();var travel=s.GetComponent<H08ExpeditionController>();
            string dir=Path.Combine(Path.GetTempPath(),"NoSpark-H08-campaign-"+Guid.NewGuid().ToString("N"));d.UseStore(new OperationSaveStore(Path.Combine(dir,"save.json")));var fixture=new FixtureContent();travel.ContentOverride=fixture;
            Assert.IsTrue(travel.RequestNew());string run=d.Save.run.id;s.Player.Teleport(H08Navigation.Exit);Assert.IsTrue(travel.ContinueOperation());d.State.ResolveOffer(false);d.State.ChooseRoute(0,0);Assert.IsTrue(d.Continue());s.ConfirmAndStart();
            for(int room=0;room<16;room++)
            {
                Assert.AreEqual(room,s.RoomIndex);
                if(s.Objective.Kind==NoSpark.Core.EncounterKind.Combat)
                {s.TogglePause();foreach(var enemy in s.Enemies.ToArray())enemy.Damage(10000);s.TogglePause();for(int f=0;f<120 && s.InCombat;f++)yield return null;}
                else
                {for(int i=0;i<3;i++){s.Player.Teleport(s.ObjectiveDefinition.interactions[i]);Physics2D.SyncTransforms();Assert.IsTrue(s.TryInteractObjective());}s.Player.Teleport(RoomLayout.Exit);s.TryAdvanceAtExit();}
                Assert.AreEqual(TrialPhase.Cleared,s.Phase);Assert.IsTrue(d.State.ResolveOffer(false));if(room%8<6)d.State.ChooseRoute(room%8+1,0);
                if(room==15)break;
                Assert.IsTrue(d.Continue());s.Player.Teleport(RoomLayout.Exit);Assert.IsTrue(s.TryAdvanceAtExit());
                if(room%8==3){Assert.IsTrue(d.Continue());s.ConfirmAndStart();}
                if(room==7)
                {
                    for(int f=0;f<10 && !travel.Active;f++)yield return null;
                    Assert.IsTrue(travel.Active);Assert.AreEqual(2,fixture.builds);Assert.AreEqual(run,d.Save.run.id);Assert.AreEqual(8,s.RoomIndex);Assert.IsFalse(s.Donation.Active);Assert.IsTrue(d.Save.run.h08Exploration);
                    s.Player.Teleport(travel.ContentRoot.transform.TransformPoint(H08Navigation.Exit));Assert.IsTrue(travel.ContinueOperation());d.State.ChooseRoute(0,0);Assert.IsTrue(d.Continue());s.ConfirmAndStart();
                }
            }
            Assert.AreEqual(200,d.State.Earned);for(int i=0;i<3;i++)Assert.IsTrue(d.OpenRestoration(i));Assert.IsTrue(d.CompleteOperation());yield return null;
            Assert.IsTrue(s.GetComponent<TramaRefuge>().Active);Assert.IsTrue(d.Save.profile.foundryRestored);Assert.IsNull(d.Save.run);
            Object.Destroy(s.gameObject);yield return null;if(Directory.Exists(dir))Directory.Delete(dir,true);LogAssert.NoUnexpectedReceived();yield return new ExitPlayMode();
        }
        [UnityTest] public IEnumerator FailedStartPreservesSuspendedAttemptInsteadOfReplacingItInMemory()
        {
            yield return new EnterPlayMode();yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;
            var s=Object.FindAnyObjectByType<StageASession>();var d=s.GetComponent<OperationDirector>();var travel=s.GetComponent<H08ExpeditionController>();
            string dir=Path.Combine(Path.GetTempPath(),"NoSpark-H08-IO-"+Guid.NewGuid().ToString("N")),path=Path.Combine(dir,"save.json");d.UseStore(new OperationSaveStore(path));travel.ContentOverride=new FixtureContent();Assert.IsTrue(travel.RequestNew());Assert.IsTrue(travel.ReturnToRefuge());yield return null;
            string id=d.Save.run.id;File.WriteAllText(path,"{\"schema\":99}");Assert.IsFalse(travel.RequestNew());Assert.IsTrue(d.InRefuge);Assert.AreEqual(id,d.Save.run.id);Assert.AreEqual("{\"schema\":99}",File.ReadAllText(path));
            travel.ContentOverride=new FixtureContent{failRead=true};Assert.IsFalse(travel.RequestNew());Assert.AreEqual(id,d.Save.run.id);Assert.IsTrue(d.InRefuge);Assert.IsNull(travel.ContentRoot);
            Object.Destroy(s.gameObject);yield return null;if(Directory.Exists(dir))Directory.Delete(dir,true);LogAssert.NoUnexpectedReceived();yield return new ExitPlayMode();
        }
        [UnityTest] public IEnumerator DefeatBeforeLateUpdateRetriesFailedWriteAndNeverReturnsWithAnActiveRun()
        {
            yield return new EnterPlayMode();yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;
            var s=Object.FindAnyObjectByType<StageASession>();var d=s.GetComponent<OperationDirector>();var travel=s.GetComponent<H08ExpeditionController>();
            string dir=Path.Combine(Path.GetTempPath(),"NoSpark-H08-defeat-"+Guid.NewGuid().ToString("N")),path=Path.Combine(dir,"save.json");d.UseStore(new OperationSaveStore(path));travel.ContentOverride=new FixtureContent();Assert.IsTrue(travel.RequestNew());s.Player.Teleport(H08Navigation.Exit);Assert.IsTrue(travel.ContinueOperation());d.State.ResolveOffer(false);d.State.ChooseRoute(0,0);Assert.IsTrue(d.Continue());s.ConfirmAndStart();
            byte[] checkpoint=File.ReadAllBytes(path);File.WriteAllText(path,"{\"schema\":99}");s.Defeat();Assert.IsFalse(d.ReturnToRefuge());Assert.IsFalse(d.InRefuge);Assert.IsNull(d.Save.run);Assert.AreEqual("{\"schema\":99}",File.ReadAllText(path));
            File.WriteAllBytes(path,checkpoint);Assert.IsTrue(d.ReturnToRefuge());Assert.IsNull(new OperationSaveStore(path).Read(out _).run);yield return null;Assert.IsTrue(s.GetComponent<TramaRefuge>().Active);
            Object.Destroy(s.gameObject);yield return null;if(Directory.Exists(dir))Directory.Delete(dir,true);LogAssert.NoUnexpectedReceived();yield return new ExitPlayMode();
        }
        [UnityTest] public IEnumerator LegacyCheckpointResumesInTheExistingOperationWithoutCallingCellBuilder()
        {
            yield return new EnterPlayMode();yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;
            var s=Object.FindAnyObjectByType<StageASession>();var d=s.GetComponent<OperationDirector>();var travel=s.GetComponent<H08ExpeditionController>();
            string dir=Path.Combine(Path.GetTempPath(),"NoSpark-H08-legacy-"+Guid.NewGuid().ToString("N")),path=Path.Combine(dir,"save.json");d.UseStore(new OperationSaveStore(path));
            Assert.IsTrue(d.TryStartOperation());Assert.IsFalse(d.Save.run.h08Exploration);Assert.IsTrue(d.ReturnToRefuge());yield return null;
            string id=d.Save.run.id;var fixture=new FixtureContent{failRead=true};travel.ContentOverride=fixture;Assert.IsTrue(s.GetComponent<TramaRefuge>().RequestResume());Assert.IsFalse(travel.Active);Assert.AreEqual(0,fixture.builds);Assert.AreEqual(id,d.Save.run.id);Assert.AreEqual(TrialPhase.Entry,s.Phase);
            Assert.IsTrue(d.ReturnToRefuge());yield return null;Object.Destroy(s.gameObject);yield return null;if(Directory.Exists(dir))Directory.Delete(dir,true);LogAssert.NoUnexpectedReceived();yield return new ExitPlayMode();
        }
        [UnityTest] public IEnumerator ExistingRestoredProfileIsPassedToContentWithoutPayingAgain()
        {
            yield return new EnterPlayMode();yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;
            var s=Object.FindAnyObjectByType<StageASession>();var d=s.GetComponent<OperationDirector>();var travel=s.GetComponent<H08ExpeditionController>();
            string dir=Path.Combine(Path.GetTempPath(),"NoSpark-H08-old-profile-"+Guid.NewGuid().ToString("N")),path=Path.Combine(dir,"save.json");
            var store=new OperationSaveStore(path);var old=new OperationSave();old.profile.foundryRestored=true;old.profile.firstRescue=true;old.profile.viveroResearch=true;store.Write(old);d.UseStore(store);
            var fixture=new FixtureContent();travel.ContentOverride=fixture;Assert.IsTrue(travel.RequestNew());Assert.IsTrue(fixture.restored);Assert.AreEqual(old.profile.id,d.Save.profile.id);Assert.AreEqual(0,d.State.Money);Assert.AreEqual(0,d.State.Earned);Assert.IsTrue(d.Save.profile.viveroResearch);Assert.IsTrue(d.Save.profile.foundryRestored);
            Assert.IsTrue(travel.ReturnToRefuge());yield return null;Assert.IsTrue(s.GetComponent<TramaRefuge>().Active);
            Object.Destroy(s.gameObject);yield return null;if(Directory.Exists(dir))Directory.Delete(dir,true);LogAssert.NoUnexpectedReceived();yield return new ExitPlayMode();
        }
        [UnityTest] public IEnumerator CellModuleContractAndPathAreCheckedWhenInstalled()
        {
            if(Type.GetType(H08ContentSource.TypeName,false)==null)Assert.Ignore("Integración CELULAR pendiente; no se sustituye por un builder de producción ficticio.");
            yield return new EnterPlayMode();yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;
            var s=Object.FindAnyObjectByType<StageASession>();var d=s.GetComponent<OperationDirector>();var travel=s.GetComponent<H08ExpeditionController>();string dir=Path.Combine(Path.GetTempPath(),"NoSpark-H08-cell-"+Guid.NewGuid().ToString("N"));d.UseStore(new OperationSaveStore(Path.Combine(dir,"save.json")));
            for(int i=0;i<2;i++)
            {
                var store=new OperationSaveStore(Path.Combine(dir,"save.json"));var profile=new OperationSave();profile.profile.foundryRestored=i==1;profile.profile.firstRescue=true;profile.profile.viveroClue=true;profile.profile.viveroResearch=true;store.Write(profile);Assert.IsTrue(d.UseStore(store));
                Assert.IsTrue(travel.RequestNew(),travel.Status);Assert.IsTrue(travel.Active);Assert.IsNotNull(travel.ContentRoot);Assert.IsTrue(travel.ReturnToRefuge());yield return null;
            }
            Object.Destroy(s.gameObject);yield return null;if(Directory.Exists(dir))Directory.Delete(dir,true);LogAssert.NoUnexpectedReceived();yield return new ExitPlayMode();
        }
    }
}
