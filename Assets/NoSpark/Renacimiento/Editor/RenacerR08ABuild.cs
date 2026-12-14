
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
    public static class RenacerR08ABuild
    {
        const string Root = "E:/NO_SPARK_SALIDAS/RENACER_R08A_20261127/CandidataWindows";
        const string Project = "D:/Unity/NO SPARK IS YOURS";
        const string Product = FoundryExpeditionReview.RenacerR08AProduct;
        const string Version = "0.8.28-renacer-r08a";
        const string Settings = "ProjectSettings/ProjectSettings.asset";
        static readonly string[] Defines = { "NOSPARK_CP02_PLAYER", "NOSPARK_RENACER_R07_OBSERVER" };

        [Serializable] sealed class Receipt
        {
            public string result, output, product, company, version, editor, platform, backend, options, renderPipeline;
            public string[] scenes, defines, graphics;
            public int errors, warnings;
            public double seconds;
            public ulong bytes;
        }

        public static void Run()
        {
            if (Directory.GetCurrentDirectory().Replace('\\','/').TrimEnd('/') != Project ||
                Application.unityVersion != "6000.5.5f1" || EditorApplication.isPlayingOrWillChangePlaymode ||
                EditorApplication.isCompiling || Directory.Exists(Root) || File.Exists(Root))
                throw new InvalidOperationException("Proyecto, Editor o destino de RENACER R-08 no conformes.");

            var target = NamedBuildTarget.Standalone;
            var backend = PlayerSettings.GetScriptingBackend(target);
            if (backend != ScriptingImplementation.Mono2x)
                throw new InvalidOperationException("El backend oficial difiere de R4.");
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (!scenes.SequenceEqual(new[] {Unity.R04Menu.ScenePath,Unity.R01Host.ScenePath}))
                throw new InvalidOperationException("Las escenas habilitadas difieren de R4.");

            const BuildOptions options = BuildOptions.DetailedBuildReport | BuildOptions.Development;
            var evidence = Path.Combine(Root,"Evidence","Build");
            var output = Path.Combine(Root,"Windows","NoSparkFundicion.exe");
            Directory.CreateDirectory(evidence);
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            byte[] before = File.ReadAllBytes(Settings);
            File.WriteAllBytes(Path.Combine(evidence,"ProjectSettings-entrada-editor.asset"),before);
            string company = PlayerSettings.companyName, product = PlayerSettings.productName, version = PlayerSettings.bundleVersion;
            CP02AssemblyFilter.Enabled = true;
            try
            {
                PlayerSettings.companyName = "NoSparkExperimental";
                PlayerSettings.productName = Product;
                PlayerSettings.bundleVersion = Version;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes, target = BuildTarget.StandaloneWindows64, locationPathName = output,
                    options = options, extraScriptingDefines = Defines
                });
                var s = report.summary;
                var pipeline = UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline;
                File.WriteAllText(Path.Combine(evidence,"build-result.json"),JsonUtility.ToJson(new Receipt
                {
                    result=s.result.ToString(), output=s.outputPath, product=Product, company=PlayerSettings.companyName,
                    version=Version, editor=Application.unityVersion, platform=s.platform.ToString(), backend=backend.ToString(),
                    options=options.ToString(), scenes=scenes, defines=Defines,
                    graphics=PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64).Select(g=>g.ToString()).ToArray(),
                    renderPipeline=pipeline ? AssetDatabase.GetAssetPath(pipeline) : string.Empty,
                    errors=s.totalErrors, warnings=s.totalWarnings, seconds=s.totalTime.TotalSeconds, bytes=s.totalSize
                },true));
                File.WriteAllLines(Path.Combine(evidence,"build-messages.txt"),
                    report.steps.SelectMany(step=>step.messages).Select(m=>m.type+": "+m.content));
                if (s.result != BuildResult.Succeeded) throw new InvalidOperationException("Build Windows "+s.result);
            }
            finally
            {
                CP02AssemblyFilter.Enabled = false;
                PlayerSettings.companyName=company; PlayerSettings.productName=product; PlayerSettings.bundleVersion=version;
                AssetDatabase.SaveAssets();
                File.WriteAllBytes(Settings,before);
                File.WriteAllText(Path.Combine(evidence,"settings-restored.txt"),
                    File.ReadAllBytes(Settings).SequenceEqual(before) ? "PASS" : "FAIL");
            }
        }
    }
}

