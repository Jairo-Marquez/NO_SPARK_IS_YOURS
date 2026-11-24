using System;
using System.IO;
using System.Linq;
using Unity.Profiling;
using UnityEngine;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Unity
{
    // Invoked only by existing opt-in synthetic QA observer. Does not issue commands.
    public sealed class IntegrationDiagnostics:IDisposable
    {
        readonly R01Host host;readonly string folder;readonly StreamWriter frames,audio,voices;readonly R04AudioCapture capture;readonly FrameTiming[] timing=new FrameTiming[1];
        ProfilerRecorder setPass;float sampleLeft,captureElapsed;string space;int sequence;long audioSerial,voiceSerial;bool disposed;
        public IntegrationDiagnostics(R01Host host)
        {
            this.host=host;folder=ReviewRoot.Evidence;var counters=new System.Collections.Generic.List<global::Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle>();global::Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetAvailable(counters);if(counters.Any(x=>global::Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetDescription(x).Name=="SetPass Calls Count"))setPass=ProfilerRecorder.StartNew(ProfilerCategory.Render,"SetPass Calls Count",1);var id=Guid.NewGuid().ToString("N");
            frames=new StreamWriter(Path.Combine(folder,"t065-frames-"+id+".jsonl"));audio=new StreamWriter(Path.Combine(folder,"t065-audio-"+id+".jsonl"));voices=new StreamWriter(Path.Combine(folder,"t065-voices-"+id+".jsonl"));
            capture=host.View.GetComponent<R04AudioCapture>();space=host.Session.State.Temporary.Space;capture.Begin();
            File.WriteAllText(Path.Combine(folder,"t065-hardware.json"),JsonUtility.ToJson(new Hardware{quality=QualitySettings.names[QualitySettings.GetQualityLevel()],vSync=QualitySettings.vSyncCount,targetFPS=Application.targetFrameRate,timingEnabled=FrameTimingManager.IsFeatureEnabled(),cpu=SystemInfo.processorType,gpu=SystemInfo.graphicsDeviceName,graphicsApi=SystemInfo.graphicsDeviceType.ToString(),memoryMB=SystemInfo.systemMemorySize,vramMB=SystemInfo.graphicsMemorySize,unity=Application.unityVersion,product=Application.productName,master=ReviewProfiles.Master,ambience=ReviewProfiles.Ambience,effects=ReviewProfiles.Effects},true));
        }
        public void Sample()
        {
            if(disposed)return;var h=host;var a=h.Presentation.Audio;uint count=0;if(FrameTimingManager.IsFeatureEnabled()){FrameTimingManager.CaptureFrameTimings();count=FrameTimingManager.GetLatestTimings(1,timing);}
            frames.WriteLine(JsonUtility.ToJson(new Frame{frame=Time.frameCount,dt=Time.unscaledDeltaTime*1000,tick=h.Session.Tick,space=h.Session.State.Temporary.Space,paused=h.Session.Paused,width=Screen.width,height=Screen.height,cpuMs=count>0?timing[0].cpuFrameTime:0,gpuMs=count>0?timing[0].gpuFrameTime:0,timingAvailable=count>0,gc0=GC.CollectionCount(0),gc1=GC.CollectionCount(1),gc2=GC.CollectionCount(2)}));
            foreach(var e in a.AtmosphereEvents)if(e.serial>audioSerial){audio.WriteLine(JsonUtility.ToJson(e));audioSerial=e.serial;}
            foreach(var e in a.VoiceEvents)if(e.serial>voiceSerial){voices.WriteLine(JsonUtility.ToJson(e));voiceSerial=e.serial;}
            sampleLeft-=Time.unscaledDeltaTime;captureElapsed+=Time.unscaledDeltaTime;
            if(sampleLeft<=0){h.Presentation.NavigationEvidence(folder);sampleLeft=1;frames.Flush();audio.Flush();voices.Flush();
                using(var process=System.Diagnostics.Process.GetCurrentProcess())File.AppendAllText(Path.Combine(folder,"t065-resources.jsonl"),JsonUtility.ToJson(new ResourcesRow{frame=Time.frameCount,tick=h.Session.Tick,space=h.Session.State.Temporary.Space,workingSet=process.WorkingSet64,privateBytes=process.PrivateMemorySize64,managed=GC.GetTotalMemory(false),unityAllocated=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong(),renderers=h.GetComponentsInChildren<SpriteRenderer>().Length,sources=h.GetComponentsInChildren<AudioSource>().Length,clips=Resources.FindObjectsOfTypeAll<AudioClip>().Length,textures=Resources.FindObjectsOfTypeAll<Texture2D>().Length,textureBytes=Resources.FindObjectsOfTypeAll<Texture2D>().Sum(x=>UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(x)),audioBytes=Resources.FindObjectsOfTypeAll<AudioClip>().Sum(x=>UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(x)),visible=h.GetComponentsInChildren<SpriteRenderer>().Count(x=>x.enabled&&x.isVisible),setPassAvailable=setPass.Valid,setPass=setPass.Valid?setPass.LastValue:-1,drawCallsAvailable=false,drawCalls=-1,master=ReviewProfiles.Master,ambience=ReviewProfiles.Ambience,effects=ReviewProfiles.Effects})+"\n");
                File.WriteAllText(Path.Combine(folder,"t065-composition.json"),JsonUtility.ToJson(new Composition{integrated=h.Presentation.Integrated,patio=h.Presentation.PatioActive,district=h.Presentation.DistrictActive,actors=h.Presentation.ActorsActive,atmosphere=a.Atmospheric,sources=h.GetComponentsInChildren<AudioSource>().Length,heart=h.Presentation.IntegratedHeartState},true));
            }
            if(space!=h.Session.State.Temporary.Space||captureElapsed>=25){FinishCapture();space=h.Session.State.Temporary.Space;captureElapsed=0;capture.Begin();}
        }
        void FinishCapture()
        {
            if(!capture||!capture.Recording)return;string name="t065-"+(sequence++).ToString("D3")+"-"+space.Replace('.','-')+"-"+Guid.NewGuid().ToString("N")+".wav";
            try{capture.Finish(Path.Combine(ReviewRoot.Captures,name));File.AppendAllText(Path.Combine(folder,"t065-pcm.jsonl"),JsonUtility.ToJson(new Pcm{file=name,space=space,seconds=captureElapsed,peak=capture.Peak,rms=capture.Rms,samples=capture.SampleCount,clipped=capture.Clipped,master=ReviewProfiles.Master,ambience=ReviewProfiles.Ambience,effects=ReviewProfiles.Effects})+"\n");}
            catch(Exception e){File.AppendAllText(Path.Combine(folder,"t065-pcm-errors.txt"),e+"\n");}
        }
        public void Dispose(){if(disposed)return;Sample();FinishCapture();disposed=true;frames.Dispose();audio.Dispose();voices.Dispose();setPass.Dispose();}
        [Serializable] sealed class Hardware {public bool timingEnabled;public string quality,cpu,gpu,graphicsApi,unity,product;public int vSync,targetFPS,memoryMB,vramMB;public float master,ambience,effects;}
        [Serializable] sealed class Frame {public int frame,width,height,gc0,gc1,gc2;public float dt;public long tick;public string space;public bool paused,timingAvailable;public double cpuMs,gpuMs;}
        [Serializable] sealed class ResourcesRow {public bool setPassAvailable,drawCallsAvailable;public int visible;public long setPass,drawCalls,textureBytes,audioBytes;public int frame,renderers,sources,clips,textures;public long tick,workingSet,privateBytes,managed,unityAllocated;public string space;public float master,ambience,effects;}
        [Serializable] sealed class Composition {public bool integrated,patio,district,actors,atmosphere;public int sources;public string heart;}
        [Serializable] sealed class Pcm {public string file,space;public float seconds,peak,master,ambience,effects;public double rms;public int samples,clipped;}
    }
}
