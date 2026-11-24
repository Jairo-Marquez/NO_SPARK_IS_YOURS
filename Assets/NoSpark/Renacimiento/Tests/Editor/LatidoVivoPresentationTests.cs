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
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests {
 public sealed class LatidoVivoPresentationTests:ReviewTestScope {
  [UnityTest] public IEnumerator RealGesturesAndAmbientCrossfadeDoNotWriteProgress(){
   string output="D:/Unity/OperacionLatidoVivo/comparativas/"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");Directory.CreateDirectory(output);R01Host h=null;
   bool live=SessionState.GetBool(LatidoVivoReview.Key,false),costura=SessionState.GetBool(CosturaReview.Key,false);float scale=Time.timeScale;bool reduced=ReviewProfiles.ReducedMotion;
   try{
    var full=CosturaContractTests.Prepared(WorldGraph.CosturaGuardian,4,true);full.DiscoveredSpaces=WorldGraph.CosturaSpaces.Select(n=>n.Id).ToArray();full.ClearedSpaces=WorldGraph.CosturaSpaces.Where(n=>n.Encounter).Select(n=>n.Id).ToArray();
    string fixture=CosturaContractTests.Folder();using(var repo=new FixtureRepository(fixture,WorldGraph.CosturaContent))repo.Commit(full,0);
    SessionState.SetBool(LatidoVivoReview.Key,true);SessionState.SetBool(CosturaReview.Key,true);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=fixture;yield return new EnterPlayMode(false);
    h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"No host");h.enabled=false;h.Input.Map.Disable();Time.timeScale=0;
    var physics=(UnityPhysics)typeof(R01Host).GetField("physics",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(h);
    foreach(string room in new[]{StableIds.Bank,WorldGraph.Delivery,WorldGraph.EchoWorkshop,WorldGraph.CosturaAgreement}){
     h.Session.Dispose();var d=full.Copy();d.Revision=0;d.Temporary.Space=d.Checkpoint=room;d.Temporary.EncounterCleared=WorldGraph.Has(d.ClearedSpaces,room);Assert.IsTrue(d.Valid());
     var repo=new FixtureRepository(CosturaContractTests.Folder(),WorldGraph.CosturaContent);repo.Commit(d,0);var s=new GameSession(physics,repo,costura:true,latidoVivo:true);typeof(R01Host).GetProperty("Session").SetValue(h,s);h.SendMessage("Rebuild");s.Changed+=f=>h.Presentation.Fact(f);s.SetPaused(false);
     s.Combat.Player.Position=room==StableIds.Bank?GameSession.TesaPosition+new V(-.7f,0):room==WorldGraph.Delivery?GameSession.JunPosition+new V(-.7f,0):room==WorldGraph.EchoWorkshop?GameSession.SiraPosition+new V(-.7f,0):GameSession.CosturaDesk;
     h.SendMessage("Paint");h.Presentation.Tick(0);yield return DistrictPresentationTests.Capture(h,output,room+"-reposo");h.enabled=false;h.Input.Map.Disable();s.SetPaused(false);
     Assert.IsTrue(s.Interact());h.Presentation.Tick(.8f);h.SendMessage("Paint");string before=FixtureRepository.Encode(s.State);long tick=s.Tick;
     yield return DistrictPresentationTests.Capture(h,output,room+"-respuesta");h.enabled=false;h.Input.Map.Disable();s.SetPaused(false);Assert.AreEqual(before,FixtureRepository.Encode(s.State));Assert.AreEqual(tick,s.Tick);
     ReviewProfiles.ReducedMotion=true;h.Presentation.Tick(0);yield return DistrictPresentationTests.Capture(h,output,room+"-reducido");h.enabled=false;h.Input.Map.Disable();s.SetPaused(false);ReviewProfiles.ReducedMotion=false;
    }
    // Real playback: two district beds overlap; pause freezes their sample positions.
    var session=h.Session;Assert.IsTrue(session.Travel(WorldGraph.EchoWorkshop));h.SendMessage("Rebuild");Assert.IsTrue(session.Travel(StableIds.Bank));h.SendMessage("Rebuild");
    for(int i=0;i<50;i++){h.Presentation.Tick(.02f);yield return null;}
    var a=h.Presentation.Audio.AtmosphereSnapshot();File.WriteAllText(output+"/audio-overlap.json",JsonUtility.ToJson(a,true));
    Assert.IsTrue(a.sources.Any(x=>x.name=="LATIDO VIVO · cola ambiental"));Assert.GreaterOrEqual(a.sources.Count(x=>x.playing&&x.clip.StartsWith("amb_")),2);
    h.Presentation.Audio.SetPaused(true);var paused=h.Presentation.Audio.AtmosphereSnapshot();yield return new WaitForSecondsRealtime(.25f);var still=h.Presentation.Audio.AtmosphereSnapshot();
    foreach(var source in paused.sources.Where(x=>x.clip.StartsWith("amb_")))Assert.AreEqual(source.time,still.sources.Single(x=>x.name==source.name).time,.03f);
    h.Presentation.Audio.SetPaused(false);File.WriteAllText(output+"/result.json","{\"passed\":true,\"preparedFixtures\":true,\"humanApproval\":false,\"renderWrites\":false,\"audioPause\":true}");h.ReleaseForReview();yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();h=null;
   }finally{if(h)h.ReleaseForReview();R01Host.FixtureOverride=null;SessionState.SetBool(LatidoVivoReview.Key,live);SessionState.SetBool(CosturaReview.Key,costura);Time.timeScale=scale;ReviewProfiles.ReducedMotion=reduced;}
  }
 }
}
