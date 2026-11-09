using UnityEngine;
using UnityEngine.SceneManagement;
using NoSpark.H21Gameplay;
using NoSpark.H21Presentation;
using NoSpark.H25Presentation;
using NoSpark.H26Presentation;
using NoSpark.H27Presentation;
using NoSpark.H28Presentation;
namespace NoSpark.H29Presentation
{
    // Called only from the ONE existing H24 reserved card, after legacy activity renderers.
    // Does not subscribe to DrawPresentationCard or create another OnGUI/HUD.
    public static class H29UnifiedPresentation
    {
        public static string DistrictResource(string district)
        {
            switch(district){case "refuge":case "vivero":case "fundicion":case "embalse":case "archivo":case "corazon":
                return "NoSpark/H29Presentation/"+district;default:return null;}
        }
        public static bool Draw(Rect area,ref Vector2 scroll,H21PresentationSnapshot s)
        {
            if(s==null || !H21ReadableCard.ValidRect(area) || Event.current==null)return false;
            // Legacy H21/H22/H23 owns all selected activities; don't replace their information.
            if(!string.IsNullOrEmpty(s.activityId))return false;
            if(s.operationSuspended)return H28ContinuityView.Draw(area,ref scroll,s);
            if(!string.IsNullOrEmpty(s.operationId))
            {
                // Objective only when gameplay actually publishes objective/progress.
                bool rendered=!string.IsNullOrEmpty(s.currentObjective) || s.required>0
                    ? H26ObjectiveView.Draw(area,ref scroll,s)
                    : H25JourneyView.Draw(area,ref scroll,s);
                if(rendered)
                {
                    // Optional short-lived badge from an actual phase change; inside reserved card only.
                    var observer=Object.FindFirstObjectByType<H27SignalObserver>();
                    if(observer && observer.gameObject.scene==SceneManager.GetActiveScene())
                        H27FeedbackView.Draw(new Rect(area.xMax-56f,area.y+8f,44f,44f),observer.Signal);
                }
                return rendered;
            }
            return false; // H24 campaign summary/unknown fallback stays authoritative.
        }
        public static bool DrawDistrictMark(Rect area,string district)
        {
            if(Event.current==null)return false;
            var sprite=H21ReadableCard.Sprite(DistrictResource(district));if(!sprite)return false;
            GUI.DrawTexture(area,sprite.texture,ScaleMode.ScaleToFit,true);return true;
        }
    }
    // Passive observer, one per active H21 source; no draw calls or audio playback.
    public static class H29ObserverBootstrap
    {
        static float nextScan;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset(){nextScan=0;SceneManager.sceneLoaded-=Loaded;Application.onBeforeRender-=Scan;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Start(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;
            Application.onBeforeRender-=Scan;Application.onBeforeRender+=Scan;Scan();}
        static void Loaded(Scene scene,LoadSceneMode mode){nextScan=0;Scan();}
        static void Scan()
        {
            if(Time.unscaledTime<nextScan)return;nextScan=Time.unscaledTime+1f;
            var sources=Object.FindObjectsByType<H21Experience>(FindObjectsInactive.Exclude,FindObjectsSortMode.None);
            int count=0;foreach(var s in sources)if(s && s.isActiveAndEnabled && s.gameObject.scene==SceneManager.GetActiveScene())count++;
            if(count!=1)return;
            foreach(var s in sources)if(s && s.isActiveAndEnabled && s.gameObject.scene==SceneManager.GetActiveScene())
            {
                var observer=s.GetComponent<H27SignalObserver>();if(!observer)observer=s.gameObject.AddComponent<H27SignalObserver>();
                observer.Bind(s);break;
            }
        }
    }
}
