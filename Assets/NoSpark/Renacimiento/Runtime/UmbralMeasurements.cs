using System;
using System.IO;
using System.Collections.Generic;
using Stopwatch=System.Diagnostics.Stopwatch;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Profiling;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Unity {
 // Opt-in, fixed memory, no live JSON/PCM/telemetry; writes once at normal shutdown.
 public sealed class UmbralMeasurements:MonoBehaviour {
  readonly float[] ms=new float[120000];int count;float second,elapsed;long peak;string output;float quitAfter;readonly List<MemoryPoint> memory=new List<MemoryPoint>(600);
  FramePoint[] timeline;
  R01Host host;
  long previousSample, collectorTicks, maximumCollectorTicks;
  int generation=-1, generationFrame=-1;
  static int requestFrame=-1;
  public static void MenuTransitionRequested()=>requestFrame=Time.frameCount;
  [Serializable] public struct FramePoint {
   public int frame,generation,framesSinceRoomChange,width,height;
   public long tick;
   public bool focused,paused,modal;
   public float unityMs;
   public double realSeconds,previousSampleMs;
   public string phase,room,displayMode;
  }
  [Serializable] public sealed class MemoryPoint {public float seconds;public long unityAllocated,managed;}
  [Serializable] public sealed class Report {public string mode="Bounded Player sampling; first sample has no prior monotonic interval",gpu="Unavailable; wall-clock frame intervals",resolution,processor,graphics;public int ramMB,frames;public float[] frameMs;public FramePoint[] timeline;public MemoryPoint[] memory;public long peakUnityAllocated;public bool qaPresent,campaignDriver,scopesEnabled;public double collectorTotalMs,collectorMaxMs;}
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void BeginPulidoSmokeExit(){if(!PulidoMaestroReview.Selected)return;string[] args=Environment.GetCommandLineArgs();for(int i=0;i<args.Length-1;i++)if(args[i]=="--pulido-smoke-seconds"&&float.TryParse(args[i+1],out float seconds)&&seconds>0){var go=new GameObject("PULIDO MAESTRO smoke exit");DontDestroyOnLoad(go);go.AddComponent<PulidoSmokeExit>().seconds=seconds;return;}}
  static bool Has(string flag)=>Array.IndexOf(Environment.GetCommandLineArgs(),flag)>=0;
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin(){
   if(!UmbralReview.Selected||!Has("--umbral-measure")||!ReviewRoot.IsConfigured)return;
   requestFrame=-1;
   var go=new GameObject("UMBRAL fixed-memory measurements");DontDestroyOnLoad(go);
   var measurement=go.AddComponent<UmbralMeasurements>();
   measurement.output=Path.Combine(ReviewRoot.Evidence,"clean-player-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff")+".json");
   if(PulidoMaestroReview.Selected)measurement.timeline=new FramePoint[measurement.ms.Length];
   measurement.SceneLoaded(SceneManager.GetActiveScene(),LoadSceneMode.Single);
   SceneManager.sceneLoaded+=measurement.SceneLoaded;
   Application.quitting+=measurement.Finish;
  }
  void SceneLoaded(Scene scene,LoadSceneMode mode){
   host=scene.path==R01Host.ScenePath?FindAnyObjectByType<R01Host>():null;
   generation=-1;
   if(!host&&scene.path==R04Menu.ScenePath)requestFrame=-1;
  }
  void LateUpdate(){
   long start=Stopwatch.GetTimestamp();
   if(count<ms.Length&&(timeline!=null||Application.isFocused)){
    float interval=Time.unscaledDeltaTime*1000;
    ms[count]=interval;
    if(timeline!=null){
     var session=host&&host.Ready?host.Session:null;
     int frame=Time.frameCount;
     if(session!=null&&session.Generation!=generation){generation=session.Generation;generationFrame=frame;}
     int since=session==null?-1:frame-generationFrame;
     string phase=count==0?"first-sample":session==null?(requestFrame>=0?"menu-to-world":"menu"):since<10?(generation==1&&requestFrame>=0?"world-entry":"room-entry"):session.Paused||session.Defeated||host.Presentation.Modal?"inactive-world":"active-world";
     timeline[count]=new FramePoint{frame=frame,phase=phase,room=session?.State.Temporary.Space,generation=generation,framesSinceRoomChange=since,tick=session?.Tick??0,focused=Application.isFocused,paused=session?.Paused??false,modal=host&&host.Ready&&host.Presentation.Modal,width=Screen.width,height=Screen.height,displayMode=Screen.fullScreen?"fullscreen":"windowed",unityMs=interval,realSeconds=Time.realtimeSinceStartupAsDouble,previousSampleMs=previousSample==0?-1:(start-previousSample)*1000d/Stopwatch.Frequency};
    }
    count++;
   }
   previousSample=start;
   second+=Time.unscaledDeltaTime;
   if(second>=1){second=0;long allocated=Profiler.GetTotalAllocatedMemoryLong();peak=Math.Max(peak,allocated);if(memory.Count<600)memory.Add(new MemoryPoint{seconds=Time.realtimeSinceStartup,unityAllocated=allocated,managed=GC.GetTotalMemory(false)});}
   long cost=Stopwatch.GetTimestamp()-start;collectorTicks+=cost;maximumCollectorTicks=Math.Max(maximumCollectorTicks,cost);
  }
  void Finish(){
   if(output==null)return;
   SceneManager.sceneLoaded-=SceneLoaded;
   Application.quitting-=Finish;
   Array.Resize(ref timeline,timeline==null?0:count);
   var samples=new float[count];Array.Copy(ms,samples,count);
   var report=new Report{resolution=Screen.width+"x"+Screen.height,processor=SystemInfo.processorType,graphics=SystemInfo.graphicsDeviceName,ramMB=SystemInfo.systemMemorySize,frames=count,frameMs=samples,timeline=timeline,memory=memory.ToArray(),peakUnityAllocated=peak,qaPresent=UmbralReview.Qa,campaignDriver=Has("--tesitura-campaign"),scopesEnabled=!Has("--pulido-frame-only"),collectorTotalMs=collectorTicks*1000d/Stopwatch.Frequency,collectorMaxMs=maximumCollectorTicks*1000d/Stopwatch.Frequency};
   File.WriteAllText(output,JsonUtility.ToJson(report));output=null;
  }
 sealed class PulidoSmokeExit:MonoBehaviour {public float seconds;float elapsed;void Update(){elapsed+=Time.unscaledDeltaTime;if(elapsed>=seconds)Application.Quit();}}
 }
}
