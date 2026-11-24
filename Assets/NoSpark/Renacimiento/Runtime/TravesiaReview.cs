using System;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity {
 public static class TravesiaReview {
  public const string Key="NoSpark.Travesia.Alpha",Product="NoSparkTravesia-Alpha1-20261116";
  public static bool Selected {get {
#if UNITY_EDITOR
   return FaroReview.Selected||UnityEditor.SessionState.GetBool(Key,false);
#else
   return FaroReview.Selected||Application.productName==Product;
#endif
  }}
  // Diagnostic reference path only affects resource creation, never simulation or progress.
  public static bool Optimized=>Selected&&Array.IndexOf(Environment.GetCommandLineArgs(),"--travesia-reference-loads")<0;
  public static string SaveMessage(string detail,bool creating=false){
   if(string.IsNullOrEmpty(detail))return "";
   Debug.LogWarning("TRAVESIA storage detail: "+detail);
   if(detail.IndexOf("ruta más corta",StringComparison.OrdinalIgnoreCase)>=0)return "Usa una carpeta con una ruta más corta. Tu progreso se conserva.";
   if(detail.IndexOf("denied",StringComparison.OrdinalIgnoreCase)>=0||detail.IndexOf("acceso",StringComparison.OrdinalIgnoreCase)>=0)return "No se pudo acceder a la partida. Comprueba los permisos de la carpeta. Tu progreso se conserva.";
   return creating?"No se pudo crear la partida. Comprueba el espacio y los permisos de la carpeta. Tu progreso anterior se conserva.":"No se puede abrir esta partida: es incompatible o está dañada. Los datos se conservan. Consulta el registro.";
  }
 }
}
