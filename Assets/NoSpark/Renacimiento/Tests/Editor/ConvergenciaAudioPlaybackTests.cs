using System;
using System.IO;
using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests {
 public sealed class ConvergenciaAudioPlaybackTests:ReviewTestScope {
  [UnityTest] public IEnumerator GuardianMusicRealDspAcrossLoopAndPause(){
   string output="D:/Unity/OperacionConvergencia/evidencias/audio-dsp-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");Directory.CreateDirectory(output);
   bool selected=SessionState.GetBool(CosturaReview.Key,false);float scale=Time.timeScale,master=ReviewProfiles.Master,ambience=ReviewProfiles.Ambience,effects=ReviewProfiles.Effects,volume=AudioListener.volume;R01Host h=null;
   try{
    var d=new SaveData{Content=WorldGraph.CosturaContent};d.Restorations=new[]{StableIds.Lighting,WorldGraph.Air,WorldGraph.Draft,WorldGraph.Circuit};d.UnlockedRoutes=new[]{WorldGraph.East,WorldGraph.Shortcuts,WorldGraph.OvenRoute,WorldGraph.MainRoute,WorldGraph.InternalShortcut};d.DiscoveredSpaces=Array.ConvertAll(WorldGraph.SpacesFor(true),r=>r.Id);d.ClearedSpaces=new[]{StableIds.Encounter,WorldGraph.Regulator,WorldGraph.FoundryStore,WorldGraph.FoundryPressure,WorldGraph.FoundryOvens,WorldGraph.FoundryRegulation};d.Temporary.Space=d.Checkpoint=WorldGraph.FoundryMain;Assert.IsTrue(d.Valid());
    string fixture=CosturaContractTests.Folder();using(var r=new FixtureRepository(fixture,WorldGraph.CosturaContent))r.Commit(d,0);
    SessionState.SetBool(CosturaReview.Key,true);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=fixture;yield return new EnterPlayMode(false);
    h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"");h.enabled=false;h.Input.Map.Disable();h.Session.SetPaused(false);Time.timeScale=0;AudioListener.volume=1;ReviewProfiles.Master=.8f;ReviewProfiles.Ambience=.8f;ReviewProfiles.Effects=.8f;
    // Ordinary pre-warning simulation only to finish the crossfade; all subsequent audio uses real DSP time.
    for(int i=0;i<55;i++){h.Session.Step(.02f,default);h.Presentation.Audio.Tick(false);}Assert.AreEqual("mus_campana",h.Presentation.Audio.AtmosphereMusicId);
    var capture=h.View.GetComponent<R04AudioCapture>();Assert.IsNotNull(capture);var sources=h.GetComponentsInChildren<AudioSource>();AudioSource music=null;foreach(var a in sources)if(a.isPlaying&&a.clip&&a.clip.name=="mus_campana")music=a;Assert.IsNotNull(music);
    string state=FixtureRepository.Encode(h.Session.State);long tick=h.Session.Tick;int wraps=0;float previous=music.time;
    for(int part=0;part<2;part++){
     capture.Begin();float until=Time.realtimeSinceStartup+58;
     while(Time.realtimeSinceStartup<until){if(music.time<previous-1)wraps++;previous=music.time;yield return null;}
     string path=Path.Combine(ReviewRoot.Captures,"convergencia-campana-"+part+".wav");capture.Finish(path);File.Copy(path,output+"/campana-"+part+".wav");
     File.AppendAllText(output+"/pcm.jsonl",JsonUtility.ToJson(new Pcm{part=part,samples=capture.SampleCount,peak=capture.Peak,rms=capture.Rms,clipped=capture.Clipped,wraps=wraps,musicTime=music.time,volume=music.volume})+"\n");Assert.Greater(capture.SampleCount,1000000);Assert.AreEqual(0,capture.Clipped);
    }
    Assert.GreaterOrEqual(wraps,1,"Observed source time must cross actual112s loop boundary");h.Presentation.Audio.SetPaused(true);float pausedTime=music.time;yield return new WaitForSecondsRealtime(.5f);Assert.AreEqual(pausedTime,music.time,.05f);h.Presentation.Audio.SetPaused(false);yield return new WaitForSecondsRealtime(.5f);Assert.Greater(music.time,pausedTime+.2f);
    Assert.AreEqual(state,FixtureRepository.Encode(h.Session.State));Assert.AreEqual(tick,h.Session.Tick);File.WriteAllText(output+"/result.json","{\"passed\":true,\"realDspSeconds\":116,\"observedLoop\":true,\"pauseResume\":true,\"preparedAudioFixture\":true,\"humanMixApproval\":false}");
    h.ReleaseForReview();yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();h=null;
   }finally{if(h)h.ReleaseForReview();R01Host.FixtureOverride=null;SessionState.SetBool(CosturaReview.Key,selected);Time.timeScale=scale;AudioListener.volume=volume;ReviewProfiles.Master=master;ReviewProfiles.Ambience=ambience;ReviewProfiles.Effects=effects;}
  }
  [Serializable] sealed class Pcm {public int part,samples,clipped,wraps;public float peak,musicTime,volume;public double rms;}
 }
}
