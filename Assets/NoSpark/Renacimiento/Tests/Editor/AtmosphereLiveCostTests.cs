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
    public sealed class AtmosphereLiveCostTests:ReviewTestScope
    {
        [UnityTest] public IEnumerator PositiveTimeAndResourceLifecycle()
        {
            R01Host h=null;float scale=Time.timeScale;bool reduced=ReviewProfiles.ReducedMotion;
            string output="D:/Unity/OperacionTrama/T06_4/evidencias/live-cost-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);
            string profile=Path.Combine(FixtureRepository.AllowedRoot,"atmosphere-live-"+Guid.NewGuid().ToString("N"));using(var r=new FixtureRepository(profile))r.Commit(new SaveData{Content=WorldGraph.ExpansionContent},0);
            try{
                SessionState.SetBool(AtmosphereReview.Key,true);SessionState.SetBool(ActorReview.Key,true);SessionState.SetBool(DistrictReview.Key,true);SessionState.SetBool(PatioReview.Key,true);SessionState.SetBool(ExpansionReview.Key,true);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=profile;yield return new EnterPlayMode(false);
                h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready);h.enabled=false;h.Input.Map.Disable();h.Session.SetPaused(false);Time.timeScale=1;var samples=new List<Sample>();long first=h.Session.Tick;double end=EditorApplication.timeSinceStartup+5;
                while(EditorApplication.timeSinceStartup<end){
                    float dt=Mathf.Clamp(Time.unscaledDeltaTime,.001f,.1f);h.Session.Step(dt,default);var timer=System.Diagnostics.Stopwatch.StartNew();h.SendMessage("Paint");h.Presentation.Tick(dt);timer.Stop();var snap=h.Presentation.Audio.AtmosphereSnapshot();
                    samples.Add(new Sample{dt=dt,frameInterval=Time.unscaledDeltaTime,presentationMs=timer.Elapsed.TotalMilliseconds,sources=snap.total,active=snap.active,clipsResident=snap.resident,clipBytes=snap.residentBytes,renderers=h.GetComponentsInChildren<SpriteRenderer>().Length,allEditorAudioClips=Resources.FindObjectsOfTypeAll<AudioClip>().Length,editorAllocated=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong(),managed=GC.GetTotalMemory(false)});yield return null;
                }
                Assert.Greater(samples.Count,10);Assert.Greater(h.Session.Tick,first);Assert.IsTrue(samples.All(x=>x.sources==15));
                int initial=h.GetComponentsInChildren<SpriteRenderer>().Length;
                for(int i=0;i<5;i++){h.Presentation.Rebuild();yield return null;Assert.AreEqual(15,h.GetComponentsInChildren<AudioSource>().Length);Assert.AreEqual(initial,h.GetComponentsInChildren<SpriteRenderer>().Length);Assert.AreEqual(0,h.Presentation.AtmosphereCelebrations);}
                ReviewProfiles.ReducedMotion=true;h.Presentation.Tick(0);Assert.IsTrue(h.GetComponentsInChildren<SpriteRenderer>().Where(x=>x.name.StartsWith("T06.4 · ambiente subordinado")).All(x=>!x.enabled));
                File.WriteAllText(output+"/samples.json",JsonUtility.ToJson(new Report{samples=samples.ToArray(),ticks=h.Session.Tick-first},true));h.ReleaseForReview();Time.timeScale=scale;yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();h=null;using(var l=new FileStream(Path.Combine(profile,"writer.lock"),FileMode.Open,FileAccess.ReadWrite,FileShare.None)){}
            }finally{if(h)h.ReleaseForReview();Time.timeScale=scale;ReviewProfiles.ReducedMotion=reduced;R01Host.FixtureOverride=null;SessionState.SetBool(AtmosphereReview.Key,false);SessionState.SetBool(ActorReview.Key,false);SessionState.SetBool(DistrictReview.Key,false);SessionState.SetBool(PatioReview.Key,false);SessionState.SetBool(ExpansionReview.Key,false);}
        }
        [Serializable] sealed class Sample {public float dt,frameInterval;public double presentationMs;public int sources,active,clipsResident,renderers,allEditorAudioClips;public long clipBytes,editorAllocated,managed;}
        [Serializable] sealed class Report {public bool passed=true,human=false;public string source="Editor Play, real DSP and rendered presentation in positive-time ordinary-input synthetic Patio harness; stopwatch includes Paint and Tick, frame interval includes Editor/QA, not GPU or Player FPS";public long ticks;public Sample[] samples;}
    }
}
