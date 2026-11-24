using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Editor
{
    [InitializeOnLoad] public static class R04Launcher
    {
        static void Guard(){if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Detén Play antes de abrir otra escena.");for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Resuelve la escena modificada antes de continuar.");}
        [MenuItem("NO SPARK/RENACIMIENTO/R-04 Iniciar nueva aventura")]
        public static void OpenMenu(){Guard();PrepareNew();ReviewProfiles.Direct();EditorSceneManager.OpenScene(R04Menu.ScenePath,OpenSceneMode.Single);}
        [MenuItem("NO SPARK/RENACIMIENTO/R-04 Revisión directa del mundo")]
        public static void OpenWorld(){Guard();PrepareNew();ReviewProfiles.Direct();R01Host.FixtureOverride=null;EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);}
        static R04Launcher()
        {
            AssemblyReloadEvents.beforeAssemblyReload+=Release;
            EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.EnteredEditMode)Release();};
        }
        static void Release(){if(ReviewStorageBootstrap.IsConfigured)ReviewStorageBootstrap.Release();}
        public static void PrepareNew()
        {
            SessionState.SetBool(FaroReview.Key,false);SessionState.SetBool(TravesiaReview.Key,false);SessionState.SetBool(UmbralReview.Key,false);SessionState.SetBool(PulsoReview.Key,false);SessionState.SetBool(EvolutionReview.Key,false);SessionState.SetBool(FinalReview.Key,false);SessionState.SetBool(EcosReview.Key,false);SessionState.SetBool(NavigationReview.Key,false);SessionState.SetBool(IntegrationReview.Key,false);SessionState.SetBool(AtmosphereReview.Key,false);SessionState.SetBool(ActorReview.Key,false);SessionState.SetBool(DistrictReview.Key,false);SessionState.SetBool(PatioReview.Key,false);SessionState.SetBool(ExpansionReview.Key,false);SessionState.SetBool(TramaReview.Key,false);
            Guard();Release();SessionState.SetBool("NoSpark.Vinculo.V07",false);SessionState.SetBool("NoSpark.Vinculo.V05",false);SessionState.SetBool("NoSpark.Vinculo.V02",false);SessionState.SetBool("NoSpark.Vinculo.V01",false);SessionState.SetInt("NoSpark.Sinergia.S02",0);SessionState.SetBool("NoSpark.Sinergia.S01",false);SessionState.SetBool("NoSpark.Despertar.Enabled",false);SessionState.SetBool("NoSpark.IteracionDiseno01.Tactical",false);SessionState.SetString(ReviewStorageBootstrap.RootKey,Path.Combine(ReviewStorageBootstrap.AuthorizedParent,"editor-"+Guid.NewGuid().ToString("N")));SessionState.SetBool(ReviewStorageBootstrap.ReopenKey,false);
        }
        [MenuItem("NO SPARK/ITERACION 01/A Original - revisión nueva")]
        public static void ReviewOriginal(){OpenWorld();}
        [MenuItem("NO SPARK/ITERACION 01/B Variante entrada - revisión nueva")]
        public static void ReviewTactical(){OpenWorld();SessionState.SetBool("NoSpark.IteracionDiseno01.Tactical",true);}
        [MenuItem("NO SPARK/DESPERTAR/Nueva revisión integrada")]
        public static void OpenDespertar(){OpenMenu();SessionState.SetBool("NoSpark.Despertar.Enabled",true);}
        public static void PrepareReopen(string root)
        {
            Guard();Release();ReviewStorageBootstrap.ValidateReopen(root);SessionState.SetString(ReviewStorageBootstrap.RootKey,root);SessionState.SetBool(ReviewStorageBootstrap.ReopenKey,true);
        }
        [MenuItem("NO SPARK/RENACIMIENTO/R-04 Continuar revisión F03.1")]
        public static void OpenReview()
        {
            Guard();string root=SessionState.GetString(ReviewStorageBootstrap.RootKey,"");PrepareReopen(root);EditorSceneManager.OpenScene(R04Menu.ScenePath,OpenSceneMode.Single);
        }
        public static void Author()
        {
            Guard();if(File.Exists(R04Menu.ScenePath))throw new InvalidOperationException("Do not overwrite scene");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);new GameObject("Renacimiento · menú cinematográfico").AddComponent<R04Menu>();EditorSceneManager.SaveScene(scene,R04Menu.ScenePath);
            R04ArtAuthoring.Create();
            string backup="D:/Unity/OperacionRenacimiento/R04/EditorBuildSettings_ANTES.asset";if(File.Exists(backup))throw new InvalidOperationException("Do not replace backup");File.Copy("ProjectSettings/EditorBuildSettings.asset",backup);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(R04Menu.ScenePath,true),new EditorBuildSettingsScene(R01Host.ScenePath,true)};
        }
    }
}
