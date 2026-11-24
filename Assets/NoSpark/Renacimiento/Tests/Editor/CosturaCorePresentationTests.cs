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
 public sealed class CosturaCorePresentationTests:ReviewTestScope {
  [UnityTest] public IEnumerator EightRoomsAndServiceBeforeAfterAtTwoResolutions()=>CaptureRooms(new[]{"T01-retales","T02-marcas","T03-ensayo","T03-encaje","T04-reparto","T05-pantallas","T06-acuerdo","T07-guardian","T08-antes","T08-servicio"});
  [UnityTest] public IEnumerator ClothAtEntryAndContinuationAtReadableScale()=>CaptureRooms(new[]{"T01-retales","T08-antes","T08-servicio"});
  IEnumerator CaptureRooms(string[] names){
   string output="D:/Unity/OperacionTrama/Fase5/evidencias/presentacion-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");Directory.CreateDirectory(output);
   R01Host h=null;float time=Time.timeScale,volume=AudioListener.volume,text=ReviewProfiles.TextScale;bool reduced=ReviewProfiles.ReducedMotion,selected=SessionState.GetBool(CosturaReview.Key,false);
   try{
    string fixture=CosturaContractTests.Folder();using(var r=new FixtureRepository(fixture,WorldGraph.CosturaContent))r.Commit(CosturaCoreContractTests.BeforeEntry(),0);
    SessionState.SetBool(CosturaReview.Key,true);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=fixture;yield return new EnterPlayMode(false);
    h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"no host");h.enabled=false;h.Input.Map.Disable();Time.timeScale=0;AudioListener.volume=0;
    var physics=(UnityPhysics)typeof(R01Host).GetField("physics",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(h);
    int captures=0;
    foreach(string name in names){
     h.Session.Dispose();string room="candidate.trama1.space."+name.Substring(1,2);SaveData d;
     if(name.StartsWith("T01")||name.StartsWith("T02")){
      d=CosturaCoreContractTests.BeforeEntry();d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,WorldGraph.CosturaEntrance);if(name.StartsWith("T02"))d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,WorldGraph.CosturaGallery);
     }else d=CosturaContractTests.Prepared(room,room==WorldGraph.CosturaWorkshop||room==WorldGraph.CosturaDestinations?0:room==WorldGraph.CosturaScreens?1:room==WorldGraph.CosturaAgreement?2:room==WorldGraph.CosturaGuardian?3:4);
     if(name=="T08-antes"){d.Restorations=Array.FindAll(d.Restorations,x=>x!=WorldGraph.CosturaRelay);d.UnlockedRoutes=Array.FindAll(d.UnlockedRoutes,x=>x!=WorldGraph.CosturaRelay);}
     d.Temporary.Space=d.Checkpoint=room;d.Temporary.EncounterCleared=WorldGraph.Has(d.ClearedSpaces,room);d.Revision=0;Assert.IsTrue(d.Valid(),name);
     var repo=new FixtureRepository(CosturaContractTests.Folder(),WorldGraph.CosturaContent);repo.Commit(d,0);var s=new GameSession(physics,repo,costura:true);typeof(R01Host).GetProperty("Session").SetValue(h,s);h.SendMessage("Rebuild");s.Changed+=fact=>h.Presentation.Fact(fact);s.SetPaused(false);var c=s.Combat;
     c.Player.Position=new V(-9,0);if(name=="T03-encaje")Assert.IsTrue(c.TryRotateCostura());
     h.SendMessage("Paint");h.Presentation.Tick(0);string before=FixtureRepository.Encode(s.State);long tick=s.Tick;
     foreach(bool mode in new[]{false,true}){
      ReviewProfiles.ReducedMotion=mode;ReviewProfiles.TextScale=mode?1.4f:1;h.Presentation.Tick(0);
      yield return DistrictPresentationTests.Capture(h,output,name+(mode?"-reducido-texto-max":"-normal"));captures+=2;h.enabled=false;h.Input.Map.Disable();s.SetPaused(false);
      Assert.AreEqual(before,FixtureRepository.Encode(s.State));Assert.AreEqual(tick,s.Tick);
     }
    }
    File.WriteAllText(output+"/result.json","{\"passed\":true,\"states\":"+names.Length+",\"captures\":"+captures+",\"preparedFixture\":true,\"ordinaryCampaign\":false,\"humanApproval\":false}");
    h.ReleaseForReview();yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();h=null;
   }finally{if(h)h.ReleaseForReview();R01Host.FixtureOverride=null;SessionState.SetBool(CosturaReview.Key,selected);ReviewProfiles.TextScale=text;ReviewProfiles.ReducedMotion=reduced;Time.timeScale=time;AudioListener.volume=volume;}
  }
 }
}
