using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Unity;
using Object=UnityEngine.Object;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class SinergiaS02MenuTests : ReviewTestScope
    {
        static IEnumerator Tap(Action<Key?> set,Key key){set(key);for(int i=0;i<5;i++)yield return null;set(null);for(int i=0;i<5;i++)yield return null;yield return new WaitForSecondsRealtime(.25f);}
        [UnityTest] public IEnumerator ContextualNewBankPauseMenuAndContinue()=>Run();
        static IEnumerator Run()
        {
            int old=UnityEditor.SessionState.GetInt("NoSpark.Sinergia.S02",0);bool oldD=UnityEditor.SessionState.GetBool("NoSpark.Despertar.Enabled",false),oldS=UnityEditor.SessionState.GetBool("NoSpark.Sinergia.S01",false);
            UnityEditor.SessionState.SetInt("NoSpark.Sinergia.S02",1);UnityEditor.SessionState.SetBool("NoSpark.Despertar.Enabled",true);UnityEditor.SessionState.SetBool("NoSpark.Sinergia.S01",true);
            try{
            R01Host.FixtureOverride=null;ReviewProfiles.Direct();EditorSceneManager.OpenScene(R04Menu.ScenePath,OpenSceneMode.Single);yield return new EnterPlayMode(false);
            var prior=InputSystem.settings;var settings=Object.Instantiate(prior);settings.hideFlags=HideFlags.HideAndDontSave;settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;InputSystem.settings=settings;
            var keyboard=InputSystem.AddDevice<Keyboard>();KeyboardState keys=default;InputActionMap last=null;
            Action feed=()=>{if(InputState.currentUpdateType!=InputUpdateType.Dynamic)return;var host=Object.FindAnyObjectByType<R01Host>();var menu=Object.FindAnyObjectByType<R04Menu>();var map=host?host.Input.Map:menu?menu.Input.Map:null;if(map!=null&&!ReferenceEquals(last,map)){last=map;map.devices=new InputDevice[]{keyboard};}InputSystem.QueueStateEvent(keyboard,keys);};InputSystem.onBeforeUpdate+=feed;Action<Key?> set=k=>keys=k.HasValue?new KeyboardState(k.Value):default;
            try{
                yield return Tap(set,Key.Enter);yield return Tap(set,Key.Enter);var host=Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(host&&host.Ready);Assert.IsTrue(host.ContextualControls&&host.Session.SinergiaVentilation);string profile=host.FixturePath;
                yield return Tap(set,Key.K);Assert.IsTrue(host.Presentation.Modal);
                foreach(var pair in new[]{(Key.Digit1,PulseForm.Original),(Key.Digit2,PulseForm.Fan),(Key.Digit3,PulseForm.Wedge)}){yield return Tap(set,pair.Item1);Assert.AreEqual(pair.Item2,host.Session.Combat.Form);}
                yield return Tap(set,Key.Enter);Assert.IsFalse(host.Presentation.Modal);Assert.IsFalse(host.Session.Paused);
                yield return Tap(set,Key.Escape);Assert.IsTrue(host.Session.Paused);yield return Tap(set,Key.DownArrow);yield return Tap(set,Key.Enter);Assert.IsNotNull(Object.FindAnyObjectByType<R04Menu>());Assert.IsNull(Object.FindAnyObjectByType<R01Host>());
                yield return Tap(set,Key.DownArrow);yield return Tap(set,Key.Enter);host=Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(host&&host.Ready);Assert.IsTrue(host.ContextualControls&&host.Session.SinergiaVentilation);Assert.AreEqual(profile,host.FixturePath);Assert.AreEqual(PulseForm.Wedge,host.Session.Combat.Form);Assert.IsFalse(R01Host.HistoricalPresent());
                File.WriteAllText("D:/Unity/OperacionSinergia/S02/evidencias/menu-"+Guid.NewGuid().ToString("N")+".json","{\"passed\":true,\"mode\":\"Virtual keyboard through exclusive input map; not human gameplay\",\"menuNew\":true,\"numericForms\":true,\"bankConfirm\":true,\"pauseReturn\":true,\"continue\":true}");
            }finally{if(last!=null&&last.enabled)last.devices=null;InputSystem.onBeforeUpdate-=feed;InputSystem.RemoveDevice(keyboard);InputSystem.settings=prior;Object.DestroyImmediate(settings);}
            yield return new ExitPlayMode();ReviewProfiles.Direct();
            }finally{UnityEditor.SessionState.SetInt("NoSpark.Sinergia.S02",old);UnityEditor.SessionState.SetBool("NoSpark.Despertar.Enabled",oldD);UnityEditor.SessionState.SetBool("NoSpark.Sinergia.S01",oldS);}
        }
    }
}
