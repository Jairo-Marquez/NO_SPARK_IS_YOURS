#if DEVELOPMENT_BUILD && !UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
namespace NoSpark.H19Gameplay
{
    public sealed class H19DevelopmentCapture:MonoBehaviour
    {
        string output;H19Diagnostics probe;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartExplicitCapture()
        {
            const string prefix="--h19-diagnostics-dir=";
            foreach(var arg in Environment.GetCommandLineArgs())if(arg.StartsWith(prefix,StringComparison.Ordinal))
            {
                string directory=arg.Substring(prefix.Length);if(string.IsNullOrWhiteSpace(directory))return;
                var root=new GameObject("H19 explicit development capture");DontDestroyOnLoad(root);
                var capture=root.AddComponent<H19DevelopmentCapture>();capture.output=Path.Combine(directory,"H19_performance_"+Guid.NewGuid().ToString("N")+".json");capture.probe=root.AddComponent<H19Diagnostics>();return;
            }
        }
        void OnApplicationQuit()
        {if(probe)try{probe.Capture();probe.Export(output);}catch(Exception ex){Debug.LogWarning("H19 diagnostic export: "+ex.Message);}}
    }
}
#endif
