using UnityEngine;
using UnityEngine.SceneManagement;
using NoSpark.H17Gameplay;
using NoSpark.H18Audio;
using NoSpark.H19Audio;
namespace NoSpark.H20Audio
{
    // Session preference only. No AudioSource/AudioListener, save writer or cue emitter.
    public sealed class H20AudioControl : MonoBehaviour
    {
        static bool requestedMute;
        H19AudioContext context;
        H18AudioPresenter presenter;
        float probeAt;
        public static bool SessionMuted=>requestedMute;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession(){requestedMute=false;}
        void Update()
        {
            if(Time.unscaledTime<probeAt)return;probeAt=Time.unscaledTime+.5f;
            if(!context)foreach(var c in Object.FindObjectsByType<H19AudioContext>(FindObjectsSortMode.None))
                if(c.gameObject.scene==gameObject.scene){context=c;if(requestedMute)c.SetMuted(true);break;}
            if(!presenter)foreach(var p in Object.FindObjectsByType<H18AudioPresenter>(FindObjectsSortMode.None))
                if(p.gameObject.scene==gameObject.scene){presenter=p;if(requestedMute)p.SetMuted(true);break;}
        }
        public void SetMuted(bool value)
        {requestedMute=value;if(context)context.SetMuted(value);if(presenter)presenter.SetMuted(value);}

    }
    static class H20AudioBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Initial(){Install();}
        static void Loaded(Scene scene,LoadSceneMode mode){Install();}
        static void Install()
        {
            var scene=SceneManager.GetActiveScene();if(scene.path!=AlphaState.StartScene && scene.path!=AlphaState.CampaignScene)return;
            foreach(var c in Object.FindObjectsByType<H20AudioControl>(FindObjectsSortMode.None))if(c.gameObject.scene==scene)return;
            var go=new GameObject("H20 · control de silencio");SceneManager.MoveGameObjectToScene(go,scene);go.AddComponent<H20AudioControl>();
        }
    }
}
