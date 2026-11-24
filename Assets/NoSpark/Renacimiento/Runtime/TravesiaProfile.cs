using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Unity {
 // Opt-in bounded timing: no per-frame files, observer, capture or alternate simulation.
 public static class TravesiaProfile {
  static readonly List<Point> points=new List<Point>(8192);static bool active;static string outputRoot;
  [Serializable] public sealed class Point {public string phase;public double startMs,durationMs;public int frame;public long managedDelta;}
  [Serializable] public sealed class Report {public bool optimized,qa;public string protocol="Stopwatch scopes; inclusive nested durations; managed delta is not total native memory";public Point[] points;}
  public readonly struct Scope:IDisposable {readonly string name;readonly long start,managed;readonly int frame;readonly bool enabled;
   internal Scope(string value){name=value;enabled=active;start=0;managed=0;frame=0;if(!enabled)return;if(outputRoot==null&&ReviewRoot.IsConfigured)outputRoot=ReviewRoot.Evidence;start=Stopwatch.GetTimestamp();managed=GC.GetTotalMemory(false);frame=Time.frameCount;}
   public void Dispose(){if(enabled&&points.Count<8192)points.Add(new Point{phase=name,startMs=start*1000d/Stopwatch.Frequency,durationMs=(Stopwatch.GetTimestamp()-start)*1000d/Stopwatch.Frequency,frame=frame,managedDelta=GC.GetTotalMemory(false)-managed});}
  }
  public static Scope Measure(string phase)=>new Scope(phase);
  public static void Interval(string phase,long start,int frame){if(active&&points.Count<8192)points.Add(new Point{phase=phase,startMs=start*1000d/Stopwatch.Frequency,durationMs=(Stopwatch.GetTimestamp()-start)*1000d/Stopwatch.Frequency,frame=frame});}
  public static T Load<T>(string path)where T:UnityEngine.Object {if(!active)return Resources.Load<T>(path);using(Measure("resource/"+typeof(T).Name+"/"+path))return Resources.Load<T>(path);}
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Begin(){points.Clear();outputRoot=null;active=(TravesiaReview.Selected||PulidoMaestroReview.Selected)&&Array.IndexOf(Environment.GetCommandLineArgs(),"--umbral-measure")>=0;if(active){Application.quitting-=Finish;Application.quitting+=Finish;}}
  static void Finish(){if(!active)return;File.WriteAllText(Path.Combine(outputRoot,"load-profile-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff")+".json"),JsonUtility.ToJson(new Report{optimized=TravesiaReview.Optimized,qa=UmbralReview.Qa,points=points.ToArray()}));active=false;}
 }
}
