using System;
using System.Collections.Generic;
using System.IO;
using NoSpark.Operation;
using NoSpark.StageA;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
namespace NoSpark.H19Gameplay
{
    // Explicit opt-in only: no bootstrap, player menu, signal emission or profile writes.
    [DisallowMultipleComponent]
    public sealed class H19Diagnostics:MonoBehaviour
    {
        [Serializable] public sealed class Sample
        {
            public string utc,scene,phase,operation;
            public int frames,room,gameObjects,audioSources,listeners,sprites,gcCollections,errors;
            public float meanFrameMs,maxFrameMs;
            public long unityAllocatedBytes,managedBytes;
        }
        [Serializable] public sealed class Report { public string unity,platform,method;public Sample[] samples;public string[] errors; }
        readonly List<Sample> samples=new List<Sample>();readonly List<string> errors=new List<string>();
        int frames,collections;float total,maximum,elapsed;
        void OnEnable(){Application.logMessageReceived+=Log;collections=GC.CollectionCount(0);}
        void OnDisable(){Application.logMessageReceived-=Log;}
        void Log(string message,string stack,LogType type)
        {if((type==LogType.Error || type==LogType.Exception || type==LogType.Assert) && errors.Count<100)errors.Add(type+": "+message+"\n"+stack);}
        void Update()
        {
            float dt=Time.unscaledDeltaTime;frames++;total+=dt;maximum=Mathf.Max(maximum,dt);elapsed+=dt;
            if(elapsed>=1){Capture();frames=0;total=maximum=elapsed=0;}
        }
        public Sample Capture()
        {
            var s=FindAnyObjectByType<StageASession>();var owner=s?s.GetComponent<OperationDirector>():null;
            var sample=new Sample{utc=DateTime.UtcNow.ToString("O"),scene=SceneManager.GetActiveScene().path,
                phase=s?s.Phase.ToString():"TITLE",operation=owner?owner.ActiveOperation.ToString():"NONE",room=s?s.RoomIndex:-1,
                frames=frames,meanFrameMs=frames>0?total*1000/frames:0,maxFrameMs=maximum*1000,
                unityAllocatedBytes=Profiler.GetTotalAllocatedMemoryLong(),managedBytes=GC.GetTotalMemory(false),
                gcCollections=GC.CollectionCount(0)-collections,errors=errors.Count,
                gameObjects=FindObjectsByType<Transform>(FindObjectsSortMode.None).Length,
                audioSources=FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Length,
                listeners=FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length,
                sprites=FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Length};
            collections=GC.CollectionCount(0);if(samples.Count>=600)samples.RemoveAt(0);samples.Add(sample);return sample;
        }
        public Report Snapshot()=>new Report{unity=Application.unityVersion,platform=Application.platform.ToString(),
            method="Opt-in; unscaled frame times. Object census once/second allocates arrays; compare identical instrumentation. Memory is a snapshot, not allocated bytes/frame. No performance verdict without measurements.",samples=samples.ToArray(),errors=errors.ToArray()};
        public void Export(string path)
        {
            string project=Path.GetFullPath(Path.Combine(Application.dataPath,"..")).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
            path=Path.GetFullPath(path);
            if(path.StartsWith(project,StringComparison.OrdinalIgnoreCase) || File.Exists(path))throw new IOException("Use a new diagnostic file outside the project.");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using(var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            using(var writer=new StreamWriter(file))writer.Write(JsonUtility.ToJson(Snapshot(),true));
        }
    }
}
