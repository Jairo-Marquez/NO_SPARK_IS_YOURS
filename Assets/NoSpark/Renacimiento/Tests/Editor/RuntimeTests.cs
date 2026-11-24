using System;
using System.Collections;
using System.Collections.Generic;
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
    public sealed class RuntimeTests : ReviewTestScope
    {
        [Serializable] sealed class Evidence {public string mode="Automated live Play; no human gameplay or preference";public bool uniqueAuthorities,exclusiveInput,physicalSweeps,equipmentLock,transitionClean,persistenceResumed,resourcesReleased;public float closeSeconds,thrownSeconds;public string fixture;}
        static R01Host H=>Object.FindAnyObjectByType<R01Host>();
        static string External(string n)=>ReviewTestScope.EvidenceFile(n);
        [UnityTest] public IEnumerator NewCompositionGate()
        {
            string fixture=Path.Combine(FixtureRepository.AllowedRoot,"runtime",Guid.NewGuid().ToString("N"));
            R01Host.FixtureOverride=fixture;EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);yield return new EnterPlayMode(false);
            double end=EditorApplication.timeSinceStartup+30;while((!H||!H.Ready)&&EditorApplication.timeSinceStartup<end)yield return null;
            Assert.IsTrue(H&&H.Ready,H?H.Error:"host absent");var host=H;host.enabled=false;host.Session.SetPaused(false);var s=host.Session;var report=new Evidence{fixture=fixture};string telemetry=host.EvidencePath;
            try{
                report.uniqueAuthorities=UnityEngine.SceneManagement.SceneManager.sceneCount==1&&Object.FindObjectsByType<R01Host>().Length==1&&!R01Host.HistoricalPresent()&&Object.FindObjectsByType<Camera>().Length==1;
                Assert.IsTrue(report.uniqueAuthorities);Assert.IsTrue(host.Input.Map.enabled);Assert.IsTrue(s.Safe);
                Assert.IsTrue(s.Select(NeedleKind.Close,PulseForm.Fan));Assert.IsTrue(s.Select(NeedleKind.Thrown,PulseForm.Original));
                var p=s.Combat.Player.Position;s.Step(.02f,new FrameInput{Move=V.right,Aim=new V(0,1)});Assert.Greater(s.Combat.Player.Position.x,p.x);Assert.AreEqual(1,s.Combat.Player.Aim.y);
                // Real physics wall sweep and escape, not a teleport claimed as input.
                var physics=new UnityPhysics(host.transform.GetComponentsInChildren<SolidTag>().First(x=>x.name=="Carro").transform);
                V moved=physics.Move(new V(8,0),.3125f,new V(4,0));Assert.Less(moved.x,9.3f);Assert.IsFalse(physics.Visible(new V(2,2.5f),new V(4,2.5f)));report.physicalSweeps=true;
                Assert.IsTrue(s.Travel(StableIds.Encounter));int generation=s.Generation;Assert.IsFalse(s.Select(NeedleKind.Close,PulseForm.Wedge));report.equipmentLock=true;
                // Directed live-physics machine fixtures. Neither is claimed as human tactical use.
                var machineWorld=s.Combat;machineWorld.Player.Position=new V(-3.3f,1.25f);machineWorld.Enemies[0].Position=new V(-1.3f,1.25f);
                Assert.IsTrue(machineWorld.Request(CommandKind.Transfer,"Fuelle"));machineWorld.Heart.Step(.25f);Assert.IsTrue(machineWorld.Request(CommandKind.Order));machineWorld.Bellows.Step(.35f);machineWorld.BeginAttack(machineWorld.Enemies[0],new V(-1,0));
                float enemyX=machineWorld.Enemies[0].Position.x;s.Step(.02f,default);Assert.Greater(machineWorld.Enemies[0].Position.x,enemyX);Assert.AreEqual(56,machineWorld.Enemies[0].Health);Assert.AreEqual(0,machineWorld.Enemies[0].AttackState);
                Assert.IsTrue(machineWorld.Request(CommandKind.Recover));Assert.IsFalse(machineWorld.Bellows.Busy);machineWorld.Heart.Step(.25f);machineWorld.Heart.Step(2);
                machineWorld.Player.Position=machineWorld.RailA+new V(0,.9f);Assert.IsTrue(machineWorld.Heart.Transfer(machineWorld.Cart,true));machineWorld.Heart.Step(.25f);Assert.IsTrue(machineWorld.Request(CommandKind.Order));s.Step(.02f,default);Assert.AreEqual(WorkPhase.Blocked,machineWorld.Cart.Phase);
                machineWorld.Request(CommandKind.Recover);machineWorld.Heart.Step(.25f);machineWorld.Heart.Step(2);machineWorld.Player.Position=new V(-7.6f,0);machineWorld.Enemies[0].Position=new V(-2.7f,-.1f);machineWorld.Enemies[0].AttackState=0;machineWorld.Enemies[0].Recovery=.7f;
                // Both tools resolve real authored encounter using actual new simulation; fixtures isolate each tool.
                foreach(var kind in new[]{NeedleKind.Thrown,NeedleKind.Close}){
                    var c=s.Combat;c.Select(kind,PulseForm.Original);float elapsed=c.Elapsed;int ticks=0;int waypoint=0;var route=new[]{new V(1,0),new V(5,0),new V(6.7f,1.1f)};
                    while(!c.Completed&&!c.Defeated&&c.Elapsed-elapsed<60){var e=c.Enemies.First(x=>x.Alive);V delta=e.Position-c.Player.Position,move=V.zero;bool attack=kind==NeedleKind.Close?delta.magnitude<1.3f:delta.magnitude<4.1f;
                        if(!attack){if(e.Shooter){while(waypoint<route.Length&&V.Distance(c.Player.Position,route[waypoint])<.2f)waypoint++;move=((waypoint<route.Length?route[waypoint]:e.Position)-c.Player.Position).normalized;}else if(delta.magnitude>1.2f)move=delta.normalized;}
                        s.Step(.02f,new FrameInput{Move=move,Aim=delta.normalized,Fire=attack});if(++ticks%100==0)File.AppendAllText(External("bot-trace.jsonl"),"{\"tool\":\""+kind+"\",\"x\":"+c.Player.Position.x.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+",\"y\":"+c.Player.Position.y.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+",\"target\":\""+e.Id+"\",\"phase\":\""+c.Needle.Phase+"\",\"waypoint\":"+waypoint+"}\n");if(ticks%30==0)yield return null;
                    }
                    Assert.IsTrue(c.Completed,"Tool completion: "+kind);if(kind==NeedleKind.Close)report.closeSeconds=c.Elapsed-elapsed;else report.thrownSeconds=c.Elapsed-elapsed;
                    if(kind==NeedleKind.Thrown){for(int i=0;i<130;i++)s.Step(.02f,default);Assert.IsTrue(s.Travel(StableIds.Bank));Assert.IsTrue(s.Travel(StableIds.Encounter));
                        // Explicit technical reset of enemy DTOs to compare tool resolution, not player operation.
                        s.Combat.Enemies[0].Health=56;s.Combat.Enemies[0].Position=new V(-2.7f,-.1f);s.Combat.Enemies[1].Health=48;s.Combat.Enemies[1].Position=new V(6.7f,2.7f);s.Combat.Integrity.Restore(100);
                    }
                }
                for(int i=0;i<130;i++)s.Step(.02f,default);Assert.IsTrue(s.RestoreService());long revision=s.State.Revision;Assert.IsTrue(s.RestoreService());Assert.AreEqual(revision,s.State.Revision);
                Assert.IsTrue(s.Travel(StableIds.Beyond));Assert.Greater(s.Generation,generation);Assert.AreEqual(0,s.Combat.Projectiles.Count);Assert.AreEqual(HeartLocation.Frame,s.Combat.Heart.Location);Assert.AreEqual(0,s.Combat.Heart.Cooldown);report.transitionClean=true;
                s.Combat.Integrity.Restore(0);Assert.IsTrue(s.Retry());Assert.AreEqual(StableIds.Beyond,s.State.Temporary.Space);Assert.IsTrue(s.State.Restored);
                // Virtual keyboard + gamepad feed the one actual map, without editing InputSettings assets.
                var prior=InputSystem.settings;var settings=Object.Instantiate(prior);settings.hideFlags=HideFlags.HideAndDontSave;settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;InputSystem.settings=settings;
                // Configure focus policy before adding virtual devices, as in the input harness.
                var keyboard=InputSystem.AddDevice<Keyboard>();var pad=InputSystem.AddDevice<Gamepad>();
                KeyboardState keys=default;GamepadState gs=default;int updates=0;Action feed=()=>{if(InputState.currentUpdateType==InputUpdateType.Dynamic){InputSystem.QueueStateEvent(keyboard,keys);InputSystem.QueueStateEvent(pad,gs);updates++;}};
                InputSystem.onBeforeUpdate+=feed;
                try{
                    host.Input.Map.devices=new InputDevice[]{keyboard,pad};host.enabled=true;s.SetPaused(false);int n=updates;while(updates<n+3)yield return null;
                    float x=s.Combat.Player.Position.x;keys=new KeyboardState(Key.D);end=EditorApplication.timeSinceStartup+3;while(s.Combat.Player.Position.x<x+.15f&&EditorApplication.timeSinceStartup<end)yield return null;Assert.Greater(s.Combat.Player.Position.x,x+.1f);
                    keys=default;n=updates;while(updates<n+3)yield return null;gs=new GamepadState{rightStick=Vector2.up,rightTrigger=1};end=EditorApplication.timeSinceStartup+3;while(s.Combat.Player.Aim.y<.9f&&EditorApplication.timeSinceStartup<end)yield return null;Assert.Greater(s.Combat.Player.Aim.y,.9f);
                    // Gallery is Calm: aiming/movement remain available but fire must stay suppressed.
                    Assert.IsTrue(s.Calm);n=updates;while(updates<n+5)yield return null;
                    Assert.AreEqual(NeedlePhase.Ready,s.Combat.Needle.Phase);Assert.AreEqual(0,s.Combat.Projectiles.Count);
                    gs=default;n=updates;while(updates<n+3)yield return null;
                    Assert.IsTrue(s.Travel(StableIds.Encounter));Assert.IsFalse(s.Calm);
                    // Let the host rebuild and observe released buttons after the generation change.
                    n=updates;while(updates<n+5)yield return null;Assert.IsTrue(host.Input.Released);
                    gs=new GamepadState{rightStick=Vector2.up,rightTrigger=1};
                    end=EditorApplication.timeSinceStartup+3;while(s.Combat.Needle.Phase==NeedlePhase.Ready&&EditorApplication.timeSinceStartup<end)yield return null;Assert.AreNotEqual(NeedlePhase.Ready,s.Combat.Needle.Phase);
                    gs=default;end=EditorApplication.timeSinceStartup+3;while(!s.Combat.ClocksReady&&EditorApplication.timeSinceStartup<end)yield return null;
                    Assert.IsTrue(s.Combat.ClocksReady);Assert.IsTrue(s.Travel(StableIds.Beyond));Assert.IsTrue(s.Calm);
                    keys=new KeyboardState(Key.Escape);end=EditorApplication.timeSinceStartup+3;while(!s.Paused&&EditorApplication.timeSinceStartup<end)yield return null;Assert.IsTrue(s.Paused);report.exclusiveInput=true;
                }finally{host.enabled=false;host.Input.Map.devices=null;InputSystem.onBeforeUpdate-=feed;InputSystem.RemoveDevice(keyboard);InputSystem.RemoveDevice(pad);InputSystem.settings=prior;Object.Destroy(settings);}
                // Duplicate host is rejected before another input/writer/simulation can be created.
                var duplicate=new GameObject("Rejected second R01 host").AddComponent<R01Host>();Assert.IsFalse(duplicate.Ready);Object.Destroy(duplicate.gameObject);
            }finally{File.WriteAllText(External("runtime-gate.json"),JsonUtility.ToJson(report,true));R01Host.FixtureOverride=null;}
            yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();
            using(var r=new FixtureRepository(fixture)){var d=r.Load();Assert.IsTrue(d.Restored);Assert.AreEqual(StableIds.Beyond,d.Temporary.Space);report.persistenceResumed=true;}
            using(var f=new FileStream(telemetry,FileMode.Open,FileAccess.Read,FileShare.None))Assert.Greater(f.Length,0);report.resourcesReleased=true;
            R01Host.FixtureOverride=fixture;yield return new EnterPlayMode(false);
            end=EditorApplication.timeSinceStartup+30;while((!H||!H.Ready)&&EditorApplication.timeSinceStartup<end)yield return null;
            try{Assert.IsTrue(H&&H.Ready,H?H.Error:"second session missing");Assert.IsTrue(H.Session.State.Restored);Assert.AreEqual(StableIds.Beyond,H.Session.State.Temporary.Space);Assert.AreEqual(1,H.Session.State.Restorations.Length);}
            finally{R01Host.FixtureOverride=null;}
            yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();
            File.WriteAllText(External("runtime-gate.json"),JsonUtility.ToJson(report,true));
        }
    }
}
