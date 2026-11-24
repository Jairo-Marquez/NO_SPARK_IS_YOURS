using System;
using System.IO;
using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Unity;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class PulsoContextTests:ReviewTestScope
    {
        [UnityTest] public IEnumerator InspectionTakesPrecedenceWithoutHidingDoorElsewhere(){
            R01Host h=null;float time=Time.timeScale,volume=AudioListener.volume;bool reduced=ReviewProfiles.ReducedMotion;
            string output="D:/Unity/OperacionPulso/P06/evidencias/contexto-c02-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);
            string fixture=Path.Combine(FixtureRepository.AllowedRoot,"pulso-context-"+Guid.NewGuid().ToString("N"));using(var r=new FixtureRepository(fixture))r.Commit(new SaveData{Content=WorldGraph.EvolutionContent},0);
            try{
                SessionState.SetBool(PulsoReview.Key,true);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=fixture;yield return new EnterPlayMode(false);
                h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"");h.enabled=false;h.Input.Map.Disable();h.Session.SetPaused(false);Time.timeScale=0;AudioListener.volume=0;var s=h.Session;string before=JsonUtility.ToJson(s.State);long tick=s.Tick;
                foreach(bool mode in new[]{false,true}){
                    ReviewProfiles.ReducedMotion=mode;s.Combat.Player.Position=s.PulsoInspectionPoint;h.SendMessage("Paint");h.Presentation.Tick(0);
                    Assert.IsTrue(s.PulsoInspectionAvailable);StringAssert.Contains("observar",R04Presentation.PulsoContext(s));Assert.IsTrue(s.Interact());yield return DistrictPresentationTests.Capture(h,output,mode?"observar-reducido":"observar-normal");s.SetPaused(false);
                    var edge=Array.Find(s.Connections,e=>e.From==s.State.Temporary.Space&&s.RouteOpen(e)&&!ExplorationMapView.Hidden(e,s));s.Combat.Player.Position=edge.Door;h.SendMessage("Paint");h.Presentation.Tick(0);StringAssert.Contains("cruzar",R04Presentation.PulsoContext(s));yield return DistrictPresentationTests.Capture(h,output,mode?"puerta-reducido":"puerta-normal");s.SetPaused(false);
                    s.Combat.Player.Position=V.zero;h.SendMessage("Paint");h.Presentation.Tick(0);Assert.AreEqual("",R04Presentation.PulsoContext(s));yield return DistrictPresentationTests.Capture(h,output,mode?"lejos-reducido":"lejos-normal");s.SetPaused(false);
                    Assert.AreEqual(before,JsonUtility.ToJson(s.State));Assert.AreEqual(tick,s.Tick);
                }
                File.WriteAllText(output+"/result.json","{\"passed\":true,\"preparedFixture\":true,\"human\":false,\"domainUnchanged\":true}");h.ReleaseForReview();yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();h=null;
            }finally{if(h)h.ReleaseForReview();R01Host.FixtureOverride=null;SessionState.SetBool(PulsoReview.Key,false);ReviewProfiles.ReducedMotion=reduced;Time.timeScale=time;AudioListener.volume=volume;}
        }
    }
    public sealed class PulsoPoseTests:ReviewTestScope
    {
        [UnityTest] public IEnumerator DefeatOverridesTheVulnerableEndOfDodge(){
            R01Host h=null;float time=Time.timeScale,volume=AudioListener.volume;
            string output="D:/Unity/OperacionPulso/P06/evidencias/pose-c02-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);
            string fixture=Path.Combine(FixtureRepository.AllowedRoot,"pulso-defeat-"+Guid.NewGuid().ToString("N"));var data=EvolutionContractTests.Prepared(WorldGraph.FoundryStore);data.Temporary.Integrity=10;Assert.IsTrue(data.Valid());using(var r=new FixtureRepository(fixture))r.Commit(data,0);
            try{
                SessionState.SetBool(PulsoReview.Key,true);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=fixture;yield return new EnterPlayMode(false);h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"");h.enabled=false;h.Input.Map.Disable();Time.timeScale=0;AudioListener.volume=0;h.Session.SetPaused(false);
                h.Session.Step(.13f,new FrameInput{Move=V.right,Aim=V.right,Dodge=true});Assert.Greater(h.Session.Combat.DashRemaining,0);Assert.IsFalse(h.Session.Combat.Invulnerable);h.Session.Combat.DamagePlayer(10);Assert.IsTrue(h.Session.Defeated);h.SendMessage("Paint");h.Presentation.Tick(0);Assert.AreEqual(15,h.Presentation.ActorFrame,"A residual dodge must not replace defeat pose");yield return DistrictPresentationTests.Capture(h,output,"derrota-real-sintetica");
                h.ReleaseForReview();yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();h=null;
            }finally{if(h)h.ReleaseForReview();R01Host.FixtureOverride=null;SessionState.SetBool(PulsoReview.Key,false);Time.timeScale=time;AudioListener.volume=volume;}
        }
    }
}
