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
    public sealed class EcosRepresentativeTests:ReviewTestScope
    {
        [UnityTest] public IEnumerator TurnRoomRealCompositionAndInteraction()=>Run();
        static IEnumerator Run(){
            R01Host h=null;float time=Time.timeScale,volume=AudioListener.volume;bool mode=ReviewProfiles.ReducedMotion;
            string output="D:/Unity/OperacionEcos/E01/evidencias/representativa-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);
            string profile=Path.Combine(FixtureRepository.AllowedRoot,"ecos-representative-"+Guid.NewGuid().ToString("N"));
            using(var r=new FixtureRepository(profile))r.Commit(EcosContractTests.Prepared(WorldGraph.EchoTurns),0);
            try{
                SessionState.SetBool(EcosReview.Key,true);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=profile;
                yield return new EnterPlayMode(false);h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"");h.enabled=false;h.Input.Map.Disable();h.Session.SetPaused(false);
                Assert.IsTrue(h.Presentation.EcosArtActive);Assert.IsTrue(h.Presentation.NavigationActive&&h.Presentation.ActorsActive);Assert.AreEqual(18,h.GetComponentsInChildren<AudioSource>().Length);
                var d=new EcosDriver(h,output);d.Move(new V(-6,-1));h.SendMessage("Paint");h.Presentation.Tick(0);
                long tick=h.Session.Tick;string state=JsonUtility.ToJson(h.Session.State);Time.timeScale=0;AudioListener.volume=0;
                foreach(bool reduced in new[]{false,true}){ReviewProfiles.ReducedMotion=reduced;h.Presentation.Tick(0);yield return DistrictPresentationTests.Capture(h,output,reduced?"reducido":"normal");h.Session.SetPaused(false);Assert.AreEqual(state,JsonUtility.ToJson(h.Session.State));Assert.AreEqual(tick,h.Session.Tick);}
                h.enabled=false;h.Input.Map.Disable();Time.timeScale=time;AudioListener.volume=volume;h.Session.SetPaused(false);
                d.Fight();d.Wait(2.1f);Assert.IsFalse(h.Session.EcosConfirmed(WorldGraph.EchoTurn));
                d.Move(h.Session.Combat.CartPosition+new V(-1.4f,0));d.Work("Carro");d.Wait(2.6f);Assert.Greater(h.Session.Combat.Cart.Position,.8f);d.Recover();d.Wait(2.1f);d.Move(GameSession.EcosConsoleB);Assert.IsTrue(h.Session.Interact());Assert.IsTrue(h.Session.EcosConfirmed(WorldGraph.EchoTurn));d.Save();
                File.WriteAllText(output+"/result.json","{\"passed\":true,\"preparedFixture\":true,\"FrameInputUnityPhysics\":true,\"doesNotApproveArt\":true,\"normalReducedBothResolutions\":true}");
                h.ReleaseForReview();yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();h=null;
            }finally{if(h)h.ReleaseForReview();R01Host.FixtureOverride=null;SessionState.SetBool(EcosReview.Key,false);ReviewProfiles.ReducedMotion=mode;Time.timeScale=time;AudioListener.volume=volume;}
        }
    }
}
