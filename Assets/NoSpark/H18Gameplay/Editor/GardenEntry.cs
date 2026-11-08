using UnityEditor;
using UnityEditor.SceneManagement;
using NoSpark.H17Gameplay;
namespace NoSpark.H18Gameplay.Editor
{
    public static class GardenEntry
    {
        [MenuItem("No Spark/Probar campaña H18")]
        public static void Open()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            EditorSceneManager.OpenScene(AlphaState.StartScene);
            EditorApplication.EnterPlaymode();
        }
    }
}
