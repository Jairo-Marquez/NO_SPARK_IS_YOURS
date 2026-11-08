using System;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace NoSpark.H19Gameplay.Editor
{
    public static class H19Tools
    {
        [MenuItem("NoSpark/H19/Comprobar recursos sin cambiar importadores")]
        public static void ResourcesAudit()
        {
            var result=H19PresentationAudit.Capture();string path=EditorUtility.SaveFilePanel("Guardar evidencia real H19",Path.GetTempPath(),"H19_resources_"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss"),"json");
            if(string.IsNullOrEmpty(path))return;
            External(path);File.WriteAllText(path,JsonUtility.ToJson(result,true));Debug.Log("H19 resource audit: "+path);
        }
        [MenuItem("NoSpark/H19/Iniciar diagnóstico de esta sesión",true)]
        static bool CanProfile()=>EditorApplication.isPlaying;
        [MenuItem("NoSpark/H19/Iniciar diagnóstico de esta sesión")]
        public static void Profile()
        {
            if(!EditorApplication.isPlaying)throw new InvalidOperationException("Enter Play Mode first.");
            if(UnityEngine.Object.FindAnyObjectByType<H19Diagnostics>())return;
            var root=new GameObject("H19 diagnóstico explícito");UnityEngine.Object.DontDestroyOnLoad(root);root.AddComponent<H19Diagnostics>();
        }
        [MenuItem("NoSpark/H19/Exportar diagnóstico de esta sesión")]
        public static void Export()
        {
            var probe=UnityEngine.Object.FindAnyObjectByType<H19Diagnostics>();if(!probe)throw new InvalidOperationException("Start the session diagnostic first.");
            string path=EditorUtility.SaveFilePanel("Exportar mediciones",Path.GetTempPath(),"H19_performance_"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss"),"json");
            if(!string.IsNullOrEmpty(path))probe.Export(path);
        }
        static void External(string path)
        {
            string root=Path.GetFullPath(Path.Combine(Application.dataPath,"..")).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
            if(Path.GetFullPath(path).StartsWith(root,StringComparison.OrdinalIgnoreCase) || File.Exists(path))throw new IOException("Use a new file outside the project.");
        }
    }
}
