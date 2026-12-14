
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
    public static class RenacerR08CBuild
    {
        const string Root = "E:/NO_SPARK_SALIDAS/RENACER_R08C_20261128/CandidataR08C";
        const string Project = "D:/Unity/NO SPARK IS YOURS";
        const string Product = FoundryExpeditionReview.RenacerR08CProduct;
        const string Version = "0.8.30-renacer-r08c";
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

        public static void Run() => Build(Root, Version);

        public static void RunCinematicIntegration() => Build(
            "E:/NO_SPARK_SALIDAS/RENACER_R08C_11_LAMINAS_20261128/CandidataR08C",
            "0.8.31-renacer-r08c");

        public static void RunCorrections() => Build(
            "E:/NO_SPARK_SALIDAS/RENACER_R08C_0832_20261128/CandidataR08C",
            "0.8.32-renacer-r08c");

        public static void RunPursuitReview() => Build(
            "E:/NO_SPARK_SALIDAS/RENACER_R08C_0833_20261128/CandidataR08C",
            "0.8.33-renacer-r08c");

        public static void RunCinematicHD() => Build(
            "E:/NO_SPARK_SALIDAS/RENACER_R08C_0834_HD_20261128/CandidataR08C",
            "0.8.34-renacer-r08c");

        public static void RunViveroR09() => Build(
            "E:/NO_SPARK_SALIDAS/RENACER_R09_20261128/CandidataR09",
            FoundryExpeditionReview.RenacerR09Version);

        public static void RunCasaR10() => Build(
            "E:/NO_SPARK_SALIDAS/RENACER_R10_20261129/CandidataR10",
            FoundryExpeditionReview.RenacerR10Version);

        public static void RunRepartoR11() => Build(
            "E:/NO_SPARK_SALIDAS/RENACER_R11_20261129/CandidataR11",
            FoundryExpeditionReview.RenacerR11Version);

        public static void RunDungeonAccess() => Build(
            "E:/NO_SPARK_SALIDAS/RENACER_R11_ACCESOS_20261129/CandidataAccesos",
            FoundryExpeditionReview.RenacerDungeonAccessVersion);

        public static void RunFundicionR12() => Build(
            "E:/NO_SPARK_SALIDAS/RENACER_R12_20261129/CandidataR12",
            FoundryExpeditionReview.RenacerR12Version);

        public static void RunFundicionR13() => Build(
            "E:/NO_SPARK_SALIDAS/RENACER_R13_20261129/CandidataR13",
            FoundryExpeditionReview.RenacerR13Version);

        public static void RunFundicionR14() => Build(
            "E:/NO_SPARK_SALIDAS/RENACER_R14_20261129/CandidataR14",
            FoundryExpeditionReview.RenacerR14Version);

        public static void RunFundicionR15() => Build(
            "E:/NO_SPARK_SALIDAS/RENACER_R15_20261129/CandidataR15",
            FoundryExpeditionReview.RenacerR15Version);

        public static void RunFundicionR16() => Build(
            "E:/NO_SPARK_SALIDAS/RENACER_R16_20261129/CandidataR16",
            FoundryExpeditionReview.RenacerR16Version);

        public static void RunFundicionR16Cierre() => Build(
            "E:/NO_SPARK_SALIDAS/RENACER_R16_CIERRE_20261129/CandidataR16Cierre",
            FoundryExpeditionReview.RenacerR16CierreVersion);

        public static void RunFundicionR17() => Build(
            "E:/NO_SPARK_SALIDAS/RENACER_R17_20261129/CandidataR17",
            FoundryExpeditionReview.RenacerR17Version);

        public static void RunFundicionR26Adjustment() => Build(
            "E:/NO_SPARK_SALIDAS/RENACER_R26_AJUSTE_20261130/CandidataR26A",
            FoundryExpeditionReview.RenacerR26AdjustmentVersion);

        public static void RunFundicionR27() => Build(
            "E:/NO_SPARK_SALIDAS/RENACER_R27_PILOTO_20261201/CandidataR27Final",
            FoundryExpeditionReview.RenacerR27Version);

        public static void RunFundicionR27Orientation() => Build(
            "E:/NO_SPARK_SALIDAS/RENACER_ORIENTACION_CASA_20261201/Candidata",
            FoundryExpeditionReview.RenacerR27Version);

        public static void RunFundicionR28() => Build(
            "E:/NO_SPARK_SALIDAS/RENACER_R28_20261201/CandidataR28",
            FoundryExpeditionReview.RenacerR28Version);

        public static void RunFundicionR29() => Build(
            "E:/NO_SPARK_SALIDAS/RENACER_R29_20261202/CandidataR29",
            FoundryExpeditionReview.RenacerR29Version);

        public static void RunExpeditionIntegrated() => Build(
            "E:/NO_SPARK_SALIDAS/RENACER_HITO_INTEGRADO_20261202/CandidataFinal",
            FoundryExpeditionReview.RenacerIntegratedVersion);

        public static void RunTramaOrientation() => Build(
            "E:/NO_SPARK_SALIDAS/RENACER_TRANSICIONES_ORIENTACION_CIERRE_20261202/CandidataFinal",
            FoundryExpeditionReview.RenacerOrientationVersion);

        public static void RunFundicionR26() => Build(
            "E:/NO_SPARK_SALIDAS/RENACER_R26_20261130/CandidataR26",
            FoundryExpeditionReview.RenacerR26Version);

        public static void RunFundicionR25() => Build(
            "E:/NO_SPARK_SALIDAS/RENACER_R25_20261130/CandidataR25",
            FoundryExpeditionReview.RenacerR25Version);

        public static void RunFundicionR24() => Build(
            "E:/NO_SPARK_SALIDAS/RENACER_R24_20261130/CandidataR24",
            FoundryExpeditionReview.RenacerR24Version);

        public static void RunFundicionR23() => Build(
            "E:/NO_SPARK_SALIDAS/RENACER_R23_20261130/CandidataR23",
            FoundryExpeditionReview.RenacerR23Version);

        public static void RunFundicionR22() => Build(
            "E:/NO_SPARK_SALIDAS/RENACER_R22_20261130/CandidataR22",
            FoundryExpeditionReview.RenacerR22Version);

        public static void RunFundicionR21() => Build(
            "E:/NO_SPARK_SALIDAS/RENACER_R21_20261130/CandidataR21",
            FoundryExpeditionReview.RenacerR21Version);

        public static void RunFundicionR20() => Build(
            "E:/NO_SPARK_SALIDAS/RENACER_R20_20261130/CandidataR20",
            FoundryExpeditionReview.RenacerR20Version);

        public static void RunFundicionR19() => Build(
            "E:/NO_SPARK_SALIDAS/RENACER_R19_20261129/CandidataR19",
            FoundryExpeditionReview.RenacerR19Version);

        public static void RunFundicionR18() => Build(
            "E:/NO_SPARK_SALIDAS/RENACER_R18_20261129/CandidataR18",
            FoundryExpeditionReview.RenacerR18Version);

        static void Build(string root, string version) => BuildWithDefines(root, version, Defines);

        public static void BuildBackgroundQa(string root) => BuildWithDefines(root,
            FoundryExpeditionReview.RenacerOrientationVersion, Defines.Concat(new[] { "NOSPARK_QA_BACKGROUND" }).ToArray());

        static void BuildWithDefines(string root, string version, string[] playerDefines)
        {
            if (Directory.GetCurrentDirectory().Replace('\\','/').TrimEnd('/') != Project ||
                Application.unityVersion != "6000.5.5f1" || EditorApplication.isPlayingOrWillChangePlaymode ||
                EditorApplication.isCompiling || Directory.Exists(root) || File.Exists(root))
                throw new InvalidOperationException("Proyecto, Editor o destino de RENACER R-08C no conformes.");

            var target = NamedBuildTarget.Standalone;
            var backend = PlayerSettings.GetScriptingBackend(target);
            if (backend != ScriptingImplementation.Mono2x)
                throw new InvalidOperationException("El backend oficial difiere de R4.");
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (!scenes.SequenceEqual(new[] {Unity.R04Menu.ScenePath,Unity.R01Host.ScenePath}))
                throw new InvalidOperationException("Las escenas habilitadas difieren de R4.");
            bool foundryPainting = version == FoundryExpeditionReview.RenacerR29Version ||
                version == FoundryExpeditionReview.RenacerIntegratedVersion ||
                version == FoundryExpeditionReview.RenacerOrientationVersion;
            if (foundryPainting || version == FoundryExpeditionReview.RenacerR28Version ||
                version == FoundryExpeditionReview.RenacerR27Version)
                ImportSewingPilot(validateOnly: false);

            const BuildOptions options = BuildOptions.DetailedBuildReport | BuildOptions.Development;
            var evidence = Path.Combine(root,"Evidence","Build");
            var output = Path.Combine(root,"Windows","NoSparkFundicion.exe");
            Directory.CreateDirectory(evidence);
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            byte[] before = File.ReadAllBytes(Settings);
            File.WriteAllBytes(Path.Combine(evidence,"ProjectSettings-entrada-editor.asset"),before);
            string company = PlayerSettings.companyName, product = PlayerSettings.productName, previousVersion = PlayerSettings.bundleVersion;
            CP02AssemblyFilter.Enabled = true;
            try
            {
                PlayerSettings.companyName = "NoSparkExperimental";
                PlayerSettings.productName = Product;
                PlayerSettings.bundleVersion = version;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes, target = BuildTarget.StandaloneWindows64, locationPathName = output,
                    options = options, extraScriptingDefines = playerDefines
                });
                var s = report.summary;
                if (s.result == BuildResult.Succeeded && foundryPainting)
                    CopyFoundryPainting(output);
                var pipeline = UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline;
                File.WriteAllText(Path.Combine(evidence,"build-result.json"),JsonUtility.ToJson(new Receipt
                {
                    result=s.result.ToString(), output=s.outputPath, product=Product, company=PlayerSettings.companyName,
                    version=version, editor=Application.unityVersion, platform=s.platform.ToString(), backend=backend.ToString(),
                    options=options.ToString(), scenes=scenes, defines=playerDefines,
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
                PlayerSettings.companyName=company; PlayerSettings.productName=product; PlayerSettings.bundleVersion=previousVersion;
                AssetDatabase.SaveAssets();
                File.WriteAllBytes(Settings,before);
                File.WriteAllText(Path.Combine(evidence,"settings-restored.txt"),
                    File.ReadAllBytes(Settings).SequenceEqual(before) ? "PASS" : "FAIL");
            }
        }

        static void CopyFoundryPainting(string executable)
        {
            var target=Path.Combine(Path.GetDirectoryName(executable),
                Path.GetFileNameWithoutExtension(executable)+"_Data","StreamingAssets","FoundryR29");
            Directory.CreateDirectory(target);
            foreach (string room in new[]{"entrada","almacen","presion","hornos","regulacion","principal"})
                foreach (string file in new[]{room+".png","apoyo-"+room+".png"})
                    File.Copy(Path.Combine(Project,"ArtSources","RenacerR29","Player",file),Path.Combine(target,file));
        }

        static void ImportSewingPilot(bool validateOnly)
        {
            const string folder = "Assets/NoSpark/Renacimiento/Resources/NoSpark/Renacimiento/RenacerR27/";
            foreach (string asset in new[] { "costurero", "mesa-nerea", "mesa-elba", "sombra", "sello",
                "nerea-1", "nerea-2", "nerea-3", "nerea-4", "nerea-5" })
            {
                if (!(AssetImporter.GetAtPath(folder + asset + ".png") is TextureImporter importer))
                    throw new InvalidOperationException("Falta la pintura del piloto: " + asset);
                if (importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single &&
                    importer.npotScale == TextureImporterNPOTScale.None && !importer.mipmapEnabled &&
                    importer.textureCompression == TextureImporterCompression.Uncompressed && importer.alphaIsTransparency)
                    continue;
                if (validateOnly) throw new InvalidOperationException("El piloto requiere los importadores existentes: " + asset);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
        }
    }
}

