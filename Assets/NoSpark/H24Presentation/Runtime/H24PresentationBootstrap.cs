using UnityEngine;
using UnityEngine.SceneManagement;
using NoSpark.H21Gameplay;
namespace NoSpark.H24Presentation
{
    public static class H24PresentationBootstrap
    {
        static float nextScan;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset(){nextScan=0;SceneManager.sceneLoaded-=Loaded;Application.onBeforeRender-=Attach;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Start()
        {
            SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;
            // Hook once to discover gameplay installed after sceneLoaded. No new scene/root/session.
            Application.onBeforeRender-=Attach;Application.onBeforeRender+=Attach;Attach();
        }
        static void Loaded(Scene scene,LoadSceneMode mode){nextScan=0;Attach();}
        static void Attach()
        {
            if(Time.unscaledTime<nextScan)return;nextScan=Time.unscaledTime+.5f;
            var sources=Object.FindObjectsByType<H21Experience>(FindObjectsInactive.Exclude,FindObjectsSortMode.None);
            int activeCount=0;
            foreach(var source in sources)
                if(source.gameObject.scene==SceneManager.GetActiveScene() && source.isActiveAndEnabled)activeCount++;
            foreach(var source in sources)
            {
                if(source.gameObject.scene!=SceneManager.GetActiveScene() || !source.isActiveAndEnabled)continue;
                var coordinator=source.GetComponent<H24PresentationCoordinator>();
                if(activeCount!=1){if(coordinator)coordinator.UniqueSource=false;continue;}
                if(!coordinator)coordinator=source.gameObject.AddComponent<H24PresentationCoordinator>();
                coordinator.UniqueSource=true;
            }
        }
    }
}
