using UnityEngine;
using UnityEngine.SceneManagement;
using NoSpark.StageA;
using NoSpark.Operation;
using NoSpark.H17Gameplay;
using NoSpark.H18Audio;
namespace NoSpark.H19Audio
{
    // Context only; the existing H18 presenter remains the 24-cue owner.
    [DisallowMultipleComponent]
    public sealed class H19AudioContext : MonoBehaviour
    {
        AudioSource domestic;
        H18AudioPresenter cues;
        OperationDirector owner;
        StageASession session;
        AlphaApplication menu;
        bool wasRefuge, wasPaused;
        float normalAmbience, weight;
        string current;
        float nextProbe;
        public bool Muted { get; private set; }
        void Awake()
        {
            domestic=gameObject.AddComponent<AudioSource>();domestic.playOnAwake=false;
            domestic.loop=true;domestic.spatialBlend=0;domestic.volume=0;domestic.priority=240;
        }
        void Update()
        {
            if(Time.unscaledTime>=nextProbe)
            {
                nextProbe=Time.unscaledTime+.5f;
                if(!owner)foreach(var candidate in Object.FindObjectsByType<OperationDirector>(FindObjectsSortMode.None))
                    if(candidate.gameObject.scene==gameObject.scene) { owner=candidate;break; }
                if(!menu)foreach(var candidate in Object.FindObjectsByType<AlphaApplication>(FindObjectsSortMode.None))
                    if(candidate.gameObject.scene==gameObject.scene) { menu=candidate;break; }
                if(owner && !session)session=owner.Session;
                if(owner && !cues) { cues=owner.GetComponent<H18AudioPresenter>();if(cues && Muted)cues.SetMuted(true); }
            }
            bool refuge=owner && owner.InRefuge && owner.gameObject.activeInHierarchy;
            bool title=gameObject.scene.path==AlphaState.StartScene;
            bool paused=session && (session.Paused || menu && menu.MenuOpen);
            if(refuge && !wasRefuge && cues)cues.StopAmbience();
            wasRefuge=refuge;
            if(cues && paused!=wasPaused)
            {
                if(paused) { normalAmbience=cues.ambience;cues.ambience=normalAmbience*.35f; }
                else cues.ambience=normalAmbience;
                wasPaused=paused;
            }
            string wanted=title?"amb_menu":refuge?"amb_refuge":null;
            if(wanted!=current)
            {
                current=wanted;
                if(current!=null)
                {
                    AudioClip clip=null;
                    try { clip=Resources.Load<AudioClip>("NoSpark/H17Presentation/Audio/"+current); } catch(UnityException) { }
                    domestic.Stop();domestic.clip=clip;weight=0;
                    if(clip && !Muted)domestic.Play();
                }
            }
            bool silence=Muted || cues && cues.IsMuted;
            float target=current==null || silence?0:1;
            weight=Mathf.MoveTowards(weight,target,Time.unscaledDeltaTime/.9f);
            domestic.volume=weight*(paused ? .025f : .055f)*(cues ? Mathf.Clamp01(cues.master) : .7f);
            if(weight==0 && current==null)domestic.Stop();
        }
        // Route existing options here when CELULAR provides the UI callback.
        // No new settings writer or PlayerPrefs.
        public void SetMuted(bool value)
        {
            Muted=value;
            if(cues)cues.SetMuted(value);
            if(value) { domestic.Stop();weight=0; }
            else if(current!=null && domestic.clip)domestic.Play();
        }
        void OnDisable()
        {
            if(domestic)domestic.Stop();
            if(cues && wasPaused)cues.ambience=normalAmbience;
            wasPaused=false;
        }
        void OnDestroy() { if(domestic)Destroy(domestic); }
    }
    static class H19AudioBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() { SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Initial() { Install(); }
        static void Loaded(Scene s,LoadSceneMode mode) { Install(); }
        static void Install()
        {
            var scene=SceneManager.GetActiveScene();
            if(scene.path!=AlphaState.StartScene && scene.path!=AlphaState.CampaignScene)return;
            foreach(var existing in Object.FindObjectsByType<H19AudioContext>(FindObjectsSortMode.None))
                if(existing.gameObject.scene==scene)return;
            var go=new GameObject("H19 · Contexto sonoro");
            SceneManager.MoveGameObjectToScene(go,scene);
            go.AddComponent<H19AudioContext>();
        }
    }
}
