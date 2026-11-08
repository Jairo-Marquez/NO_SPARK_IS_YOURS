using System;
using System.IO;
using NoSpark.H19Gameplay.Editor;
using UnityEditor;
using UnityEngine;
namespace NoSpark.H20Gameplay.Editor
{
    public static class H20Evidence
    {
        [Serializable] sealed class Report
        {public string utc,unity,scene,saveFeedback;public bool depot,service,resume,locked,workshop,reduced;public int writes,observers,consumers;public string[] unavailable;}
        [MenuItem("NoSpark/H20/Exportar observación real de hooks")]
        public static void Capture()
        {
            if(!EditorApplication.isPlaying)throw new InvalidOperationException("Enter Play Mode first.");
            var source=UnityEngine.Object.FindAnyObjectByType<H20SessionObserver>();if(!source)throw new InvalidOperationException("No H20 observer in the anchor scene.");
            string path=NewPath("H20_hooks","json");if(string.IsNullOrEmpty(path))return;
            var state=source.State;
            File.WriteAllText(path,JsonUtility.ToJson(new Report{utc=DateTime.UtcNow.ToString("O"),unity=Application.unityVersion,scene=source.gameObject.scene.path,
                depot=state.Depot,service=state.Service,resume=state.Continue,locked=state.Locked,workshop=state.Workshop,reduced=state.ReduceFlashes,
                writes=source.ObservedWrites,saveFeedback=state.Save.ToString(),observers=UnityEngine.Object.FindObjectsByType<H20SessionObserver>(FindObjectsSortMode.None).Length,consumers=UnityEngine.Object.FindObjectsByType<H20Feedback>(FindObjectsSortMode.None).Length,
                unavailable=new[]{"nido_alert: "+H20HookCatalog.UnavailableReason("nido_alert"),"brote_alert: "+H20HookCatalog.UnavailableReason("brote_alert")}},true));
        }
        [MenuItem("NoSpark/H20/Iniciar medición H19 de esta sesión")]
        public static void Profile(){H19Tools.Profile();}
        [MenuItem("NoSpark/H20/Solicitar captura real de Game View")]
        public static void Screenshot()
        {
            if(!EditorApplication.isPlaying)throw new InvalidOperationException("Enter Play Mode first.");
            string path=NewPath("H20_gameview","png");if(string.IsNullOrEmpty(path))return;
            ScreenCapture.CaptureScreenshot(path);Debug.Log("H20 screenshot requested; verify file and scene before using as evidence: "+path);
        }
        static string NewPath(string name,string extension)
        {
            string path=EditorUtility.SaveFilePanel("Guardar evidencia real H20",Path.GetTempPath(),name+"_"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss"),extension);
            if(string.IsNullOrEmpty(path))return null;
            string project=Path.GetFullPath(Path.Combine(Application.dataPath,"..")).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
            if(Path.GetFullPath(path).StartsWith(project,StringComparison.OrdinalIgnoreCase) || File.Exists(path))throw new IOException("Use a NEW file outside the project.");
            return path;
        }
    }
}
