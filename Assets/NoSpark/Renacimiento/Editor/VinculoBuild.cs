using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace NoSpark.Renacimiento.Editor
{
    public static class VinculoBuild
    {
        public const string Output="D:/Unity/OperacionVinculo/V03/Builds/WindowsReview/NoSparkVinculo.exe";
        public static void Queue()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling)throw new InvalidOperationException("Editor must be stopped and compiled");
            for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)if(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Dirty scene");
            if(File.Exists(Output))throw new IOException("Do not overwrite sealed build");
            EditorApplication.delayCall+=Run;
        }
        static void Run()
        {
            const string evidence="D:/Unity/OperacionVinculo/V03/evidencias/";
            if(!string.Equals(Path.GetFullPath(Application.dataPath),Path.GetFullPath("D:/Unity/NO SPARK IS YOURS/Assets"),StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Official project only");
            string company=PlayerSettings.companyName,product=PlayerSettings.productName,version=PlayerSettings.bundleVersion;
            var backend=PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone);byte[] settings=File.ReadAllBytes("ProjectSettings/ProjectSettings.asset");
            File.WriteAllBytes(evidence+"ProjectSettings-before-build.asset",settings);
            try{
                PlayerSettings.companyName="NoSparkVinculoReview";PlayerSettings.productName="NoSparkVinculo-V03-V02-20261114";PlayerSettings.bundleVersion="0.7.0-vinculo-v03-v02";
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
                Directory.CreateDirectory(Path.GetDirectoryName(Output));
                var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Unity.R04Menu.ScenePath,Unity.R01Host.ScenePath},target=BuildTarget.StandaloneWindows64,locationPathName=Output,options=BuildOptions.DetailedBuildReport});
                var r=report.summary;
                File.WriteAllText(evidence+"build-result.json",JsonUtility.ToJson(new Result{result=r.result.ToString(),errors=r.totalErrors,warnings=r.totalWarnings,seconds=r.totalTime.TotalSeconds,bytes=r.totalSize,output=r.outputPath,company=PlayerSettings.companyName,product=PlayerSettings.productName,version=PlayerSettings.bundleVersion},true));
                File.WriteAllText(evidence+"build-messages.txt",string.Join("\n",report.steps.SelectMany(s=>s.messages).Select(m=>m.type+": "+m.content)));
                string reportPath=AssetDatabase.GetAssetPath(report);if(File.Exists(reportPath))File.Copy(reportPath,evidence+"LastBuild.buildreport",true);
            }catch(Exception ex){File.WriteAllText(evidence+"build-exception.txt",ex.ToString());Debug.LogException(ex);}
            finally{
                PlayerSettings.companyName=company;PlayerSettings.productName=product;PlayerSettings.bundleVersion=version;PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,backend);
                AssetDatabase.SaveAssets();File.WriteAllBytes("ProjectSettings/ProjectSettings.asset",settings);
                File.WriteAllText(evidence+"settings-restored.txt",Convert.ToBase64String(File.ReadAllBytes("ProjectSettings/ProjectSettings.asset"))==Convert.ToBase64String(settings)?"PASS exact bytes restored":"FAIL");
            }
        }
        [Serializable] sealed class Result {public string result,output,company,product,version;public int errors,warnings;public double seconds;public ulong bytes;}
    }
}
