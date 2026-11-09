using NoSpark.H17Gameplay;
using NoSpark.Operation;
using NoSpark.StageA;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace NoSpark.H21Gameplay
{
    public static class H21Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;ResearchJourney.H21Launch=Pilot;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Initial(){Install(SceneManager.GetActiveScene());}
        static void Loaded(Scene scene,LoadSceneMode mode){Install(scene);}
        public static H21Experience Install(Scene scene)
        {
            if(!scene.IsValid() || !scene.isLoaded || scene.path!=AlphaState.CampaignScene)return null;
            foreach(var root in scene.GetRootGameObjects()){var existing=root.GetComponent<H21Experience>();if(existing)return existing;}
            var go=new GameObject("H21 · actividades opcionales");SceneManager.MoveGameObjectToScene(go,scene);return go.AddComponent<H21Experience>();
        }
        static bool Pilot(StageASession s,OperationDirector owner,int index)
        {var experience=Install(s.gameObject.scene);return experience && experience.AcceptPilot(s,owner,index);}
    }
}
