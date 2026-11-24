using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests {
 public sealed class TesituraPresentationTests:ReviewTestScope {
  [UnityTest] public IEnumerator CosturaToOptionalTransitionsReleasePreviousScreenRenderers(){
   R01Host h=null;bool selected=SessionState.GetBool(TesituraReview.Key,false);float time=Time.timeScale;
   try{
    string fixture=TesituraContractTests.Folder();using(var r=new FixtureRepository(fixture,WorldGraph.TesituraContent))r.Commit(TesituraContractTests.Prepared(),0);
    SessionState.SetBool(TesituraReview.Key,true);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=fixture;yield return new EnterPlayMode(false);
    h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready);h.enabled=false;h.Input.Map.Disable();Time.timeScale=0;
    var physics=(UnityPhysics)typeof(R01Host).GetField("physics",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(h);
    foreach(string room in new[]{WorldGraph.CosturaScreens,WorldGraph.CosturaAttic,WorldGraph.CosturaWorkshop,WorldGraph.CosturaKiln,WorldGraph.CosturaScreens,WorldGraph.CosturaLookout,WorldGraph.CosturaAgreement,WorldGraph.CosturaNote,WorldGraph.CosturaGallery,WorldGraph.CosturaAttic}){
     h.Session.Dispose();var d=TesituraContractTests.Prepared(room,true);var r=new FixtureRepository(TesituraContractTests.Folder(),WorldGraph.TesituraContent);r.Commit(d,0);var s=new GameSession(physics,r,tesitura:true);typeof(R01Host).GetProperty("Session").SetValue(h,s);h.SendMessage("Rebuild");h.enabled=false;
     // Let Unity actually destroy the previous room before reading the same presenter again.
     yield return null;yield return null;string before=FixtureRepository.Encode(s.State);h.Presentation.Tick(.02f);
     if(WorldGraph.TesituraSpace(room))foreach(string field in new[]{"claridadWheels","claridadArmor","claridadRails"}){
      var renderers=(ICollection)typeof(R04Presentation).GetField(field,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(h.Presentation);Assert.AreEqual(0,renderers.Count,room+" retains "+field);
     }
     Assert.AreEqual(before,FixtureRepository.Encode(s.State));
    }
    h.ReleaseForReview();yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();h=null;
   }finally{if(h)h.ReleaseForReview();R01Host.FixtureOverride=null;SessionState.SetBool(TesituraReview.Key,selected);Time.timeScale=time;}
  }
  [UnityTest] public IEnumerator OptionalRoomsAndSharedWorkUseRealProjectionAndAccessibleDoors(){
   string output="D:/Unity/OperacionTesitura/comparativas/"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");Directory.CreateDirectory(output);R01Host h=null;bool selected=SessionState.GetBool(TesituraReview.Key,false),reduced=ReviewProfiles.ReducedMotion;float time=Time.timeScale,text=ReviewProfiles.TextScale;var doors=new List<string>();
   try{
    string fixture=TesituraContractTests.Folder();using(var r=new FixtureRepository(fixture,WorldGraph.TesituraContent))r.Commit(TesituraContractTests.Prepared(),0);
    SessionState.SetBool(TesituraReview.Key,true);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=fixture;yield return new EnterPlayMode(false);
    h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"No host");h.enabled=false;h.Input.Map.Disable();Time.timeScale=0;
    var physics=(UnityPhysics)typeof(R01Host).GetField("physics",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(h);
    foreach(string room in new[]{WorldGraph.CosturaAttic,WorldGraph.CosturaKiln,WorldGraph.CosturaLookout,WorldGraph.CosturaNote,StableIds.Bank,StableIds.Beyond,WorldGraph.FoundryEntry,WorldGraph.Delivery,WorldGraph.Rim,WorldGraph.EchoWorkshop,WorldGraph.CosturaContinuation,WorldGraph.Relay}){
     foreach(bool after in new[]{false,true}){
      h.Session.Dispose();var d=TesituraContractTests.Prepared(room,true);d.Revision=0;
      if(after){d.DiscoveredSpaces=WorldGraph.TesituraSpaces.Select(n=>n.Id).ToArray();d.ClearedSpaces=WorldGraph.TesituraSpaces.Where(n=>n.Encounter).Select(n=>n.Id).ToArray();foreach(string f in WorldGraph.TesituraFindings)ExpansionContractTests.Service(d,f);d.Temporary.EncounterCleared=WorldGraph.Has(d.ClearedSpaces,room);}
      Assert.IsTrue(d.Valid(),room);var r=new FixtureRepository(TesituraContractTests.Folder(),WorldGraph.TesituraContent);r.Commit(d,0);var s=new GameSession(physics,r,tesitura:true);typeof(R01Host).GetProperty("Session").SetValue(h,s);h.SendMessage("Rebuild");s.Changed+=f=>h.Presentation.Fact(f);s.SetPaused(false);
      if(after&&WorldGraph.TesituraSpace(room)){if(room==WorldGraph.CosturaLookout)s.Combat.Player.Position=GameSession.TesituraLookTrace+new V(-1.5f,0);else s.Combat.Player.Position=GameSession.TesituraFirst;}
      else s.Combat.Player.Position=WorldGraph.TesituraSpace(room)?new V(-9,0):s.TesituraRegionPoint;
      if(after&&s.TesituraRegionRoom)s.Interact();h.SendMessage("Paint");h.Presentation.Tick(.7f);string before=FixtureRepository.Encode(s.State);long tick=s.Tick;
      ReviewProfiles.ReducedMotion=after;ReviewProfiles.TextScale=after?1.4f:1;yield return DistrictPresentationTests.Capture(h,output,room+(after?"-uso-reducido":"-antes"));h.enabled=false;h.Input.Map.Disable();s.SetPaused(false);Assert.AreEqual(before,FixtureRepository.Encode(s.State));Assert.AreEqual(tick,s.Tick);
      if(after&&WorldGraph.TesituraSpace(room)){
       // Deliberate prepared layout audit, independent of the representative Windows campaign.
       var driver=new CosturaDriver(h,output);foreach(var edge in s.Connections.Where(e=>e.From==room)){
        driver.Move(edge.Door);Assert.Less(V.Distance(s.Combat.Player.Position,edge.Door),.2f);doors.Add(edge.Id);driver.Move(new V(-9,0));
       }
      }
     }
    }
    File.WriteAllText(output+"/result.json",JsonUtility.ToJson(new Receipt{passed=true,doorApproaches=doors.ToArray()},true));h.ReleaseForReview();yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();h=null;
   }finally{if(h)h.ReleaseForReview();R01Host.FixtureOverride=null;SessionState.SetBool(TesituraReview.Key,selected);ReviewProfiles.ReducedMotion=reduced;ReviewProfiles.TextScale=text;Time.timeScale=time;}
  }
  [Serializable] sealed class Receipt {public bool passed;public string[] doorApproaches;public bool preparedFixtures=true,renderWrites=false,humanApproval=false;}
 }
}
