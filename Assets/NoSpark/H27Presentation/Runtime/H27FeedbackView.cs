using System;
using UnityEngine;
using NoSpark.H21Gameplay;
using NoSpark.H21Presentation;
namespace NoSpark.H27Presentation
{
    // This is a read-only event consumer. No hitboxes, attacks, save writes, or AudioSources.
    public static class H27FeedbackView
    {
        public static string Resource(string signal)
        {
            switch(signal){case "warning":case "execute":case "impact":case "mechanism":case "confirmed":case "denied":
                case "conductor":case "brasa":case "eco":return "NoSpark/H27Presentation/"+signal;default:return null;}
        }
        public static bool Draw(Rect area,string signal,float opacity=1)
        {
            if(Event.current==null || string.IsNullOrEmpty(Resource(signal)))return false;
            var icon=H21ReadableCard.Sprite(Resource(signal));if(!icon)return false;
            var previous=GUI.color;GUI.color=new Color(previous.r,previous.g,previous.b,previous.a*Mathf.Clamp01(opacity));
            GUI.DrawTexture(area,icon.texture,ScaleMode.ScaleToFit,true);GUI.color=previous;return true;
        }
    }
}
