using System;
using System.IO;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests {
 public sealed class ClaridadDiagnosticsTests:ReviewTestScope {
  [UnityTest] public IEnumerator BankQaProjectionRemainsFreshWithoutChangingCampaignState(){
   R01Host h=null;bool selected=SessionState.GetBool(CosturaReview.Key,false);float scale=Time.timeScale,volume=AudioListener.volume;
   try{
    var data=CosturaContractTests.Prepared();data.Temporary.Space=data.Checkpoint=StableIds.Bank;data.Temporary.EncounterCleared=false;Assert.IsTrue(data.Valid());string fixture=CosturaContractTests.Folder();using(var repo=new FixtureRepository(fixture,WorldGraph.CosturaContent))repo.Commit(data,0);
    SessionState.SetBool(CosturaReview.Key,true);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=fixture;yield return new EnterPlayMode(false);
    h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"no host");h.enabled=false;h.Input.Map.Disable();Time.timeScale=0;AudioListener.volume=0;Assert.IsNull(h.Session.Combat.Room);Assert.IsFalse(h.Session.Combat.CosturaRoom);
    string before=FixtureRepository.Encode(h.Session.State);long tick=h.Session.Tick;string file=Path.Combine(ReviewRoot.Evidence,"qa-live.json");
    using(var observer=new DespertarDiagnostics()){
     observer.SampleHost(h);var first=JsonUtility.FromJson<DespertarDiagnostics.Sample>(File.ReadAllText(file));float until=Time.unscaledTime+.35f;
     while(Time.unscaledTime<until){yield return null;observer.SampleHost(h);}
     var next=JsonUtility.FromJson<DespertarDiagnostics.Sample>(File.ReadAllText(file));Assert.AreEqual(StableIds.Bank,next.space);Assert.IsFalse(next.staplerAwake);Assert.Greater(next.frame,first.frame);Assert.AreNotEqual(first.utc,next.utc);Assert.AreEqual(before,FixtureRepository.Encode(h.Session.State));Assert.AreEqual(tick,h.Session.Tick);
    }
    h.ReleaseForReview();yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();h=null;
   }finally{if(h)h.ReleaseForReview();R01Host.FixtureOverride=null;SessionState.SetBool(CosturaReview.Key,selected);Time.timeScale=scale;AudioListener.volume=volume;}
  }
 }
}
