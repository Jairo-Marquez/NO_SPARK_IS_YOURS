using System;
using System.Collections;
using System.IO;
using System.Linq;
using NoSpark.H17Gameplay.Editor;
using NoSpark.H14Gameplay;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.World;
using NoSpark.ViveroBeta;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace NoSpark.H17Gameplay.Tests
{
    public sealed class AlphaTests
    {
        [TearDown] public void ClearOverrides(){AlphaApplication.StoreOverride=null;AlphaApplication.QuitOverride=null;}
        [Test] public void DistributionStartsAtTitleAndKeepsCampaignSecond()
        {
            AlphaBuild.Validate();
            Assert.AreEqual("fa7e767671025e1d9f0ee9ea684479ff",AssetDatabase.AssetPathToGUID(AlphaState.CampaignScene));
            Assert.AreEqual(2,EditorBuildSettings.scenes.Length);
        }
        [TestCase(false,false,false,false)]
        [TestCase(true,false,false,false)]
        [TestCase(true,true,false,false)]
        [TestCase(true,false,true,false)]
        [TestCase(false,true,true,false)]
        [TestCase(true,true,true,true)]
        public void AlphaLimitRequiresEveryConfirmedService(bool f,bool e,bool a,bool complete)
        {
            var p=new CampaignProfile{foundryRestored=f,reservoirRestored=e,archiveRestored=a};
            string before=JsonUtility.ToJson(p);
            Assert.AreEqual(complete,AlphaState.ContentComplete(p));
            Assert.AreEqual(before,JsonUtility.ToJson(p));
            Assert.AreEqual(SectorState.PendingRestoration,WorldFacts.Sector(p,0,true,true));
            Assert.AreEqual(SectorState.Blocked,WorldFacts.Sector(p,4,true,true));
        }
        [Test] public void FirstTitleReadNeverCreatesAFile()
        {
            using(var t=new Temp())
            {
                var save=new AlphaTitleSave(t.Store);
                Assert.IsTrue(save.Ready);Assert.IsTrue(save.Fresh);
                Assert.IsFalse(File.Exists(t.Path));
                Assert.IsFalse(save.Save.profile.foundryRestored);
            }
        }
        [Test] public void ValidPreferencesRoundTripWithoutChangingProgress()
        {
            using(var t=new Temp())
            {
                var original=new OperationSave{profile=new CampaignProfile{foundryRestored=true,reservoirRestored=true,worldSeen=new[]{"world.record.kiln"}}};
                t.Store.Write(original);string profile=JsonUtility.ToJson(original.profile);
                var title=new AlphaTitleSave(t.Store);
                Assert.IsTrue(title.Preferences(1.5f,true,.5f,.8f));
                var reloaded=t.Store.Read(out _);
                Assert.AreEqual(profile,JsonUtility.ToJson(reloaded.profile));
                Assert.AreEqual(1.5f,reloaded.textScale);Assert.AreEqual(.5f,reloaded.damageHelp);
                Assert.IsFalse(reloaded.profile.archiveRestored);
                Assert.IsFalse(new AlphaTitleSave(t.Store).Fresh);
            }
        }
        [Test] public void SuspendedAttemptSurvivesTitleReloadAndPreferences()
        {
            using(var t=new Temp())
            {
                var save=new OperationSave{run=new RunSave{id="h17-pending",economy=new BetaState{ExtendedCatalog=true}.Capture(),
                    session=new SessionCheckpoint{room=0,phase=(int)TrialPhase.Entry,maximum=100,integrity=94,
                        channels=new[]{new ChannelCheckpoint{effect=1,capacity=50,regen=8,charge=50},
                            new ChannelCheckpoint{trigger=1,shape=1,effect=2,capacity=50,regen=8,charge=50}}}}};
                t.Store.Write(save);string run=JsonUtility.ToJson(save.run);
                var title=new AlphaTitleSave(t.Store);Assert.IsFalse(title.Fresh);
                Assert.AreEqual(run,JsonUtility.ToJson(title.Save.run));
                Assert.IsTrue(title.Preferences(1.25f,true,.75f,.9f));title.Reload();
                Assert.AreEqual(run,JsonUtility.ToJson(title.Save.run));
                Assert.IsFalse(title.Save.profile.foundryRestored);
            }
        }
        [Test] public void CorruptPrimaryUsesValidBackupAndUnrecoverableDataIsPreserved()
        {
            using(var t=new Temp())
            {
                t.Store.Write(new OperationSave{profile=new CampaignProfile{foundryRestored=true}});
                var valid=File.ReadAllBytes(t.Path);File.WriteAllBytes(t.Path+".bak",valid);
                File.WriteAllText(t.Path,"{corrupt");
                var title=new AlphaTitleSave(t.Store);
                Assert.IsTrue(title.Ready);Assert.IsTrue(title.Save.profile.foundryRestored);
                CollectionAssert.AreEqual(valid,File.ReadAllBytes(t.Path+".bak"));
                Assert.AreEqual("{corrupt",File.ReadAllText(t.Path));
                File.WriteAllText(t.Path+".bak","{also corrupt");title.Reload();
                Assert.IsFalse(title.Ready);Assert.IsFalse(title.Fresh);
                Assert.IsFalse(title.Preferences(1,true,1,1));
                Assert.AreEqual("{corrupt",File.ReadAllText(t.Path));
            }
        }
        [Test] public void PreferenceFailureRollsBackAndDoesNotReplaceCorruptCopies()
        {
            using(var t=new Temp())
            {
                t.Store.Write(new OperationSave());var title=new AlphaTitleSave(t.Store);
                string before=JsonUtility.ToJson(title.Save);
                File.WriteAllText(t.Path,"{corrupt");File.Delete(t.Path+".bak");
                Assert.IsFalse(title.Preferences(1.5f,false,.25f,.8f));
                Assert.AreEqual(before,JsonUtility.ToJson(title.Save));
                Assert.AreEqual("{corrupt",File.ReadAllText(t.Path));
            }
        }
        [TestCase(0.5f,1f,1f)]
        [TestCase(1f,0f,1f)]
        [TestCase(1f,1f,2f)]
        public void UnsupportedPreferencesCannotWrite(float scale,float damage,float tempo)
        {
            using(var t=new Temp())
            {
                var title=new AlphaTitleSave(t.Store);
                Assert.IsFalse(title.Preferences(scale,true,damage,tempo));
                Assert.IsFalse(File.Exists(t.Path));
            }
        }
        [TestCase(false)] [TestCase(true)]
        public void EveryOptionalSpriteCanBeMissingOrFail(bool fail)
        {
            int count=0;var art=new AlphaArt(path=>{count++;if(fail)throw new UnityException("missing");return null;});
            foreach(var id in AlphaArt.Ids){Assert.IsNull(art.Get(id));Assert.IsNull(art.Get(id));}
            Assert.AreEqual(17,count);Assert.IsNull(art.Get("unknown"));Assert.AreEqual(17,count);
        }
        [UnityTest] public IEnumerator TitleLoadsInIsolationThenCampaignHasOneDirectorAndMenuOwnsPause()
        {
            yield return new EnterPlayMode();
            using(var t=new Temp())
            {
                AlphaApplication.StoreOverride=()=>t.Store;
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(AlphaState.StartScene,new LoadSceneParameters(LoadSceneMode.Single));
                yield return null;yield return null;
                Assert.AreEqual(1,Object.FindObjectsByType<AlphaApplication>(FindObjectsSortMode.None).Length);
                Assert.IsTrue(Object.FindAnyObjectByType<AlphaApplication>().MenuOpen);
                Assert.IsNull(Object.FindAnyObjectByType<OperationDirector>());
                Assert.IsFalse(File.Exists(t.Path));
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(AlphaState.CampaignScene,new LoadSceneParameters(LoadSceneMode.Single));
                yield return null;yield return null;yield return null;
                var director=Object.FindAnyObjectByType<OperationDirector>();Assert.IsNotNull(director);
                Assert.AreEqual(1,Object.FindObjectsByType<OperationDirector>(FindObjectsSortMode.None).Length);
                t.Store.Write(new OperationSave{profile=new CampaignProfile{worldSeen=new[]{"world.intro.skip"}}});
                Assert.IsTrue(director.UseStore(t.Store));
                var app=Object.FindAnyObjectByType<AlphaApplication>();Assert.IsFalse(app.MenuOpen);
                var session=Object.FindAnyObjectByType<StageASession>();string before=JsonUtility.ToJson(director.Save);
                app.Open();Assert.IsTrue(app.MenuOpen);Assert.IsFalse(session.enabled);
                yield return null;
                app.Close();yield return null;yield return null;
                Assert.IsTrue(session.enabled);Assert.AreEqual(before,JsonUtility.ToJson(director.Save));
                AlphaApplication.StoreOverride=null;
            }
            yield return new ExitPlayMode();
        }
        sealed class Temp:IDisposable
        {
            readonly string root=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"h17-"+Guid.NewGuid().ToString("N"));
            public string Path=>System.IO.Path.Combine(root,"operation.json");
            public OperationSaveStore Store=>new OperationSaveStore(Path);
            public void Dispose(){if(Directory.Exists(root))Directory.Delete(root,true);}
        }
    }
}
