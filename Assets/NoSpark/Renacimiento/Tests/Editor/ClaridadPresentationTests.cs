using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests {
 public sealed class ClaridadPresentationTests:ReviewTestScope {
  [UnityTest] public IEnumerator ClearLearningStatesAtBothResolutions(){
   string output="D:/Unity/OperacionTrama/Fase5/evidencias/legacy-c04/evidencias/lectura-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");Directory.CreateDirectory(output);
   R01Host h=null;float time=Time.timeScale,volume=AudioListener.volume,text=ReviewProfiles.TextScale;bool reduced=ReviewProfiles.ReducedMotion,selected=SessionState.GetBool(CosturaReview.Key,false);
   try{
    string fixture=CosturaContractTests.Folder();using(var r=new FixtureRepository(fixture,WorldGraph.CosturaContent))r.Commit(CosturaContractTests.Prepared(),0);
    SessionState.SetBool(CosturaReview.Key,true);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=fixture;yield return new EnterPlayMode(false);
    h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"no host");h.enabled=false;h.Input.Map.Disable();Time.timeScale=0;AudioListener.volume=0;
    var physics=(UnityPhysics)typeof(R01Host).GetField("physics",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(h);
    foreach(string scene in new[]{"entrada","eleccion","ciclo","carro","carro-marcha","carro-estacion","pantalla","ocupada","pinza","acuerdo","guardian-A","guardian-B","servicio"}){
     h.Session.Dispose();string room=scene=="entrada"||scene=="eleccion"||scene=="ciclo"?WorldGraph.CosturaDestinations:scene.StartsWith("carro")||scene=="pantalla"||scene=="ocupada"||scene=="pinza"?WorldGraph.CosturaScreens:scene=="acuerdo"?WorldGraph.CosturaAgreement:scene=="servicio"?WorldGraph.CosturaContinuation:WorldGraph.CosturaGuardian;
     int stage=room==WorldGraph.CosturaDestinations?0:room==WorldGraph.CosturaScreens?1:room==WorldGraph.CosturaAgreement?2:3;
     var d=CosturaContractTests.Prepared(room,stage);if(scene=="servicio"){d=CosturaContractTests.Prepared(WorldGraph.CosturaContinuation,4);d.Restorations=Array.FindAll(d.Restorations,x=>x!=WorldGraph.CosturaRelay);d.UnlockedRoutes=Array.FindAll(d.UnlockedRoutes,x=>x!=WorldGraph.CosturaRelay);}
     var repo=new FixtureRepository(CosturaContractTests.Folder(),WorldGraph.CosturaContent);repo.Commit(d,0);var s=new GameSession(physics,repo,costura:true);typeof(R01Host).GetProperty("Session").SetValue(h,s);h.SendMessage("Rebuild");s.Changed+=fact=>h.Presentation.Fact(fact);s.SetPaused(false);var c=s.Combat;
     Assert.AreEqual("",typeof(R04Presentation).GetField("finalMessage",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(h.Presentation),"A new room must not retain the previous room's instruction");
     c.Player.Position=room==WorldGraph.CosturaDestinations?new V(-10.5f,0):new V(-1,-2.7f);
     if(scene=="eleccion"||scene=="ciclo"){c.Player.Position=GameSession.CosturaCluePosition;Assert.IsTrue(s.Interact());c.Player.Position=GameSession.CosturaClothPosition;Assert.IsTrue(s.PrepareCosturaPriority(2));if(scene=="ciclo"){c.Player.Position=GameSession.CosturaDesk;Assert.IsTrue(s.Interact());CosturaContractTests.Wait(s,15);Assert.IsTrue(s.Interact());CosturaContractTests.Wait(s,45);}}
     if(scene.StartsWith("carro")){
      c.Player.Position=c.CartPosition+new V(-1,0);if(scene!="carro"){Assert.IsTrue(s.Interact());CosturaContractTests.Wait(s,15);Assert.IsTrue(s.Interact());CosturaContractTests.Wait(s,scene=="carro-marcha"?55:145);}
     }
     if(scene=="ocupada")c.Enemies[0].Position=c.ScreenCenter;
     if(scene=="pinza"){
      c.Enemies.Single(e=>e.Role==EnemyRole.Shuttle).Health=0;Assert.IsTrue(c.TryRotateCostura());c.Player.Position=new V(-6,2.8f);
      for(int i=0;i<1000&&c.StapledReceiver=="";i++)c.Step(.02f,default);Assert.AreNotEqual("",c.StapledReceiver);
     }
     if(scene.StartsWith("guardian")){
      var g=c.Enemies.Single(e=>e.Role==EnemyRole.LoadDistributor);if(scene=="guardian-B"){c.Player.Position=new V(-8,0);Assert.IsTrue(c.TryRotateCostura());g.Position=new V(2,5);g.PatternStep=1;g.Health=1;}
      g.AttackState=3;g.Recovery=3;g.Aim=scene=="guardian-A"?new V(-1,0):new V(0,-1);c.Player.Position=g.Position+new V(-3,-1);
     }
     if(scene=="acuerdo"||scene=="servicio")c.Player.Position=GameSession.CosturaDesk;
     h.SendMessage("Paint");h.Presentation.Tick(0);string before=FixtureRepository.Encode(s.State);long tick=s.Tick;
     foreach(bool mode in scene=="pantalla"||scene=="guardian-B"?new[]{false,true}:new[]{false}){
      ReviewProfiles.ReducedMotion=mode;ReviewProfiles.TextScale=mode?1.15f:1;h.Presentation.Tick(0);
      yield return DistrictPresentationTests.Capture(h,output,scene+(mode?"-reducido":"-normal"));h.enabled=false;h.Input.Map.Disable();s.SetPaused(false);
      Assert.AreEqual(before,FixtureRepository.Encode(s.State));Assert.AreEqual(tick,s.Tick);
     }
    }
    File.WriteAllText(output+"/result.json","{\"passed\":true,\"states\":13,\"captures\":30,\"preparedFixture\":true,\"ordinaryCampaign\":false,\"humanApproval\":false}");
    h.ReleaseForReview();yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();h=null;
   }finally{if(h)h.ReleaseForReview();R01Host.FixtureOverride=null;SessionState.SetBool(CosturaReview.Key,selected);ReviewProfiles.TextScale=text;ReviewProfiles.ReducedMotion=reduced;Time.timeScale=time;AudioListener.volume=volume;}
  }
 }
}
