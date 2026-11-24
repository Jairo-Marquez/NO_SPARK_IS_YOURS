using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Unity;
using NoSpark.Renacimiento.Persistence;
using Object=UnityEngine.Object;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class WorldRuntimeTests : ReviewTestScope
    {
        [Serializable] sealed class Report {public string fixture,telemetry;public bool unique,keyboardDoor,blockedDoor,heartAndMachines,worldContinuity,secondPlay,release;public int generations;public string mode="Automated fixtures and virtual keyboard; not human gameplay";}
        static R01Host H=>Object.FindAnyObjectByType<R01Host>();
        static string Output=>ReviewTestScope.EvidenceFile("runtime-world.json");
        [UnityTest] public IEnumerator ConnectedWorldUsesOneCompositionAndResumesAcrossPlaySessions()
        {
            string fixture=WorldTests.Folder();R01Host.FixtureOverride=fixture;EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);yield return new EnterPlayMode(false);
            double deadline=EditorApplication.timeSinceStartup+30;while((!H||!H.Ready)&&EditorApplication.timeSinceStartup<deadline)yield return null;
            Assert.IsTrue(H&&H.Ready,H?H.Error:"host missing");var host=H;host.enabled=false;var s=host.Session;s.SetPaused(false);var report=new Report{fixture=fixture,telemetry=host.EvidencePath};
            try{
                Assert.AreEqual(1,Object.FindObjectsByType<R01Host>().Length);Assert.AreEqual(1,Object.FindObjectsByType<Camera>().Length);Assert.AreEqual(1,UnityEngine.SceneManagement.SceneManager.sceneCount);Assert.IsFalse(R01Host.HistoricalPresent());Assert.IsTrue(host.Input.Map.enabled);report.unique=true;
                Assert.IsTrue(s.Select(NeedleKind.Close,PulseForm.Wedge));s.Combat.Player.Position=new V(8.1f,0);
                var keyboard=InputSystem.AddDevice<Keyboard>();var prior=InputSystem.settings;var settings=Object.Instantiate(prior);settings.hideFlags=HideFlags.HideAndDontSave;settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;InputSystem.settings=settings;
                KeyboardState keys=default;int updates=0;Action feed=()=>{if(InputState.currentUpdateType==InputUpdateType.Dynamic){InputSystem.QueueStateEvent(keyboard,keys);updates++;}};InputSystem.onBeforeUpdate+=feed;
                try{
                    host.Input.Map.devices=new InputDevice[]{keyboard};host.enabled=true;s.SetPaused(false);int before=updates;while(updates<before+3)yield return null;
                    keys=new KeyboardState(Key.E);deadline=EditorApplication.timeSinceStartup+4;while(s.Safe&&EditorApplication.timeSinceStartup<deadline)yield return null;Assert.IsFalse(s.Safe);Assert.AreEqual(StableIds.Encounter,s.State.Temporary.Space);int generation=s.Generation;
                    before=updates;while(updates<before+5)yield return null;Assert.AreEqual(HeartLocation.Frame,s.Combat.Heart.Location);Assert.AreEqual(generation,s.Generation);report.keyboardDoor=true;
                }finally{host.enabled=false;host.Input.Map.devices=null;InputSystem.onBeforeUpdate-=feed;InputSystem.RemoveDevice(keyboard);InputSystem.settings=prior;Object.Destroy(settings);}
                s.SetPaused(false);Assert.IsFalse(s.Select(NeedleKind.Thrown,PulseForm.Original));s.Combat.Player.Position=new V(8.1f,0);Assert.IsTrue(s.AtDoor);Assert.IsFalse(s.Interact());Assert.AreEqual(HeartLocation.Frame,s.Combat.Heart.Location);report.blockedDoor=true;
                // Authored encounter completion is a fixture; combat-resolution evidence is reused from R01.
                WorldTests.Clear(s);Assert.IsTrue(s.RestoreService());Assert.IsTrue(s.Interact());Assert.AreEqual(StableIds.Beyond,s.State.Temporary.Space);Assert.IsTrue(s.Travel(WorldGraph.Regulator));Assert.IsFalse(s.Combat.Completed);
                s.Combat.Integrity.Restore(0);Assert.IsTrue(s.Retry());Assert.AreEqual(WorldGraph.Regulator,s.State.Temporary.Space);Assert.AreEqual(100,s.Combat.Integrity.Value);Assert.AreEqual(NeedleKind.Close,s.Combat.Needle.Kind);
                WorldTests.Clear(s);WorldTests.StartAir(s);Assert.IsFalse(s.Combat.Request(CommandKind.Pulse));Assert.IsFalse(s.Travel(StableIds.Beyond));s.Step(.5f,default);s.Step(.02f,new FrameInput{Recover=true});s.Step(2,default);Assert.IsFalse(s.State.AirRestored);
                WorldTests.StartAir(s);s.Step(1.76f,default);Assert.IsTrue(s.State.AirRestored);s.Step(.3f,default);Assert.AreEqual(HeartLocation.Frame,s.Combat.Heart.Location);Assert.IsFalse(s.Combat.Bellows.Busy);report.heartAndMachines=true;
                Assert.IsTrue(s.Travel(StableIds.Beyond));Assert.IsTrue(s.Travel(WorldGraph.Passage));Assert.IsTrue(s.Travel(StableIds.Encounter));Assert.IsTrue(s.Combat.Completed);Assert.IsTrue(s.Travel(WorldGraph.Passage));Assert.IsTrue(s.Travel(StableIds.Bank));Assert.AreEqual(5,s.State.DiscoveredSpaces.Length);Assert.IsTrue(s.State.AirRestored);Assert.AreEqual(PulseForm.Wedge,s.Combat.Form);report.worldContinuity=true;report.generations=s.Generation;
                var duplicate=new GameObject("Rejected duplicate composition").AddComponent<R01Host>();Assert.IsFalse(duplicate.Ready);Object.Destroy(duplicate.gameObject);
            }finally{File.WriteAllText(Output,JsonUtility.ToJson(report,true));R01Host.FixtureOverride=null;}
            yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();
            using(var r=new FixtureRepository(fixture)){Assert.IsTrue(r.Load().AirRestored);}
            using(var f=new FileStream(report.telemetry,FileMode.Open,FileAccess.Read,FileShare.None))Assert.Greater(f.Length,0);
            Assert.IsFalse(InputSystem.ListEnabledActions().Any(a=>a.actionMap!=null&&a.actionMap.name=="R01Exclusive"));report.release=true;
            R01Host.FixtureOverride=fixture;yield return new EnterPlayMode(false);deadline=EditorApplication.timeSinceStartup+30;while((!H||!H.Ready)&&EditorApplication.timeSinceStartup<deadline)yield return null;
            try{Assert.IsTrue(H&&H.Ready,H?H.Error:"second host missing");Assert.IsTrue(H.Session.Safe);Assert.IsTrue(H.Session.State.AirRestored);Assert.AreEqual(5,H.Session.State.DiscoveredSpaces.Length);Assert.AreEqual(NeedleKind.Close,H.Session.Combat.Needle.Kind);Assert.AreEqual(PulseForm.Wedge,H.Session.Combat.Form);report.secondPlay=true;}
            finally{R01Host.FixtureOverride=null;}
            yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();File.WriteAllText(Output,JsonUtility.ToJson(report,true));
        }
    }
}
