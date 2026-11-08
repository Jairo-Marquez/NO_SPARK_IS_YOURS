using System;
using System.IO;
using NoSpark.H17Gameplay;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;

namespace NoSpark.H17Gameplay.Editor
{
    public static class AlphaBuild
    {
        public static readonly string[] Scenes={AlphaState.StartScene,AlphaState.CampaignScene};
        [MenuItem("No Spark/Preparar alfa H17")]
        public static void Prepare()
        {
            Validate();
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            EditorSceneManager.OpenScene(AlphaState.StartScene);
            UnityEngine.Debug.Log("H17: escenas verificadas. Inicia Play desde la portada; build mediante No Spark/Compilar alfa Windows H17.");
        }
        public static void Validate()
        {
            var scenes=EditorBuildSettings.scenes;
            if(scenes.Length!=2)throw new BuildFailedException("H17 requiere exactamente inicio y campaña en Build Settings.");
            for(int i=0;i<2;i++)if(!scenes[i].enabled || scenes[i].path!=Scenes[i] || !File.Exists(Scenes[i]))
                throw new BuildFailedException("Escenas de build incorrectas: "+i);
        }
        [MenuItem("No Spark/Compilar alfa Windows H17")]
        public static void BuildWindows()
        {
            Validate();
            if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,BuildTarget.StandaloneWindows64))
                throw new BuildFailedException("Instala Windows Build Support de Unity 6000.5.5f1 en el equipo de build.");
            string output=Path.GetFullPath(Path.Combine("..","Builds","H17Windows","NO_SPARK_IS_YOURS.exe"));
            var args=Environment.GetCommandLineArgs();
            for(int i=0;i<args.Length-1;i++)if(args[i]=="-h17Output")output=Path.GetFullPath(args[i+1]);
            string assets=Path.GetFullPath("Assets")+Path.DirectorySeparatorChar;
            if(output.StartsWith(assets,StringComparison.OrdinalIgnoreCase) || !output.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))
                throw new BuildFailedException("El destino debe ser un .exe fuera de Assets.");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=Scenes,locationPathName=output,
                target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});
            if(report.summary.result!=BuildResult.Succeeded)throw new BuildFailedException("H17 build: "+report.summary.result);
            UnityEngine.Debug.Log("H17 BUILD_OK "+output+" bytes="+report.summary.totalSize+" time="+report.summary.totalTime);
        }
    }
}
