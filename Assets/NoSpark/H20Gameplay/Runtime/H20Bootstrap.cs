using NoSpark.H17Gameplay;
using NoSpark.StageA;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace NoSpark.H20Gameplay
{
    public static class H20Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Initial(){Install(SceneManager.GetActiveScene());}
        static void Loaded(Scene scene,LoadSceneMode mode){Install(scene);}
        public static void Install(Scene scene)
        {
            if(!scene.IsValid() || !scene.isLoaded || (scene.path!=AlphaState.StartScene && scene.path!=AlphaState.CampaignScene))return;
            foreach(var root in scene.GetRootGameObjects())if(root.GetComponent<H20SceneDriver>())return;
            var go=new GameObject("H20 · observación de experiencia");SceneManager.MoveGameObjectToScene(go,scene);go.AddComponent<H20SceneDriver>();
        }
    }
}
