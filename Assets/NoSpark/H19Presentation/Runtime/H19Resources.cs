using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.H19Presentation
{
    public static class H19Resources
    {
        static readonly Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>();
        public static Sprite Sprite(string id)
        {
            if(string.IsNullOrEmpty(id))return null;
            if(sprites.TryGetValue(id,out var sprite))return sprite;
            try { sprite=Resources.Load<Sprite>(id=="epilogue_circulation" || id=="epilogue_conservation" ? "NoSpark/H18Presentation/heart_"+id : "NoSpark/H19Presentation/"+id); }
            catch(UnityException) { sprite=null; }
            sprites[id]=sprite;return sprite;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { sprites.Clear(); }
    }
    public static class H19VisualWidgets
    {
        // Explicit optional hook for CELULAR. Does not draw controls or consume input.
        public static void DrawState(Rect rect,string id)
        {
            var s=H19Resources.Sprite("ui_"+id);if(!s)return;
            GUI.DrawTexture(rect,s.texture,ScaleMode.ScaleToFit,true);
        }
        public static void DrawSurface(Rect rect,string id)
        {
            var s=H19Resources.Sprite(id);if(s)GUI.DrawTexture(rect,s.texture,ScaleMode.ScaleToFit,true);
        }
    }
}
