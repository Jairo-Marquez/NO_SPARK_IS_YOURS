using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests {
 public sealed class UmbralControlTests:ReviewTestScope {
  [UnityTest] public IEnumerator KeyboardMouseMenuExplorationCombatPauseOptions()=>Flow(false);
  [UnityTest] public IEnumerator VirtualGamepadMenuExplorationCombatPauseOptions()=>Flow(true);
  static R04Menu Menu=>UnityEngine.Object.FindAnyObjectByType<R04Menu>();
  static R01Host Host=>UnityEngine.Object.FindAnyObjectByType<R01Host>();
  static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
  IEnumerator Flow(bool pad){
   InputSettings previous=null,settings=null;Keyboard keyboard=null;Gamepad gamepad=null;Mouse mouse=null;Action feed=null;
   float master=ReviewProfiles.Master,amb=ReviewProfiles.Ambience,effects=ReviewProfiles.Effects,text=ReviewProfiles.TextScale;bool reduced=ReviewProfiles.ReducedMotion;
   int updates=0;ExclusiveInput assigned=null;KeyboardState keys=default;GamepadState gs=default;MouseState ms=default;
   IEnumerator Tap(Key key,GamepadButton button){keys=pad?default:new KeyboardState(key);gs=pad?new GamepadState().WithButton(button):default;for(int n=0;n<5;n++)yield return null;keys=default;gs=default;for(int n=0;n<5;n++)yield return null;yield return new WaitForSecondsRealtime(.28f);if(Menu)File.AppendAllText(EvidenceFile("umbral-input-trace.txt"),key+" updates="+updates+" focus="+typeof(R04Menu).GetField("focus",Flags).GetValue(Menu)+" page="+typeof(R04Menu).GetField("page",Flags).GetValue(Menu)+" enabled="+Menu.enabled+"\n");}
   try{
    SessionState.SetBool(UmbralReview.Key,true);ReviewProfiles.Direct();EditorSceneManager.OpenScene(R04Menu.ScenePath,OpenSceneMode.Single);yield return new EnterPlayMode(false);Assert.IsTrue(Application.isPlaying,"Harness must have entered live Play");double waitMenu=EditorApplication.timeSinceStartup+20;while((!Menu||Menu.Input==null)&&EditorApplication.timeSinceStartup<waitMenu)yield return null;Assert.IsNotNull(Menu);Assert.IsTrue(Menu.enabled,Menu.Error);Assert.IsNotNull(Menu.Input,Menu.Error);Assert.IsTrue(Menu.Input.Map.enabled);EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
    previous=InputSystem.settings;settings=UnityEngine.Object.Instantiate(previous);settings.hideFlags=HideFlags.HideAndDontSave;settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;InputSystem.settings=settings;
    keyboard=InputSystem.AddDevice<Keyboard>();gamepad=InputSystem.AddDevice<Gamepad>();mouse=InputSystem.AddDevice<Mouse>();
    feed=()=>{if(InputState.currentUpdateType!=InputUpdateType.Dynamic)return;updates++;var input=Menu?Menu.Input:Host?Host.Input:null;if(input!=null&&input!=assigned){input.Map.devices=new InputDevice[]{keyboard,mouse,gamepad};assigned=input;}InputSystem.QueueStateEvent(keyboard,keys);InputSystem.QueueStateEvent(gamepad,gs);InputSystem.QueueStateEvent(mouse,ms);};InputSystem.onBeforeUpdate+=feed;
    for(int n=0;n<5;n++)yield return null;
    yield return Tap(Key.DownArrow,GamepadButton.DpadDown);yield return Tap(Key.DownArrow,GamepadButton.DpadDown);yield return Tap(Key.Enter,GamepadButton.South);
    Assert.AreEqual("options",typeof(R04Menu).GetField("page",Flags).GetValue(Menu));float volume=ReviewProfiles.Master;yield return Tap(Key.RightArrow,GamepadButton.DpadRight);Assert.Greater(ReviewProfiles.Master,volume);
    for(int n=0;n<3;n++)yield return Tap(Key.DownArrow,GamepadButton.DpadDown);bool before=ReviewProfiles.ReducedMotion;yield return Tap(Key.Enter,GamepadButton.South);Assert.AreNotEqual(before,ReviewProfiles.ReducedMotion);
    yield return Tap(Key.DownArrow,GamepadButton.DpadDown);yield return Tap(Key.RightArrow,GamepadButton.DpadRight);Assert.Greater(ReviewProfiles.TextScale,1);
    yield return Tap(Key.Escape,GamepadButton.East);yield return Tap(Key.Enter,GamepadButton.South);yield return Tap(Key.Enter,GamepadButton.South);Assert.IsTrue(Host&&Host.Ready,Host?Host.Error:"missing host");var h=Host;var s=h.Session;s.SetPaused(false);
    for(int n=0;n<5;n++)yield return null;V start=s.Combat.Player.Position;keys=pad?default:new KeyboardState(Key.D);gs=pad?new GamepadState{leftStick=Vector2.right}:default;for(int n=0;n<12;n++)yield return null;keys=default;gs=default;for(int n=0;n<5;n++)yield return null;Assert.Greater(s.Combat.Player.Position.x,start.x);
    var needle=s.Combat.Needle.Kind;yield return Tap(Key.V,GamepadButton.RightStick);Assert.AreNotEqual(needle,s.Combat.Needle.Kind);
    yield return Tap(Key.M,GamepadButton.Select);Assert.IsTrue(h.Presentation.Modal);yield return Tap(Key.Escape,GamepadButton.East);Assert.IsFalse(h.Presentation.Modal);
    yield return Tap(Key.Escape,GamepadButton.Start);Assert.IsTrue(s.Paused);long tick=s.Tick;float elapsed=s.Combat.Elapsed;yield return Tap(Key.DownArrow,GamepadButton.DpadDown);volume=ReviewProfiles.Master;yield return Tap(Key.LeftArrow,GamepadButton.DpadLeft);Assert.Less(ReviewProfiles.Master,volume);Assert.AreEqual(tick,s.Tick);Assert.AreEqual(elapsed,s.Combat.Elapsed);
    yield return Tap(Key.Escape,GamepadButton.Start);Assert.IsFalse(s.Paused);Assert.IsTrue(s.Travel(StableIds.Encounter));for(int n=0;n<10;n++)yield return null;
    ms=new MouseState{position=new Vector2(Screen.width*.6f,Screen.height*.5f)}.WithButton(MouseButton.Left,!pad);gs=pad?new GamepadState{rightStick=Vector2.up,rightTrigger=1}:default;bool attacked=false;
    for(int n=0;n<16;n++){attacked|=s.Combat.Needle.Phase!=NeedlePhase.Ready;yield return null;}Assert.IsTrue(attacked,"Actual mapped mouse or gamepad trigger must attack in encounter");Assert.Greater(s.Combat.Player.Aim.sqrMagnitude,.9f);ms=default;gs=default;
    File.WriteAllText(EvidenceFile("umbral-controls-"+(pad?"virtual-gamepad":"keyboard-mouse")+".json"),"{\"passed\":true,\"virtualDevices\":true,\"physicalGamepad\":false,\"menuOptions\":true,\"movement\":true,\"legitimateSwap\":true,\"map\":true,\"pauseOptionsFrozen\":true,\"actualCombatInput\":true}");
   }finally{
    if(feed!=null)InputSystem.onBeforeUpdate-=feed;if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);if(gamepad!=null&&gamepad.added)InputSystem.RemoveDevice(gamepad);if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);if(previous)InputSystem.settings=previous;if(settings)UnityEngine.Object.DestroyImmediate(settings);if(Host)Host.ReleaseForReview();ReviewProfiles.Master=master;ReviewProfiles.Ambience=amb;ReviewProfiles.Effects=effects;ReviewProfiles.TextScale=text;ReviewProfiles.ReducedMotion=reduced;SessionState.SetBool(UmbralReview.Key,false);ReviewProfiles.Direct();
   }
   yield return new ExitPlayMode();
  }
 }
}
