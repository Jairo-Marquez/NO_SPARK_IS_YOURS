using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace NoSpark.Renacimiento.Editor
{
    public static class CosturaBuildC01
    {
        public const string Output="D:/Unity/OperacionTrama/Fase2/E06/Candidata01/Builds/WindowsReview/NoSparkCostura.exe";
        public static void Queue()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||BuildPipeline.isBuildingPlayer)throw new InvalidOperationException("Editor must be stopped, compiled and without an active build");
            for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)if(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Dirty scene");
            if(File.Exists(Output))throw new IOException("Do not overwrite sealed build");
            EditorApplication.delayCall+=Run;
        }
        public static void Run()
        {
            const string evidence="D:/Unity/OperacionTrama/Fase2/E06/Candidata01/evidencias/";
            if(!string.Equals(Path.GetFullPath(Application.dataPath),Path.GetFullPath("D:/Unity/NO SPARK IS YOURS/Assets"),StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Official project only");
            string company=PlayerSettings.companyName,product=PlayerSettings.productName,version=PlayerSettings.bundleVersion;
            var backend=PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone);var allSettings=Directory.GetFiles("ProjectSettings","*",SearchOption.AllDirectories).ToDictionary(p=>p,p=>File.ReadAllBytes(p));byte[] settings=File.ReadAllBytes("ProjectSettings/ProjectSettings.asset");byte[] timeSettings=File.ReadAllBytes("ProjectSettings/TimeManager.asset");
            File.WriteAllBytes(evidence+"ProjectSettings-before-build.asset",settings);
            try{
                PlayerSettings.companyName="NoSparkTramaCosturaProto01";PlayerSettings.productName="NoSparkTrama-Costura-Prototype1";PlayerSettings.bundleVersion="0.1.0-costura-prototype-c01";
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
                Directory.CreateDirectory(Path.GetDirectoryName(Output));
                var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Unity.R04Menu.ScenePath,Unity.R01Host.ScenePath},target=BuildTarget.StandaloneWindows64,locationPathName=Output,options=BuildOptions.DetailedBuildReport});
                var r=report.summary;
                File.WriteAllText(evidence+"build-result.json",JsonUtility.ToJson(new Result{result=r.result.ToString(),errors=r.totalErrors,warnings=r.totalWarnings,seconds=r.totalTime.TotalSeconds,bytes=r.totalSize,output=r.outputPath,company=PlayerSettings.companyName,product=PlayerSettings.productName,version=PlayerSettings.bundleVersion},true));
                File.WriteAllText(evidence+"build-messages.txt",string.Join("\n",report.steps.SelectMany(s=>s.messages).Select(m=>m.type+": "+m.content)));
                string reportPath=AssetDatabase.GetAssetPath(report);if(File.Exists(reportPath))File.Copy(reportPath,evidence+"LastBuild.buildreport",false);
            }catch(Exception ex){File.WriteAllText(evidence+"build-exception.txt",ex.ToString());Debug.LogException(ex);}
            finally{
                PlayerSettings.companyName=company;PlayerSettings.productName=product;PlayerSettings.bundleVersion=version;PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,backend);
                AssetDatabase.SaveAssets();foreach(var setting in allSettings){var current=File.ReadAllBytes(setting.Key);if(!current.SequenceEqual(setting.Value)){File.WriteAllBytes(evidence+Path.GetFileName(setting.Key)+"-serialized",current);File.WriteAllBytes(setting.Key,setting.Value);}}File.WriteAllBytes(evidence+"TimeManager-serialized.asset",File.ReadAllBytes("ProjectSettings/TimeManager.asset"));File.WriteAllBytes("ProjectSettings/TimeManager.asset",timeSettings);File.WriteAllBytes("ProjectSettings/ProjectSettings.asset",settings);
                File.WriteAllText(evidence+"settings-restored.txt",Convert.ToBase64String(File.ReadAllBytes("ProjectSettings/ProjectSettings.asset"))==Convert.ToBase64String(settings)?"PASS exact bytes restored":"FAIL");
            }
        }
        [Serializable] sealed class Result {public string result,output,company,product,version;public int errors,warnings;public double seconds;public ulong bytes;}
    }
}
