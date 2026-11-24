using System;
using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class DespertarUiTests : ReviewTestScope
    {
        [UnityTest] public IEnumerator FeedbackProjectsFactsWithoutChangingRulesAndReleasesResources()
        {
            bool before=SessionState.GetBool("NoSpark.Despertar.Enabled",false);SessionState.SetBool("NoSpark.Despertar.Enabled",true);
            EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);yield return new EnterPlayMode(false);
            var h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready);h.enabled=false;var s=h.Session;s.SetPaused(false);Assert.IsTrue(s.Travel(StableIds.Encounter));h.SendMessage("Rebuild");
            try{
                var e=s.Combat.Enemies[0];float hp=e.Health;int n=h.Presentation.FeedbackCount;
                s.Combat.DamageEnemy(e,14);Assert.Greater(h.Presentation.FeedbackCount,n);StringAssert.Contains("Impacto",h.Presentation.FeedbackText);Assert.AreEqual(hp-14,e.Health);
                s.Combat.Player.Position=new V(-7,3.5f);s.Step(.02f,new FrameInput{Pulse=true,Aim=new V(-1,0)});s.Step(.14f,default);StringAssert.Contains("sin contacto",h.Presentation.FeedbackText);
                Assert.IsFalse(s.Combat.Request(CommandKind.Pulse));StringAssert.Contains("recarga",h.Presentation.FeedbackText);
                ReviewProfiles.ReducedMotion=true;h.Presentation.Tick(.02f);Assert.IsTrue(h.Presentation.Audio.AcceptedCues>0);
                s.SetPaused(true);int suppressed=h.Presentation.Audio.SuppressedCues;h.Presentation.Audio.Cue("NoSpark/Renacimiento/Audio/Cues/ui_confirm");Assert.Greater(h.Presentation.Audio.SuppressedCues,suppressed);
                h.ReleaseForReview();Assert.IsTrue(h.ResourcesReleased);Assert.AreEqual(0,h.Presentation.Audio.ActiveVoices);
            }finally{ReviewProfiles.ReducedMotion=false;SessionState.SetBool("NoSpark.Despertar.Enabled",before);}
            yield return new ExitPlayMode();
        }
        [UnityTest] public IEnumerator VisualMapUsesKeyboardAndGamepadAndFreezesCombatClock()
        {
            bool before=SessionState.GetBool("NoSpark.Despertar.Enabled",false);SessionState.SetBool("NoSpark.Despertar.Enabled",true);
            EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);yield return new EnterPlayMode(false);
            var host=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(host&&host.Ready,host?host.Error:"Host missing");
            var keyboard=InputSystem.AddDevice<Keyboard>();var pad=InputSystem.AddDevice<Gamepad>();var prior=InputSystem.settings;var settings=UnityEngine.Object.Instantiate(prior);
            settings.hideFlags=HideFlags.HideAndDontSave;settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;InputSystem.settings=settings;
            KeyboardState keys=default;GamepadState buttons=default;int updates=0;
            Action feed=()=>{if(InputState.currentUpdateType==InputUpdateType.Dynamic){InputSystem.QueueStateEvent(keyboard,keys);InputSystem.QueueStateEvent(pad,buttons);updates++;}};InputSystem.onBeforeUpdate+=feed;
            try{
                host.Input.Map.devices=new InputDevice[]{keyboard,pad};host.Session.SetPaused(false);Assert.IsTrue(host.Session.Travel(StableIds.Encounter));
                int n=updates;while(updates<n+4)yield return null;keys=new KeyboardState(Key.M);n=updates;while(updates<n+4)yield return null;
                Assert.IsTrue(host.Presentation.Modal);Assert.IsTrue(host.Session.Paused);long tick=host.Session.Tick;
                keys=default;n=updates;while(updates<n+6)yield return null;Assert.AreEqual(tick,host.Session.Tick);
                buttons=new GamepadState().WithButton(GamepadButton.Select);n=updates;while(updates<n+4)yield return null;Assert.IsFalse(host.Presentation.Modal);Assert.IsFalse(host.Session.Paused);
                buttons=default;n=updates;while(updates<n+4)yield return null;Assert.Greater(host.Session.Tick,tick);
            }finally{host.Input.Map.devices=null;InputSystem.onBeforeUpdate-=feed;InputSystem.RemoveDevice(keyboard);InputSystem.RemoveDevice(pad);InputSystem.settings=prior;UnityEngine.Object.Destroy(settings);SessionState.SetBool("NoSpark.Despertar.Enabled",before);}
            yield return new ExitPlayMode();
        }
    }
}
