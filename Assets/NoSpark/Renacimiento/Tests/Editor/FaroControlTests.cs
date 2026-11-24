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
 public sealed class FaroControlTests:ReviewTestScope {
  [UnityTest] public IEnumerator KeyboardMouseMenuExplorationCombatPauseOptions()=>Flow(false);
  [UnityTest] public IEnumerator VirtualGamepadMenuExplorationCombatPauseOptions()=>Flow(true);
  static R04Menu Menu=>UnityEngine.Object.FindAnyObjectByType<R04Menu>();
  static R01Host Host=>UnityEngine.Object.FindAnyObjectByType<R01Host>();
  static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
  IEnumerator Flow(bool pad){
   InputSettings previous=null,settings=null;Keyboard keyboard=null;Gamepad gamepad=null;Mouse mouse=null;Action feed=null;
   float master=ReviewProfiles.Master,amb=ReviewProfiles.Ambience,effects=ReviewProfiles.Effects,text=ReviewProfiles.TextScale;bool reduced=ReviewProfiles.ReducedMotion;
   int updates=0;ExclusiveInput assigned=null;KeyboardState keys=default;GamepadState gs=default;MouseState ms=default;
   IEnumerator Tap(Key key,GamepadButton button){keys=pad?default:new KeyboardState(key);gs=pad?new GamepadState().WithButton(button):default;for(int n=0;n<5;n++)yield return null;keys=default;gs=default;for(int n=0;n<5;n++)yield return null;yield return new WaitForSecondsRealtime(.28f);if(Menu)File.AppendAllText(EvidenceFile("faro-input-trace.txt"),key+" updates="+updates+" focus="+typeof(R04Menu).GetField("focus",Flags).GetValue(Menu)+" page="+typeof(R04Menu).GetField("page",Flags).GetValue(Menu)+" enabled="+Menu.enabled+"\n");}
   try{
    SessionState.SetBool(FaroReview.Key,true);ReviewProfiles.Direct();EditorSceneManager.OpenScene(R04Menu.ScenePath,OpenSceneMode.Single);yield return new EnterPlayMode(false);Assert.IsTrue(Application.isPlaying,"Harness must have entered live Play");double waitMenu=EditorApplication.timeSinceStartup+20;while((!Menu||Menu.Input==null)&&EditorApplication.timeSinceStartup<waitMenu)yield return null;Assert.IsNotNull(Menu);Assert.IsTrue(Menu.enabled,Menu.Error);Assert.IsNotNull(Menu.Input,Menu.Error);Assert.IsTrue(Menu.Input.Map.enabled);EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
    previous=InputSystem.settings;settings=UnityEngine.Object.Instantiate(previous);settings.hideFlags=HideFlags.HideAndDontSave;settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;InputSystem.settings=settings;
    keyboard=InputSystem.AddDevice<Keyboard>();gamepad=InputSystem.AddDevice<Gamepad>();mouse=InputSystem.AddDevice<Mouse>();
    feed=()=>{if(InputState.currentUpdateType!=InputUpdateType.Dynamic)return;updates++;var input=Menu?Menu.Input:Host?Host.Input:null;if(input!=null&&input!=assigned){input.Map.devices=new InputDevice[]{keyboard,mouse,gamepad};assigned=input;}InputSystem.QueueStateEvent(keyboard,keys);InputSystem.QueueStateEvent(gamepad,gs);InputSystem.QueueStateEvent(mouse,ms);};InputSystem.onBeforeUpdate+=feed;
    for(int n=0;n<5;n++)yield return null;
    yield return Tap(Key.DownArrow,GamepadButton.DpadDown);yield return Tap(Key.DownArrow,GamepadButton.DpadDown);yield return Tap(Key.Enter,GamepadButton.South);
    Assert.AreEqual("options",typeof(R04Menu).GetField("page",Flags).GetValue(Menu));float volume=ReviewProfiles.Master;yield return Tap(Key.RightArrow,GamepadButton.DpadRight);Assert.Greater(ReviewProfiles.Master,volume);
    yield return Tap(Key.DownArrow,GamepadButton.DpadDown);float ambience=ReviewProfiles.Ambience;yield return Tap(Key.RightArrow,GamepadButton.DpadRight);Assert.Greater(ReviewProfiles.Ambience,ambience);yield return Tap(Key.DownArrow,GamepadButton.DpadDown);float effectVolume=ReviewProfiles.Effects;yield return Tap(Key.RightArrow,GamepadButton.DpadRight);Assert.Greater(ReviewProfiles.Effects,effectVolume);yield return Tap(Key.DownArrow,GamepadButton.DpadDown);bool before=ReviewProfiles.ReducedMotion;yield return Tap(Key.Enter,GamepadButton.South);Assert.AreNotEqual(before,ReviewProfiles.ReducedMotion);
    yield return Tap(Key.DownArrow,GamepadButton.DpadDown);yield return Tap(Key.RightArrow,GamepadButton.DpadRight);Assert.Greater(ReviewProfiles.TextScale,1);
    yield return Tap(Key.Escape,GamepadButton.East);yield return Tap(Key.Enter,GamepadButton.South);yield return Tap(Key.Enter,GamepadButton.South);double hostDeadline=EditorApplication.timeSinceStartup+20;while((!Host||!Host.Ready)&&EditorApplication.timeSinceStartup<hostDeadline)yield return null;Assert.IsTrue(Host&&Host.Ready,Host?Host.Error:"missing host");var h=Host;var s=h.Session;s.SetPaused(false);
    Assert.IsTrue(TravesiaReview.Selected);Assert.IsTrue(s.Pulso);Assert.AreEqual(38,WorldGraph.EvolutionSpaces.Length);
    var atlas=(System.Collections.Generic.Dictionary<string,Sprite[]>)typeof(R04Presentation).GetField("actorAtlas",Flags).GetValue(h.Presentation);int resident=0;foreach(var cell in atlas["miga"])if(cell)resident++;Assert.AreEqual(atlas["miga"].Length,resident,"Final candidate retains the original eager atlas after the C02 timing comparison");
    var get=typeof(R04Presentation).GetMethod("ActorSprite",Flags);var texture=Resources.Load<Texture2D>("NoSpark/Renacimiento/Pulso/Actors/miga");for(int y=0;y<texture.height/64;y++)for(int x=0;x<texture.width/64;x++){var sprite=(Sprite)get.Invoke(h.Presentation,new object[]{"miga",x,y,false});Assert.AreSame(texture,sprite.texture);Assert.AreEqual(new Rect(x*64,texture.height-(y+1)*64,64,64),sprite.rect);Assert.AreEqual(new Vector2(32,64*.22f),sprite.pivot);Assert.AreEqual(48,sprite.pixelsPerUnit);Assert.AreSame(sprite,get.Invoke(h.Presentation,new object[]{"miga",x,y,false}));}

    for(int n=0;n<5;n++)yield return null;V start=s.Combat.Player.Position;keys=pad?default:new KeyboardState(Key.D);gs=pad?new GamepadState{leftStick=Vector2.right}:default;for(int n=0;n<12;n++)yield return null;keys=default;gs=default;for(int n=0;n<5;n++)yield return null;Assert.Greater(s.Combat.Player.Position.x,start.x);
    var needle=s.Combat.Needle.Kind;yield return Tap(Key.V,GamepadButton.RightStick);Assert.AreNotEqual(needle,s.Combat.Needle.Kind);
    yield return Tap(Key.M,GamepadButton.Select);Assert.IsTrue(h.Presentation.Modal);yield return Tap(Key.Escape,GamepadButton.East);Assert.IsFalse(h.Presentation.Modal);
    yield return Tap(Key.Escape,GamepadButton.Start);Assert.IsTrue(s.Paused);long tick=s.Tick;float elapsed=s.Combat.Elapsed;yield return Tap(Key.DownArrow,GamepadButton.DpadDown);volume=ReviewProfiles.Master;yield return Tap(Key.LeftArrow,GamepadButton.DpadLeft);Assert.Less(ReviewProfiles.Master,volume);Assert.AreEqual(tick,s.Tick);Assert.AreEqual(elapsed,s.Combat.Elapsed);
    yield return Tap(Key.Escape,GamepadButton.Start);Assert.IsFalse(s.Paused);keys=pad?default:new KeyboardState(Key.D);gs=pad?new GamepadState{leftStick=Vector2.right}:default;int travelFrames=0;while(s.Combat.Player.Position.x<7.8f&&travelFrames++<600)yield return null;keys=default;gs=default;for(int n=0;n<5;n++)yield return null;yield return Tap(Key.E,GamepadButton.West);for(int n=0;n<10;n++)yield return null;Assert.AreEqual(StableIds.Encounter,s.State.Temporary.Space,"Door crossed with ordinary movement and interaction, no Travel/teleport");
    yield return Tap(Key.Space,GamepadButton.South);Assert.Greater(s.Combat.DodgeCooldown,0,"Mapped keyboard/gamepad dodge must be accepted in the live encounter");
    ms=new MouseState{position=new Vector2(Screen.width*.6f,Screen.height*.5f)}.WithButton(MouseButton.Left,!pad);gs=pad?new GamepadState{rightStick=Vector2.up,rightTrigger=1}:default;bool attacked=false;
    for(int n=0;n<16;n++){attacked|=s.Combat.Needle.Phase!=NeedlePhase.Ready;yield return null;}Assert.IsTrue(attacked,"Actual mapped mouse or gamepad trigger must attack in encounter");Assert.Greater(s.Combat.Player.Aim.sqrMagnitude,.9f);ms=default;gs=default;
    yield return Tap(Key.Escape,GamepadButton.Start);Assert.IsTrue(s.Paused);for(int row=0;row<6;row++)yield return Tap(Key.DownArrow,GamepadButton.DpadDown);yield return Tap(Key.Enter,GamepadButton.South);Assert.IsNotNull(Menu);
    File.WriteAllText(EvidenceFile("faro-controls-"+(pad?"virtual-gamepad":"keyboard-mouse")+".json"),"{\"passed\":true,\"virtualDevices\":true,\"physicalGamepad\":false,\"menuOptions\":true,\"movement\":true,\"legitimateSwap\":true,\"map\":true,\"pauseOptionsFrozen\":true,\"actualCombatInput\":true,\"mappedDodgeAccepted\":true}");
   }finally{
    if(feed!=null)InputSystem.onBeforeUpdate-=feed;if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);if(gamepad!=null&&gamepad.added)InputSystem.RemoveDevice(gamepad);if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);if(previous)InputSystem.settings=previous;if(settings)UnityEngine.Object.DestroyImmediate(settings);if(Host)Host.ReleaseForReview();ReviewProfiles.Master=master;ReviewProfiles.Ambience=amb;ReviewProfiles.Effects=effects;ReviewProfiles.TextScale=text;ReviewProfiles.ReducedMotion=reduced;SessionState.SetBool(FaroReview.Key,false);ReviewProfiles.Direct();
   }
   yield return new ExitPlayMode();
  }
 }
}
