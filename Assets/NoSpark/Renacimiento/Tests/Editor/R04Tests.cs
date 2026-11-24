using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Unity;
using NoSpark.Renacimiento.Persistence;
using Object=UnityEngine.Object;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class R04Tests : ReviewTestScope
    {
        [Test] public void NewExperienceNeverOverwritesPriorProgressAndReadReleasesWriter()
        {
            string first=ReviewProfiles.Create();using(var repo=new FixtureRepository(first)){var d=repo.Load();d.Equipment.Pulse=2;repo.Commit(d,d.Revision);}
            byte[] before=File.ReadAllBytes(Path.Combine(first,"r04-synthetic.json"));string second=ReviewProfiles.Create();Assert.AreNotEqual(first,second);CollectionAssert.AreEqual(before,File.ReadAllBytes(Path.Combine(first,"r04-synthetic.json")));
            Assert.IsTrue(ReviewProfiles.Select(first));using(var repo=new FixtureRepository(first))Assert.AreEqual(2,repo.Load().Equipment.Pulse);
        }
        [TestCase("D:/Unity/OperacionRenacimiento/R01/Fixtures/Review")][TestCase("D:/Unity/OperacionRenacimiento/R02/Fixtures/Review")][TestCase("D:/Unity/OperacionRenacimiento/R04/Fixtures")][TestCase("D:/Unity/OperacionRenacimiento/R04/Fixtures/../other")]
        public void R04StorageRejectsHistoricalRootsAndTraversal(string path){Assert.Throws<ArgumentException>(()=>new FixtureRepository(path));}
        [UnityTest] public IEnumerator MenuWorldAnimationRestorationAndContinueGate()
        {
            R01Host.FixtureOverride=null;ReviewProfiles.Direct();EditorSceneManager.OpenScene(R04Menu.ScenePath,OpenSceneMode.Single);yield return new EnterPlayMode(false);
            var menu=Object.FindAnyObjectByType<R04Menu>();Assert.IsNotNull(menu);Assert.IsNull(Object.FindAnyObjectByType<R01Host>());Assert.AreEqual(1,Object.FindObjectsByType<AudioListener>().Length);
            Assert.IsTrue(menu.StartNew());yield return null;var host=Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(host&&host.Ready,host?host.Error:"host absent");host.enabled=false;var s=host.Session;s.SetPaused(false);var view=host.Presentation;string profile=host.FixturePath;
            Assert.IsTrue(profile.StartsWith(ReviewRoot.Fixtures+Path.DirectorySeparatorChar+"Profiles"+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase));Assert.IsTrue(s.Safe);Assert.AreEqual(1,InputSystem.ListEnabledActions().Where(a=>a.actionMap!=null&&a.actionMap.name=="R01Exclusive").Select(a=>a.actionMap).Distinct().Count());
            s.Step(.02f,new FrameInput{Move=V.right,Aim=new V(0,1)});yield return null;view.Tick(.02f);Assert.IsTrue(view.Moving);Assert.AreEqual("movimiento",view.AnimationState);Assert.AreEqual(1,view.Direction);Assert.Greater(s.Combat.Player.Aim.y,.9f);
            yield return null;view.Tick(.02f);Assert.IsFalse(view.Moving);Assert.AreEqual("reposo",view.AnimationState);
            // Actual Unity wall contact: sustained movement input without displacement becomes idle.
            s.Combat.Player.Position=new V(9.17f,0);s.Step(.2f,new FrameInput{Move=V.right});view.Tick(0);yield return null;s.Step(.2f,new FrameInput{Move=V.right});view.Tick(.2f);Assert.IsFalse(view.Moving);Assert.Less(view.ActualSpeed,.01f);
            Assert.IsTrue(s.Select(NeedleKind.Close,PulseForm.Wedge));WorldTests.ToRegulator(s);yield return null;view.Tick(.02f);Assert.IsTrue(view.LightingVisible);Assert.IsFalse(view.VentilationVisible);
            WorldTests.StartAir(s);s.Step(1.76f,default);s.Step(.3f,default);yield return null;view.Tick(.02f);Assert.IsTrue(view.VentilationVisible);Assert.AreEqual(HeartLocation.Frame,s.Combat.Heart.Location);
            int suppressed=view.Audio.SuppressedCues;s.SetPaused(true);view.Audio.Cue("NoSpark/CinematicMenu/ui_focus");Assert.Greater(view.Audio.SuppressedCues,suppressed);Assert.IsFalse(view.Audio.Ambient.isPlaying);s.SetPaused(false);
            s.Combat.Integrity.Restore(0);Assert.IsTrue(s.Retry());Assert.IsTrue(s.State.AirRestored);Assert.IsTrue(s.Travel(StableIds.Beyond));Assert.IsTrue(s.Travel(WorldGraph.Passage));Assert.IsTrue(s.Travel(StableIds.Bank));Assert.IsTrue(s.Safe);
            host.ReturnToMenu();yield return null;Assert.IsNull(Object.FindAnyObjectByType<R01Host>());menu=Object.FindAnyObjectByType<R04Menu>();Assert.IsNotNull(menu);using(var repo=new FixtureRepository(profile))Assert.IsTrue(repo.Load().AirRestored);
            Assert.IsTrue(menu.Continue());yield return null;host=Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(host&&host.Ready);Assert.AreEqual(profile,host.FixturePath);Assert.IsTrue(host.Session.State.AirRestored);Assert.IsTrue(host.Session.Safe);Assert.IsTrue(host.Presentation.VentilationVisible);Assert.AreEqual(NeedleKind.Close,host.Session.Combat.Needle.Kind);Assert.AreEqual(PulseForm.Wedge,host.Session.Combat.Form);
            string telemetry=host.EvidencePath;yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();using(var repo=new FixtureRepository(profile))Assert.IsTrue(repo.Load().AirRestored);using(var f=new FileStream(telemetry,FileMode.Open,FileAccess.Read,FileShare.None))Assert.Greater(f.Length,0);
            Assert.IsFalse(InputSystem.ListEnabledActions().Any(a=>a.actionMap!=null&&a.actionMap.name=="R01Exclusive"));ReviewProfiles.Direct();
            File.WriteAllText(ReviewTestScope.EvidenceFile("integration-gate.json"),JsonUtility.ToJson(new Report{passed=true,profile=profile,menuTransitions=true,actualDisplacementAnimation=true,blockedWallIdle=true,restorationProjection=true,continueResumed=true,singleInput=true,pauseAudio=true,resourcesReleased=true},true));
        }
        [Serializable] sealed class Report {public bool passed,menuTransitions,actualDisplacementAnimation,blockedWallIdle,restorationProjection,continueResumed,singleInput,pauseAudio,resourcesReleased;public string profile;}
    }
}
