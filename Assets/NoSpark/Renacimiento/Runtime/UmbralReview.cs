using System;
using System.IO;
using UnityEngine;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Unity {
 public static class UmbralReview {
  public const string Key="NoSpark.Umbral.Alpha",Product="NoSparkUmbral-Alpha1-20261116";
  public static bool Selected {get {
#if UNITY_EDITOR
   return TravesiaReview.Selected||PulidoMaestroReview.Selected||UnityEditor.SessionState.GetBool(Key,false);
#else
   return TravesiaReview.Selected||PulidoMaestroReview.Selected||Application.productName==Product;
#endif
  }}
  public static bool Qa=>Selected&&Array.IndexOf(Environment.GetCommandLineArgs(),"--umbral-qa-observe")>=0;
  public static void Validate(string path){string id=Path.GetFileName((path??"").Replace('\\','/'));
#if UNITY_EDITOR
   if(id.StartsWith("f04-test-",StringComparison.Ordinal))return;
#endif
   if(!id.StartsWith("umbral-qa-",StringComparison.Ordinal)&&!id.StartsWith("umbral-review-",StringComparison.Ordinal)&&!id.StartsWith("umbral-editor-",StringComparison.Ordinal))throw new ArgumentException("UMBRAL requiere una partida propia. Las ediciones anteriores se conservan sin migración.");
  }
  public static void ConfigurePortable(){
   string parent=Path.GetFullPath(Path.Combine(Application.dataPath,"..","UmbralData","ReviewRuns"));
   ReviewRoot.UsePortableParent(parent);
   string root=Path.Combine(parent,TravesiaReview.Selected?"umbral-review-travesia":"umbral-review-alpha1");Validate(root);
   ReviewRoot.Configure(root,Directory.Exists(root));
  }
 }
}
