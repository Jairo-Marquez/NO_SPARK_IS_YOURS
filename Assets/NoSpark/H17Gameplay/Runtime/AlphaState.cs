using System;
using System.Collections.Generic;
using System.IO;
using NoSpark.H14Gameplay;
using NoSpark.Operation;
using UnityEngine;

namespace NoSpark.H17Gameplay
{
    public static class AlphaState
    {
        public const string StartScene="Assets/NoSpark/H17Gameplay/Scenes/NoSpark_H17_Inicio.unity";
        public const string CampaignScene="Assets/NoSpark/H13Gameplay/Scenes/NoSpark_H13_El_Archivo_Recuerda.unity";
        public static bool ContentComplete(CampaignProfile p)=>p!=null &&
            CampaignGuide.Restored(p,CampaignOperation.Foundry) && CampaignGuide.Restored(p,CampaignOperation.Reservoir) &&
            CampaignGuide.Restored(p,CampaignOperation.Archive);
        public static bool ExpectedError(Exception e)=>e is IOException || e is InvalidDataException || e is UnauthorizedAccessException ||
            e is ArgumentException || e is InvalidOperationException || e is NotSupportedException;
    }

    // The title has no live Director. It uses the same store, envelope and recovery rules.
    // It never creates a new profile over an existing file or resets an attempt.
    public sealed class AlphaTitleSave
    {
        readonly OperationSaveStore store;
        public OperationSave Save {get;private set;}
        public string Message {get;private set;}="";
        public bool Ready=>Save!=null;
        public bool Fresh {get;private set;}
        public AlphaTitleSave(OperationSaveStore store){this.store=store;Reload();}
        public void Reload()
        {
            Save=null;
            try{Fresh=!store.Exists;Save=store.Read(out bool recovered);Message=recovered?
                "Partida recuperada del respaldo válido.":Fresh?"Primera entrada · prepara Fundición desde el refugio.":"Partida disponible. Entrar conserva perfil e intento.";}
            catch(Exception e) when(AlphaState.ExpectedError(e)){Fresh=false;Message="No se sustituye el guardado. "+e.Message;}
        }
        public bool Preferences(float scale,bool flashes,float damage,float tempo)
        {
            if(!Ready || !ValidPreferences(scale,damage,tempo))return false;
            float s=Save.textScale,d=Save.damageHelp,t=Save.enemyTempo;bool f=Save.reduceFlashes;
            Save.textScale=scale;Save.reduceFlashes=flashes;Save.damageHelp=damage;Save.enemyTempo=tempo;
            try{store.Write(Save);Fresh=false;Message="Preferencias guardadas.";return true;}
            catch(Exception e) when(AlphaState.ExpectedError(e))
            {Save.textScale=s;Save.reduceFlashes=f;Save.damageHelp=d;Save.enemyTempo=t;Message="No se pudo guardar. "+e.Message;return false;}
        }
        public static bool ValidPreferences(float scale,float damage,float tempo)=>
            (scale==1 || scale==1.25f || scale==1.5f) && (damage==1 || damage==.75f || damage==.5f || damage==.25f) &&
            (tempo==1 || tempo==.9f || tempo==.8f);
    }

    public sealed class AlphaArt
    {
        public static readonly string[] Ids={"title_background","title_logo","menu_continue","menu_new","menu_options","menu_exit",
            "refuge_overview","mission_foundry","mission_reservoir","mission_archive","return_summary","campaign_progress",
            "alpha_limit","pause_background","fx_foundry_embers","fx_reservoir_water","fx_archive_echo"};
        readonly Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>();
        readonly Func<string,Sprite> load;
        public AlphaArt(Func<string,Sprite> loader=null){load=loader??(p=>Resources.Load<Sprite>(p));}
        public Sprite Get(string id)
        {
            if(Array.IndexOf(Ids,id)<0)return null;
            if(sprites.TryGetValue(id,out var s))return s;
            try{s=load("NoSpark/H17Presentation/"+id);}
            catch(UnityException){s=null;}catch(ArgumentException){s=null;}
            sprites[id]=s;return s;
        }
        public void Banner(string id,float height=90)
        {
            var s=Get(id);if(!s)return;
            var rect=GUILayoutUtility.GetRect(0,height,GUILayout.ExpandWidth(true));
            GUI.DrawTexture(rect,s.texture,ScaleMode.ScaleToFit,true);
        }
    }
}
