using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Editor
{
    public static class R01Launcher
    {
        [MenuItem("NO SPARK/RENACIMIENTO/R-02 Nuevo mundo")]
        public static void Open()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode){Debug.LogWarning("R01: detén Play antes de abrir otra sesión.");return;}
            for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty){Debug.LogWarning("R01: resuelve voluntariamente la escena modificada.");return;}
            if(!System.IO.File.Exists(R01Host.ScenePath)){Debug.LogError("Falta la escena R01 autorizada; no se sustituye otra escena.");return;}
            EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);Selection.activeObject=Object.FindAnyObjectByType<R01Host>();
        }
        // Explicit one-time authoring, invoked by the R01 delivery process, never by a runtime bootstrap.
        public static void CreateScene()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new System.InvalidOperationException("Stop Play before authoring");
            if(System.IO.File.Exists(R01Host.ScenePath))throw new System.InvalidOperationException("Do not overwrite existing scene");
            for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new System.InvalidOperationException("Dirty scene");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);new GameObject("R01 · composición única").AddComponent<R01Host>();EditorSceneManager.SaveScene(scene,R01Host.ScenePath);
        }
    }
}
