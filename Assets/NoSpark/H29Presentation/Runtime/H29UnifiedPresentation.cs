using UnityEngine;
using UnityEngine.SceneManagement;
using NoSpark.H21Gameplay;
using NoSpark.H21Presentation;
using NoSpark.H25Presentation;
using NoSpark.H26Presentation;
using NoSpark.H27Presentation;
using NoSpark.H28Presentation;
using NoSpark.Operation;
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
        public static bool Draw(Rect area,ref Vector2 scroll,H21PresentationSnapshot s,H27SignalObserver observer=null)
        {
            if(s==null || !H21ReadableCard.ValidRect(area) || Event.current==null)return false;
            // Legacy H21/H22/H23 owns all selected activities; don't replace their information.
            string view=ViewFor(s);
            if(view=="legacy")return false;
            if(view=="continuity")return H28ContinuityView.Draw(area,ref scroll,s);
            if(!string.IsNullOrEmpty(s.operationId) || s.contextId=="refuge")
            {
                // Objective only when gameplay actually publishes objective/progress.
                bool rendered=view=="objective"
                    ? H26ObjectiveView.Draw(area,ref scroll,s)
                    : H25JourneyView.Draw(area,ref scroll,s);
                if(rendered)
                {
                    DrawDistrictMark(new Rect(area.x+8,area.y+8,24,24),s.districtId=="refugio"?"refuge":s.districtId);
                    // Optional short-lived badge from an actual phase change; inside reserved card only.
                    if(observer && observer.isActiveAndEnabled && observer.gameObject.scene==SceneManager.GetActiveScene())
                        H27FeedbackView.Draw(new Rect(area.xMax-56f,area.y+8f,44f,44f),observer.Signal,observer.Opacity);
                }
                return rendered;
            }
            return false; // H24 campaign summary/unknown fallback stays authoritative.
        }
        public static string ViewFor(H21PresentationSnapshot s)
        {
            if(s==null)return "unknown";
            if(!s.loanActive && (s.operationSuspended || s.Campaign?.saveStatus=="write_failed" || s.Campaign?.saveStatus=="unavailable"))return "continuity";
            if(!string.IsNullOrEmpty(s.activityId))return "legacy";
            if(s.contextId=="refuge")return "journey";
            if(s.Campaign!=null && s.Campaign.phaseId!="combat" && s.Campaign.phaseId!="exit_required")return "journey";
            return !string.IsNullOrEmpty(s.currentObjective) || s.required>0?"objective":"journey";
        }
        public static bool DrawDistrictMark(Rect area,string district)
        {
            if(Event.current==null)return false;
            var sprite=H21ReadableCard.Sprite(DistrictResource(district));if(!sprite)return false;
            GUI.DrawTexture(area,sprite.texture,ScaleMode.ScaleToFit,true);return true;
        }
    }
    // Installed by the existing H24 coordinator. No second discovery/render loop.
    public static class H29ObserverBootstrap
    {
        public static H27SignalObserver Bind(H21Experience source,OperationDirector owner)
        {
            if(!source)return null;
            var observer=source.GetComponent<H27SignalObserver>();if(!observer)observer=source.gameObject.AddComponent<H27SignalObserver>();
            observer.enabled=true;observer.Bind(source,owner);return observer;
        }
    }
}
