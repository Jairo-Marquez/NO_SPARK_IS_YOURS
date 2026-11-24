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
    public sealed class V05InputTests:ReviewTestScope
    {
        [UnityTest] public IEnumerator TesaKeyboardPriorityAndMovementFixture()=>Run(false);
        [UnityTest] public IEnumerator TesaGamepadPriorityAndMovementFixture()=>Run(true);
        static IEnumerator Run(bool pad)
        {
            bool oldN=SessionState.GetBool("NoSpark.Vinculo.V05",false);bool previous=SessionState.GetBool("NoSpark.Vinculo.V01",false);R01Host h=null;Keyboard keyboard=null;Gamepad gamepad=null;Mouse mouse=null;InputSettings settings=null,oldSettings=null;Action feed=null;
            string output="D:/Unity/OperacionVinculo/V05/evidencias/input-fixture-"+(pad?"pad-":"keyboard-")+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);
            try{
                SessionState.SetBool("NoSpark.Vinculo.V05",true);SessionState.SetBool("NoSpark.Vinculo.V01",true);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=Path.Combine(FixtureRepository.AllowedRoot,"v01-input");
                yield return new EnterPlayMode(false);h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"No host");var s=h.Session;s.SetPaused(false);
                oldSettings=InputSystem.settings;settings=UnityEngine.Object.Instantiate(oldSettings);settings.hideFlags=HideFlags.HideAndDontSave;settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;InputSystem.settings=settings;
                keyboard=InputSystem.AddDevice<Keyboard>();gamepad=InputSystem.AddDevice<Gamepad>();mouse=InputSystem.AddDevice<Mouse>();h.Input.Map.devices=new InputDevice[]{keyboard,gamepad,mouse};
                bool interact=false,move=false;KeyboardState keys=default;
                feed=()=>{if(InputState.currentUpdateType!=InputUpdateType.Dynamic)return;InputSystem.QueueStateEvent(keyboard,keys);InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(350,350)});InputSystem.QueueStateEvent(gamepad,new GamepadState{leftStick=pad&&move?Vector2.right:Vector2.zero}.WithButton(GamepadButton.X,pad&&interact));};InputSystem.onBeforeUpdate+=feed;
                s.Combat.Player.Position=GameSession.TesaPosition+new V(-.6f,0);int attention=0,transfers=0,travels=0;
                s.Changed+=f=>{if(f.Kind=="tesa.attention")attention++;if(f.Kind=="transfer.accepted")transfers++;if(f.Kind=="travel.confirmed")travels++;};
                for(int i=0;i<8;i++)yield return null;s.SetPaused(false);int initialFrame=Time.frameCount;long tick=s.Tick;
                interact=true;keys=!pad?new KeyboardState(Key.E):default;for(int i=0;i<6;i++)yield return null;
                interact=false;keys=default;for(int i=0;i<6;i++)yield return null;
                Assert.AreEqual(1,attention);Assert.AreEqual(0,transfers);Assert.AreEqual(0,travels);Assert.IsTrue(s.TesaReading);Assert.AreEqual(TesaPose.Stopped,s.TesaState);Assert.IsFalse(h.Presentation.Modal);
                V start=s.Combat.Player.Position;move=true;keys=!pad?new KeyboardState(Key.D):default;for(int i=0;i<7;i++)yield return null;move=false;keys=default;
                Assert.Greater(s.Combat.Player.Position.x,start.x);Assert.AreEqual(s.NearTesa,s.TesaReading);Assert.AreEqual(TesaPose.Stopped,s.TesaState);Assert.Greater(Time.frameCount,initialFrame);Assert.Greater(s.Tick,tick);
                if(!pad){
                    keys=new KeyboardState(Key.K);for(int i=0;i<4;i++)yield return null;keys=default;for(int i=0;i<4;i++)yield return null;Assert.IsTrue(h.Presentation.Modal);
                    keys=new KeyboardState(Key.Enter);for(int i=0;i<4;i++)yield return null;keys=default;for(int i=0;i<4;i++)yield return null;Assert.IsFalse(h.Presentation.Modal);
                    keys=new KeyboardState(Key.M);for(int i=0;i<4;i++)yield return null;keys=default;for(int i=0;i<4;i++)yield return null;Assert.IsTrue(h.Presentation.Modal);
                    keys=new KeyboardState(Key.M);for(int i=0;i<4;i++)yield return null;keys=default;for(int i=0;i<4;i++)yield return null;Assert.IsFalse(h.Presentation.Modal);
                    keys=new KeyboardState(Key.Escape);for(int i=0;i<4;i++)yield return null;keys=default;for(int i=0;i<4;i++)yield return null;Assert.IsTrue(s.Paused);h.ResumeFromUI();Assert.IsFalse(s.Paused);
                }
                File.WriteAllText(output+"/result.json","{\"passed\":true,\"fixture\":true,\"virtualInput\":true,\"human\":false,\"oneInteraction\":true,\"readingTracksProximity\":true,\"ticksAdvance\":true}");
                h.ReleaseForReview();yield return new ExitPlayMode();
            }finally{
                if(feed!=null)InputSystem.onBeforeUpdate-=feed;if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);if(gamepad!=null&&gamepad.added)InputSystem.RemoveDevice(gamepad);if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);
                if(oldSettings)InputSystem.settings=oldSettings;if(settings)UnityEngine.Object.DestroyImmediate(settings);if(h)h.ReleaseForReview();R01Host.FixtureOverride=null;SessionState.SetBool("NoSpark.Vinculo.V05",oldN);SessionState.SetBool("NoSpark.Vinculo.V01",previous);
            }
        }
    }
}
