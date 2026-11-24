using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests {
 public sealed class CosturaMapTests:ReviewTestScope {
  [UnityTest] public IEnumerator All46KnownFourPresentationModes()=>Run(true);
  [UnityTest] public IEnumerator NewCampaignDoesNotRevealExpansionOrSecrets()=>Run(false);
  static IEnumerator Run(bool all){
   string output="D:/Unity/OperacionTrama/Fase5/evidencias/legacy-fase2/E06/evidencias/mapa-"+(all?"42":"nueva")+"-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");Directory.CreateDirectory(output);
   R01Host h=null;float time=Time.timeScale,volume=AudioListener.volume,text=ReviewProfiles.TextScale;bool reduced=ReviewProfiles.ReducedMotion,selected=SessionState.GetBool(CosturaReview.Key,false);string fixture=CosturaContractTests.Folder();
   try{
    var d=all?CosturaContractTests.Prepared(WorldGraph.CosturaGuardian,4,true):new SaveData{Content=WorldGraph.CosturaContent};
    if(all){d.DiscoveredSpaces=Array.ConvertAll(WorldGraph.CosturaSpaces,s=>s.Id);d.ClearedSpaces=Array.ConvertAll(Array.FindAll(WorldGraph.CosturaSpaces,s=>s.Encounter),s=>s.Id);Assert.IsTrue(d.Valid());}
    using(var r=new FixtureRepository(fixture,WorldGraph.CosturaContent))r.Commit(d,0);
    SessionState.SetBool(CosturaReview.Key,true);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=fixture;yield return new EnterPlayMode(false);
    h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"no host");h.enabled=false;h.Input.Map.Disable();h.Session.SetPaused(false);Time.timeScale=0;AudioListener.volume=0;
    var s=h.Session;Assert.AreEqual(all?46:5,s.Spaces.Count(n=>ExplorationMapView.Known(s,n.Id)));if(!all){Assert.IsFalse(ExplorationMapView.Known(s,WorldGraph.CosturaWorkshop));Assert.IsFalse(ExplorationMapView.Known(s,WorldGraph.CosturaGuardian));}string before=FixtureRepository.Encode(s.State);long tick=s.Tick;
    typeof(R04Presentation).GetMethod("SetMap",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(h.Presentation,new object[]{true});
    foreach(bool motion in new[]{false,true})foreach(float size in new[]{1f,1.4f}){
     ReviewProfiles.ReducedMotion=motion;ReviewProfiles.TextScale=size;h.Presentation.Tick(1);
     yield return DistrictPresentationTests.Capture(h,output,(motion?"reducido":"normal")+(size>1?"-texto-max":"-texto-normal"));h.enabled=false;h.Input.Map.Disable();h.Session.SetPaused(false);Assert.AreEqual(tick,s.Tick);Assert.AreEqual(before,FixtureRepository.Encode(s.State));
    }
    File.WriteAllText(output+"/result.json","{\"passed\":true,\"known\":"+(all?46:5)+",\"preparedFixture\":true,\"newCampaignTraversal\":false,\"humanApproval\":false}");
    h.ReleaseForReview();yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();h=null;
   }finally{if(h)h.ReleaseForReview();R01Host.FixtureOverride=null;SessionState.SetBool(CosturaReview.Key,selected);ReviewProfiles.TextScale=text;ReviewProfiles.ReducedMotion=reduced;Time.timeScale=time;AudioListener.volume=volume;}
  }
 }
}
