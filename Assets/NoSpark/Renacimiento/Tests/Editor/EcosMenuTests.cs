using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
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
    public sealed class EcosMenuTests:ReviewTestScope
    {
        [TearDown] public void ClearEdition(){SessionState.SetBool(EcosReview.Key,false);SessionState.SetBool(IntegrationReview.Key,false);}
        [UnityTest] public IEnumerator ThreeMenuNewContinueCycles()
        {
            var output="D:/Unity/OperacionEcos/E05/evidencias/menu-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);var rows=new List<string>();
            SessionState.SetBool(EcosReview.Key,true);SessionState.SetBool(IntegrationReview.Key,true);EditorSceneManager.OpenScene(R04Menu.ScenePath,OpenSceneMode.Single);yield return new EnterPlayMode(false);
            var keyboard=InputSystem.AddDevice<Keyboard>();var pad=InputSystem.AddDevice<Gamepad>();GamepadState padState=default;KeyboardState keys=default;Action feed=()=>{if(InputState.currentUpdateType==InputUpdateType.Dynamic){InputSystem.QueueStateEvent(keyboard,keys);InputSystem.QueueStateEvent(pad,padState);}};InputSystem.onBeforeUpdate+=feed;
            var prior=InputSystem.settings;var settings=UnityEngine.Object.Instantiate(prior);settings.hideFlags=HideFlags.HideAndDontSave;settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;InputSystem.settings=settings;
            try {
                for(int cycle=0;cycle<3;cycle++){
                    var menu=UnityEngine.Object.FindAnyObjectByType<R04Menu>();Assert.IsNotNull(menu);Assert.IsTrue(menu.Input.Map.enabled);if(cycle==0)Assert.IsNull(menu.Available);
                    Assert.IsTrue(menu.StartNew());yield return null;yield return null;
                    var host=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(host&&host.Ready,host?host.Error:"host absent");var s=host.Session;Assert.IsTrue(s.Expansion);Assert.IsTrue(host.Presentation.Integrated&&host.Presentation.PatioActive&&host.Presentation.ActorsActive&&host.Presentation.Audio.Atmospheric);
                    Assert.AreEqual(1,UnityEngine.Object.FindObjectsByType<R01Host>().Length);Assert.AreEqual(18,host.GetComponentsInChildren<AudioSource>().Length);host.Input.Map.devices=new InputDevice[]{keyboard,pad};
                    keys=new KeyboardState(Key.M);yield return null;yield return null;keys=default;yield return null;Assert.IsTrue(host.Presentation.Modal);
                    padState=new GamepadState().WithButton(GamepadButton.East);yield return null;yield return null;padState=default;yield return null;Assert.IsFalse(host.Presentation.Modal);Assert.IsFalse(s.Paused);
                    long start=s.Tick;float x=s.Combat.Player.Position.x;keys=new KeyboardState(Key.D);double end=EditorApplication.timeSinceStartup+3;while(s.Combat.Player.Position.x<x+.2f&&EditorApplication.timeSinceStartup<end)yield return null;keys=default;yield return null;yield return null;
                    Assert.Greater(s.Combat.Player.Position.x,x+.15f);Assert.Greater(s.Tick,start);Assert.IsFalse(s.Paused);string fixture=host.FixturePath;string id=s.Id;
                    rows.Add(JsonUtility.ToJson(new Row{cycle=cycle,kind="new",session=id,tick=s.Tick,fixture=fixture,focus=EditorWindow.focusedWindow?EditorWindow.focusedWindow.GetType().Name:"",sources=18}));
                    host.ReturnToMenu();yield return null;yield return null;menu=UnityEngine.Object.FindAnyObjectByType<R04Menu>();Assert.IsNotNull(menu);Assert.AreEqual(fixture,menu.Available);Assert.AreEqual(0,UnityEngine.Object.FindObjectsByType<R01Host>().Length);
                    Assert.IsTrue(menu.Continue());yield return null;yield return null;host=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(host&&host.Ready);Assert.AreEqual(fixture,host.FixturePath);Assert.AreNotEqual(id,host.Session.Id);Assert.IsTrue(host.Presentation.Integrated);Assert.AreEqual(18,host.GetComponentsInChildren<AudioSource>().Length);
                    long t=host.Session.Tick;yield return new WaitForSeconds(.15f);Assert.Greater(host.Session.Tick,t);Assert.IsTrue(host.Input.Released);rows.Add(JsonUtility.ToJson(new Row{cycle=cycle,kind="continue",session=host.Session.Id,tick=host.Session.Tick,fixture=fixture,sources=18}));host.ReturnToMenu();yield return null;yield return null;
                }
            } finally {keys=default;InputSystem.onBeforeUpdate-=feed;InputSystem.RemoveDevice(keyboard);InputSystem.RemoveDevice(pad);InputSystem.settings=prior;UnityEngine.Object.Destroy(settings);File.WriteAllLines(output+"/cycles.jsonl",rows);}
            yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();SessionState.SetBool(EcosReview.Key,false);SessionState.SetBool(IntegrationReview.Key,false);
        }
        [Serializable] sealed class Row {public int cycle,sources;public string kind,session,fixture,focus;public long tick;}
        [Test] public void EditionAdmissionAndServiceText()
        {
            Assert.IsTrue(ExpansionReview.IsEdition(EcosReview.Product));Assert.AreNotEqual(EcosReview.Product,NavigationReview.Product);EcosReview.ValidateCampaign("D:/synthetic/ecos-qa-contract");Assert.Throws<ArgumentException>(()=>EcosReview.ValidateCampaign("D:/foreign/trama-expansion-qa-t065-contract"));
            Assert.IsTrue(ExpansionReview.IsEdition(EcosReview.Product));EcosReview.ValidateCampaign("D:/synthetic/ecos-qa-contract");Assert.Throws<ArgumentException>(()=>EcosReview.ValidateCampaign("D:/foreign/trama-expansion-qa-old"));
            Assert.IsTrue(ExpansionReview.IsEdition(IntegrationReview.Product));Assert.Throws<ArgumentException>(()=>IntegrationReview.ValidateCampaign("D:/foreign/trama-expansion-qa-old"));
            IntegrationReview.ValidateCampaign("D:/synthetic/trama-expansion-qa-t065-contract");Assert.AreNotEqual(R04Presentation.RestorationText(WorldGraph.Water),R04Presentation.RestorationText(WorldGraph.Irrigation));Assert.IsFalse(R04Presentation.RestorationText(WorldGraph.Heat).Contains("LUZ"));
        }
    }
}
