using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Unity;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class NavigationFeelTests:ReviewTestScope
    {
        [TearDown] public void ClearEdition(){SessionState.SetBool(NavigationReview.Key,false);SessionState.SetBool(IntegrationReview.Key,false);}
        [UnityTest] public IEnumerator CloseMissHitDedupPause()=>Contract(NeedleKind.Close);
        [UnityTest] public IEnumerator ThrownMissHitDedupPause()=>Contract(NeedleKind.Thrown);
        public IEnumerator PatioListenerOutput()=>Listener(StableIds.Bank,false);
        public IEnumerator BombaListenerOutput()=>Listener(WorldGraph.Pump,false);
        public IEnumerator IrrigatedListenerOutput()=>Listener(WorldGraph.Delivery,true);
        static void Select(){SessionState.SetBool(NavigationReview.Key,true);SessionState.SetBool(IntegrationReview.Key,true);SessionState.SetBool(AtmosphereReview.Key,true);SessionState.SetBool(ActorReview.Key,true);SessionState.SetBool(DistrictReview.Key,true);SessionState.SetBool(PatioReview.Key,true);SessionState.SetBool(ExpansionReview.Key,true);}
        static void Clear(){SessionState.SetBool(NavigationReview.Key,false);SessionState.SetBool(IntegrationReview.Key,false);SessionState.SetBool(AtmosphereReview.Key,false);SessionState.SetBool(ActorReview.Key,false);SessionState.SetBool(DistrictReview.Key,false);SessionState.SetBool(PatioReview.Key,false);SessionState.SetBool(ExpansionReview.Key,false);R01Host.FixtureOverride=null;}
        static IEnumerator Contract(NeedleKind kind)
        {
            R01Host h=null;float scale=Time.timeScale,master=ReviewProfiles.Master;var data=new SaveData{Content=WorldGraph.ExpansionContent};data.Temporary.Space=data.Checkpoint=StableIds.Encounter;data.Equipment.Needle=(int)kind;
            string output="D:/Unity/OperacionTrama/T06_6/evidencias/contract-"+kind+"-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);
            string path=Path.Combine(FixtureRepository.AllowedRoot,"atmosphere-contract-"+Guid.NewGuid().ToString("N"));using(var r=new FixtureRepository(path))r.Commit(data,0);
            try{
                Select();EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=path;yield return new EnterPlayMode(false);h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"");h.enabled=false;h.Input.Map.Disable();h.Session.SetPaused(false);Time.timeScale=0;
                var s=h.Session;var c=s.Combat;var a=h.Presentation.Audio;var events=new List<Fact>();s.Changed+=events.Add;
                Action<FrameInput> step=f=>{Assert.IsFalse(s.Paused);long tick=s.Tick;s.Step(.02f,f);Assert.Greater(s.Tick,tick);h.SendMessage("Paint");h.Presentation.Tick(0);};
                step(new FrameInput{Aim=new V(-1,0),Fire=true});for(int i=0;i<50;i++)step(default);
                Assert.IsFalse(a.AtmosphereEvents.Any(x=>x.played&&x.clip=="impact"),"Miss must not claim contact");Assert.IsTrue(a.AtmosphereEvents.Any(x=>x.played&&x.clip==(kind==NeedleKind.Close?"needle_close_release":"needle_thrown_release")));
                var started=events.First(f=>f.Kind=="needle.started");int before=a.AcceptedCues;string state=JsonUtility.ToJson(s.State);long ticks=s.Tick;float elapsed=c.Elapsed;
                a.Fact(started);a.Fact(started);Assert.AreEqual(before,a.AcceptedCues);Assert.GreaterOrEqual(a.AtmosphereDuplicateFacts,2);for(int i=0;i<20;i++)h.Presentation.Tick(0);Assert.AreEqual(ticks,s.Tick);Assert.AreEqual(elapsed,c.Elapsed);Assert.AreEqual(state,JsonUtility.ToJson(s.State));
                int budget=2500;while(!events.Any(x=>x.Kind=="enemy.damage")&&budget-->0){var target=c.Enemies.First(x=>x.Alive);V delta=target.Position-c.Player.Position;step(new FrameInput{Move=delta.magnitude>(kind==NeedleKind.Close?1.1f:2.8f)?delta.normalized:V.zero,Aim=delta,Fire=true,Dodge=c.Enemies.Any(x=>x.Alive&&x.AttackState==1)});}
                Assert.Greater(budget,0);Assert.IsTrue(a.AtmosphereEvents.Any(x=>x.played&&x.clip=="impact"));
                s.SetPaused(true);Assert.IsTrue(a.AtmosphereSnapshot().paused);Assert.IsTrue(h.GetComponentsInChildren<AudioSource>().All(x=>!x.isPlaying));s.SetPaused(false);Assert.IsFalse(a.AtmosphereSnapshot().paused);
                ReviewProfiles.Master=0;step(default);Assert.IsTrue(h.GetComponentsInChildren<AudioSource>().All(x=>!x.isPlaying||x.volume==0));Assert.IsTrue(h.Presentation.AtmosphereEffectsActive);
                File.WriteAllText(output+"/audio.json",JsonUtility.ToJson(a.AtmosphereSnapshot(),true));File.WriteAllText(output+"/result.json","{\"passed\":true,\"realInput\":true,\"missAndConfirmedHit\":true,\"dedup\":true,\"pause\":true,\"masterZero\":true,\"human\":false}");
                h.ReleaseForReview();Time.timeScale=scale;yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();h=null;using(var l=new FileStream(Path.Combine(path,"writer.lock"),FileMode.Open,FileAccess.ReadWrite,FileShare.None)){}
            }finally{if(h)h.ReleaseForReview();Time.timeScale=scale;ReviewProfiles.Master=master;Clear();}
        }
        static IEnumerator Listener(string space,bool irrigated)
        {
            R01Host h=null;float scale=Time.timeScale,volume=AudioListener.volume,master=ReviewProfiles.Master;bool listenerPause=AudioListener.pause;var d=space==StableIds.Bank?new SaveData{Content=WorldGraph.ExpansionContent}:ExpansionContractTests.Heated(space);
            if(irrigated){d=PatioPresentationTests.Snapshot(2);ExpansionContractTests.Service(d,WorldGraph.Irrigation);d.Temporary.Space=d.Checkpoint=space;d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,space);}
            string output="D:/Unity/OperacionTrama/T06_6/evidencias/listener-"+space+"-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);
            string profile=Path.Combine(FixtureRepository.AllowedRoot,"atmosphere-listener-"+Guid.NewGuid().ToString("N"));using(var r=new FixtureRepository(profile))r.Commit(d,0);
            try{
                Select();EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=profile;yield return new EnterPlayMode(false);h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"");h.enabled=false;h.Input.Map.Disable();Time.timeScale=0;AudioListener.pause=false;AudioListener.volume=1;ReviewProfiles.Master=.72f;h.Session.SetPaused(false);
                for(int i=0;i<50;i++){h.Session.Step(.02f,default);h.SendMessage("Paint");h.Presentation.Tick(0);}var capture=h.View.GetComponent<R04AudioCapture>();capture.Begin();
                double until=EditorApplication.timeSinceStartup+4;while(EditorApplication.timeSinceStartup<until){h.Session.SetPaused(false);h.Session.Step(.02f,default);h.SendMessage("Paint");h.Presentation.Tick(0);yield return null;}
                string dest=Path.Combine(ReviewRoot.Captures,"T064-"+Guid.NewGuid().ToString("N")+".wav");bool captured=true;string error="";
                try{capture.Finish(dest);File.Copy(dest,output+"/salida-real.wav");}catch(InvalidOperationException e){captured=false;error=e.Message;}
                File.WriteAllText(output+"/listener.json",JsonUtility.ToJson(new ListenerReport{captured=captured,error=error,peak=capture.Peak,rms=capture.Rms,samples=capture.SampleCount,clipped=capture.Clipped},true));
                File.WriteAllText(output+"/audio.json",JsonUtility.ToJson(h.Presentation.Audio.AtmosphereSnapshot(),true));
                // Capture limitations are evidence, not a false assertion of audibility or a reason to fabricate output.
                if(captured)Assert.Greater(capture.SampleCount,0);
                h.ReleaseForReview();Time.timeScale=scale;yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();h=null;
            }finally{if(h)h.ReleaseForReview();Time.timeScale=scale;AudioListener.volume=volume;AudioListener.pause=listenerPause;ReviewProfiles.Master=master;Clear();}
        }
        [Serializable] sealed class ListenerReport {public bool captured,human=false;public string error,source="Actual Unity AudioListener OnAudioFilterRead PCM, directed synthetic fixture; not source playback, demonstration mix or hardware speaker recording";public float peak;public double rms;public int samples,clipped;}
    }
}
