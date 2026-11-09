using System;
using System.Collections.Generic;
using UnityEngine;
using NoSpark.StageA;
namespace NoSpark.H21Presentation
{
    // Stateless read-only view API, NOT a gameplay snapshot or its final adapter.
    // Invoke only from a native UI rect after the real H21 API is supplied.
    public static class H21CardView
    {
        static readonly string[] ActivityIds={
            "research.vivero.01","research.fundicion.01","research.embalse.01","research.archivo.01",
            "contract.circuito_publico","contract.horno_abierto","contract.paso_invierno","contract.mensaje_retorno",
            "protocol.guardia","protocol.precision"};
        static readonly string[] Titles={"Vivero · investigación","Fundición · investigación","Embalse · investigación","Archivo · investigación",
            "Circuito público","Horno abierto","Paso de invierno","Mensaje de retorno","Guardia","Precisión"};
        static readonly Dictionary<string,Sprite> cache=new Dictionary<string,Sprite>();
        public static bool KnownActivity(string id)=>Array.IndexOf(ActivityIds,id)>=0;
        public static Sprite Load(string id)
        {
            if(string.IsNullOrEmpty(id))return null;
            if(cache.TryGetValue(id,out var sprite))return sprite;
            try {sprite=Resources.Load<Sprite>("NoSpark/H21Presentation/"+id);}catch(UnityException){sprite=null;}
            cache[id]=sprite;return sprite;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset(){cache.Clear();}
        public static string Key(string activityId)=>KnownActivity(activityId)?"h21_"+activityId.Replace('.','_'):null;
        // All values are display inputs supplied by the authority's future adapter.
        // This method emits nothing and never infers a reward, loan or availability.
        public static void Draw(Rect area,ref Vector2 scroll,string activityId,string phaseId,string objective,int progress,int required,
            bool loanActive,bool firstRewardConfirmed,bool reduceFlashes,string hintCaption,string hintText)
        {
            if(Event.current==null)return;
            float scale=Mathf.Clamp(ReadableUI.TextScale,1,1.5f);
            var title=new GUIStyle(GUI.skin.label){fontSize=Mathf.RoundToInt(18*scale),wordWrap=true,richText=false};
            var body=new GUIStyle(GUI.skin.label){fontSize=Mathf.RoundToInt(14*scale),wordWrap=true,richText=false};
            title.normal.textColor=body.normal.textColor=new Color(.94f,.85f,.7f);
            float textWidth=Mathf.Max(1,area.width-44);
            float objectiveHeight=Mathf.Max(64*scale,body.CalcHeight(new GUIContent(objective??""),textWidth));
            float hintHeight=string.IsNullOrEmpty(hintText)?0:body.CalcHeight(new GUIContent((hintCaption??"")+"\n"+hintText),textWidth)+12;
            float contentHeight=Mathf.Max(area.height,Mathf.Min(160,area.width*.25f)+20+40*scale+objectiveHeight+8+
                (required>0?32*scale:0)+(loanActive?36*scale:0)+(firstRewardConfirmed?36*scale:0)+hintHeight+20);
            GUI.BeginGroup(area);
            try
            {
                scroll=GUI.BeginScrollView(new Rect(0,0,area.width,area.height),scroll,new Rect(0,0,area.width-20,contentHeight));
                try
                {
                area.width-=20;area.height=contentHeight;
                GUI.Box(new Rect(0,0,area.width,area.height),GUIContent.none);
                string key=Key(activityId);var panel=key==null?null:Load(key+"_panel");
                float header=Mathf.Min(160,area.width*.25f);
                if(panel)GUI.DrawTexture(new Rect(0,0,area.width,header),panel.texture,ScaleMode.ScaleToFit,true);
                int index=Array.IndexOf(ActivityIds,activityId);
                GUI.Label(new Rect(12,12,Mathf.Max(1,area.width-150),header-16),index>=0?Titles[index]:"Actividad",title);
                float y=header+8;
                string state=PhaseLabel(phaseId);
                GUI.Label(new Rect(12,y,area.width-24,36*scale),state,body);y+=40*scale;
                GUI.Label(new Rect(12,y,area.width-24,objectiveHeight),objective??"",body);y+=objectiveHeight+8;
                if(required>0){GUI.Label(new Rect(12,y,area.width-24,30*scale),Mathf.Max(0,progress)+" / "+required,body);y+=32*scale;}
                if(loanActive){Status(new Rect(12,y,28,28),"loan");GUI.Label(new Rect(48,y,area.width-60,32*scale),"Equipo prestado · temporal",body);y+=36*scale;}
                if(firstRewardConfirmed){Status(new Rect(12,y,28,28),"reward_confirmed");GUI.Label(new Rect(48,y,area.width-60,32*scale),"Confirmación recibida",body);y+=36*scale;}
                if(!string.IsNullOrEmpty(hintText))GUI.Label(new Rect(12,y,area.width-24,area.height-y-12),(hintCaption??"")+"\n"+hintText,body);
                } finally{GUI.EndScrollView();}
            }
            finally{GUI.EndGroup();}
            // All visuals are static: both reduceFlashes inputs are inherently safe.
        }
        public static void Status(Rect area,string id)
        {
            var sprite=Load("h21_state_"+id);if(sprite)GUI.DrawTexture(area,sprite.texture,ScaleMode.ScaleToFit,true);
        }
        public static string PhaseLabel(string phase)
        {
            switch(phase)
            {
                case "locked":return "Bloqueado";case "available":return "Disponible";case "intro":return "Preparación";
                case "combat":return "Combate";case "chamber":return "Cámara";case "completed":return "Completado";
                case "failed":return "Intento no completado";case "return":return "Regreso";default:return "Estado sin confirmar";
            }
        }
    }
}
