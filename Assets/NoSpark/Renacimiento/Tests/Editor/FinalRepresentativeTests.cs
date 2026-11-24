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
    public sealed class FinalRepresentativeTests:ReviewTestScope
    {
        [UnityTest] public IEnumerator CentralLoomRealCamera()=>Run(WorldGraph.FinalLoom);
        [UnityTest] public IEnumerator QuietudRealCamera()=>Run(WorldGraph.FinalQuiet);
        static IEnumerator Run(string room){
            R01Host h=null;float oldTime=Time.timeScale,oldVolume=AudioListener.volume;bool oldMode=ReviewProfiles.ReducedMotion;
            string output="D:/Unity/OperacionLatidoFinal/L06/evidencias/representativa-"+room+"-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);
            string fixture=Path.Combine(FixtureRepository.AllowedRoot,"final-representative-"+Guid.NewGuid().ToString("N"));using(var r=new FixtureRepository(fixture))r.Commit(FinalContractTests.Prepared(room),0);
            try{
                SessionState.SetBool(FinalReview.Key,true);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=fixture;
                yield return new EnterPlayMode(false);h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"");h.enabled=false;h.Input.Map.Disable();h.Session.SetPaused(false);
                Assert.IsTrue(h.Session.FinalCampaign);Assert.AreEqual(32,h.Session.Spaces.Length);Assert.AreEqual(92,h.Session.Connections.Length);Assert.AreEqual(18,h.GetComponentsInChildren<AudioSource>().Length);
                long tick=h.Session.Tick;string state=JsonUtility.ToJson(h.Session.State);Time.timeScale=0;AudioListener.volume=0;h.SendMessage("Paint");h.Presentation.Tick(0);
                foreach(bool reduced in new[]{false,true}){ReviewProfiles.ReducedMotion=reduced;h.Presentation.Tick(0);yield return DistrictPresentationTests.Capture(h,output,reduced?"reducido":"normal");h.Session.SetPaused(false);Assert.AreEqual(state,JsonUtility.ToJson(h.Session.State));Assert.AreEqual(tick,h.Session.Tick);}
                File.WriteAllText(output+"/result.json",JsonUtility.ToJson(new Result{room=room,tick=tick},true));h.ReleaseForReview();yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();h=null;
            }finally{if(h)h.ReleaseForReview();R01Host.FixtureOverride=null;SessionState.SetBool(FinalReview.Key,false);ReviewProfiles.ReducedMotion=oldMode;Time.timeScale=oldTime;AudioListener.volume=oldVolume;}
        }
        [Serializable] sealed class Result{public bool passed=true,preparedFixture=true,human=false;public string room;public long tick;public string source="Current GameView/OnGUI and real camera; four resolution/mode combinations; art acceptance pending.";}
    }
}
