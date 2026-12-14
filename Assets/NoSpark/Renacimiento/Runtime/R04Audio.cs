using System;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    // A view of confirmed facts. Owns sources only; no gameplay state, save or global mixer changes.
    public sealed partial class R04Audio:IDisposable
    {
        readonly GameObject root;readonly AudioSource ambient,music,work;AudioSource foundryHeat;readonly AudioSource[] voices=new AudioSource[6];int voice;
        readonly bool trama;bool tramaContext;bool paused,disposed;string context="";float baseAmbient,baseMusic;public int AcceptedCues {get;private set;}public int SuppressedCues {get;private set;}
        public int ActiveVoices {get{int n=0;foreach(var v in voices)if(v&&v.isPlaying)n++;return n;}}
        public AudioSource Ambient=>ambient;public AudioSource Music=>music;public AudioSource Work=>work;
        static AudioClip Clip(string path)=>TravesiaProfile.Load<AudioClip>(path);
        AudioSource Source(string name,bool loop=false){var go=new GameObject(name);go.transform.SetParent(root.transform,false);var s=go.AddComponent<AudioSource>();if(finalAudio)go.AddComponent<RenderedVoiceProbe>();s.playOnAwake=false;s.loop=loop;s.spatialBlend=0;s.dopplerLevel=0;return s;}
        public R04Audio(Transform owner,bool menu,bool trama=false)
        {this.trama=trama;root=new GameObject("Sonido · presentación Renacimiento");root.transform.SetParent(owner,false);ambient=Source("Ambiente",true);music=Source("Música",true);work=Source("Trabajo",true);for(int i=0;i<voices.Length;i++)voices[i]=Source("Señal "+i);InitializeAtmosphere(owner,menu);InitializeIntegrationVoices();Context(menu?"menu":StableIds.Bank);}
        public void Context(string space,bool peaceful=false)
        {
            if(Atmospheric){AtmosphereContext(space);return;}string key=space+(peaceful?"|peaceful":"");if(disposed||context==key)return;
            if(context==NoriaRun.Id)EndArenaMusic();
            context=key;
            if(space==NoriaRun.Id){StartArenaMusic();return;}
            string a=space=="menu"?"NoSpark/Renacimiento/Audio/Menu/amb_city_dormant":space==StableIds.Bank?"NoSpark/Renacimiento/Audio/Ambience/amb_refuge":"NoSpark/Renacimiento/Audio/Ambience/amb_foundry";
            tramaContext=trama&&TramaReview.SampleSpace(space);
            if(ExpansionReview.Selected&&WorldGraph.ExpansionSpace(space))a="NoSpark/Renacimiento/Expansion/"+(WorldGraph.ViveroSpace(space)?"vivero":"embalse");
            if(tramaContext)a="NoSpark/Renacimiento/Trama/"+(space==StableIds.Bank?"patio":"hornos");
            if(finalAudio&&space=="menu")a="NoSpark/Renacimiento/AtmosphereT064/amb_patio";
            ambient.clip=Clip(space=="menu"&&foundryMix?FoundrySoundPath+"amb_menu":a);
            bool expeditionMenu = space == "menu" && FoundryExpeditionReview.Selected;
            AudioClip arrivalScore=FoundryExpeditionReview.TramaArrivalSelected && WorldGraph.ArrivalRoom(space)
                ? Clip(RenacerPrologue.Art+"audio/threshold") : null;
            bool continueArrivalScore=arrivalScore && music.clip==arrivalScore && music.isPlaying;
            if (arrivalScore) { if (!continueArrivalScore) music.clip=arrivalScore; }
            else if (expeditionMenu && FoundryExpeditionReview.TramaSelected) music.clip=Clip(TramaMenuScenery.City+"CiudadViva");
            else if (expeditionMenu) music.clip = Clip(foundryMix?FoundrySoundPath+"mus_menu":"NoSpark/Renacimiento/Evolution/Audio/mus_menu");
            else if(finalAudio&&space=="menu")music.clip=Clip(PulsoReview.Selected?"NoSpark/Renacimiento/Pulso/Audio/mus_menu":EvolutionReview.Selected?"NoSpark/Renacimiento/Evolution/Audio/mus_menu":"NoSpark/Renacimiento/AtmosphereT064/mus_patio");
            else music.clip=Clip(space=="menu"?"NoSpark/Renacimiento/Audio/Ambience/amb_menu":"NoSpark/Renacimiento/Audio/Ambience/"+(space==StableIds.Bank||peaceful?"amb_vivero":"combat_vivero_layer"));
            // Independent scene-local gain, conservative source levels. No boost to imported assets.
            baseAmbient=space=="menu"?.85f:space==StableIds.Bank?.45f:.38f;baseMusic=space=="menu"?(expeditionMenu||EvolutionReview.Selected?.29f:.18f):space==StableIds.Bank?.12f:.17f;
            if(space=="menu"&&foundryMix){baseAmbient=.25f;baseMusic=.44f;}
            if (FoundryExpeditionReview.TramaArrivalSelected && WorldGraph.ArrivalRoom(space))
            {
                string motif=space==WorldGraph.ArrivalWater?"water":space==WorldGraph.ArrivalGallery?"gallery":"passage";
                ambient.clip=Clip(RenacerPrologue.ArrivalArt+"audio/"+motif);
                baseAmbient=.55f;
                baseMusic=.32f;
            }
            if (FoundryExpeditionReview.RenacerOpeningSelected && space == StableIds.Bank)
            {
                music.clip=Clip(RenacerPrologue.Art+"audio/patio-music");baseMusic=.30f;
            }
            if (FoundryExpeditionReview.RenacerRescueSelected && (WorldGraph.RescueRoom(space)||WorldGraph.RescueDepth(space)))
            {
                bool shelter=space==WorldGraph.RescueRefuge;
                ambient.clip=Clip(RenacerPrologue.ArrivalArt+"audio/"+(shelter?"passage":"water"));
                music.clip=Clip(RenacerPrologue.Art+"audio/"+(shelter?"threshold":"ash-wind"));
                baseAmbient=shelter?.37f:.29f;
                baseMusic=shelter?.21f:.16f;
            }
            if(ambient.clip)ambient.Play();if(music.clip&&!continueArrivalScore)music.Play();if(paused){ambient.Pause();music.Pause();}Tick(false);
        }
        public void Cue(string resource,float gain=.22f)
        {if(Atmospheric){AtmosphereLegacyCue(resource);return;}
            if(context==NoriaRun.Id){ArenaCue(resource,.22f,124,.055f,"");return;}
            if(disposed||paused){SuppressedCues++;return;}var c=Clip(resource);if(!c){SuppressedCues++;return;}var s=voices[voice++%voices.Length];s.Stop();s.clip=c;s.volume=gain*ReviewProfiles.Effects*ReviewProfiles.Master;admittedGains[s]=gain;s.Play();AcceptedCues++;}
        internal void PatioVentCue()
        {
            if(Atmospheric)APlay("fuelle_work",115,.34f,"patio.vent");
            else Cue("NoSpark/Renacimiento/AtmosphereT064/fuelle_work",.34f);
        }
        public void Fact(Fact f,bool peaceful=false)
        {
            if(Atmospheric){AtmosphereFact(f);return;}
            if(context==NoriaRun.Id){ArenaFact(f);return;}
            if(f.Kind=="projectile.bounce"&&f.Amount>0)
            {Cue("NoSpark/Renacimiento/AtmosphereT064/cart_block",.30f);return;}
            if(tramaContext){
                string cue=f.Kind=="enemy.damage"?"impacto":f.Kind=="projectile.cover"?"bloqueo":f.Kind=="enemy.warning"?"peligro":f.Kind=="order.accepted"?"maquina":f.Kind=="restoration.confirmed"?"restauracion":f.Kind=="enemy.interrupted"||f.Kind=="projectile.deflected"?"bloqueo":null;
                if(cue!=null){Cue("NoSpark/Renacimiento/Trama/"+cue,cue=="peligro"?.24f:.20f);return;}
            }
            if(f.Detail==CombatWorld.DispatchProwler && f.Kind=="enemy.charge")
            {Cue("NoSpark/Renacimiento/Audio/Cues/ui_warning",.26f);return;}
            if(f.Kind=="archive.dispatch.delivered")
            {Cue("NoSpark/Renacimiento/Audio/Cues/vivero_restored",.34f);return;}
            if(FoundryReview.Selected&&f.Kind=="enemy.warning"&&f.Detail=="foundry.campana"){Cue("NoSpark/Renacimiento/Foundry/campana-aviso",.32f);return;}
            if(FoundryReview.Selected&&f.Kind=="restoration.confirmed"&&(f.Detail==WorldGraph.Draft||f.Detail==WorldGraph.Circuit||f.Detail==WorldGraph.Heat)){Cue("NoSpark/Renacimiento/Foundry/apoyo-ceramico",.32f);return;}
            switch(f.Kind){
                case "defense.warning":Cue("NoSpark/Renacimiento/Audio/Cues/ui_warning",.24f);break;
                case "defense.hit":Cue("NoSpark/Renacimiento/Trama/impacto",.34f);break;
                case "defense.victory":Cue("NoSpark/Renacimiento/Audio/Cues/vivero_restored",.34f);break;
                case "defense.lost":Cue("NoSpark/Renacimiento/Audio/Menu/ui_back",.30f);break;
                 case "space.entered":Context(f.Space,peaceful);Cue("NoSpark/Renacimiento/Audio/Cues/vivero_arrival",.17f);break;
                 case "rhythm.arrival":case "encounter.turning_point":Cue("NoSpark/Renacimiento/Audio/Cues/heart_ready",.18f);break;
                case "needle.started":Cue("NoSpark/Renacimiento/Audio/Cues/ui_focus",.14f);break;
                case "projectile.emitted":Cue("NoSpark/Renacimiento/Audio/Cues/jardinero_seed_warn",.12f);break;
                case "enemy.warning":Cue("NoSpark/Renacimiento/Audio/Cues/vivero_enemies_alert",.22f);break;
                case "enemy.interrupted":Cue("NoSpark/Renacimiento/Audio/Cues/heart_ready",.16f);break;
                case "projectile.cover":Cue("NoSpark/Renacimiento/Audio/Menu/ui_back",.10f);break;
                case "enemy.defeated":Cue("NoSpark/Renacimiento/Audio/Cues/return_safe",.16f);break;
                case "encounter.complete":Cue("NoSpark/Renacimiento/Audio/Cues/checkpoint_reached",.24f);break;
                case "enemy.damage":Cue("NoSpark/Renacimiento/Audio/Cues/ui_confirm",.18f);break;
                case "player.damage":Cue("NoSpark/Renacimiento/Audio/Cues/ui_warning",.26f);break;
                case "dodge.accepted":Cue("NoSpark/Renacimiento/Audio/Menu/ui_back",.14f);break;
                case "transfer.accepted":case "arrival":case "recover.accepted":Cue("NoSpark/Renacimiento/Audio/Cues/heart_pair_transition",.20f);break;
                case "pulse.accepted":Cue("NoSpark/Renacimiento/Audio/Cues/heart_ready",.24f);break;
                case "pulse.rejected":case "order.rejected":case "transfer.rejected":Cue("NoSpark/Renacimiento/Audio/Cues/heart_locked",.10f);break;
                case "projectile.deflected":Cue("NoSpark/Renacimiento/Audio/Cues/vivero_support_activate",.20f);break;
                case "order.accepted":Cue("NoSpark/Renacimiento/Audio/Cues/vivero_support_activate",.18f);break;
                case "restoration.confirmed":Cue("NoSpark/Renacimiento/Audio/Cues/vivero_restored",.32f);break;
                case "travel.confirmed":Cue("NoSpark/Renacimiento/Audio/Cues/checkpoint_reached",.20f);break;
                case "retry.nearby":Cue("NoSpark/Renacimiento/Audio/Cues/return_safe",.22f);break;
                case "pause":SetPaused(f.Detail=="True");break;
            }
        }
        public void FoundryHeat(bool active){
            if(disposed||Atmospheric)return;if(!foundryHeat)foundryHeat=Source("V07 · calor confirmado",true);
            if(active){foundryHeat.clip=Clip("NoSpark/Renacimiento/Foundry/calor-estable");foundryHeat.volume=.35f*ReviewProfiles.Ambience*ReviewProfiles.Master;if(foundryHeat.clip){foundryHeat.Play();if(paused)foundryHeat.Pause();}}
            else foundryHeat.Stop();
        }
        public void SetPaused(bool value)
        {
            if(disposed||paused==value)return;paused=value;
            if(value)CancelPendingDownbeat();
            foreach(var s in root.GetComponentsInChildren<AudioSource>()){if(value)s.Pause();else s.UnPause();}
            if(!value&&!Atmospheric&&context!=NoriaRun.Id)Cue("NoSpark/Renacimiento/Audio/Menu/ui_back",.10f);
        }
        public void Tick(bool working)
        {
            if(disposed)return;
            if(Atmospheric){AtmosphereTick();return;}
            if(context==NoriaRun.Id){ArenaMix();return;}
            ambient.volume=baseAmbient*ReviewProfiles.Ambience*ReviewProfiles.Master;music.volume=baseMusic*ReviewProfiles.Ambience*ReviewProfiles.Master;if(foundryHeat)foundryHeat.volume=.35f*ReviewProfiles.Ambience*ReviewProfiles.Master;
            foreach(var source in voices)
                if(source.clip&&admittedGains.TryGetValue(source,out float gain))
                    source.volume=gain*ReviewProfiles.Master*ReviewProfiles.Effects;
            if(working&&!paused&&!work.isPlaying){work.clip=Clip("NoSpark/Renacimiento/Audio/Ambience/layer_refuge_foundry");work.volume=.07f*ReviewProfiles.Master*ReviewProfiles.Effects;if(work.clip)work.Play();}else if(!working&&work.isPlaying)work.Stop();
        }
        public void Dispose(){if(disposed)return;disposed=true;foreach(var s in root.GetComponentsInChildren<AudioSource>()){s.Stop();s.clip=null;}UnityEngine.Object.Destroy(root);}
    }
}

