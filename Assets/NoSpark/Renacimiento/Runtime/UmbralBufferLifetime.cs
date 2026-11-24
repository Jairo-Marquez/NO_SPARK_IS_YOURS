using System;
using System.Reflection;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity {
 // Narrow compatibility adapter for installed 2D Animation's unconditional fallback allocation.
 // Never edits package code, creates buffers, or touches a live SpriteSkin/deformation system.
 public static class UmbralBufferLifetime {
  static FieldInfo Field {get{foreach(var a in AppDomain.CurrentDomain.GetAssemblies()){var t=a.GetType("UnityEngine.U2D.Animation.GpuDeformationSystem");if(t!=null)return t.GetField("s_FallbackBuffer",BindingFlags.Static|BindingFlags.NonPublic);}return null;}}
  public static bool Present=>Field?.GetValue(null) is ComputeBuffer b&&b.IsValid();
  public static bool ReleaseUnused(){
   foreach(var a in AppDomain.CurrentDomain.GetAssemblies()){var t=a.GetType("UnityEngine.U2D.Animation.SpriteSkin");if(t!=null&&UnityEngine.Object.FindObjectsByType(t,FindObjectsInactive.Include).Length>0){Debug.LogWarning("UMBRAL: SpriteSkin still alive; package fallback remains package-owned.");return false;}}
   var f=Field;if(f==null)return false;var b=f.GetValue(null) as ComputeBuffer;if(b==null)return false;bool valid=b.IsValid();b.Release();f.SetValue(null,null);Debug.Log("UMBRAL: released unused 2D Animation fallback buffer; valid before="+valid);return valid;
  }
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Initialize(){if(!UmbralReview.Selected)return;Application.quitting+=()=>Debug.Log("UMBRAL fallback buffer at quit: valid="+Present);if(Array.IndexOf(Environment.GetCommandLineArgs(),"--umbral-keep-fallback")<0){Application.quitting-=Quit;Application.quitting+=Quit;}}
  static void Quit(){ReleaseUnused();}
 }
}
