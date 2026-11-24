using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Unity;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class SinergiaS02SelectionTests
    {
        [TestCase(0f,true)][TestCase(.49f,true)][TestCase(.51f,false)][TestCase(2f,false)]
        public void CursorRequiresActualProximity(float offset,bool expected)
        {
            var w=World();var intent=ReceiverSelection.Evaluate(w,V.right,w.BellowsPosition+new V(offset,0),true,"");Assert.AreEqual(expected,intent.Selected=="Fuelle");w.Close();
        }
        static CombatWorld World(TestPhysics p=null)=>new CombatWorld(p??new TestPhysics(),null,false,NeedleKind.Thrown,PulseForm.Original,new V(-3.7f,1.25f),false,true,WorldGraph.Regulator,true);
        [Test] public void CursorOverEnemyNeverSelectsNearbyMachine()
        {var w=World();w.Enemies[0].Position=w.BellowsPosition;Assert.AreEqual("",ReceiverSelection.Evaluate(w,V.right,w.BellowsPosition,true,"").Selected);w.Close();}
        [Test] public void CursorCannotBorrowByAimRayAlone()
        {var w=World();Assert.AreEqual("",ReceiverSelection.Evaluate(w,V.right,new V(5,1.25f),true,"").Selected);w.Close();}
        [Test] public void CursorHasStableExitMargin()
        {var w=World();var cursor=w.BellowsPosition+new V(.57f,0);Assert.AreEqual("",ReceiverSelection.Evaluate(w,V.right,cursor,true,"").Selected);Assert.AreEqual("Fuelle",ReceiverSelection.Evaluate(w,V.right,cursor,true,"Fuelle").Selected);w.Close();}
        [TestCase(0,true)][TestCase(15,true)][TestCase(35,false)][TestCase(90,false)]
        public void GamepadRequiresIntentionalAngle(float angle,bool expected)
        {var w=World();Assert.AreEqual(expected,ReceiverSelection.Evaluate(w,V.Rotate(V.right,angle),V.zero,false,"").Selected=="Fuelle");w.Close();}
        [Test] public void SelectionExplainsRange()
        {var w=World();w.Player.Position=new V(-9,1.25f);var i=ReceiverSelection.Evaluate(w,V.right,w.BellowsPosition,true,"");Assert.AreEqual("Fuera de alcance",i.Reason);Assert.AreEqual("",i.Selected);w.Close();}
        [Test] public void SelectionExplainsOcclusionAndDomainRechecks()
        {var p=new TestPhysics();var w=World(p);Assert.AreEqual("Fuelle",ReceiverSelection.Evaluate(w,V.right,w.BellowsPosition,true,"").Selected);p.Walls.Add(new Influence(new V(-3.2f,0),V.right,.2f,4));Assert.AreEqual("Receptor ocluido",ReceiverSelection.Evaluate(w,V.right,w.BellowsPosition,true,"").Reason);Assert.IsFalse(w.Request(CommandKind.Transfer,"Fuelle"));w.Close();}
        [Test] public void UnavailableReceiverHasNoConfirmedSelection()
        {var w=World();w.Bellows.Available=false;Assert.AreEqual("Receptor no disponible",ReceiverSelection.Evaluate(w,V.right,w.BellowsPosition,true,"").Reason);w.Close();}
    }
    public sealed class SinergiaS02InputTests:ReviewTestScope
    {
        [UnityTest] public IEnumerator ContextualStateMachineFixture()=>Run(false,false);
        [UnityTest] public IEnumerator VirtualMouseKeyboardThroughHost()=>Run(true,false);
        [UnityTest] public IEnumerator VirtualGamepadThroughHost()=>Run(true,true);
        static IEnumerator Tap(Action<bool> set){set(true);for(int i=0;i<5;i++)yield return null;set(false);for(int i=0;i<5;i++)yield return null;yield return new WaitForSecondsRealtime(.28f);}
        static IEnumerator Run(bool virtualInput,bool pad)
        {
            int old=SessionState.GetInt("NoSpark.Sinergia.S02",0);bool oldD=SessionState.GetBool("NoSpark.Despertar.Enabled",false),oldS=SessionState.GetBool("NoSpark.Sinergia.S01",false);
            SessionState.SetBool("NoSpark.Despertar.Enabled",true);SessionState.SetBool("NoSpark.Sinergia.S01",true);SessionState.SetInt("NoSpark.Sinergia.S02",1);
            R01Host h=null;Keyboard keyboard=null;Mouse mouse=null;Gamepad gamepad=null;InputSettings previousSettings=null,settings=null;Action feed=null;
            string output="D:/Unity/OperacionSinergia/S02/evidencias/entrada-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);
            try{
                EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=Path.Combine(FixtureRepository.AllowedRoot,"s02-input-fixture");
                yield return new EnterPlayMode(false);h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"no host");Assert.IsTrue(h.ContextualControls);h.enabled=false;var s=h.Session;s.SetPaused(false);
                // Labelled input fixture: position at door and isolated threats, never a full maneuver claim.
                s.Combat.Player.Position=new V(8.1f,0);Assert.IsTrue(s.Interact());h.SendMessage("Rebuild");s.Combat.Player.Position=new V(-3.7f,1.25f);foreach(var e in s.Combat.Enemies)e.Health=0;
                h.SelectContextReceiver(V.right,s.Combat.BellowsPosition,true);
                if(!virtualInput){
                    var first=h.RouteContextual(default,true);Assert.IsTrue(first.Transfer);Assert.IsFalse(first.Order||first.Pulse);s.Step(.01f,first);Assert.AreEqual(HeartLocation.ToReceiver,s.Combat.Heart.Location);
                    var rejected=h.RouteContextual(default,true);Assert.IsFalse(rejected.Transfer||rejected.Order||rejected.Pulse);s.Step(.3f,rejected);Assert.AreEqual(HeartLocation.Receiver,s.Combat.Heart.Location);Assert.AreEqual(WorkPhase.Ready,s.Combat.Bellows.Phase);
                    h.SelectContextReceiver(new V(1,-1),s.Combat.CartPosition,true);Assert.AreEqual("Carro",h.Selected);Assert.AreSame(s.Combat.Bellows,s.Combat.Heart.Host);
                    s.Step(.01f,h.RouteContextual(default,true));Assert.AreEqual(WorkPhase.Warning,s.Combat.Bellows.Phase);Assert.IsFalse(s.Combat.Cart.Busy);
                    s.Step(.01f,h.RouteContextual(default,true));Assert.IsTrue(h.Notice.Contains("recarga")||h.Notice.Contains("trabajo"));
                    Assert.IsFalse(s.Combat.Request(CommandKind.Pulse));s.Step(.4f,default);Assert.AreEqual(WorkPhase.Working,s.Combat.Bellows.Phase);h.SendMessage("Paint");h.Presentation.Tick(0);Assert.Greater(h.Presentation.VisibleWindSamples,0);
                    s.Step(.01f,new FrameInput{Recover=true});Assert.IsFalse(s.Combat.Bellows.Busy);s.Step(.3f,default);Assert.AreEqual(HeartLocation.Frame,s.Combat.Heart.Location);Assert.IsFalse(s.Combat.Request(CommandKind.Pulse));s.Step(2,default);Assert.IsTrue(s.Combat.Request(CommandKind.Pulse));
                    s.Step(2.1f,default);h.SelectContextReceiver(V.right,new V(8,4),true);Assert.AreEqual("",h.Selected);s.Step(.01f,h.RouteContextual(default,true));Assert.AreEqual(0,s.Combat.Heart.Cooldown);Assert.AreEqual(HeartLocation.Frame,s.Combat.Heart.Location);
                    h.SelectContextReceiver(V.right,s.Combat.BellowsPosition,true);s.Step(.01f,h.RouteContextual(default,true));s.Step(.01f,new FrameInput{Recover=true});s.Step(.3f,default);Assert.AreEqual(HeartLocation.Frame,s.Combat.Heart.Location);Assert.IsNull(s.Combat.Heart.Reserved);
                    // Busy independently of cooldown: no duplicate Begin and no queue.
                    s.Combat.Heart.Transfer(s.Combat.Bellows,true);s.Combat.Heart.Step(.25f);Assert.IsTrue(s.Combat.Heart.Order(null));s.Combat.Heart.Step(2.1f);Assert.IsTrue(s.Combat.Bellows.Busy);Assert.IsFalse(s.Combat.Request(CommandKind.Order));s.Combat.Heart.Recover();s.Combat.Heart.Step(.25f);Assert.IsFalse(s.Combat.Bellows.Busy);
                    File.WriteAllText(output+"/contratos.json","{\"passed\":true,\"kind\":\"host-state-fixture\",\"notFullManeuver\":true,\"oneAction\":true,\"noQueue\":true,\"currentHost\":true,\"pulseA\":true,\"recoverTransitAndWorking\":true,\"cooldownAndBusy\":true}");
                }else{
                    previousSettings=InputSystem.settings;settings=UnityEngine.Object.Instantiate(previousSettings);settings.hideFlags=HideFlags.HideAndDontSave;settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;InputSystem.settings=settings;
                    keyboard=InputSystem.AddDevice<Keyboard>();mouse=InputSystem.AddDevice<Mouse>();gamepad=InputSystem.AddDevice<Gamepad>();h.Input.Map.devices=new InputDevice[]{keyboard,mouse,gamepad};KeyboardState keys=default;bool right=false,recover=false,pulse=false,fire=false,interact=false;Vector2 stick=Vector2.right;
                    Vector2 cursor=h.View.WorldToScreenPoint(UnityPhysics.ToUnity(s.Combat.BellowsPosition));
                    feed=()=>{if(InputState.currentUpdateType!=InputUpdateType.Dynamic)return;InputSystem.QueueStateEvent(keyboard,keys);InputSystem.QueueStateEvent(mouse,new MouseState{position=cursor}.WithButton(MouseButton.Right,!pad&&right).WithButton(MouseButton.Left,!pad&&fire));InputSystem.QueueStateEvent(gamepad,new GamepadState{rightStick=pad?stick:Vector2.zero,rightTrigger=pad&&fire?1:0}.WithButton(GamepadButton.RightShoulder,pad&&right).WithButton(GamepadButton.LeftShoulder,pad&&recover).WithButton(GamepadButton.B,pad&&pulse).WithButton(GamepadButton.X,pad&&interact));};InputSystem.onBeforeUpdate+=feed;
                    h.enabled=true;for(int i=0;i<8;i++)yield return null;s.SetPaused(false);
                    yield return Tap(b=>right=b);Assert.AreEqual(HeartLocation.Receiver,s.Combat.Heart.Location);Assert.AreSame(s.Combat.Bellows,s.Combat.Heart.Host);Assert.AreEqual(WorkPhase.Ready,s.Combat.Bellows.Phase);
                    cursor=h.View.WorldToScreenPoint(UnityPhysics.ToUnity(s.Combat.CartPosition));stick=UnityPhysics.ToUnity((s.Combat.CartPosition-s.Combat.Player.Position).normalized);
                    for(int i=0;i<6;i++)yield return null;Assert.AreSame(s.Combat.Bellows,s.Combat.Heart.Host);
                    fire=true;yield return Tap(b=>right=b);fire=false;Assert.IsTrue(s.Combat.Bellows.Busy);Assert.IsFalse(s.Combat.Cart.Busy);
                    yield return Tap(b=>{recover=b;keys=!pad&&b?new KeyboardState(Key.R):default;});Assert.AreEqual(HeartLocation.Frame,s.Combat.Heart.Location);Assert.IsFalse(s.Combat.Bellows.Busy);
                    yield return new WaitForSecondsRealtime(2.1f);yield return Tap(b=>{pulse=b;keys=!pad&&b?new KeyboardState(Key.Q):default;});Assert.Greater(s.Combat.Heart.Cooldown,0);
                    if(!pad){yield return Tap(b=>keys=b?new KeyboardState(Key.Escape):default);Assert.IsTrue(s.Paused);yield return Tap(b=>keys=b?new KeyboardState(Key.Escape):default);Assert.IsFalse(s.Paused);yield return Tap(b=>keys=b?new KeyboardState(Key.M):default);Assert.IsTrue(h.Presentation.Modal);yield return Tap(b=>keys=b?new KeyboardState(Key.M):default);Assert.IsFalse(h.Presentation.Modal);}
                    yield return Tap(b=>{interact=b;keys=!pad&&b?new KeyboardState(Key.E):default;});Assert.AreSame(s.Combat.Cart,s.Combat.Heart.Host);
                    yield return Tap(b=>{recover=b;keys=!pad&&b?new KeyboardState(Key.R):default;});Assert.AreEqual(HeartLocation.Frame,s.Combat.Heart.Location);
                    yield return new WaitForSecondsRealtime(2.1f);s.Combat.Player.Position=new V(5.8f,2.6f);
                    yield return Tap(b=>{interact=b;keys=!pad&&b?new KeyboardState(Key.E):default;});Assert.IsTrue(s.State.Restored);
                    s.Combat.Player.Position=new V(8.1f,0);yield return Tap(b=>{interact=b;keys=!pad&&b?new KeyboardState(Key.E):default;});Assert.AreEqual(StableIds.Beyond,s.State.Temporary.Space);
                    File.WriteAllText(output+"/entrada.json","{\"passed\":true,\"mode\":\"virtual "+(pad?"gamepad":"mouse-keyboard")+" through enabled host Update and FixedUpdate\",\"human\":false,\"separatePresses\":true,\"hostStable\":true,\"recover\":true,\"explicitPulse\":true}");
                }
                h.ReleaseForReview();Assert.IsTrue(h.ResourcesReleased);yield return new ExitPlayMode();
            }finally{
                if(feed!=null)InputSystem.onBeforeUpdate-=feed;if(keyboard!=null)InputSystem.RemoveDevice(keyboard);if(mouse!=null)InputSystem.RemoveDevice(mouse);if(gamepad!=null)InputSystem.RemoveDevice(gamepad);if(previousSettings!=null)InputSystem.settings=previousSettings;if(settings)UnityEngine.Object.DestroyImmediate(settings);
                if(h)h.ReleaseForReview();R01Host.FixtureOverride=null;SessionState.SetInt("NoSpark.Sinergia.S02",old);SessionState.SetBool("NoSpark.Despertar.Enabled",oldD);SessionState.SetBool("NoSpark.Sinergia.S01",oldS);
            }
        }
    }
}
