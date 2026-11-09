using System;
using UnityEngine;
namespace NoSpark.StageA
{
    // IMGUI and world rendering have independent scales. No project settings are changed.
    public sealed class ReadableUI : IDisposable
    {
        readonly Matrix4x4 matrix; readonly GUISkin previous;
        static GUISkin cachedSkin,sourceSkin;static float cachedScale;
        public readonly float Width,Height;
        public static float TextScale=1;
        public static bool ReduceFlashes=true;
        public static event Action<Rect,bool,int,string> ButtonObserved;
        static int buttonOrdinal;readonly int previousOrdinal;
        public static Vector2 LogicalSize(int pixelWidth,int pixelHeight)
        {
            if(pixelWidth<=0 || pixelHeight<=0)throw new ArgumentOutOfRangeException();
            float width=Mathf.Clamp(pixelWidth,640,1280);
            return new Vector2(width,pixelHeight/(pixelWidth/width));
        }
        public ReadableUI()
        {
            previousOrdinal=buttonOrdinal;buttonOrdinal=0;
            matrix=GUI.matrix;previous=GUI.skin;
            var size=LogicalSize(Screen.width,Screen.height);Width=size.x;Height=size.y;float scale=Screen.width/Width;
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float textScale=Mathf.Clamp(TextScale,1,1.5f);
            if(!cachedSkin || sourceSkin!=previous || !Mathf.Approximately(cachedScale,textScale))
            {
                if(cachedSkin)UnityEngine.Object.Destroy(cachedSkin);
                cachedSkin=UnityEngine.Object.Instantiate(previous);sourceSkin=previous;cachedScale=textScale;
                int fontSize=Mathf.RoundToInt(20*textScale);
                foreach(var style in new[]{cachedSkin.label,cachedSkin.button,cachedSkin.box,cachedSkin.toggle,cachedSkin.textField})
                {style.fontSize=fontSize;style.wordWrap=true;style.clipping=TextClipping.Clip;style.normal.textColor=Color.white;style.padding=new RectOffset(10,10,7,7);}
                cachedSkin.button.fixedHeight=0;cachedSkin.button.stretchHeight=false;cachedSkin.button.alignment=TextAnchor.MiddleLeft;
                cachedSkin.button.margin=new RectOffset(4,4,5,5);cachedSkin.label.margin=new RectOffset(4,4,3,3);
                cachedSkin.box.normal.background=Texture2D.whiteTexture;
            }
            GUI.skin=cachedSkin;
        }
        public static void Backdrop(Rect r) {Color c=GUI.color;GUI.color=new Color(.025f,.04f,.055f,.99f);GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=c;}
        public static bool Button(string label)
        {
            int ordinal=buttonOrdinal++;
            bool clicked=GUILayout.Button(label,GUILayout.MinHeight(48));
            if(Event.current.type==EventType.Repaint)ObserveButton(GUILayoutUtility.GetLastRect(),GUI.enabled,ordinal);
            return clicked;
        }
        // Fixed-rect menus publish from the same real IMGUI repaint as layout buttons.
        public static void ObserveButton(Rect rect,bool enabled,int ordinal)
        {
            var listeners=ButtonObserved;
            if(Event.current.type==EventType.Repaint && listeners!=null)
                foreach(Delegate listener in listeners.GetInvocationList())
                    try{((Action<Rect,bool,int,string>)listener)(rect,enabled,ordinal,GUI.GetNameOfFocusedControl());}catch(Exception){ }
        }
        public static void Title(string label) {var s=new GUIStyle(GUI.skin.label){fontSize=Mathf.RoundToInt(27*TextScale),fontStyle=FontStyle.Bold};GUILayout.Label(label,s);}
        public void Dispose(){buttonOrdinal=previousOrdinal;GUI.matrix=matrix;GUI.skin=previous;}
    }
}
