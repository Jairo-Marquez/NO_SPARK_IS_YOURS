using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Unity {
 // Diagnostic milestones use wall/process and monotonic clocks. No extra simulation or resources.
 public static class FaroStartup {
  [Serializable] public sealed class Point {public string phase,utc;public double processMs;public int frame;}
  [Serializable] public sealed class Report {public string processStartUtc,limit="Milestones include scheduler/engine costs; first Update delta is not a CPU profile";public Point[] points;}
  static readonly List<Point> points=new List<Point>();static bool active;static DateTime start;static string output;
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]static void Assemblies(){
   points.Clear();output=null;active=(FaroReview.Selected||PulidoMaestroReview.Selected)&&Array.IndexOf(Environment.GetCommandLineArgs(),"--umbral-measure")>=0;
   if(!active)return;using(var process=Process.GetCurrentProcess())start=process.StartTime.ToUniversalTime();Mark("managed.afterAssemblies");Application.quitting-=Finish;Application.quitting+=Finish;
  }
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]static void Splash()=>Mark("engine.beforeSplash");
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Before()=>Mark("engine.beforeScene");
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void After(){Mark("scene.afterLoad");if(active&&ReviewRoot.IsConfigured){output=Path.Combine(ReviewRoot.Evidence,"startup-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff")+".json");var go=new GameObject("FARO startup milestones");UnityEngine.Object.DontDestroyOnLoad(go);go.AddComponent<FaroFirstFrame>();}}
  public static void Mark(string phase){if(!active||points.Count>=32)return;var now=DateTime.UtcNow;points.Add(new Point{phase=phase,utc=now.ToString("O"),processMs=(now-start).TotalMilliseconds,frame=Time.frameCount});}
  static void Finish(){if(active&&output!=null)File.WriteAllText(output,JsonUtility.ToJson(new Report{processStartUtc=start.ToString("O"),points=points.ToArray()},true));active=false;}
 }
}
