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
    public static class FoundryExpeditionBuild
    {
        public const string Output="D:/Unity/OperacionFundicion/PrimeraExpedicion/Builds/WindowsPlayerRelease13/NoSparkFundicion.exe";
        public const string Evidence="D:/Unity/OperacionFundicion/PrimeraExpedicion/evidencias/";
        const string TacticsRoot="D:/Unity/OperacionFundicion/SegundaVisitaTacticaC01/";
        const string PatioRoot="D:/Unity/OperacionFundicion/PatioApoyoC01/";
        const string SpoolRoot="D:/Unity/OperacionFundicion/CarreteAstilladoC01/";
        public static void Build() => Build(Output,Evidence,Array.Empty<string>());
        public static void BuildTacticsCandidate() => Build(
            TacticsRoot+"Windows/NoSparkFundicion.exe",TacticsRoot+"Evidence/Build/Player/",Array.Empty<string>());
        public static void BuildTacticsQa() => Build(
            TacticsRoot+"QA/Windows/NoSparkFundicion.exe",TacticsRoot+"Evidence/Build/QA/",new[]{"NOSPARK_FOUNDRY_TACTICS_QA"});
        public static void BuildPatioCandidate() => Build(
            PatioRoot+"Windows/NoSparkFundicion.exe",PatioRoot+"Evidence/Build/Player/",Array.Empty<string>());
        public static void BuildPatioQa() => Build(
            PatioRoot+"QA/Windows/NoSparkFundicion.exe",PatioRoot+"Evidence/Build/QA/",new[]{"NOSPARK_FOUNDRY_PATIO_QA"});
        public static void BuildSpoolCandidate() => Build(
            SpoolRoot+"Windows/NoSparkFundicion.exe",SpoolRoot+"Evidence/Build/Player/",Array.Empty<string>());
        public static void BuildSpoolStabilization() => Build(
            "D:/Unity/OperacionFundicion/CarreteAstilladoC01_Estabilizada/Windows/NoSparkFundicion.exe",
            "D:/Unity/OperacionFundicion/CarreteAstilladoC01_Estabilizada/Evidence/Build/",Array.Empty<string>());
        public static void BuildLastEmberCandidate() => Build(
            "D:/Unity/OperacionFundicion/UltimaBrasaC01/Windows/NoSparkFundicion.exe",
            "D:/Unity/OperacionFundicion/UltimaBrasaC01/Evidence/Build/",Array.Empty<string>());
        public static void BuildLoomCandidate() => Build(
            "D:/Unity/OperacionFundicion/TelarGemelaC01/Windows/NoSparkFundicion.exe",
            "D:/Unity/OperacionFundicion/TelarGemelaC01/Evidence/Build/",Array.Empty<string>());
        public static void BuildTwoVisitsCandidate() => Build(
            "D:/Unity/OperacionFundicion/DosVisitasC01/Windows/NoSparkFundicion.exe",
            "D:/Unity/OperacionFundicion/DosVisitasC01/Evidence/Build/",Array.Empty<string>());
        public static void BuildPressureAndOvensCandidate() => Build(
            "D:/Unity/OperacionFundicion/PresionYHornosC01/Windows/NoSparkFundicion.exe",
            "D:/Unity/OperacionFundicion/PresionYHornosC01/Evidence/Build/",Array.Empty<string>());
        public static void BuildCanalCandidate() => Build(
            "D:/Unity/OperacionFundicion/CanalDelPatioC01/Windows/NoSparkFundicion.exe",
            "D:/Unity/OperacionFundicion/CanalDelPatioC01/Evidence/Build/",Array.Empty<string>());
        public static void BuildCanalC02() => Build(
            "D:/Unity/OperacionFundicion/CanalDelPatioC02/Windows/NoSparkFundicion.exe",
            "D:/Unity/OperacionFundicion/CanalDelPatioC02/Evidence/Build/",Array.Empty<string>());
        public static void BuildTramaC03() => Build(
            "D:/Unity/OperacionFundicion/TramaFundicionC03/Windows/NoSparkFundicion.exe",
            "D:/Unity/OperacionFundicion/TramaFundicionC03/Evidence/Build/",Array.Empty<string>(),FoundryExpeditionReview.TramaProduct);
        public static void BuildViveroC04() => Build(
            "D:/Unity/OperacionFundicion/ViveroC04/Windows/NoSparkFundicion.exe",
            "D:/Unity/OperacionFundicion/ViveroC04/Evidence/Build/",Array.Empty<string>(),FoundryExpeditionReview.DownstreamProduct);
        public static void BuildFichasC05() => Build(
            "D:/Unity/OperacionFundicion/FichasC05/Windows/NoSparkFundicion.exe",
            "D:/Unity/OperacionFundicion/FichasC05/Evidence/Build/",Array.Empty<string>(),FoundryExpeditionReview.ArchiveProduct);
        public static void BuildFichasC05Orientacion() => Build(
            "D:/Unity/OperacionFundicion/FichasC05/Candidata02/Windows/NoSparkFundicion.exe",
            "D:/Unity/OperacionFundicion/FichasC05/Candidata02/Evidence/Build/",Array.Empty<string>(),FoundryExpeditionReview.ArchiveProduct);
        public static void BuildFichasC05Regreso() => Build(
            "D:/Unity/OperacionFundicion/FichasC05/Candidata03_Regreso/Windows/NoSparkFundicion.exe",
            "D:/Unity/OperacionFundicion/FichasC05/Candidata03_Regreso/Evidence/Build/",Array.Empty<string>(),FoundryExpeditionReview.ArchiveProduct);
        public static void BuildFichasC05RegresoLatencia() => Build(
            "D:/Unity/OperacionFundicion/FichasC05/Candidata03_Regreso_Latencia/Windows/NoSparkFundicion.exe",
            "D:/Unity/OperacionFundicion/FichasC05/Candidata03_Regreso_Latencia/Evidence/Build/",Array.Empty<string>(),FoundryExpeditionReview.ArchiveProduct);
        public static void BuildFichasC05Ruta() => Build(
            "D:/Unity/OperacionFundicion/FichasC05/Candidata04_Ruta/Windows/NoSparkFundicion.exe",
            "D:/Unity/OperacionFundicion/FichasC05/Candidata04_Ruta/Evidence/Build/",Array.Empty<string>(),FoundryExpeditionReview.ArchiveProduct);
        public static void BuildFichasC05PrimerReparto() => Build(
            "D:/Unity/OperacionFundicion/FichasC05/Candidata05_ElPrimerReparto/Windows/NoSparkFundicion.exe",
            "D:/Unity/OperacionFundicion/FichasC05/Candidata05_ElPrimerReparto/Evidence/Build/",Array.Empty<string>(),FoundryExpeditionReview.ArchiveProduct);
        public static void BuildFichasC06()
        {
            const string destination = "E:/NO_SPARK_SALIDAS/Builds/Fundicion/C06/";
            Build(destination+"Windows/NoSparkFundicion.exe",destination+"Evidence/Build/",Array.Empty<string>(),
                FoundryExpeditionReview.ArchiveProduct,"0.8.6-distribucion");
        }

        public static void BuildFichasC07()
        {
            const string destination = "E:/NO_SPARK_SALIDAS/Builds/Fundicion/C07/";
            Build(destination+"Windows/NoSparkFundicion.exe",destination+"Evidence/Build/",Array.Empty<string>(),
                FoundryExpeditionReview.DispatchProduct,"0.8.7-embarcadero");
        }

        public static void BuildFichasC08()
        {
            const string destination = "E:/NO_SPARK_SALIDAS/Builds/Fundicion/C08/";
            Build(destination+"Windows/NoSparkFundicion.exe",destination+"Evidence/Build/",Array.Empty<string>(),
                FoundryExpeditionReview.ReturnProduct,"0.8.8-compuerta");
        }

        public static void BuildFichasC08Mapa()
        {
            const string destination = "E:/NO_SPARK_SALIDAS/Builds/Fundicion/C08_Mapa/";
            Build(destination+"Windows/NoSparkFundicion.exe",destination+"Evidence/Build/",Array.Empty<string>(),
                FoundryExpeditionReview.MapProduct,"0.8.8-mapa");
        }

        public static void BuildFichasC08MapaCompacto()
        {
            const string destination = "E:/NO_SPARK_SALIDAS/Builds/Fundicion/C08_Mapa_Compacto/";
            Build(destination+"Windows/NoSparkFundicion.exe",destination+"Evidence/Build/",Array.Empty<string>(),
                FoundryExpeditionReview.MapProduct,"0.8.8-mapa-compacto");
        }

        public static void BuildFichasC08MapaZonas()
        {
            const string destination = "E:/NO_SPARK_SALIDAS/Builds/Fundicion/C08_Mapa_Zonas/";
            Build(destination+"Windows/NoSparkFundicion.exe",destination+"Evidence/Build/",Array.Empty<string>(),
                FoundryExpeditionReview.MapProduct,"0.8.8-mapa-zonas");
        }

        public static void BuildFichasC08BaseTecnica()
        {
            const string destination = "E:/NO_SPARK_SALIDAS/Builds/Fundicion/FASE2A_BASE_TECNICA/";
            Build(destination + "Windows/NoSparkFundicion.exe", destination + "Evidence/Build/",
                Array.Empty<string>(), FoundryExpeditionReview.MapProduct, "0.8.8-mapa-zonas");
        }

        public static void BuildFichasC08Saneamiento()
        {
            const string destination = "E:/NO_SPARK_SALIDAS/Builds/Fundicion/FASE2B_SANEAMIENTO/";
            Build(destination + "Windows/NoSparkFundicion.exe", destination + "Evidence/Build/",
                Array.Empty<string>(), FoundryExpeditionReview.MapProduct, "0.8.8-mapa-zonas");
        }

        public static void BuildFichasC08Recursos()
        {
            const string destination = "E:/NO_SPARK_SALIDAS/Builds/Fundicion/FASE2C_RECURSOS/";
            Build(destination + "Windows/NoSparkFundicion.exe", destination + "Evidence/Build/",
                Array.Empty<string>(), FoundryExpeditionReview.MapProduct, "0.8.8-mapa-zonas");
        }

        public static void BuildFichasC05TallerTesa()
        {
            const string root="D:/Unity/OperacionFundicion/FichasC05/Candidata02_TallerTesa/";
            if(File.Exists(root+"Windows/NoSparkFundicion.exe"))throw new IOException("La build existente se conserva.");
            foreach(string name in new[]{"taller-detalle","luz-banco","tesa"})
            {
                string asset="Assets/NoSpark/Renacimiento/Resources/NoSpark/Renacimiento/PatioTesaC05/"+name+".png";
                var importer=(TextureImporter)AssetImporter.GetAtPath(asset);
                var filter=name=="tesa"?FilterMode.Point:FilterMode.Bilinear;
                if(importer.textureType==TextureImporterType.Default&&importer.filterMode==filter&&
                    importer.textureCompression==TextureImporterCompression.Uncompressed)continue;
                importer.textureType=TextureImporterType.Default;
                importer.npotScale=TextureImporterNPOTScale.None;
                importer.mipmapEnabled=false;
                importer.filterMode=filter;
                importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency=true;
                importer.SaveAndReimport();
            }
            Build(root+"Windows/NoSparkFundicion.exe",root+"Evidence/Build/",Array.Empty<string>(),FoundryExpeditionReview.ArchiveProduct);
        }
        public static void BuildVentilationFindCandidate() => Build(
            "D:/Unity/OperacionFundicion/HallazgosVentilacionC01/Windows/NoSparkFundicion.exe",
            "D:/Unity/OperacionFundicion/HallazgosVentilacionC01/Evidence/Build/",Array.Empty<string>());
        public static void BuildSpoolQa() => Build(
            SpoolRoot+"QA/Windows/NoSparkFundicion.exe",SpoolRoot+"Evidence/Build/QA/",new[]{"NOSPARK_FOUNDRY_SPOOL_QA"});
        static void Build(string output,string evidence,string[] defines,string edition=FoundryExpeditionReview.Product,string versionOverride=null)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling)throw new InvalidOperationException("Editor debe estar detenido y compilado");
            if(File.Exists(output))throw new IOException("La build experimental existente no se sobrescribe");
            Directory.CreateDirectory(evidence);
            string company=PlayerSettings.companyName,product=PlayerSettings.productName,version=PlayerSettings.bundleVersion;
            var backend=PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone);
            byte[] settings=File.ReadAllBytes("ProjectSettings/ProjectSettings.asset");
            File.WriteAllBytes(evidence+"ProjectSettings-before-build.asset",settings);
            BuildReport report=null;
            try
            {
                PlayerSettings.companyName="NoSparkExperimental";
                PlayerSettings.productName=edition;
                PlayerSettings.bundleVersion=versionOverride??(edition==FoundryExpeditionReview.ArchiveProduct?"0.8.5-fichas":edition==FoundryExpeditionReview.DownstreamProduct?"0.8.4-vivero":edition==FoundryExpeditionReview.TramaProduct?"0.8.3-trama":"0.8.1-expedition");
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Unity.R04Menu.ScenePath,Unity.R01Host.ScenePath},target=BuildTarget.StandaloneWindows64,locationPathName=output,options=BuildOptions.DetailedBuildReport,extraScriptingDefines=defines});
                var s=report.summary;
                File.WriteAllText(evidence+"build-result.json",JsonUtility.ToJson(new Result{result=s.result.ToString(),errors=s.totalErrors,warnings=s.totalWarnings,seconds=s.totalTime.TotalSeconds,bytes=s.totalSize,output=s.outputPath,product=PlayerSettings.productName},true));
                File.WriteAllText(evidence+"build-messages.txt",string.Join("\n",report.steps.SelectMany(x=>x.messages).Select(x=>x.type+": "+x.content)));
                if(s.result!=BuildResult.Succeeded)throw new InvalidOperationException("La compilaci\u00F3n Windows termin\u00F3 con "+s.result);
            }
            finally
            {
                PlayerSettings.companyName=company;PlayerSettings.productName=product;PlayerSettings.bundleVersion=version;PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,backend);
                AssetDatabase.SaveAssets();File.WriteAllBytes("ProjectSettings/ProjectSettings.asset",settings);
                File.WriteAllText(evidence+"settings-restored.txt",Convert.ToBase64String(File.ReadAllBytes("ProjectSettings/ProjectSettings.asset"))==Convert.ToBase64String(settings)?"PASS":"FAIL");
            }
        }
        [Serializable] sealed class Result {public string result,output,product;public int errors,warnings;public double seconds;public ulong bytes;}
    }
}








