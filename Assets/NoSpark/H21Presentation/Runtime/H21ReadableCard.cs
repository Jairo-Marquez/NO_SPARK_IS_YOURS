using System;
using System.Collections.Generic;
using UnityEngine;
using NoSpark.StageA;
namespace NoSpark.H21Presentation
{
    public static class H21ReadableCard
    {
        static readonly Dictionary<string,Sprite> cache=new Dictionary<string,Sprite>();
        public static Sprite Sprite(string path)
        {
            if(string.IsNullOrEmpty(path))return null;
            if(cache.TryGetValue(path,out var value))return value;
            value=Resources.Load<Sprite>(path);cache[path]=value;return value;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()=>cache.Clear();
        public static bool ValidRect(Rect r)=>!float.IsNaN(r.x) && !float.IsNaN(r.y) &&
            !float.IsNaN(r.width) && !float.IsNaN(r.height) && !float.IsInfinity(r.x) && !float.IsInfinity(r.y) &&
            !float.IsInfinity(r.width) && !float.IsInfinity(r.height) && r.width>=240 && r.height>=96;
        public static void Draw(Rect area,ref Vector2 scroll,string title,string spritePath,string phase,string objective,
            int progress,int required,bool loan,bool confirmed,string extra,string statusPath=null,string panelPath=null)
        {
            if(Event.current==null || !ValidRect(area))return;
            float scale=Mathf.Clamp(ReadableUI.TextScale,1,1.5f);
            var body=new GUIStyle(GUI.skin.label){fontSize=Mathf.RoundToInt(16*scale),wordWrap=true,richText=false,
                padding=new RectOffset(0,0,0,0),normal={textColor=new Color(.94f,.9f,.8f)}};
            var heading=new GUIStyle(body){fontSize=Mathf.RoundToInt(20*scale),fontStyle=FontStyle.Bold};
            var rows=new List<string>{H21CardView.PhaseLabel(phase),objective??""};
            var panel=area.width>=560?Sprite(panelPath):null;
            // Display counters, never interpret them as success or a saved reward.
            if(required>0)rows.Add(progress+" / "+required);
            if(loan)rows.Add("Préstamo temporal · se retira al salir");
            if(confirmed)rows.Add("Registro confirmado en el perfil");
            if(!string.IsNullOrEmpty(extra))rows.Add(extra);
            float w=area.width-44,titleHeight=Mathf.Max(56,heading.CalcHeight(new GUIContent(title??""),w-64));
            float height=titleHeight+32;
            foreach(var row in rows)height+=Mathf.Max(body.lineHeight,body.CalcHeight(new GUIContent(row),w))+12;
            GUI.BeginGroup(area);
            try
            {
                ReadableUI.Backdrop(new Rect(0,0,area.width,area.height));
                scroll=GUI.BeginScrollView(new Rect(0,0,area.width,area.height),scroll,new Rect(0,0,area.width-20,height));
                try
                {
                    var icon=Sprite(spritePath);if(icon)GUI.DrawTexture(new Rect(12,12,52,52),icon.texture,ScaleMode.ScaleToFit,true);
                    if(panel)GUI.DrawTexture(new Rect(area.width-98,12,64,64),panel.texture,ScaleMode.ScaleToFit,true);
                    GUI.Label(new Rect(76,12,Mathf.Max(1,w-64-(panel?110:0)),titleHeight),title??"",heading);
                    float y=titleHeight+24;
                    foreach(var row in rows)
                    {float h=Mathf.Max(body.lineHeight,body.CalcHeight(new GUIContent(row),w));GUI.Label(new Rect(12,y,w,h),row,body);y+=h+12;}
                    // State strip is decorative, does not encode a numeric counter.
                    var status=Sprite(statusPath);if(status)GUI.DrawTexture(new Rect(panel?area.width-130:area.width-56,12,24,24),status.texture,ScaleMode.ScaleToFit,true);
                }
                finally{GUI.EndScrollView();}
            }
            finally{GUI.EndGroup();}
        }
    }
}
