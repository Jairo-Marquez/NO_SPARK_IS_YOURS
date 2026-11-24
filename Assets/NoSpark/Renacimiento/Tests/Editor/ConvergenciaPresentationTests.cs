using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests {
 public sealed class ConvergenciaPresentationTests:ReviewTestScope {
  [UnityTest] public IEnumerator RegionalCompositionAndReadability()=>Capture(false);
  [UnityTest] public IEnumerator ReservoirAndArchiveReadability()=>Capture(true);
  [UnityTest] public IEnumerator FinalArchitecturePlacement()=>Capture(false,true);
  IEnumerator Capture(bool remaining,bool finalLayout=false){
   string stage=SessionState.GetString("NoSpark.Convergencia.CaptureStage","antes");
   string output="D:/Unity/OperacionConvergencia/comparativas/"+stage+"-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");Directory.CreateDirectory(output);
   R01Host h=null;float time=Time.timeScale,volume=AudioListener.volume,text=ReviewProfiles.TextScale;bool reduced=ReviewProfiles.ReducedMotion,selected=SessionState.GetBool(CosturaReview.Key,false);
   var rows=new List<Row>();
   try{
    var full=CosturaContractTests.Prepared(WorldGraph.CosturaGuardian,4,true);full.DiscoveredSpaces=Array.ConvertAll(WorldGraph.CosturaSpaces,n=>n.Id);full.ClearedSpaces=Array.ConvertAll(Array.FindAll(WorldGraph.CosturaSpaces,n=>n.Encounter),n=>n.Id);
    string fixture=CosturaContractTests.Folder();using(var r=new FixtureRepository(fixture,WorldGraph.CosturaContent))r.Commit(full,0);
    SessionState.SetBool(CosturaReview.Key,true);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=fixture;yield return new EnterPlayMode(false);
    h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"no host");h.enabled=false;h.Input.Map.Disable();Time.timeScale=0;AudioListener.volume=0;
    var physics=(UnityPhysics)typeof(R01Host).GetField("physics",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(h);
    string[] rooms=finalLayout?new[]{StableIds.Bank,StableIds.Encounter,WorldGraph.FoundryStore,WorldGraph.Pump,WorldGraph.Delivery,WorldGraph.EchoWorkshop,WorldGraph.FinalLoom,WorldGraph.CosturaScreens}:remaining?new[]{WorldGraph.Pump,WorldGraph.EchoWorkshop}:new[]{StableIds.Bank,StableIds.Encounter,WorldGraph.Regulator,WorldGraph.FoundryOvens,WorldGraph.FoundryStore,WorldGraph.Head,WorldGraph.Delivery,WorldGraph.FinalLoom,WorldGraph.FinalQuiet,WorldGraph.CosturaEntrance,WorldGraph.CosturaScreens};
    foreach(string room in rooms){
     h.Session.Dispose();var d=full.Copy();d.Temporary.Space=d.Checkpoint=room;d.Temporary.EncounterCleared=WorldGraph.Has(d.ClearedSpaces,room);d.Revision=0;Assert.IsTrue(d.Valid(),room);
     var repo=new FixtureRepository(CosturaContractTests.Folder(),WorldGraph.CosturaContent);repo.Commit(d,0);var s=new GameSession(physics,repo,costura:true);typeof(R01Host).GetProperty("Session").SetValue(h,s);h.SendMessage("Rebuild");s.Changed+=f=>h.Presentation.Fact(f);s.SetPaused(false);h.SendMessage("Paint");h.Presentation.Tick(1);
     string before=FixtureRepository.Encode(s.State);long tick=s.Tick;var watch=System.Diagnostics.Stopwatch.StartNew();for(int i=0;i<100;i++)h.Presentation.Tick(0);watch.Stop();
     if(stage!="antes")Assert.IsTrue(h.Presentation.ConvergenceActive);
     foreach(var surface in h.GetComponentsInChildren<SpriteRenderer>().Where(r=>r.name=="CONVERGENCIA · superficie de cobertura real")){
      var bounds=surface.bounds;Assert.IsTrue(h.GetComponentsInChildren<SolidTag>().Any(tag=>{var collider=tag.GetComponent<Collider2D>();return collider&&collider.enabled&&Vector2.Distance(collider.bounds.center,bounds.center)<.01f&&Vector2.Distance(collider.bounds.size,bounds.size)<.01f;}),"Cover surface must match an actual collider in "+room);
     }
     rows.Add(new Row{room=room,tick100Ms=watch.Elapsed.TotalMilliseconds,sprites=h.GetComponentsInChildren<SpriteRenderer>().Length,colliders=h.GetComponentsInChildren<Collider2D>().Length});
     foreach(bool mode in new[]{false,true}){ReviewProfiles.ReducedMotion=mode;ReviewProfiles.TextScale=mode?1.15f:1;h.Presentation.Tick(0);yield return DistrictPresentationTests.Capture(h,output,room+(mode?"-reducido":"-normal"));h.enabled=false;h.Input.Map.Disable();s.SetPaused(false);Assert.AreEqual(before,FixtureRepository.Encode(s.State));Assert.AreEqual(tick,s.Tick);}
    }
    File.WriteAllText(output+"/result.json",JsonUtility.ToJson(new Report{stage=stage,rows=rows.ToArray()},true));
    h.ReleaseForReview();yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();h=null;
   }finally{if(h)h.ReleaseForReview();R01Host.FixtureOverride=null;SessionState.SetBool(CosturaReview.Key,selected);ReviewProfiles.TextScale=text;ReviewProfiles.ReducedMotion=reduced;Time.timeScale=time;AudioListener.volume=volume;}
  }
  [Serializable] sealed class Row {public string room;public double tick100Ms;public int sprites,colliders;}
  [Serializable] sealed class Report {public bool passed=true,preparedFixture=true,ordinaryCampaign=false,humanApproval=false;public string stage;public Row[] rows;}
 }
}
