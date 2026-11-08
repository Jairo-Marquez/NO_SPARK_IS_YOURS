using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using NoSpark.H17Gameplay;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace NoSpark.H19Gameplay.Editor
{
    public static class H19WindowsBuild
    {
        [Serializable] sealed class FileHash {public string path,sha256;}
        [Serializable] sealed class Receipt
        {public string unity,utc,baseCommit,result,executable,exeSha256,error;public bool development,configurationUnchanged;public string[] scenes;public double seconds;public FileHash[] files;}
        static string Hash(string path){using(var sha=SHA256.Create())using(var file=File.OpenRead(path))return BitConverter.ToString(sha.ComputeHash(file)).Replace("-","").ToLowerInvariant();}
        static string Configuration()
        {
            var rows=new List<string>();foreach(string folder in new[]{"Packages","ProjectSettings"})
            {var files=Directory.GetFiles(folder,"*",SearchOption.AllDirectories);Array.Sort(files,StringComparer.Ordinal);foreach(var file in files)rows.Add(file.Replace('\\','/')+" "+Hash(file));}
            return string.Join("\n",rows);
        }
        public static void Run()
        {
            if(Application.unityVersion!="6000.5.5f1")throw new InvalidOperationException("H19 requires Unity 6000.5.5f1.");
            string output=Environment.GetEnvironmentVariable("NOSPARK_H19_BUILD_DIR");
            if(string.IsNullOrWhiteSpace(output))throw new InvalidOperationException("Set NOSPARK_H19_BUILD_DIR to a new external folder.");
            output=Path.GetFullPath(output);
            string project=Path.GetFullPath(Path.Combine(Application.dataPath,"..")).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
            if(Directory.Exists(output) || File.Exists(output) || output.StartsWith(project,StringComparison.OrdinalIgnoreCase))throw new IOException("Build destination must be NEW and outside the project.");
            if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,BuildTarget.StandaloneWindows64))throw new InvalidOperationException("Windows Build Support is unavailable.");
            var scenes=new List<string>{AlphaState.StartScene,AlphaState.CampaignScene};
            foreach(var item in EditorBuildSettings.scenes)if(item.enabled && !scenes.Contains(item.path))scenes.Add(item.path);
            foreach(string scene in scenes)if(!File.Exists(scene))throw new FileNotFoundException("Missing build scene",scene);
            string config=Configuration();Directory.CreateDirectory(output);
            var receipt=new Receipt{unity=Application.unityVersion,utc=DateTime.UtcNow.ToString("O"),baseCommit="77bdd6b (declared snapshot; no .git)",
                result="Failed",executable=Path.Combine(output,"NO_SPARK_IS_YOURS.exe"),scenes=scenes.ToArray(),development=Environment.GetEnvironmentVariable("NOSPARK_H19_DEVELOPMENT")=="1"};
            try
            {
                var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=receipt.scenes,locationPathName=receipt.executable,target=BuildTarget.StandaloneWindows64,options=receipt.development?BuildOptions.Development:BuildOptions.None});
                receipt.result=report.summary.result.ToString();receipt.seconds=report.summary.totalTime.TotalSeconds;
                if(report.summary.result!=BuildResult.Succeeded || !File.Exists(receipt.executable))throw new InvalidOperationException("Windows build did not produce a successful executable.");
                receipt.exeSha256=Hash(receipt.executable);
                var hashes=new List<FileHash>();foreach(string file in Directory.GetFiles(output,"*",SearchOption.AllDirectories))hashes.Add(new FileHash{path=file.Substring(output.Length+1).Replace('\\','/'),sha256=Hash(file)});
                receipt.files=hashes.ToArray();
            }
            catch(Exception ex){receipt.result="Failed";receipt.error=ex.ToString();throw;}
            finally
            {
                receipt.configurationUnchanged=config==Configuration();
                if(!receipt.configurationUnchanged){receipt.result="Failed";receipt.error+="\nProtected configuration changed during Unity build; inspect before using.";}
                File.WriteAllText(Path.Combine(output,"H19_BUILD_RESULT.json"),JsonUtility.ToJson(receipt,true));
                if(!receipt.configurationUnchanged)throw new InvalidOperationException("Protected configuration changed; no automatic restoration was performed.");
            }
        }
    }
}
