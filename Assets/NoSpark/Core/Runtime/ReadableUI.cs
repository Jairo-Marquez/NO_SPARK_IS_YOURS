using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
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
        static Navigation activeNavigation;
        readonly Navigation previousNavigation,navigation;
        // Opt-in navigation for existing IMGUI panels, using their session's UI map.
        public sealed class Navigation
        {
            readonly List<int> enabled=new List<int>();
            int previousDirection,activatedFrame=-1;
            bool submit;
            public int Focus {get;private set;}
            public void Poll(InputActionAsset input,bool active)
            {
                if(!active || !input){submit=false;previousDirection=0;return;}
                float vertical=input.FindAction("UI/Navigate",false)?.ReadValue<Vector2>().y??0;
                int direction=vertical>.5f?-1:vertical<-.5f?1:0;
                if(direction!=0 && direction!=previousDirection && enabled.Count>0)
                {
                    int index=enabled.IndexOf(Focus);
                    Focus=enabled[(Mathf.Max(0,index)+direction+enabled.Count)%enabled.Count];
                }
                previousDirection=direction;
                submit=input.FindAction("UI/Submit",false)?.WasPressedThisFrame()==true;
            }
            internal void Begin(){enabled.Clear();}
            internal void End(){if(enabled.Count>0 && !enabled.Contains(Focus))Focus=enabled[0];}
            internal bool Button(int ordinal,bool available,bool clicked)
            {
                if(available)enabled.Add(ordinal);
                if(Event.current.type==EventType.Repaint && Focus==ordinal)GUI.FocusControl("campaign-ui-"+ordinal);
                // Change panel content during layout, so its repaint uses the same controls.
                bool activate=available && (clicked || submit && ordinal==Focus && Event.current.type==EventType.Layout);
                if(!activate || activatedFrame==Time.frameCount)return false;
                Focus=ordinal;submit=false;activatedFrame=Time.frameCount;return true;
            }
        }
        public static Vector2 LogicalSize(int pixelWidth,int pixelHeight)
        {
            if(pixelWidth<=0 || pixelHeight<=0)throw new ArgumentOutOfRangeException();
            float width=Mathf.Clamp(pixelWidth,640,1280);
            return new Vector2(width,pixelHeight/(pixelWidth/width));
        }
        public ReadableUI(Navigation controls=null)
        {
            previousNavigation=activeNavigation;navigation=controls;activeNavigation=controls;navigation?.Begin();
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
            if(activeNavigation!=null)GUI.SetNextControlName("campaign-ui-"+ordinal);
            bool clicked=GUILayout.Button(label,GUILayout.MinHeight(48));
            if(activeNavigation!=null)clicked=activeNavigation.Button(ordinal,GUI.enabled,clicked);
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
        public void Dispose(){navigation?.End();activeNavigation=previousNavigation;buttonOrdinal=previousOrdinal;GUI.matrix=matrix;GUI.skin=previous;}
    }
}
