using System;
using System.Collections.Generic;
using System.IO;
using NoSpark.H17Gameplay;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace NoSpark.H18Gameplay.Editor
{
    public static class H18WindowsBuild
    {
        [Serializable] sealed class Receipt {public string unity,result,executable,bytes;public double seconds;}
        public static void Run()
        {
            if(Application.unityVersion!="6000.5.5f1")throw new InvalidOperationException("H18 requiere Unity 6000.5.5f1.");
            string destination=Environment.GetEnvironmentVariable("NOSPARK_H18_BUILD_DIR");
            if(string.IsNullOrEmpty(destination) || Directory.Exists(destination))throw new InvalidOperationException("NOSPARK_H18_BUILD_DIR debe señalar una carpeta nueva fuera del proyecto.");
            string project=Path.GetFullPath(Path.Combine(Application.dataPath,"..")).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
            destination=Path.GetFullPath(destination);
            if(destination.StartsWith(project,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("El build no se escribe dentro del proyecto fuente.");
            if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,BuildTarget.StandaloneWindows64))throw new InvalidOperationException("Falta el módulo Windows Build Support del Editor.");
            var scenes=new List<string>{AlphaState.StartScene,GardenBootstrap.CampaignScene};
            foreach(var scene in EditorBuildSettings.scenes)if(scene.enabled && !scenes.Contains(scene.path))scenes.Add(scene.path);
            foreach(var scene in scenes)if(!File.Exists(scene))throw new FileNotFoundException("Escena de build ausente",scene);
            Directory.CreateDirectory(destination);string executable=Path.Combine(destination,"NO_SPARK_IS_YOURS.exe");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes.ToArray(),locationPathName=executable,target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
            var receipt=new Receipt{unity=Application.unityVersion,result=report.summary.result.ToString(),executable=executable,bytes=report.summary.totalSize.ToString(),seconds=report.summary.totalTime.TotalSeconds};
            File.WriteAllText(Path.Combine(destination,"H18_BUILD_RESULT.json"),JsonUtility.ToJson(receipt,true));
            if(report.summary.result!=BuildResult.Succeeded || !File.Exists(executable))throw new InvalidOperationException("Build Windows no completado; consultar log y H18_BUILD_RESULT.json.");
            Debug.Log("H18 Windows build: "+executable);
        }
    }
}
