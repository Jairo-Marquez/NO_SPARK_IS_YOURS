using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Unity;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Tests {
 public sealed class ConvergenciaCombatPresentationTests:ReviewTestScope {
  [UnityTest] public IEnumerator ActualNeedlePhasesAndQuietudReading(){
   string output="D:/Unity/OperacionConvergencia/evidencias/combate-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");Directory.CreateDirectory(output);R01Host h=null;bool selected=SessionState.GetBool(CosturaReview.Key,false);float scale=Time.timeScale,volume=AudioListener.volume;
   try{
    string fixture=CosturaContractTests.Folder();using(var r=new FixtureRepository(fixture,WorldGraph.CosturaContent))r.Commit(CosturaContractTests.Prepared(WorldGraph.CosturaScreens,1),0);
    SessionState.SetBool(CosturaReview.Key,true);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=fixture;yield return new EnterPlayMode(false);
    h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready);h.enabled=false;h.Input.Map.Disable();Time.timeScale=0;AudioListener.volume=0;var physics=(UnityPhysics)typeof(R01Host).GetField("physics",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(h);
    foreach(string stage in new[]{"cercana-preparacion","cercana-impacto","lanzada-preparacion","lanzada-recuperacion","quietud-aviso","quietud-abierta"}){
     h.Session.Dispose();bool quiet=stage.StartsWith("quietud"),close=stage.StartsWith("cercana");var d=quiet?FinalContractTests.Prepared(WorldGraph.FinalQuiet):CosturaContractTests.Prepared(WorldGraph.CosturaScreens,1);d.Content=WorldGraph.CosturaContent;d.Revision=0;d.Equipment.Needle=(int)(close?NeedleKind.Close:NeedleKind.Thrown);Assert.IsTrue(d.Valid());var repo=new FixtureRepository(CosturaContractTests.Folder(),WorldGraph.CosturaContent);repo.Commit(d,0);var s=new GameSession(physics,repo,costura:true);typeof(R01Host).GetProperty("Session").SetValue(h,s);h.SendMessage("Rebuild");s.Changed+=f=>h.Presentation.Fact(f);s.SetPaused(false);
     if(quiet){var g=s.Combat.Enemies.Single(e=>e.Role==EnemyRole.Quietud);int budget=300;int target=stage.EndsWith("aviso")?1:3;while(g.AttackState!=target&&budget-->0)s.Step(.02f,default);Assert.Greater(budget,0);}
     else{s.Step(.02f,new FrameInput{Aim=V.right,Fire=true});if(stage.EndsWith("impacto")||stage.EndsWith("recuperacion"))for(int i=0;i<6;i++)s.Step(.02f,new FrameInput{Aim=V.right});Assert.AreEqual(stage.EndsWith("impacto")?NeedlePhase.Impact:stage.EndsWith("recuperacion")?NeedlePhase.Recovery:NeedlePhase.Preparation,s.Combat.Needle.Phase);}
     h.SendMessage("Paint");h.Presentation.Tick(1);string before=FixtureRepository.Encode(s.State);long tick=s.Tick;yield return DistrictPresentationTests.Capture(h,output,stage);h.enabled=false;h.Input.Map.Disable();s.SetPaused(false);Assert.AreEqual(before,FixtureRepository.Encode(s.State));Assert.AreEqual(tick,s.Tick);
    }
    File.WriteAllText(output+"/result.json","{\"passed\":true,\"preparedCombatFixtures\":true,\"realAuthorityPhases\":true,\"renderDoesNotWrite\":true,\"humanFeelApproval\":false}");h.ReleaseForReview();yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();h=null;
   }finally{if(h)h.ReleaseForReview();R01Host.FixtureOverride=null;SessionState.SetBool(CosturaReview.Key,selected);Time.timeScale=scale;AudioListener.volume=volume;}
  }
 }
}
