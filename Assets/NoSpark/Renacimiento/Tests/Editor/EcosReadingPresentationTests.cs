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
    public sealed class EcosReadingPresentationTests:ReviewTestScope
    {
        [UnityTest] public IEnumerator SiraReading()=>Run(WorldGraph.EchoWorkshop);
        [UnityTest] public IEnumerator PublicLoanReading()=>Run(WorldGraph.EchoAntechamber);
        static IEnumerator Run(string room){
            R01Host h=null;float previousTime=Time.timeScale;bool previousMode=ReviewProfiles.ReducedMotion;
            string output="D:/Unity/OperacionEcos/E05/Candidata02/evidencias/lectura-"+room+"-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);
            string fixture=Path.Combine(FixtureRepository.AllowedRoot,"ecos-reading-"+Guid.NewGuid().ToString("N"));var data=EcosContractTests.Prepared(room);
            using(var repo=new FixtureRepository(fixture))repo.Commit(data,0);
            try{
                SessionState.SetBool(EcosReview.Key,true);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=fixture;
                yield return new EnterPlayMode(false);h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"");h.enabled=false;h.Input.Map.Disable();h.Session.SetPaused(false);
                var driver=new EcosDriver(h,output);driver.Move(room==WorldGraph.EchoWorkshop?GameSession.SiraPosition+new V(-.7f,0):GameSession.EcosRecordPosition);Assert.IsTrue(h.Session.Interact());
                Assert.IsTrue(h.Session.EcosConfirmed(room==WorldGraph.EchoWorkshop?WorldGraph.EchoSira:WorldGraph.EchoService));h.SendMessage("Paint");h.Presentation.Tick(0);
                string snapshot=JsonUtility.ToJson(h.Session.State);long tick=h.Session.Tick;Time.timeScale=0;
                foreach(bool reduced in new[]{false,true}){ReviewProfiles.ReducedMotion=reduced;h.Presentation.Tick(0);yield return DistrictPresentationTests.Capture(h,output,reduced?"reducido":"normal");h.Session.SetPaused(false);Assert.AreEqual(tick,h.Session.Tick);Assert.AreEqual(snapshot,JsonUtility.ToJson(h.Session.State));}
                File.WriteAllText(output+"/result.json",JsonUtility.ToJson(new Result{room=room,tick=tick},true));h.ReleaseForReview();yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();h=null;
            }finally{if(h)h.ReleaseForReview();R01Host.FixtureOverride=null;SessionState.SetBool(EcosReview.Key,false);ReviewProfiles.ReducedMotion=previousMode;Time.timeScale=previousTime;}
        }
        [Serializable] sealed class Result{public bool passed=true,preparedFixture=true,human=false;public string room;public long tick;public string source="Real interaction and GameView/OnGUI capture; current message and south plaque coexist; no runtime state mutation during capture.";}
    }
}
