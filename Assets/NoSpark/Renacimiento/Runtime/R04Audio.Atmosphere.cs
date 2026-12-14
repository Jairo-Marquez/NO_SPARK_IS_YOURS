using System;
using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Audio
    {
        R01Host atmosphereHost;AudioSource alternateMusic,alternateAmbient,serviceBed,cartBed,heartCue,patioHeat,patioWater;AudioSource musicNow,musicBefore,ambientNow,ambientBefore;float heartCueGain=.5f;
        readonly Dictionary<string,AudioClip> atmosphereClips=new Dictionary<string,AudioClip>();
        readonly HashSet<string> atmosphereFacts=new HashSet<string>();
        readonly Dictionary<string,int> atmosphereEnemyPhases=new Dictionary<string,int>();
        readonly List<AtmosphereEvent> atmosphereEvents=new List<AtmosphereEvent>();
        readonly Dictionary<AudioSource,float> admittedGains=new Dictionary<AudioSource,float>();
        string atmosphereMusic="",atmosphereService="",atmosphereSpace="",atmosphereSelected="";float atmosphereElapsed,fadeLeft,ambientFadeLeft,dangerLeft;
        int atmosphereGeneration=-1;long atmosphereSerial;bool atmosphereReady,atmosphereDefeated;NeedlePhase atmosphereNeedle;
        WorkPhase atmosphereBellows,atmosphereCart;
        public bool Atmospheric=>atmosphereHost!=null;
        public int AtmosphereConsumedFacts {get;private set;}
        public int AtmosphereDuplicateFacts {get;private set;}
        public int AtmosphereDroppedVoices {get;private set;}
        public string AtmosphereMusicId=>atmosphereMusic;
        public string AtmosphereServiceId=>atmosphereService;
        public IReadOnlyList<AtmosphereEvent> AtmosphereEvents=>atmosphereEvents;
        void InitializeAtmosphere(Transform owner,bool menu)
        {
            if(menu||!(AtmosphereReview.Selected||FoundryExpeditionReview.Selected))return;var h=owner.GetComponent<R01Host>();if(!h||h.Session==null||!(h.Session.Expansion||h.Session.FoundryExpedition))return;
            atmosphereHost=h;alternateMusic=Source("ALMA transition musical",true);alternateAmbient=Source("ALMA transition ambiental",true);serviceBed=Source("T06.4 servicio confirmado",true);cartBed=Source("T06.4 rodadura",true);heartCue=Source("T06.4 latido unico");heartCue.priority=110;patioHeat=Source("T06.4 calor domestico",true);patioWater=Source("T06.4 agua domestica",true);patioHeat.panStereo=-.3f;patioWater.panStereo=-.2f;
            musicNow=music;musicBefore=alternateMusic;ambientNow=ambient;ambientBefore=alternateAmbient;music.priority=alternateMusic.priority=170;ambient.priority=alternateAmbient.priority=220;serviceBed.priority=220;work.priority=cartBed.priority=130;
            atmosphereNeedle=h.Session.Combat.Needle.Phase;atmosphereReady=h.Session.Combat.Heart.PulseReady;
        }
        AudioClip AClip(string id){if(!atmosphereClips.TryGetValue(id,out var c)){bool ecos=id.StartsWith("mus_archivo",StringComparison.Ordinal)||id=="amb_archivo"||id=="svc_archivo"||id.StartsWith("ecos_",StringComparison.Ordinal);bool final=id.StartsWith("quietud_",StringComparison.Ordinal)||id.StartsWith("final_",StringComparison.Ordinal)||id=="amb_corazon"||id=="svc_final"||id=="mus_corazon"||id=="mus_quietud"||id=="mus_final"||id=="mus_epilogue";c=LocalClip(id)?Clip(AlbaRoot+id):id.StartsWith("r26_",StringComparison.Ordinal)?Clip(R04Presentation.RefugeArtPath+id):id.StartsWith("r25_",StringComparison.Ordinal)?Clip(R04Presentation.AtrioArtPath+id):id.StartsWith("r24_",StringComparison.Ordinal)?Clip(R04Presentation.VigiliaArtPath+id):id.StartsWith("r23_",StringComparison.Ordinal)?Clip(R04Presentation.PathsArtPath+id):id.StartsWith("r22_",StringComparison.Ordinal)?Clip(R04Presentation.CisternArtPath+id):id.StartsWith("r21_",StringComparison.Ordinal)?Clip(R04Presentation.WindArtPath+id):id.StartsWith("r19_",StringComparison.Ordinal)?Clip(R04Presentation.ViveroR19Art+id):id.StartsWith("r18_",StringComparison.Ordinal)?Clip(R04Presentation.CustodioArt+id):id.StartsWith("r17_",StringComparison.Ordinal)?Clip(R04Presentation.RepertoryArt+id):id.StartsWith("r16_",StringComparison.Ordinal)?Clip(R04Presentation.RegulationArtPath+id):id.StartsWith("r15_",StringComparison.Ordinal)?Clip(R04Presentation.TurnosArtPath+id):id.StartsWith("r14_",StringComparison.Ordinal)?Clip(R04Presentation.SweepArt+id):id.StartsWith("r13_",StringComparison.Ordinal)?Clip(DoubleEchoAudioPath+id):id.StartsWith("r12_",StringComparison.Ordinal)?Clip(R04Presentation.CompasArt+id):id.StartsWith("r11_",StringComparison.Ordinal)?Clip(R04Presentation.RepartoArtPath+id):id.StartsWith("r10_",StringComparison.Ordinal)?Clip(R04Presentation.CasaArtPath+id):id.StartsWith("r07_",StringComparison.Ordinal)?Clip("NoSpark/Renacimiento/FoundryR07/"+id):SectorDiscoveryVariant.IsCue(id)?Clip(SectorDiscoveryVariant.ResourcePath+id):id==DiscoveryCue?Clip("NoSpark/Renacimiento/SectorDiscoveryP11/"+id):foundryMix?Clip(FoundrySoundPath+id):null;if(!c)c=CosturaReview.Selected&&(id=="mus_campana"||id=="mus_bomba")?TravesiaProfile.Load<AudioClip>("NoSpark/Renacimiento/Convergencia/Audio/"+id):null;if(!c)c=PulsoReview.Selected?TravesiaProfile.Load<AudioClip>("NoSpark/Renacimiento/Pulso/Audio/"+id):null;if(!c&&(EvolutionReview.Selected||FoundryExpeditionReview.ArchiveSelected&&(id.StartsWith("guardavia_",StringComparison.Ordinal)||id.StartsWith("cruceta_",StringComparison.Ordinal))))c=TravesiaProfile.Load<AudioClip>("NoSpark/Renacimiento/Evolution/Audio/"+id);if(!c)c=Clip((final?"NoSpark/Renacimiento/Final/":ecos?"NoSpark/Renacimiento/Ecos/":"NoSpark/Renacimiento/AtmosphereT064/")+id);if(!c)throw new InvalidOperationException("Missing T06.4 audio "+id);atmosphereClips.Add(id,c);}return c;}
        void ATrace(string kind,string id,float gain,int priority,bool played)
        {
            if(atmosphereEvents.Count>=1024)atmosphereEvents.RemoveRange(0,256);
            atmosphereEvents.Add(new AtmosphereEvent{serial=++atmosphereSerial,kind=kind,clip=id,gain=gain,priority=priority,played=played,tick=atmosphereHost.Session.Tick,generation=atmosphereHost.Session.Generation,elapsed=atmosphereHost.Session.Combat.Elapsed});
        }
        void APlay(string id,int priority=110,float gain=.5f,string origin="state",string actor=null,string warning=null)
        {
            if(EvolutionReview.Selected&&id=="heart_ready"&&heartCue&&heartCue.isPlaying&&heartCue.clip&&heartCue.clip.name=="heart_return"){ATrace("deferred.ready-to-return",id,gain,priority,false);return;}
            if(EvolutionReview.Selected&&id=="heart_return"&&heartCue&&heartCue.isPlaying&&heartCue.clip&&heartCue.clip.name==id){ATrace("coalesced.return",id,gain,priority,false);return;}
            if(IntegrationCriticalPlay(id,priority,gain,origin))return;TrackCompletions();if(disposed||paused){SuppressedCues++;ATrace(origin,id,gain,priority,false);return;}
            AudioSource selected=id.StartsWith("heart_",StringComparison.Ordinal)?heartCue:null;if(!selected)foreach(var s in voices)if(!s.isPlaying && !(discoveryCuePaused && s.clip && SectorDiscoveryVariant.IsCue(s.clip.name))){selected=s;break;}
            if(selected==null){foreach(var s in voices)if(selected==null||s.priority>selected.priority)selected=s;if(selected.priority<priority||foundryMix&&priority<=62&&selected.priority==priority){AtmosphereDroppedVoices++;ATrace(origin,id,gain,priority,false);return;}}
            TrackStop(selected,"interrupted.priority");selected.Stop();selected.clip=AClip(id);selected.priority=priority;selected.pitch=priority<=105?1f+((atmosphereSerial%3)-1)*.035f:1f;selected.volume=foundryMix?FoundryEffectGain(gain,priority):Mathf.Min(.62f,gain*ReviewProfiles.Master*ReviewProfiles.Effects);if(foundryMix)TrackFoundryWarning(selected,actor,warning);if(selected==heartCue)heartCueGain=gain;else admittedGains[selected]=gain;selected.Play();if(foundryMix)ApplyFoundryVoiceBudget();TrackStart(selected,id);AcceptedCues++;ATrace(origin,id,gain,priority,true);if(priority<=80)dangerLeft=.75f;
        }
        static string AKRole(Combatant e)=>e.Role==EnemyRole.CrossShuttle?"cruceta":e.Role==EnemyRole.RailKeeper?"guardavia":e.Role==EnemyRole.FurnaceBell?"campana":e.Role==EnemyRole.WaterPump?"bomba":e.Role==EnemyRole.Porter?"porter":e.Role==EnemyRole.Marker?"marker":e.Role==EnemyRole.Shuttle||e.Shooter?"shuttle":"closer";
        string ADistrict(string space)=>foundryMix&&WorldGraph.DownstreamSpace(space)?"vivero":space==WorldGraph.Canal?"embalse":WorldGraph.EvolutionSpace(space)?ExplorationMapView.District(space).ToLowerInvariant():FinalReview.Selected&&WorldGraph.FinalSpace(space)?"corazon":(EcosReview.Selected&&WorldGraph.EcosSpace(space)||FoundryExpeditionReview.ArchiveSelected&&WorldGraph.ArchiveRoom(space))?"archivo":space==StableIds.Bank?"patio":WorldGraph.ExpansionSpace(space)?WorldGraph.ViveroSpace(space)?"vivero":"embalse":WorldGraph.FoundryLayout(space)!=null?"fundicion":"lavadero";
        void ALoop(AudioSource source,string id,float gain,int priority)
        {
            if(id==""){if(source.isPlaying||source.clip){source.Stop();source.clip=null;ATrace("loop.stop",source.name,0,priority,false);}return;}
            var clip=AClip(id);source.volume=gain;source.priority=priority;
            if(source.clip!=clip){source.Stop();source.clip=clip;source.Play();ATrace("loop.start",id,gain,priority,true);if(paused)source.Pause();}
        }
        void AtmosphereContext(string space)
        {using(TravesiaProfile.Measure("audio.context")){
            if(disposed)return;var c=atmosphereHost.Session.Combat;
            if(atmosphereSpace!=space||atmosphereGeneration!=atmosphereHost.Session.Generation){
                IntegrationContextStop();foreach(var v in voices)
                {
                    if(v.clip && SectorDiscoveryVariant.IsCue(v.clip.name) &&
                        WorldGraph.C08Sector(atmosphereSpace)==WorldGraph.C08Sector(space))continue;
                    TrackStop(v,"interrupted.context");v.Stop();v.clip=null;
                }TrackStop(heartCue,"interrupted.context");heartCue.Stop();heartCue.clip=null;work.Stop();work.clip=null;cartBed.Stop();cartBed.clip=null;
                if(foundryMix)
                {
                    ResetFoundryMix();
                    ResetWalk(c.Player.Position,FloorAt(space));
                    areaDrive=0;
                }
                atmosphereFacts.Clear();atmosphereEnemyPhases.Clear();atmosphereSpace=space;atmosphereGeneration=atmosphereHost.Session.Generation;atmosphereElapsed=c.Elapsed;atmosphereSelected=atmosphereHost.Selected;
                atmosphereNeedle=c.Needle.Phase;atmosphereBellows=c.Bellows.Phase;atmosphereCart=c.Cart.Phase;atmosphereDefeated=c.Defeated;atmosphereReady=c.Heart.PulseReady;
            }
            string district=ADistrict(space);if(!LatidoVivoReview.Selected)AmbientCrossfade(FoundryIdentityAmbience(space,district),.25f*ReviewProfiles.Master*ReviewProfiles.Ambience);AtmosphereTick();
        }}
        void AmbientCrossfade(string id,float gain)
        {
            if(ambientNow==null||ambientBefore==null)return;
            if(ambientNow.clip==null||ambientNow.clip.name!=id){
                var swap=ambientBefore;ambientBefore=ambientNow;ambientNow=swap;
                ambientNow.Stop();ambientNow.clip=AClip(id);ambientNow.volume=0;ambientNow.Play();if(paused)ambientNow.Pause();
                ambientFadeLeft=Mathf.Max(ambientFadeLeft,.70f);ATrace("ambient.transition",id,0,220,true);
            }
            if(paused)return;
            float blend=1-Mathf.Clamp01(ambientFadeLeft/.70f);ambientNow.volume=gain*Mathf.Sin(blend*Mathf.PI*.5f);ambientBefore.volume=gain*Mathf.Cos(blend*Mathf.PI*.5f);
            if(ambientFadeLeft<=0&&ambientBefore.clip){ambientBefore.Stop();ambientBefore.clip=null;}
        }
        void AtmosphereLegacyCue(string resource)
        {
            string leaf=resource.Substring(resource.LastIndexOf('/')+1);
            if(foundryMix && leaf=="phrase"){APlay("paso_hoja",141,.21f,"dialogue.text");return;}
            if(foundryMix && leaf=="needle"){APlay("troquel",84,.38f,"needle.received");return;}
            APlay(leaf=="cuenco-v01"?"narrative":leaf=="ui_back"?"ui_cancel":leaf=="ui_focus"?"ui_select":"ui_confirm",125,.35f,"legacy-ui-consumer");
        }
        void AtmosphereFact(Fact f)
        {
            if(disposed)return;if(f.Kind=="pause"){SetPaused(f.Detail=="True");return;}
            if(f.Kind=="space.entered"||f.Kind=="retry.nearby"){AtmosphereContext(f.Space);return;}
            var c=atmosphereHost.Session.Combat;
            if(c.RenacerEncounter && f.Kind=="projectile.emitted" && f.Detail=="Enemy")return;
            string key=f.SessionId+"/"+f.Generation+"/"+f.Tick+"/"+f.Kind+"/"+f.Detail+"/"+f.Execution;
            if(f.Kind=="projectile.bounce"&&f.Amount>0)key+="/"+(int)f.Amount;
            if(!atmosphereFacts.Add(key)){AtmosphereDuplicateFacts++;return;}AtmosphereConsumedFacts++;LiveAudioFact(f);
            if (AtrioAudioFact(f)||VigiliaAudioFact(f)||PathsAudioFact(f)||CisternAudioFact(f)||WindAudioFact(f)) return;
            if (c.CasaTurnos && f.Kind == "encounter.complete")
                APlay("r15_cierre",70,.42f,f.Kind);
            if (DoubleEchoAudio(f) || CustodioAudioFact(f) || ViveroAudioFact(f,c)) return;
            if (c.RepertoryEncounter && RepertoryAudioFact(f,c)) return;
            if (f.Kind == "ricochet.sweep")
            {
                APlay("r14_barrido",62,.57f,f.Kind);
                return;
            }
            if (atmosphereHost.Session.DeliveryEdition && RepartoAudioFact(f))
                return;
            if (FoundryExpeditionReview.RenacerR10Selected && CombatWorld.IsCasaRoom(f.Space))
            {
                string casaCue=f.Kind switch
                {
                    "index.warning" => f.Detail=="oeste" ? "r10_oeste" : "r10_sur",
                    "index.open" => "r10_bisagra",
                    "index.seal" or "index.released" => "r10_ficha",
                    _ => null
                };
                if (casaCue!=null)
                {
                    APlay(casaCue,f.Kind=="index.warning"?43:68,.52f,f.Kind);
                    return;
                }
            }
            var enemy=c.Enemies.Find(e=>e.Id==f.Detail);string role=enemy==null?"":AKRole(enemy);
            if(foundryMix&&FoundryFact(f,c,enemy))return;
            string id=null;int priority=100;
            switch(f.Kind){
                case "defense.warning":id="order";priority=108;break;
                case "defense.hit":id="impact";priority=125;break;
                case "defense.victory":id="restore_riego";priority=120;break;
                case "defense.lost":id="machine_stop";priority=120;break;
                case "costura.screen":id="machine_stop";priority=105;break;
                case "costura.confirmed":id="ui_confirm";priority=105;break;
                case "costura.blocked":case "costura.guarded":id="block";priority=105;break;
                case "costura.stapled":id="cart_block";priority=75;break;
                case "guardian.opening":if(FinalReview.Selected&&f.Space==WorldGraph.FinalQuiet){id="quietud_open";priority=50;}break;
                case "evolution.confirmed":id="final_confirm";priority=45;break;
                case "final.confirmed":id="final_confirm";priority=45;break;
                case "final.bowl":id="final_bowl";priority=120;break;
                case "ecos.confirmed":id=f.Detail==WorldGraph.EchoService?"ecos_service":"ecos_confirm";priority=45;break;
                case "archive.return.piece":id="ui_confirm";priority=115;break;
                case "archive.return.choice":id=f.Detail=="instalar"?"restore_agua":"ui_confirm";priority=115;break;
                case "projectile.bounce":
                    if(f.Amount>0){id="cart_block";priority=96;}
                    else if(f.Space==WorldGraph.ReturnSluice)id="block";
                    break;
                case "needle.started":id=c.Needle.Kind==NeedleKind.Close?"needle_close_prepare":"needle_thrown_prepare";break;
                case "enemy.damage":id=PulsoReview.Selected?"pulso_hit":"impact";break;
                case "projectile.cover":case "enemy.guard":case "guardian.guarded":id="block";break;
                case "enemy.interrupted":id="interrupt";break;
                case "enemy.warning":priority=70;id=enemy?.Role==EnemyRole.SlagBellows?"fuelle_warning":enemy!=null&&enemy.Role==EnemyRole.Quietud?"quietud_warning":role=="bomba"?enemy.PatternStep%2==0?"bomba_high":"bomba_low":role+"_warning";break;
                case "campana.corridor.hit":id="campana_execute";priority=80;break;
                case "campana.steam.warning":id="fuelle_warning";priority=78;break;
                case "campana.steam.active":id="fuelle_work";priority=82;break;
                case "enemy.steam":id="fuelle_work";priority=70;break;
                case "enemy.cable.taut":id="order";priority=90;break;
                case "enemy.cable.cover":id="cruceta_warning";priority=76;break;
                case "enemy.opening":if(enemy?.Role==EnemyRole.SlagBellows){id="machine_stop";priority=105;}break;
                case "enemy.defeated":id="enemy_defeat";break;
                case "player.damage":id="damage";break;
                case "dodge.accepted":id=PulsoReview.Selected?"pulso_dash":"dodge";break;
                case "pulse.accepted":id="pulse";break;
                case "transfer.accepted":id="heart_transfer";priority=110;break;
                case "arrival":id=f.Detail=="bastidor"?"heart_return":"heart_arrival";priority=110;break;
                case "recover.accepted":id="heart_return";priority=110;work.Stop();work.clip=null;cartBed.Stop();cartBed.clip=null;break;
                case "order.accepted":id=f.Detail=="Fuelle"?"fuelle_warning":"order";priority=110;break;
                case "cart.state":if(f.Detail=="Blocked")id="cart_block";break;
                 case "jun.attention":case "tesa.attention":case "rhythm.arrival":id="narrative";priority=120;break;
                 case "encounter.turning_point":id="narrative";priority=115;break;
                case "infrastructure.channel":id="ui_confirm";priority=120;break;
                case "infrastructure.rejected":case "transfer.rejected":case "order.rejected":case "pulse.rejected":id="ui_cancel";priority=120;break;
                case "canal.flow.confirmed":id="restore_agua";priority=115;break;
                case "restoration.confirmed":
                    id=f.Detail==WorldGraph.Air?"restore_aire":f.Detail==WorldGraph.Heat?"restore_calor":f.Detail==WorldGraph.Water?"restore_agua":f.Detail==WorldGraph.Irrigation?"restore_riego":null;priority=115;break;
            }
            ATrace("fact.consumed",f.Kind+"/"+f.Detail,0,priority,false);if(id!=null)APlay(id,priority,NavigationCueGain(id),f.Kind);
        }
        void AtmosphereTick()
        {
            TrackCompletions();IntegrationVoiceGains();var s=atmosphereHost.Session;var c=s.Combat;if(atmosphereGeneration!=s.Generation){AtmosphereContext(s.State.Temporary.Space);return;}
            float dt=s.Paused?0:s.FoundryExpedition?Time.unscaledDeltaTime:s.FinalCampaign&&s.Calm&&!s.EnvironmentalWork?Time.unscaledDeltaTime:Mathf.Max(0,c.Elapsed-atmosphereElapsed);atmosphereElapsed=c.Elapsed;dangerLeft=Mathf.Max(0,dangerLeft-dt);ambientFadeLeft=Mathf.Max(0,ambientFadeLeft-dt);
            if(foundryMix)
            {
                TickFoundryDuck(dt);
                StoryMotion(s,dt);
            }
            string district=ADistrict(s.State.Temporary.Space);var guardian=c.Enemies.Find(e=>e.Alive&&(e.Role==EnemyRole.FurnaceBell||e.Role==EnemyRole.WaterPump));
            string desired=s.FinalCampaign&&(WorldGraph.FinalSpace(s.State.Temporary.Space)||s.State.Temporary.Space==WorldGraph.Relay||s.Safe&&s.State.FinalRestored)?s.State.FinalRestored?s.Safe?"mus_epilogue":"mus_final":s.State.Temporary.Space==WorldGraph.FinalQuiet&&!c.Completed?"mus_quietud":"mus_corazon":"mus_"+(district=="archivo"?s.State.ArchiveRestored||s.ArchiveRestoredReader?"archivo_servicio":"archivo":guardian!=null?guardian.Role==EnemyRole.FurnaceBell?"campana":"bomba":district=="vivero"?s.State.Irrigated?"vivero_riego":"vivero_seco":district);
            if(s.DeliveryEdition && CombatWorld.InReparto(s.State.Temporary.Space))
                desired="r11_tema";
            if(foundryMix)desired=FoundryGuardianMusic(desired,c.RedesignedCampana);
            desired=AtrioMusic(s,VigiliaMusic(s,PathsMusic(s,CisternMusic(s,WindMusic(s,ViveroMusic(s,desired))))));
            desired=RefugeMusic(s,desired);
            if(foundryMix)desired=ArrivalMusic(s.State.Temporary.Space,desired);
            if(c.Custodio!=null && c.Custodio.Alive) desired=c.CustodioSecondPhase?"r18_arrastre":"r18_amarre";
            bool endingFilm=s.Ending==StoryEnding.Film;
            if(endingFilm||s.Ending==StoryEnding.Credits)desired="CiudadViva";
            if(desired!=atmosphereMusic)
            {
                int alignedSample = ((foundryMix && IsCampanaMusic(desired) && IsCampanaMusic(atmosphereMusic)) ||
                    (IsCustodioMusic(desired) && IsCustodioMusic(atmosphereMusic))) && musicNow.clip
                    ? musicNow.timeSamples : 0;
                var swap=musicBefore;musicBefore=musicNow;musicNow=swap;musicNow.clip=desired=="CiudadViva"?Clip(TramaMenuScenery.City+"CiudadViva"):AClip(desired);musicNow.volume=0;
                if(alignedSample>0)musicNow.timeSamples=alignedSample%musicNow.clip.samples;
                musicNow.Play();if(paused)musicNow.Pause();fadeLeft=LatidoVivoReview.Selected?1.8f:.85f;
                atmosphereMusic=desired;ATrace("music.transition",desired,0,170,true);
            }
            fadeLeft=Mathf.Max(0,fadeLeft-dt);float blend=1-fadeLeft/(LatidoVivoReview.Selected?1.8f:.85f);float musicGain=(s.FoundryExpedition?.32f:EvolutionReview.Selected?(dangerLeft>0?.065f:.28f):(TesituraReview.Selected?(dangerLeft>0?.10f:.23f):.14f))*ReviewProfiles.Master*ReviewProfiles.Ambience;
            if(foundryMix)
                musicGain=Mathf.Lerp(.364f,.425f,areaDrive)*(1-.43f*foundryDuck)*ReviewProfiles.Master*ReviewProfiles.Ambience;
            float stillness=endingFilm?1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(13.36f,15.28f,s.EndingTime)):1;
            if(endingFilm)musicGain*=stillness;
            if(s.Ending==StoryEnding.Credits)musicGain*=Mathf.Clamp01(GameSession.CreditsSeconds-s.EndingTime);
            if(CosturaReview.Selected)musicGain*=desired=="mus_campana"||desired=="mus_bomba"?1.2f:1.8f;if(LatidoVivoReview.Selected)musicGain=LiveMusicGain(musicGain,dt);if(c.Defeated)musicGain*=.35f;if(PulsoReview.Selected){pulsoMusicGain=Mathf.MoveTowards(pulsoMusicGain,musicGain,dt*(musicGain<pulsoMusicGain?2.2f:.18f));musicGain=pulsoMusicGain;}musicNow.volume=musicGain*(foundryMix||PulsoReview.Selected?Mathf.Sin(blend*Mathf.PI*.5f):blend);musicBefore.volume=musicGain*(foundryMix||PulsoReview.Selected?Mathf.Cos(blend*Mathf.PI*.5f):1-blend);if(fadeLeft<=0&&musicBefore.isPlaying){musicBefore.Stop();musicBefore.clip=null;}
             if(LatidoVivoReview.Selected)LiveAmbient("amb_"+district,dt);else AmbientCrossfade(FoundryIdentityAmbience(s.State.Temporary.Space,district),(foundryMix?.25f*(1-.32f*foundryDuck):.25f)*ReviewProfiles.Master*ReviewProfiles.Ambience);
            atmosphereService=district=="corazon"?s.State.FinalRestored?"svc_final":"":district=="archivo"?s.State.ArchiveRestored||s.ArchiveRestoredReader?"svc_archivo":"":district=="vivero"?s.State.Irrigated?(s.ViveroEdition?"r19_cauda":"svc_riego"):"":district=="embalse"?s.State.WaterRestored||s.CanalFlowRestored?"svc_agua":"":district=="fundicion"?s.State.HeatRestored?"svc_calor":"":s.State.AirRestored?"svc_aire":"";
            ALoop(serviceBed,atmosphereService,(foundryMix?.16f*(1-.34f*foundryDuck):.23f)*ReviewProfiles.Master*ReviewProfiles.Ambience,210);
            ALoop(patioHeat,district=="patio"&&s.State.HeatRestored?"svc_calor":"",.16f*ReviewProfiles.Master*ReviewProfiles.Ambience,215);
            ALoop(patioWater,district=="patio"&&s.State.WaterRestored?"svc_agua":"",.16f*ReviewProfiles.Master*ReviewProfiles.Ambience,215);
            if (endingFilm)
            {
                ambientNow.volume*=stillness;
                ambientBefore.volume*=stillness;
                serviceBed.volume*=stillness;
                patioHeat.volume*=stillness;
                patioWater.volume*=stillness;
            }
            ALoop(work,!c.Defeated&&c.Bellows.Phase==WorkPhase.Working?"work_fuelle":"",.38f*(foundryMix?1-.34f*foundryDuck:1)*ReviewProfiles.Master*ReviewProfiles.Effects,130);
            ALoop(cartBed,!c.Defeated&&c.Cart.Phase==WorkPhase.Working?"work_carro":"",.36f*(foundryMix?1-.34f*foundryDuck:1)*ReviewProfiles.Master*ReviewProfiles.Effects,130);
            if(!s.Paused){
                if(atmosphereSelected!=atmosphereHost.Selected&&atmosphereHost.Selected!=""&&c.CanSelect(c.Receiver(atmosphereHost.Selected)))APlay("heart_select",110,.25f,"receiver.selection");
                if(atmosphereNeedle==NeedlePhase.Preparation&&c.Needle.Phase!=NeedlePhase.Preparation&&
                    (!foundryMix||c.Needle.Kind==NeedleKind.Close&&c.Needle.Phase==NeedlePhase.Impact))APlay(c.Needle.Kind==NeedleKind.Close?"needle_close_release":"needle_thrown_release",100,.40f,"needle.phase");
                if(atmosphereBellows!=c.Bellows.Phase){if(c.Bellows.Phase==WorkPhase.Working)APlay("fuelle_work",110,.4f,"bellows.phase");else if(c.Bellows.Phase==WorkPhase.Ready&&atmosphereBellows!=WorkPhase.Ready)APlay("machine_stop",110,.3f,"bellows.phase");}
                if(atmosphereCart!=c.Cart.Phase){if(c.Cart.Phase==WorkPhase.Working)APlay("cart_start",110,.4f,"cart.phase");else if(c.Cart.Phase==WorkPhase.Ready&&atmosphereCart!=WorkPhase.Ready)APlay("machine_stop",110,.3f,"cart.phase");}
                if(!atmosphereReady&&c.Heart.PulseReady)APlay("heart_ready",110,.3f,"heart.available");
                if(!atmosphereDefeated&&c.Defeated)
                {
                    if(foundryMix)CancelFoundryWarning(null);
                    APlay("defeat",95,.5f,"player.defeated");
                }
                if(foundryMix)TickFoundrySoot(c);
                foreach(var e in c.Enemies){if(foundryMix&&CombatWorld.IsExpansionEnemy(e.Role))continue;int old=atmosphereEnemyPhases.TryGetValue(e.Id,out var p)?p:e.AttackState;
                    if(e.Alive&&old!=e.AttackState){string role=AKRole(e);if(e.AttackState==2&&e!=c.RedesignedCampana||e.AttackState==3&&old==1&&role!="campana"&&role!="bomba")APlay(role+"_execute",80,.43f,"enemy.execute");
                        if(e.AttackState==3&&(role=="campana"||role=="bomba"))APlay(role+"_open",85,.43f,"guardian.open");if(e.AttackState==4&&role=="campana")APlay("campana_retract",85,.4f,"guardian.retract");}
                    atmosphereEnemyPhases[e.Id]=e.AttackState;
                }
            }
            atmosphereSelected=atmosphereHost.Selected;atmosphereNeedle=c.Needle.Phase;atmosphereBellows=c.Bellows.Phase;atmosphereCart=c.Cart.Phase;atmosphereReady=c.Heart.PulseReady;atmosphereDefeated=c.Defeated;
            if(foundryMix)ApplyFoundryVoiceBudget();
            else
            {
                foreach(var v in voices)if(v.clip&&v.isPlaying&&admittedGains.TryGetValue(v,out float gain))v.volume=gain*ReviewProfiles.Master*ReviewProfiles.Effects;
                if(heartCue.clip)heartCue.volume=heartCueGain*ReviewProfiles.Master*ReviewProfiles.Effects;
            }
        }
        public AtmosphereAudioSnapshot AtmosphereSnapshot()
        {
            var sources=new List<AtmosphereSource>();int active=0;foreach(var a in root.GetComponentsInChildren<AudioSource>()){if(a.isPlaying)active++;sources.Add(new AtmosphereSource{name=a.name,clip=a.clip?a.clip.name:"",playing=a.isPlaying,loop=a.loop,volume=a.volume,priority=a.priority,time=a.clip?a.time:0});}
            long bytes=0;foreach(var c in atmosphereClips.Values)bytes+=UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(c);
            return new AtmosphereAudioSnapshot{music=atmosphereMusic,service=atmosphereService,paused=paused,active=active,total=sources.Count,resident=atmosphereClips.Count,residentBytes=bytes,consumedFacts=AtmosphereConsumedFacts,duplicateFacts=AtmosphereDuplicateFacts,droppedVoices=AtmosphereDroppedVoices,sources=sources.ToArray(),events=atmosphereEvents.ToArray()};
        }
        [Serializable] public sealed class AtmosphereEvent {public string kind,clip;public long serial,tick;public int generation,priority;public float gain,elapsed;public bool played;}
        [Serializable] public sealed class AtmosphereSource {public string name,clip;public bool playing,loop;public float volume,time;public int priority;}
        [Serializable] public sealed class AtmosphereAudioSnapshot {public string music,service;public bool paused;public int active,total,resident,consumedFacts,duplicateFacts,droppedVoices;public long residentBytes;public AtmosphereSource[] sources;public AtmosphereEvent[] events;}
    }
}
