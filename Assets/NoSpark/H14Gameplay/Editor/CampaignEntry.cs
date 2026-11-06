using UnityEditor;
using UnityEditor.SceneManagement;

namespace NoSpark.H14Gameplay.Editor
{
    static class CampaignEntry
    {
        const string CampaignScene="Assets/NoSpark/H13Gameplay/Scenes/NoSpark_H13_El_Archivo_Recuerda.unity";
        const string Menu="No Spark/Probar campaña H14";

        [MenuItem(Menu,true)]
        static bool CanPlay()=>!EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(Menu)]
        static void Play()
        {
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            EditorSceneManager.OpenScene(CampaignScene,OpenSceneMode.Single);
            EditorApplication.EnterPlaymode();
        }
    }
}
