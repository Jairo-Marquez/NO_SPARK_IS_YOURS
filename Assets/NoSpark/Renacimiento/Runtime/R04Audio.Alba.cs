using System;
using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Audio
    {
        const string AlbaRoot="NoSpark/Renacimiento/Audio/Alba/";
        const string PhysicalRoot="NoSpark/Renacimiento/AtmosphereT064/";
        static readonly string[][] Footsteps={
            new[]{"paso00","paso01","paso02"}, new[]{"paso10","paso11","paso12"},
            new[]{"paso20","paso21","paso22"}, new[]{"paso30","paso31","paso32"},
            new[]{"paso40","paso41","paso42"}
        };
        static readonly string[] ArenaStems={"noria","respuesta","pulso","tormenta","guardian"};
        readonly Dictionary<string,AudioClip> localCues=new Dictionary<string,AudioClip>();
        readonly Dictionary<string,double> nextCue=new Dictionary<string,double>();
        AudioSource[] layers;
        readonly float[] targets=new float[5];
        float stride, pressure, duck, areaDrive;
        int foot, material, lastWave, lastClock, shieldHits, bossStage, fallen;
        V previousFoot;
        bool showBook;
        double arenaStart;
        NoriaState arenaPhase;

        static bool LocalClip(string id) => id is "primera_luz" or "subsuelo" or "primer_hogar" or "hallazgo"
            or "galeria" or "abrigo" or "taller" or "paso_hoja" or "troquel" or "tela" ||
            id.StartsWith("paso",StringComparison.Ordinal);

        // Preserve the regular music selectors and the phase-aligned guardian transitions.
        static string ArrivalMusic(string space,string previous)
        {
            if(WorldGraph.ArrivalRoom(space))return "primera_luz";
            if(space==WorldGraph.RescueRefuge)return "primer_hogar";
            if(WorldGraph.RescueInterior(space))return "subsuelo";
            if(WorldGraph.FirstDeliverySpace(space))return "hallazgo";
            return previous;
        }

        static int FloorAt(string space)
        {
            if(WorldGraph.CisternSpace(space)||space==WorldGraph.ArrivalWater||space==WorldGraph.Canal||
               space==WorldGraph.ReturnSluice)return 2;
            if(WorldGraph.PathsSpace(space)||WorldGraph.DownstreamSpace(space)||WorldGraph.RescueInterior(space))return 3;
            if(WorldGraph.WindSpace(space)||CombatWorld.InReparto(space)||WorldGraph.RefugeSpace(space)||
               CombatWorld.IsCasaRoom(space)||space==WorldGraph.RescueRefuge)return 1;
            return WorldGraph.C08Sector(space)==FoundrySector.Foundry?4:0;
        }
        void ResetWalk(V at,int surface)
        {
            material=surface;previousFoot=at;stride=0;foot=0;
        }
        void Walk(CombatWorld combat,bool arena,bool still)
        {
            V now=combat.Player.Position;
            float travel=V.Distance(previousFoot,now);
            previousFoot=now;
            if(still||paused||combat.Defeated||combat.DashRemaining>0||travel>1.65f){stride=0;return;}
            if(travel<.001f)return;
            stride+=travel;
            if(stride<.94f)return;
            stride%=.94f;
            string clip=Footsteps[material][foot%3];
            float gain=foot%2==0?.164f:.136f;
            if(arena)ArenaCue(clip,gain,207,.08f);
            else APlay(clip,207,gain,"miga.step");
            if(foot++%4==2)
            {
                if(arena)ArenaCue("tela",.082f,215,.22f);
                else APlay("tela",215,.082f,"miga.cloth");
            }
        }
        void StoryMotion(GameSession session,float dt)
        {
            if(!foundryMix)return;
            var combat=session.Combat;
            if(!PulsoReview.Selected)Walk(combat,false,session.Paused);
            float drive=0;
            if(!session.Calm&&!combat.Completed&&!combat.Defeated)
                foreach(var e in combat.Enemies)if(e.Alive)
                {
                    drive=Mathf.Max(drive,e.AttackState==1?1f:.67f);
                    if(drive>=1)break;
                }
            areaDrive=Mathf.MoveTowards(areaDrive,drive,dt*(drive>areaDrive?1.2f:.48f));
        }

        AudioClip CachedCue(string path)
        {
            if(!localCues.TryGetValue(path,out var clip))
            {
                clip=Clip(path);
                if(!clip){Debug.LogError("Falta audio en "+path);return null;}
                localCues.Add(path,clip);
            }
            return clip;
        }

        void ClearMenuVoices()
        {
            foreach(var source in voices)
            {
                source.Stop();source.clip=null;source.pitch=1;source.priority=128;source.panStereo=0;
                admittedGains.Remove(source);
            }
            nextCue.Clear();
        }
        void StartArenaMusic()
        {
            ClearMenuVoices();
            ambient.Stop();music.Stop();
            if(layers==null)
            {
                layers=new AudioSource[ArenaStems.Length];layers[0]=music;
                for(int i=1;i<layers.Length;i++)layers[i]=Source("Noria · "+ArenaStems[i],true);
            }
            ambient.clip=CachedCue(AlbaRoot+"rueda");ambient.volume=0;
            for(int i=0;i<layers.Length;i++)
            {
                var s=layers[i];s.Stop();s.clip=CachedCue(AlbaRoot+ArenaStems[i]);
                s.volume=0;s.priority=165+i;s.loop=true;
                if(s.clip&&s.clip.loadState==AudioDataLoadState.Unloaded)s.clip.LoadAudioData();
            }
            ResetArenaMix();
            arenaStart=0;
            if(!paused)ScheduleArenaMusic();
        }
        void ScheduleArenaMusic()
        {
            // One DSP origin for all five parts. Only levels change during the run.
            arenaStart=AudioSettings.dspTime+.08;
            foreach(var s in layers)if(s.clip)s.PlayScheduled(arenaStart);
            if(ambient.clip)ambient.PlayScheduled(arenaStart);
        }
        void CancelPendingDownbeat()
        {
            if(context!=NoriaRun.Id||arenaStart<=AudioSettings.dspTime)return;
            ambient.Stop();
            foreach(var s in layers)s.Stop();
            arenaStart=0;
        }
        void EndArenaMusic()
        {
            ClearMenuVoices();ambient.Stop();ambient.clip=null;
            if(layers!=null)foreach(var s in layers){s.Stop();s.clip=null;s.priority=128;}
        }
        internal void ResetArenaMix()
        {
            if(disposed||context!=NoriaRun.Id)return;
            ClearMenuVoices();
            shieldHits=lastWave=fallen=0;bossStage=1;lastClock=60;pressure=duck=0;
            showBook=false;arenaPhase=NoriaState.Challenge;
            Array.Clear(targets,0,targets.Length);targets[0]=.34f;
            ResetWalk(V.zero,0);
        }
        internal void ObserveArena(NoriaRun run,bool book)
        {
            if(disposed||context!=NoriaRun.Id||run==null||paused)return;
            bool battle=run.State==NoriaState.Combat;
            bool guardian=run.BossesAlive>0;
            if(book!=showBook)ArenaCue("atlas",.29f,106,.09f);
            showBook=book;
            if(run.Wave!=lastWave||run.State!=arenaPhase)
            {
                if(run.State==NoriaState.Announcement)
                    ArenaCue(run.HasGuardian?"guardian_aviso":"umbral",.45f,38,.2f);
                if(run.State==NoriaState.Rest)ArenaCue(run.TimedOut?"reloj":"relevo",.37f,50,.23f);
                if(run.State==NoriaState.Victory)ArenaCue("victoria",.54f,12,.36f);
                if(run.State==NoriaState.Defeat)ArenaCue("perdida",.49f,12,.36f);
                arenaPhase=run.State;lastWave=run.Wave;
            }
            if(run.GuardiansDown>fallen)ArenaCue("brasa",.46f,46,.18f);
            if(run.Phase!=bossStage&&run.Wave==NoriaRun.Limit)ArenaCue("guardian_aviso",.49f,32,.38f);
            fallen=run.GuardiansDown;bossStage=run.Phase;
            if(run.ShieldHits>shieldHits)ArenaCue(run.Shields>0?"escudo":"quiebre",.49f,28,.08f);
            shieldHits=run.ShieldHits;
            if(battle&&run.ClockSeconds<lastClock&&run.ClockSeconds<=5&&run.ClockSeconds>0)
                ArenaCue("segundo",.235f,94,.34f);
            lastClock=run.ClockSeconds;
            Walk(run.World,true,book||!battle);
            float danger=battle?Mathf.Clamp01(run.Remaining/38f+(run.ClockSeconds<=10?.25f:0)+run.Wave*.004f):0;
            pressure=Mathf.MoveTowards(pressure,danger,Time.unscaledDeltaTime*1.25f);
            float bed=run.Finished?.095f:book?.15f:run.Choosing?.24f:battle?.348f:.32f;
            bool alternate=((run.Wave-1)/3)%2==1;
            targets[0]=alternate?0:bed;
            targets[1]=alternate?bed:0;
            targets[2]=battle&&!book?.225f+.13f*pressure:0;
            targets[3]=battle&&!book?.18f*pressure+(guardian?.055f:0):0;
            targets[4]=battle&&!book&&guardian?.205f+.027f*(run.Phase-1):0;
        }

        void ArenaMix()
        {
            if(paused||layers==null)return;
            if(arenaStart==0)ScheduleArenaMusic();
            float dt=Time.unscaledDeltaTime;
            duck=Mathf.Max(0,duck-dt*1.85f);
            float volume=ReviewProfiles.Master*ReviewProfiles.Ambience;
            ambient.volume=.21f*volume;
            for(int i=0;i<layers.Length;i++)
            {
                float goal=targets[i]*volume*(1-.34f*duck);
                layers[i].volume=volume<=0?0:Mathf.MoveTowards(layers[i].volume,goal,dt*(duck>.72f?1.38f:.46f));
            }
            LimitArenaVoices();
        }
        void LimitArenaVoices()
        {
            float busy=0,important=0;
            foreach(var s in voices)if(s.isPlaying&&admittedGains.TryGetValue(s,out var gain))
            {
                if(s.priority<=69)important+=gain;else busy+=gain;
            }
            float reserve=Mathf.Min(.79f,important),effects=ReviewProfiles.Master*ReviewProfiles.Effects;
            foreach(var s in voices)if(s.clip&&admittedGains.TryGetValue(s,out var amount))
            {
                float scale=s.priority<=69?reserve/Mathf.Max(.001f,important):Mathf.Min(1,(1.03f-reserve)/Mathf.Max(.001f,busy));
                s.volume=amount*effects*scale;
            }
        }
        internal void ArenaCue(string id,float gain,int priority,float gap,string folder=AlbaRoot)
        {
            if(disposed||paused||context!=NoriaRun.Id)return;
            if(nextCue.TryGetValue(id,out var until)&&Time.unscaledTimeAsDouble<until){SuppressedCues++;return;}
            AudioSource use=null;
            foreach(var source in voices)
            {
                if(!source.isPlaying){use=source;break;}
                if(source.priority>priority&&(use==null||source.priority>use.priority))use=source;
            }
            if(!use){SuppressedCues++;return;}
            var clip=CachedCue(folder+id);
            if(!clip)return;
            nextCue[id]=Time.unscaledTimeAsDouble+gap;
            use.Stop();use.clip=clip;use.priority=priority;
            use.pitch=priority>80?1+((AcceptedCues%5)-2)*.026f:1f;
            use.volume=gain*ReviewProfiles.Master*ReviewProfiles.Effects;
            admittedGains[use]=gain;use.Play();AcceptedCues++;
            if(priority<60)duck=1;
            LimitArenaVoices();
        }
        void ArenaFact(Fact f)
        {
            switch(f.Kind)
            {
                case "projectile.emitted" when f.Detail=="Player":ArenaCue("dardo",.249f,119,.096f);break;
                case "projectile.bounce":ArenaCue("rebote",.12f,165,.145f);break;
                case "projectile.deflected":case "projectile.cover":ArenaCue("block",.27f,111,.113f,PhysicalRoot);break;
                case "dodge.accepted":ArenaCue("dodge",.43f,71,.09f,PhysicalRoot);break;
                case "enemy.warning":ArenaCue("alerta",.31f,57,.32f);break;
                case "enemy.damage":ArenaCue("impact",.265f,112,.089f,FoundrySoundPath);break;
                case "enemy.defeated":ArenaCue("enemy_defeat",.253f,122,.146f,PhysicalRoot);break;
                case "enemy.interrupted":ArenaCue("interrupt",.27f,91,.19f,PhysicalRoot);break;
                case "player.damage":ArenaCue("damage",.55f,17,.09f,PhysicalRoot);break;
                case "pulse.accepted":ArenaCue("destello",.38f,73,.24f);break;
                case "defense.warning" when f.Detail!="":ArenaCue("guardian_aviso",.37f,55,.54f);break;
            }
        }
    }
}

