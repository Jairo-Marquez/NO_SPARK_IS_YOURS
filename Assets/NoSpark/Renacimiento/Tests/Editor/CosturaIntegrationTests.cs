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
 public sealed class CosturaIntegrationTests:ReviewTestScope {
  const string Output="D:/Unity/OperacionTrama/Fase5/evidencias/legacy-fase2/E06/evidencias/integrado";
  [UnityTest] public IEnumerator MixedNeedlesThroughFourRoomsAndReopen(){
   string output=Output+"-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");Directory.CreateDirectory(output);R01Host h=null;float scale=Time.timeScale,volume=AudioListener.volume;bool old=SessionState.GetBool(CosturaReview.Key,false);string fixture=CosturaContractTests.Folder();long revision=0;
   try{
    var initial=CosturaContractTests.Prepared();initial.Equipment.Needle=(int)NeedleKind.Close;
    File.WriteAllText("D:/Unity/OperacionTrama/Fase5/evidencias/legacy-fase2/E00/DEMO_SINTETICA.json",FixtureRepository.Encode(initial));
    using(var r=new FixtureRepository(fixture,WorldGraph.CosturaContent))r.Commit(initial,0);
    SessionState.SetBool(CosturaReview.Key,true);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=fixture;
    yield return new EnterPlayMode(false);h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"no host");h.enabled=false;h.Input.Map.Disable();h.Session.SetPaused(false);Time.timeScale=0;AudioListener.volume=0;
    var s=h.Session;var d=new CosturaDriver(h,output);Assert.AreEqual(46,s.Spaces.Length);Assert.AreEqual(132,s.Connections.Length);d.Capture("01-antes");
    d.Move(GameSession.CosturaCluePosition);Assert.IsTrue(s.Interact());
    d.Move(GameSession.CosturaDesk);Assert.IsTrue(s.Interact());d.Wait(.3f);Assert.IsTrue(s.Interact());d.Wait(2.6f);Assert.AreEqual(1,s.State.CosturaPriority);d.Capture("03-mesa");
    d.Move(GameSession.CosturaClothPosition);Assert.IsTrue(s.PrepareCosturaPriority(2));d.Move(GameSession.CosturaDesk);Assert.IsTrue(s.Interact());d.Wait(.3f);Assert.IsTrue(s.Interact());d.Wait(2.6f);Assert.AreEqual(2,s.State.CosturaPriority);d.Capture("04-tendal");
    yield return Capture(h,output,"reparto-tendal");h.Session.SetPaused(false);
    d.Door(WorldGraph.CosturaScreens);d.Move(new V(-1,-2.6f));int orientation=s.Combat.ScreenOrientation;for(int i=0;i<35;i++)d.Step(new FrameInput{Aim=V.right,Fire=i==0});Assert.AreNotEqual(orientation,s.Combat.ScreenOrientation);d.Capture("02-tensor-cercana");d.Capture("05-grapador-antes");d.Fight();d.Wait(2.2f);Assert.IsTrue(WorldGraph.Has(s.State.ClearedSpaces,WorldGraph.CosturaScreens));d.Capture("06-grapador-resuelto");
    d.Door(WorldGraph.CosturaAgreement);d.Move(GameSession.CosturaDesk);Assert.IsTrue(s.Interact());Assert.IsTrue(WorldGraph.Has(s.State.Restorations,WorldGraph.CosturaAccord));d.Capture("07-acuerdo");
    // Ordinary open route to the original bank; change equipment using its existing Select contract.
    d.Door(WorldGraph.EchoWorkshop);d.Door(StableIds.Bank);Assert.IsTrue(s.Select(NeedleKind.Thrown,PulseForm.Original));d.Capture("08-banco-cambio-legitimo");
    d.Door(WorldGraph.EchoWorkshop);d.Door(WorldGraph.CosturaAgreement);d.Door(WorldGraph.CosturaGuardian);d.Capture("09-guardian-antes");
    var g=s.Combat.Enemies.Single(e=>e.Role==EnemyRole.LoadDistributor);
    for(int phase=0;phase<2;phase++){
     if(phase==1){d.Move(GameSession.CosturaLever);Assert.IsTrue(s.Interact());Assert.AreEqual(1,s.Combat.ScreenOrientation);}
     d.Move(phase==0?new V(7,-3):new V(-1,5));int budget=1200;
     while(g.Health>1-phase&&budget-->0){d.Step(new FrameInput{Aim=g.Position-s.Combat.Player.Position,Fire=g.AttackState==3});}
     Assert.Greater(budget,0,"guardian phase "+phase);d.Capture("10-entrega-"+phase);
    }
    Assert.IsTrue(s.Combat.Completed);d.Wait(2.2f);Assert.IsFalse(WorldGraph.Has(s.State.Restorations,WorldGraph.CosturaRelay));
    d.Door(WorldGraph.CosturaContinuation);d.Move(GameSession.CosturaDesk);Assert.IsTrue(s.Interact());d.Wait(.3f);Assert.IsTrue(s.Interact());d.Wait(2.6f);Assert.IsTrue(WorldGraph.Has(s.State.Restorations,WorldGraph.CosturaRelay));Assert.IsFalse(s.State.FinalRestored);d.Capture("11-relevo");
    yield return Capture(h,output,"relevo");s.SetPaused(false);
    typeof(R04Presentation).GetMethod("SetMap",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(h.Presentation,new object[]{true});yield return Capture(h,output,"mapa-conjunto");typeof(R04Presentation).GetMethod("SetMap",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(h.Presentation,new object[]{false});s.SetPaused(false);
    d.Door(WorldGraph.CosturaGuardian);d.Door(WorldGraph.CosturaAgreement);d.Door(WorldGraph.EchoWorkshop);d.Door(StableIds.Bank);d.Move(GameSession.CosturaTesaPiece);Assert.IsTrue(s.Interact());d.Capture("12-tesa-decide");revision=s.State.Revision;d.Save();File.WriteAllText(output+"/final-state.json",FixtureRepository.Encode(s.State));
    h.ReleaseForReview();yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();h=null;
    using(var r=new FixtureRepository(fixture,WorldGraph.CosturaContent))using(var resumed=new GameSession(new TestPhysics(),r,costura:true)){Assert.AreEqual(revision,resumed.State.Revision);Assert.IsTrue(WorldGraph.Has(resumed.State.Restorations,WorldGraph.CosturaRelay));Assert.IsFalse(resumed.State.FinalRestored);}
   }finally{if(h)h.ReleaseForReview();R01Host.FixtureOverride=null;SessionState.SetBool(CosturaReview.Key,old);Time.timeScale=scale;AudioListener.volume=volume;}
  }
  static IEnumerator Capture(R01Host h,string output,string name){
   long tick=h.Session.Tick;string before=FixtureRepository.Encode(h.Session.State);Time.timeScale=0;h.Input.Map.Disable();h.enabled=false;h.Session.SetPaused(false);h.Presentation.Tick(1);
   bool oldReduced=ReviewProfiles.ReducedMotion;float oldText=ReviewProfiles.TextScale;
   try{foreach(bool reduced in new[]{false,true}){ReviewProfiles.ReducedMotion=reduced;ReviewProfiles.TextScale=reduced?1.4f:1;h.Presentation.Tick(1);yield return DistrictPresentationTests.Capture(h,output,name+(reduced?"-reducido-texto-max":"-normal"));h.enabled=false;h.Input.Map.Disable();h.Session.SetPaused(false);Assert.AreEqual(tick,h.Session.Tick);Assert.AreEqual(before,FixtureRepository.Encode(h.Session.State));}}
   finally{ReviewProfiles.ReducedMotion=oldReduced;ReviewProfiles.TextScale=oldText;}
  }
 }
}
