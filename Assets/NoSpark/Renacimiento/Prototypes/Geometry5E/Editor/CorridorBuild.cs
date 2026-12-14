using System;
using System.IO;
using NoSpark.Renacimiento.Geometry5E;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NoSpark.Renacimiento.Geometry5E.Editor
{
    public static class CorridorBuild
    {
        [Serializable] sealed class Result
        {
            public string scene, output, result, unity;
            public int errors, warnings;
            public ulong bytes;
            public double seconds;
        }

        public static void BuildWindows()
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "--geometry-output");
            if (at < 0 || at+1 == args.Length)
                throw new ArgumentException("Falta --geometry-output.");
            string root = Path.GetFullPath(args[at+1]);
            if (Directory.Exists(root) || File.Exists(root))
                throw new IOException("La candidata requiere un destino nuevo.");

            if (!File.Exists(CorridorHost.ScenePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(CorridorHost.ScenePath));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                new GameObject("Laboratorio geométrico 5E").AddComponent<CorridorHost>();
                if (!EditorSceneManager.SaveScene(scene,CorridorHost.ScenePath))
                    throw new IOException("No se pudo guardar la escena del corredor.");
            }
            string windows = Path.Combine(root,"Windows");
            Directory.CreateDirectory(windows);
            string output = Path.Combine(windows,"NoSparkGeometry5E.exe");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { CorridorHost.ScenePath },
                target = BuildTarget.StandaloneWindows64,
                locationPathName = output,
                options = BuildOptions.DetailedBuildReport
            });
            var summary = report.summary;
            string evidence = Path.Combine(root,"Evidence");
            Directory.CreateDirectory(evidence);
            File.WriteAllText(Path.Combine(evidence,"build-result.json"),JsonUtility.ToJson(new Result
            {
                scene=CorridorHost.ScenePath, output=output, result=summary.result.ToString(),
                unity=Application.unityVersion, errors=summary.totalErrors, warnings=summary.totalWarnings,
                bytes=summary.totalSize, seconds=summary.totalTime.TotalSeconds
            },true));
            if (summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Falló la build de laboratorio: "+summary.result);
        }
    }
}
