using System;
using System.IO;
using System.Reflection;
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
    public sealed class FinalAfterStatePresentationTests:ReviewTestScope
    {
        [UnityTest] public IEnumerator ThresholdAfterFinal()=>Run(WorldGraph.FinalThreshold);
        [UnityTest] public IEnumerator RegulatorsAfterFinal()=>Run(WorldGraph.FinalRegulators);
        [UnityTest] public IEnumerator LoomAfterFinal()=>Run(WorldGraph.FinalLoom);
        static IEnumerator Run(string room){
            R01Host h=null;float oldTime=Time.timeScale;bool oldMode=ReviewProfiles.ReducedMotion;
            string output="D:/Unity/OperacionLatidoFinal/L08/Candidata02/evidencias/lectura-"+room+"-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);
            string fixture=Path.Combine(FixtureRepository.AllowedRoot,"final-afterstate-"+Guid.NewGuid().ToString("N"));var data=FinalContractTests.Prepared(WorldGraph.FinalQuiet,true,true,true);data.Temporary.Space=data.Checkpoint=room;data.Temporary.EncounterCleared=false;Assert.IsTrue(data.Valid());using(var r=new FixtureRepository(fixture))r.Commit(data,0);
            try{
                SessionState.SetBool(FinalReview.Key,true);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=fixture;
                yield return new EnterPlayMode(false);h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"");h.enabled=false;h.Input.Map.Disable();h.Session.SetPaused(false);
                var d=new EcosDriver(h,output);d.Move(GameSession.FinalConsole);long revision=h.Session.State.Revision;Assert.IsTrue(h.Session.Interact());Assert.AreEqual(revision,h.Session.State.Revision);
                string message=(string)typeof(R04Presentation).GetField("finalMessage",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(h.Presentation);StringAssert.Contains("La certificación ya es local",message);StringAssert.DoesNotContain("retiene",message);StringAssert.DoesNotContain("retenidas",message);
                string snapshot=JsonUtility.ToJson(h.Session.State);long tick=h.Session.Tick;Time.timeScale=0;h.SendMessage("Paint");h.Presentation.Tick(0);
                foreach(bool reduced in new[]{false,true}){ReviewProfiles.ReducedMotion=reduced;h.Presentation.Tick(0);yield return DistrictPresentationTests.Capture(h,output,reduced?"reducido":"normal");h.Session.SetPaused(false);Assert.AreEqual(snapshot,JsonUtility.ToJson(h.Session.State));Assert.AreEqual(tick,h.Session.Tick);}
                File.WriteAllText(output+"/result.json",JsonUtility.ToJson(new Result{room=room,message=message,tick=tick},true));h.ReleaseForReview();yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();h=null;
            }finally{if(h)h.ReleaseForReview();R01Host.FixtureOverride=null;SessionState.SetBool(FinalReview.Key,false);ReviewProfiles.ReducedMotion=oldMode;Time.timeScale=oldTime;}
        }
        [Serializable] sealed class Result{public bool passed=true,preparedFixture=true,human=false;public string room,message;public long tick;public string source="Current post-final interaction, idempotent save and GameView/OnGUI; presentation-only change. Not a full campaign.";}
    }
}
