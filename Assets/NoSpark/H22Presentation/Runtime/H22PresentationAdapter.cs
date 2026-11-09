using System;
using UnityEngine;
using NoSpark.H21Gameplay;
using NoSpark.H21Presentation;
namespace NoSpark.H22Presentation
{
    // Pure renderer. One H24 coordinator owns the only subscription for all milestones.
    public static class H22PresentationAdapter
    {
        [Serializable] public sealed class Entry {public string id,title,icon,panel;}
        [Serializable] sealed class Catalog {public Entry[] entries;}
        static Catalog catalog;
        public static Entry Find(string id)
        {
            if(catalog==null){var json=Resources.Load<TextAsset>("NoSpark/H22Presentation/Catalog");
                if(!json)return null;catalog=JsonUtility.FromJson<Catalog>(json.text);}
            if(catalog?.entries==null)return null;
            foreach(var item in catalog.entries)if(item.id==id)return item;return null;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()=>catalog=null;
        public static bool Draw(Rect area,ref Vector2 scroll,H21PresentationSnapshot s)
        {
            if(s==null)return false;var entry=Find(s.activityId);if(entry==null)return false;
            string hint=s.hintState=="none"?"":s.hintState=="solution"?"Solución solicitada; ver texto de la actividad.":
                s.hintState=="principle"?"Principio solicitado; ver texto de la actividad.":"Ayuda: "+s.hintState;
            H21ReadableCard.Draw(area,ref scroll,entry.title,entry.icon,s.phaseId,s.currentObjective,
                s.progress,s.required,s.loanActive,s.firstRewardConfirmed,hint,StatePath(s),entry.panel);return true;
        }
        public static string StatePath(H21PresentationSnapshot s)
        {
            if(s==null || Find(s.activityId)==null)return null;
            string state=s.firstRewardConfirmed?"registered":s.loanActive?"loan":s.phaseId=="locked"?"locked":
                s.phaseId=="chamber"?"chamber":s.hintState=="solution"?"solution":s.hintState=="principle"?"principle":s.phaseId=="available"?"available":null;
            if(state==null)return null;
            return "NoSpark/H22Presentation/state_"+state;
        }
        // Decorative art access only; the caller must own the actual context/positions.
        public static bool DrawPanel(Rect bounds,string id)
        {
            var item=Find(id);if(item==null || Event.current==null)return false;
            var sprite=H21ReadableCard.Sprite(item.panel);if(!sprite)return false;
            GUI.DrawTexture(bounds,sprite.texture,ScaleMode.ScaleToFit,true);return true;
        }
        public static bool DrawResearchMarker(Rect bounds,string id,bool mechanism)
        {
            if(Find(id)==null || !id.StartsWith("research.") || Event.current==null)return false;
            var sprite=H21ReadableCard.Sprite("NoSpark/H22Presentation/"+id.Replace('.','_')+(mechanism?"_mechanism":"_clue"));
            if(!sprite)return false;GUI.DrawTexture(bounds,sprite.texture,ScaleMode.ScaleToFit,true);return true;
        }
    }
}
