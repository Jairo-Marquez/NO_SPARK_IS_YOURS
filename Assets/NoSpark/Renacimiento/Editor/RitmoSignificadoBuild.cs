using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using NoSpark.Renacimiento.Unity;

namespace NoSpark.Renacimiento.Editor
{
    public static class RitmoSignificadoBuild
    {
        public const string Output = "D:/Unity/OperacionRitmoSignificado/Candidata01/Windows/NoSparkRitmoSignificado.exe";
        const string Evidence = "D:/Unity/OperacionRitmoSignificado/Candidata01/evidencias/";

        public static void Queue()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || BuildPipeline.isBuildingPlayer)
                throw new InvalidOperationException("Editor must be stopped, compiled and without an active build");
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Dirty scene");
            if (File.Exists(Output)) throw new IOException("Do not overwrite sealed build");
            EditorApplication.delayCall += Run;
        }

        public static void Run()
        {
            if (!string.Equals(Path.GetFullPath(Application.dataPath), Path.GetFullPath("D:/Unity/NO SPARK IS YOURS/Assets"), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Official project only");
            Directory.CreateDirectory(Evidence);
            string company = PlayerSettings.companyName, product = PlayerSettings.productName, version = PlayerSettings.bundleVersion;
            var backend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone);
            var allSettings = Directory.GetFiles("ProjectSettings", "*", SearchOption.AllDirectories).ToDictionary(p => p, p => File.ReadAllBytes(p));
            byte[] settings = File.ReadAllBytes("ProjectSettings/ProjectSettings.asset");
            byte[] timeSettings = File.ReadAllBytes("ProjectSettings/TimeManager.asset");
            File.WriteAllBytes(Path.Combine(Evidence, "ProjectSettings-before-build.asset"), settings);
            try
            {
                PlayerSettings.companyName = "NoSparkRitmoSignificado";
                // Keep the full 50-room/144-connection Beta admission guard in the Player.
                PlayerSettings.productName = TesituraReview.BetaProduct;
                PlayerSettings.bundleVersion = "1.1.0-ritmo-significado";
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
                Directory.CreateDirectory(Path.GetDirectoryName(Output));
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { Unity.R04Menu.ScenePath, Unity.R01Host.ScenePath },
                    target = BuildTarget.StandaloneWindows64,
                    locationPathName = Output,
                    options = BuildOptions.DetailedBuildReport
                });
                var summary = report.summary;
                File.WriteAllText(Path.Combine(Evidence, "build-result.json"), JsonUtility.ToJson(new Result
                {
                    result = summary.result.ToString(), errors = summary.totalErrors, warnings = summary.totalWarnings,
                    seconds = summary.totalTime.TotalSeconds, bytes = summary.totalSize, output = summary.outputPath,
                    company = PlayerSettings.companyName, product = PlayerSettings.productName, version = PlayerSettings.bundleVersion
                }, true));
                File.WriteAllText(Path.Combine(Evidence, "build-messages.txt"), string.Join("\n", report.steps.SelectMany(s => s.messages).Select(m => m.type + ": " + m.content)));
            }
            catch (Exception ex)
            {
                File.WriteAllText(Path.Combine(Evidence, "build-exception.txt"), ex.ToString());
                Debug.LogException(ex);
            }
            finally
            {
                PlayerSettings.companyName = company; PlayerSettings.productName = product; PlayerSettings.bundleVersion = version;
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, backend);
                AssetDatabase.SaveAssets();
                foreach (var setting in allSettings)
                {
                    var current = File.ReadAllBytes(setting.Key);
                    if (!current.SequenceEqual(setting.Value))
                    {
                        File.WriteAllBytes(Path.Combine(Evidence, Path.GetFileName(setting.Key) + "-serialized"), current);
                        File.WriteAllBytes(setting.Key, setting.Value);
                    }
                }
                File.WriteAllBytes(Path.Combine(Evidence, "TimeManager-serialized.asset"), File.ReadAllBytes("ProjectSettings/TimeManager.asset"));
                File.WriteAllBytes("ProjectSettings/TimeManager.asset", timeSettings);
                File.WriteAllBytes("ProjectSettings/ProjectSettings.asset", settings);
                File.WriteAllText(Path.Combine(Evidence, "settings-restored.txt"), File.ReadAllBytes("ProjectSettings/ProjectSettings.asset").SequenceEqual(settings) ? "PASS exact bytes restored" : "FAIL");
            }
        }

        [Serializable]
        sealed class Result
        {
            public string result, output, company, product, version;
            public int errors, warnings;
            public double seconds;
            public ulong bytes;
        }
    }
}
