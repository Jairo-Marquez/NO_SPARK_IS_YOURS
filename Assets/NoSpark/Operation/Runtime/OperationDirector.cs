using System;
using System.IO;
using NoSpark.Core;
using NoSpark.StageA;
using NoSpark.ViveroBeta;
using UnityEngine;
namespace NoSpark.Operation
{
    public sealed class OperationDirector : MonoBehaviour
    {
        // H19: isolated QA uses the same writer; null keeps the published profile path.
        public static Func<OperationSaveStore> StoreOverride;
        StageASession s;OperationJourney journey;OperationSaveStore store;
        public OperationSave Save {get;private set;}=new OperationSave();
        public BetaState State {get;private set;}=new BetaState{ExtendedCatalog=true};
        public bool Overlay {get;private set;}=true;
        public StageASession Session=>s;
        public bool IsHeart=>ActiveOperation==CampaignOperation.Heart;
        public bool HeartAvailable=>CanUseCampaign && Save.profile.HeartReady && journey && journey.Heart!=null && journey.Heart.Ready;
        public event Action QuietudCommitted;
        public event Action<EndingChoice> EndingCommitted;
        public int District=>s!=null && IsHeart && s.RoomIndex>=16?2:s!=null && s.RoomIndex>=8?1:0;
        public CampaignOperation ActiveOperation => journey ? journey.Operation : CampaignOperation.Foundry;
        public bool IsVivero=>ActiveOperation==CampaignOperation.Vivero;
        public bool HasViveroContent=>journey && journey.Vivero!=null;
        // Fundición is an accessible authored district in the current campaign. No three-service gate is invented.
        public bool ViveroAvailable=>CanUseCampaign && HasViveroContent;
        public ViveroProgress Garden {get;private set;}
        public event Action<CampaignOperation> RestorationCommitted;
        public event Action DepotCommitted;
        public event Action<CampaignOperation,int> EncounterCommitted,DistrictCommitted;
        public bool IsArchive=>ActiveOperation==CampaignOperation.Archive;
        bool IsFoundry=>ActiveOperation==CampaignOperation.Foundry;
        public bool HasArchiveContent=>journey && journey.Archive!=null;
        public bool ArchiveAvailable=>CanUseCampaign && HasArchiveContent && Save.profile.foundryRestored;
        public ArchiveProgress ArchiveState {get;private set;}
        public bool IsReservoir => ActiveOperation==CampaignOperation.Reservoir;
        public bool HasReservoirContent => journey && journey.reservoirArena && GetComponent(typeof(IReservoirGameplay))!=null;
        public bool ReservoirAvailable => CanUseCampaign && HasReservoirContent && Save.profile.foundryRestored;
        public bool HasLivingContent=>HasReservoirContent && journey.Living!=null;
        public LivingRoute RoutePlan=>journey?journey.RoutePlan:default;
        public int ReservoirBossRoom=>RoutePlan.Active?LivingRoute.BossRoom:ReservoirProgress.ArenaRoom;
        public ReservoirProgress Water {get;private set;}
        public bool ReservoirExploring => IsReservoir && !hub && s.RoomIndex==ReservoirProgress.ArenaRoom &&
            s.Phase==TrialPhase.Entry && !Water.access;
        public string Message="";
        string runId;int runShell;bool hub=true,loaded,loadError,restoring,resultCommitted;
        bool starting,defeatWriteAttempted,confirmWithdrawal,quietudCue;
        public bool H08Enabled {get;set;}
        public bool PrepareFoundryExploration {get;set;}
        public bool FoundryApproachEnabled {get;set;}
        public FoundryApproach Approach {get;private set;}
        public bool H08Exploring {get;private set;}
        public event Action<int> SafeDistrictEntry;
        static readonly Vector2[] ValvePoints={new Vector2(-4,2.8f),new Vector2(0,-2.8f),new Vector2(6,2.8f)};
        readonly RaycastHit2D[] valveHits=new RaycastHit2D[64];
        bool showHelp,helpDetails;
        bool[] restoration=new bool[3];Vector2 scroll;int targetRelic,replacement=-1;
        public void Built(StageASession session,OperationJourney definition)
        {
            s=session;journey=definition;s.LawSelectionRule=CanSelectLaw;
            if(!loaded)
            {
                loaded=true;store=StoreOverride?.Invoke()??new OperationSaveStore(Path.Combine(Application.persistentDataPath,"NoSpark","operation-v1.json"));
                try{Save=store.Read(out bool recovered);Message=recovered?"Guardado recuperado desde la copia anterior.":"Refugio · prepara la operación.";}
                catch(Exception ex) when(ex is InvalidDataException || ex is IOException || ex is ArgumentException || ex is NotSupportedException || ex is UnauthorizedAccessException){loadError=true;Message="No se sobrescribe el guardado: "+ex.Message;}
                ReadableUI.TextScale=Save.textScale;ReadableUI.ReduceFlashes=Save.reduceFlashes;
            }
            if(IsFoundry && s.RoomIndex==15)for(int i=0;i<3;i++)s.Visuals.Ring("Válvula segura "+(i+1),s.RoomRoot,ValvePoints[i],.45f,.12f,restoration[i]?StageVisuals.Cyan:StageVisuals.Copper,4,6);
            var coach=s.GetComponent<FirstJourneyCoach>();if(!coach)coach=s.gameObject.AddComponent<FirstJourneyCoach>();coach.Bind(s,this);
            if(s.RoomIndex==1 || (IsFoundry || IsVivero) && s.RoomIndex==9)s.Visuals.Ring("Pista investigable · E junto al relé",s.RoomRoot,RoomLayout.Relay,.85f,.08f,StageVisuals.Amber,5,3);
            if(restoring)return;
            if(s.Phase==TrialPhase.Workshop){State.EnterWorkshop();Overlay=true;Message="Taller seguro · compras y una revisión de cesión.";SaveSafe();}
            else State.LeaveWorkshop();
            if(s.Phase==TrialPhase.Entry)
            {
                Overlay=true;
                if(!hub && !starting)
                {
                    if(IsFoundry && PrepareFoundryExploration && H08Enabled && s.RoomIndex==8) H08Exploring=true;
                    bool entered=SaveSafe();
                    if(IsFoundry)SafeDistrictEntry?.Invoke(s.RoomIndex);
                    if((IsVivero || IsHeart) && entered)DistrictCommitted?.Invoke(ActiveOperation,s.RoomIndex);
                }
            }
        }
        public void ResetRun()
        {
            State=new BetaState{ExtendedCatalog=true,FoundryUnlocked=Save.profile.foundryRestored,ViveroUnlocked=Save.profile.viveroRestored};
            quietudCue=false;runId=Guid.NewGuid().ToString("N");runShell=Save.profile.shell;restoration=new bool[3];Water=default;ArchiveState=default;Garden=default;confirmWithdrawal=false;
            hub=false;Overlay=true;resultCommitted=false;defeatWriteAttempted=false;H08Exploring=false;Approach=FoundryApproach.Unset;replacement=-1;scroll=Vector2.zero;
        }
        public bool RecordResearch(int index)
        {
            bool old=index==0?Save.profile.viveroResearch:Save.profile.foundryResearch;
            if(old)return true;
            if(index==0)Save.profile.viveroResearch=true;else Save.profile.foundryResearch=true;
            if(Write())return true;
            if(index==0)Save.profile.viveroResearch=false;else Save.profile.foundryResearch=false;return false;
        }
        // World requests campaign actions; this class remains the only writer.
        public bool InRefuge=>hub;
        // Installed only by the unified refuge. Older scenes keep their published flow.
        public bool RequireReplacementConfirmation {get;set;}
        RunSave authorizedReplacement;
        CampaignOperation? restorationNotice;

        public bool ConfirmReplacement(RunSave expected,Func<bool> start)
        {
            if(!hub || expected==null || !ReferenceEquals(expected,Save.run) ||
                authorizedReplacement!=null || start==null)return false;
            authorizedReplacement=expected;
            try{return start();}
            finally{authorizedReplacement=null;}
        }

        public CampaignOperation? TakeRestorationNotice()
        {
            if(!hub)return null;
            var notice=restorationNotice;
            restorationNotice=null;
            if(notice.HasValue)Message="Refugio · prepara la operación.";
            return notice;
        }
        public bool WorldAttached {get;set;}
        public bool CanUseCampaign=>!loadError;
        public bool ReturnToRefuge()
        {
            if(hub)return true;
            if(s.Phase==TrialPhase.Defeated){if(!CommitDefeat())return false;hub=true;Overlay=true;return true;}
            if(!SaveSafe())return false;
            hub=true;Overlay=true;Message="Expedición suspendida. Reanudar conserva el mismo intento.";return true;
        }
        public bool SaveAlphaPreferences(float scale,bool reduced,float damage,float tempo)
        {
            if(!hub || loadError || !(scale==1 || scale==1.25f || scale==1.5f) ||
                !(damage==1 || damage==.75f || damage==.5f || damage==.25f) ||
                !(tempo==1 || tempo==.9f || tempo==.8f))return false;
            float a=Save.textScale,b=Save.damageHelp,c=Save.enemyTempo;bool f=Save.reduceFlashes;
            Save.textScale=scale;Save.reduceFlashes=reduced;Save.damageHelp=damage;Save.enemyTempo=tempo;
            if(Write())return true;
            Save.textScale=a;Save.reduceFlashes=f;Save.damageHelp=b;Save.enemyTempo=c;return false;
        }
        public bool SaveWorldPreferences(float scale,bool reduced)
        {
            if(!hub || loadError || scale<1 || scale>1.5f)return false;
            float old=Save.textScale;bool flashes=Save.reduceFlashes;
            Save.textScale=scale;Save.reduceFlashes=reduced;
            if(Write())return true;Save.textScale=old;Save.reduceFlashes=flashes;return false;
        }
        public bool SelectWorldShell(int choice)
        {
            if(!hub || loadError)return false;int previous=Save.profile.shell;
            if(!Save.profile.Select(choice))return false;
            if(Write())return true;Save.profile.shell=previous;return false;
        }
        public bool MarkWorldSeen(string id)
        {
            if((!hub && !H08Exploring) || loadError || Save.profile.worldVersion>1 || string.IsNullOrEmpty(id) || !id.StartsWith("world.",StringComparison.Ordinal) || id.Length>96)return false;
            var old=Save.profile.worldSeen;int version=Save.profile.worldVersion;
            var list=new System.Collections.Generic.List<string>(old??new string[0]);
            if(list.Contains(id))return true;if(list.Count>=128)return false;
            list.Add(id);Save.profile.worldSeen=list.ToArray();Save.profile.worldVersion=1;
            if(Write())return true;Save.profile.worldSeen=old;Save.profile.worldVersion=version;return false;
        }
        public bool UseStore(OperationSaveStore replacementStore)
        {if(!hub || replacementStore==null)return false;store=replacementStore;Save=store.Read(out _);loadError=false;restorationNotice=null;return true;}
        public void StartOperation(){TryStartOperation();}
        public bool TryStartOperation(bool beginExploration=false)=>BeginOperation(CampaignOperation.Foundry,beginExploration,default);
        public bool TryStartHeart()=>HeartAvailable && BeginOperation(CampaignOperation.Heart,false,default);
        public bool TryStartVivero()=>ViveroAvailable && BeginOperation(CampaignOperation.Vivero,false,default);
        public bool TryStartArchive()=>ArchiveAvailable && BeginOperation(CampaignOperation.Archive,false,default);
        public bool TryStartReservoir()=>TryStartReservoir(0);
        public bool TryStartReservoir(int plan)
        {
            if(!ReservoirAvailable)return false;
            var route=HasLivingContent?new LivingRoute{plan=plan,seed=UnityEngine.Random.Range(1,int.MaxValue)}:default;
            return route.Valid && BeginOperation(CampaignOperation.Reservoir,false,route);
        }
        bool BeginOperation(CampaignOperation operation,bool beginExploration,LivingRoute route)
        {
            if(loadError || !hub || beginExploration && !H08Enabled)return false;
            if(RequireReplacementConfirmation && Save.run!=null && !ReferenceEquals(Save.run,authorizedReplacement))
            {Message="Confirma el reemplazo del intento suspendido antes de iniciar otro.";return false;}
            var previousOperation=journey.Operation;
            var previousRoute=journey.RoutePlan;
            var previousState=State;
            var previousWater=Water;
            var previousArchive=ArchiveState;var previousGarden=Garden;
            var previousApproach=Approach;
            var previousPosition=s.Player.Position;
            starting=true;journey.Operation=operation;journey.RoutePlan=route;
            try
            {
                s.NewTrial();s.Player.ConfigureIntegrity(Save.profile.Maximum,Save.profile.Maximum);
                ConfigureShell();Apply();H08Exploring=beginExploration;
            }
            finally{starting=false;}
            if(!SaveSafe())
            {
                journey.Operation=previousOperation;journey.RoutePlan=previousRoute;
                State=previousState;Water=previousWater;ArchiveState=previousArchive;Garden=previousGarden;Approach=previousApproach;
                H08Exploring=false;hub=true;Overlay=true;
                s.Player.Teleport(previousPosition);
                if(WorldAttached)s.RoomRoot.gameObject.SetActive(false);
                Physics2D.SyncTransforms();
                return false;
            }
            Message=IsArchive?"Recuperar el Archivo · prepara el tramo inicial de Vivero.":IsReservoir?"Devolver el agua · prepara el tramo inicial de Vivero.":"Primera entrada: elige efecto adicional, ruta y cesión cuando continúes al encuentro.";return true;
        }
        void ConfigureShell()
        {
            s.Player.CustomDodgeCooldown=runShell==1?.85f:-1;
            s.Player.MovementScale=runShell==3?.9f:1f;
        }

        public bool TryReservoirAction(ReservoirAction action)
        {
            if(!IsReservoir || hub || loadError || (s.RoomIndex!=8 || s.Phase!=TrialPhase.Entry) &&
                (s.RoomIndex!=ReservoirBossRoom || s.Phase!=TrialPhase.Cleared) || s.Player.Dodging ||
                !Water.TryApply(action,s.Phase,State.OfferPending,out var next))return false;
            var previous=Water;Water=next;
            if(SaveSafe())return true;
            Water=previous;return false;
        }

        public bool CanCedeFoundrySpark => s && s.Channels!=null &&
            (s.Donation.Law==EffectKind.Chispa || Array.Exists(s.Channels,c=>c.Effect==EffectKind.Chispa && !c.Sealed));

        bool CanSelectLaw(EffectKind law)
        {
            if(s.RoomIndex!=8 || s.Phase!=TrialPhase.Entry || Approach==FoundryApproach.Unset)return true;
            return law==(Approach==FoundryApproach.Ceded?EffectKind.Chispa:EffectKind.Neutro);
        }

        public bool TryChooseFoundryApproach(FoundryApproach choice, out string error)
        {
            error="La decisión se confirma en el cruce de la entrada segura de Fundición.";
            if(!IsFoundry || !FoundryApproachEnabled || hub || loadError || !H08Exploring ||
                s.RoomIndex!=8 || s.Phase!=TrialPhase.Entry || choice==FoundryApproach.Unset ||
                !Enum.IsDefined(typeof(FoundryApproach),choice))return false;
            if(Approach!=FoundryApproach.Unset)
            {
                error="La decisión ya está guardada para este intento.";
                return Approach==choice;
            }
            if(s.Player.Dodging){error="Termina la esquiva y vuelve a pulsar E.";return false;}
            // A legacy safe entry can have a law but no H10 decision.
            var previousLaw=s.Donation.Law;
            int previousSource=s.Donation.SourceChannel;
            var law=choice==FoundryApproach.Ceded?EffectKind.Chispa:EffectKind.Neutro;
            var layout=s.Donation.Layout;
            bool revision=s.Donation.RevisionUsed;
            if(!s.Donation.TryConfirm(law,layout,s.Channels,false,out error))return false;
            Approach=choice;s.ResetPreview();
            if(SaveSafe())return true;
            Approach=FoundryApproach.Unset;
            s.Donation.Recover(s.Channels);
            s.Donation.Restore(previousLaw,layout,revision,s.Channels,previousSource);
            s.ResetPreview();error=Message;return false;
        }

        public bool SetExplorationCheckpoint(bool value)
        {
            if(!IsFoundry || !H08Enabled || hub || loadError || s.Phase!=TrialPhase.Entry || (s.RoomIndex!=0 && s.RoomIndex!=8))return false;
            if(!value && FoundryApproachEnabled && s.RoomIndex==8 && Approach==FoundryApproach.Unset)return false;
            bool previous=H08Exploring;H08Exploring=value;
            if(SaveSafe())return true;H08Exploring=previous;return false;
        }
        public void EnterFoundry()=>EnterSecondDistrict(); // Existing callers keep their entry point.
        internal void EnterSecondDistrict()
        {
            State.BeginNextDistrict();Overlay=true;Message=IsHeart?"Guardián resuelto. Bastidor, integridad, remaches y cesión conservados; revisión de distrito renovada.":IsVivero?"Campana vencida; Fundición no se restaura en esta operación. Build e integridad conservadas. Prepara el Vivero.":IsArchive
                ?"Archivo de Ecos · entra en la galería y lee la primera ficha."
                :IsReservoir
                ?"Embalse · entrada segura. Selecciona una toma y un paso desde la pasarela."
                :"Jardinero vencido. Efecto recuperado; build, integridad y remaches conservados. Decide de nuevo la cesión para Fundición.";
        }
        public void Resolved()
        {
            int local=IsHeart && s.RoomIndex==19 || IsReservoir && s.RoomIndex==ReservoirBossRoom?7:s.RoomIndex%8;
            bool archiveRoom=IsArchive && District==1;
            int archiveMask=archiveRoom && s.RoomIndex!=ArchiveProgress.BossRoom?journey.Archive.CompletedMask:0;
            if(archiveRoom && !ArchiveState.CanCommit(s.RoomIndex,archiveMask))return;
            if(!State.PayAndOffer(local))return;
            if(archiveRoom)ArchiveState=ArchiveState.Commit(s.RoomIndex,archiveMask);
            if(IsReservoir && RoutePlan.Active && s.RoomIndex>=8)
            {
                var route=RoutePlan;
                route.roomMask=s.RoomIndex==ReservoirBossRoom?0:journey.Living.CompletedMask;
                journey.RoutePlan=route;
            }
            if(local==7 && State.Has(SupportRelic.Stitch))s.Player.Integrity.Heal(10);
            Overlay=true;scroll=Vector2.zero;replacement=-1;
            Message="Encuentro resuelto: compara y elige una opción. No hay pago por enemigos individuales.";if(SaveSafe())EncounterCommitted?.Invoke(ActiveOperation,s.RoomIndex);
        }
        public bool Apply()
        {
            if(s==null || s.Channels==null)return false;
            float regen=runShell==2?State.Regen-2:State.Regen;
            float capacity=State.Capacity+(runShell==3?15:0);
            var channels=new ChannelState[2];
            for(int i=0;i<2;i++)channels[i]=new ChannelState((TriggerKind)State.Equipped[i*3].Value,(ShapeKind)State.Equipped[i*3+1].Value,(EffectKind)State.Equipped[i*3+2].Value,capacity,regen);
            return s.TryApplyLoadout(channels);
        }
        int NextLocal=>IsHeart && s.RoomIndex>=16?(s.Phase==TrialPhase.Entry?0:s.RoomIndex>=18?7:s.RoomIndex-15):s.Phase==TrialPhase.Entry?s.RoomIndex%8:s.Phase==TrialPhase.Workshop?4:Mathf.Min(7,s.RoomIndex%8+1);
        bool Locked(int channel)=>s.Donation.Active && s.Donation.SourceChannel==channel;
        public bool Continue()
        {
            if(IsHeart && s.RoomIndex>=16)
            {
                if(hub || State.OfferPending || !Apply())return false;
                if(NextLocal<7 && State.Route(NextLocal)<0 && !State.ChooseRoute(NextLocal,0))return false;
                if(!SaveSafe())return false;Overlay=false;if(s.Paused)s.TogglePause();s.Input.Flush();if(s.CanEdit)s.OpenPlan();return true;
            }
            if(IsVivero && s.RoomIndex==15 && s.Phase==TrialPhase.Cleared)
            {
                if(hub || State.OfferPending || !Apply() || !SaveSafe())return false;
                Overlay=false;if(s.Paused)s.TogglePause();s.Input.Flush();return true;
            }
            if(H08Exploring || ReservoirExploring)return false;
            if(IsReservoir && s.RoomIndex>=8)
            {
                if(hub || !Water.access || State.OfferPending || !Apply() || !SaveSafe())return false;
                Overlay=false;
                if(s.Paused)s.TogglePause();
                s.Input.Flush();
                if(s.CanEdit)s.OpenPlan();
                return true;
            }
            if(IsArchive && District==1)
            {
                if(hub || State.OfferPending || !Apply() || !SaveSafe())return false;
                Overlay=false;confirmWithdrawal=false;
                if(s.Paused)s.TogglePause();
                s.Input.Flush();
                if(s.CanEdit)s.OpenPlan();
                return true;
            }
            if(State.OfferPending || State.Route(NextLocal)<0 || !Apply())return false;
            if(!SaveSafe())return false;Overlay=false;if(s.Paused)s.TogglePause();s.Input.Flush();if(s.CanEdit)s.OpenPlan();return true;
        }
        void Update()
        {
            if(s && s.Player && !Overlay && s.InCombat && (s.RoomIndex==1 || (IsFoundry || IsVivero) && s.RoomIndex==9) && s.Input.InteractPressed && Vector2.Distance(s.Player.Position,RoomLayout.Relay)<1.2f)
            {if(IsVivero?s.RoomIndex>=8:s.RoomIndex==1)Save.profile.viveroClue=true;else Save.profile.foundryClue=true;Message="Pista descubierta. Investigación disponible en el refugio al guardar el siguiente punto seguro.";s.Notify(Message);}
            if(!IsFoundry || !s || !s.Player || Overlay || s.Paused || s.PanelOpen || s.RoomIndex!=15 || s.Phase!=TrialPhase.Cleared || State.OfferPending)return;
            s.Notify("Campana vencida · abre las tres válvulas de cobre con E: "+Array.FindAll(restoration,v=>v).Length+"/3. Busca los hexágonos al norte y al sur.");
            if(s.Input.InteractPressed)for(int i=0;i<3;i++)
                if(!restoration[i] && Vector2.Distance(s.Player.Position,ValvePoints[i])<1.15f && StagePhysics.Visible(s.Player.Position,ValvePoints[i],valveHits))
                {if(!OpenRestoration(i))break;s.Visuals.Ring("ABIERTA",s.RoomRoot,ValvePoints[i],.55f,.1f,StageVisuals.Cyan,5,8);if(!Array.Exists(restoration,v=>!v))Overlay=true;break;}
        }
        void LateUpdate()
        {
            if(!s || !s.Player)return;
            if(Overlay && s.PanelOpen)s.ClosePanel();
            if(s.Phase==TrialPhase.Finished){Overlay=true;hub=false;}
            if(s.Phase==TrialPhase.Defeated && !resultCommitted && !defeatWriteAttempted)
            {
                CommitDefeat();Overlay=true;
            }
        }
        bool CommitDefeat()
        {
            if(resultCommitted)return true;
            if(!defeatWriteAttempted){State.End();Save.run=null;H08Exploring=false;Approach=FoundryApproach.Unset;defeatWriteAttempted=true;}
            resultCommitted=Write();
            if(resultCommitted)Message="Derrota: se pierden los remaches del intento. Se conservan los hitos permanentes.";
            return resultCommitted;
        }
        public bool SaveSafe()
        {
            if(loadError || restoring || starting || hub || string.IsNullOrEmpty(runId))return false;
            var checkpoint=s.CaptureSafeCheckpoint();if(checkpoint==null)return false;
            float previousScale=Save.textScale;bool previousFlashes=Save.reduceFlashes;
            Save.textScale=ReadableUI.TextScale;Save.reduceFlashes=ReadableUI.ReduceFlashes;
            var previousRun=Save.run;
            Save.run=new RunSave{id=runId,shell=runShell,session=checkpoint,economy=State.Capture(),restoration=(bool[])restoration.Clone(),refundBefore=State.RefundBefore,refundAfter=State.RefundAfter,h08Exploration=H08Exploring,h08Version=H08Exploring?1:0,foundryApproach=Approach,operation=ActiveOperation,reservoir=Water,livingRoute=RoutePlan,archive=ArchiveState,vivero=Garden};
            bool priorQuietud=Save.profile.quietudDefeated,priorRescue=Save.profile.firstRescue;
            if(s.Phase==TrialPhase.Cleared && s.Objective!=null && s.Objective.Kind==EncounterKind.Rescue)Save.profile.firstRescue=true;
            if(IsHeart && s.RoomIndex==19 && s.Phase==TrialPhase.Cleared)Save.profile.quietudDefeated=true;
            if(Write()){if(IsHeart && s.RoomIndex==19 && s.Phase==TrialPhase.Cleared && !quietudCue){quietudCue=true;QuietudCommitted?.Invoke();}return true;}
            Save.profile.quietudDefeated=priorQuietud;Save.profile.firstRescue=priorRescue;
            Save.run=previousRun;Save.textScale=previousScale;Save.reduceFlashes=previousFlashes;
            return false;
        }
        bool Write()
        {
            if(loadError)return false;
            try{store.Write(Save);return true;}
            catch(Exception ex) when(ex is InvalidDataException || ex is IOException || ex is ArgumentException || ex is InvalidOperationException || ex is NotSupportedException || ex is UnauthorizedAccessException){Message="No se pudo guardar; conserva la sesión abierta. "+ex.Message;return false;}
        }
        public bool Resume()
        {
            var run=Save.run;
            if(run?.operation==CampaignOperation.Heart && !HeartAvailable){Message="El intento final requiere cuatro servicios y el módulo del Corazón.";return false;}
            if(run?.operation==CampaignOperation.Vivero && !HasViveroContent){Message="Se requiere el módulo H18 para reanudar Abrir el Vivero.";return false;}
            if(run?.operation==CampaignOperation.Archive && !HasArchiveContent)
            {Message="Abre la escena H13 para reanudar Recuperar el Archivo.";return false;}
            if(run?.livingRoute.Active==true && !HasLivingContent)
            {Message="Abre la escena H12 para reanudar La expedición viva.";return false;}
            if(run?.operation==CampaignOperation.Reservoir && !HasReservoirContent)
            {Message="Abre la escena H11 para reanudar Devolver el agua.";return false;}
            if(run!=null && run.h08Exploration && !H08Enabled){Message="Este intento requiere la escena H08 y su paquete de contenido para reanudar la exploración.";return false;}
            if(run!=null && run.h08Exploration && run.foundryApproach!=FoundryApproach.Unset && !FoundryApproachEnabled)
            {Message="Abre la escena H10 para reanudar el cruce guardado de Fundición.";return false;}
            if(loadError || run==null || !Save.Validate() || !CampaignInventory.TryRestore(run.economy,(run.livingRoute.Active || run.operation==CampaignOperation.Archive || run.operation==CampaignOperation.Vivero || run.operation==CampaignOperation.Heart) && Save.profile.reservoirRestored,out var economy))return false;
            restoring=true;
            try
            {
                journey.Operation=run.operation;journey.RoutePlan=run.livingRoute;Water=run.reservoir;ArchiveState=run.archive;Garden=run.vivero;confirmWithdrawal=false;
                State=economy;quietudCue=run.operation==CampaignOperation.Heart && run.session.room==19 && run.session.phase==(int)TrialPhase.Cleared;runId=run.id;runShell=run.shell;restoration=(bool[])run.restoration.Clone();
                State.RefundBefore=run.refundBefore;State.RefundAfter=run.refundAfter;
                if(!s.RestoreSafeCheckpoint(run.session))return false;
                ConfigureShell();
                resultCommitted=false;defeatWriteAttempted=false;
                Approach=run.foundryApproach;H08Exploring=run.h08Exploration;hub=false;Overlay=true;Message="Expedición restaurada en pausa segura. Ofertas, rutas, tienda y cesión conservadas.";return true;
            }
            finally{restoring=false;}
        }
        public bool OpenRestoration(int index)
        {
            if(!IsFoundry || s.RoomIndex!=15 || s.Phase!=TrialPhase.Cleared || State.OfferPending || index<0 || index>=3 || restoration[index])return false;
            restoration[index]=true;
            if(SaveSafe())return true;
            restoration[index]=false;return false;
        }
        public bool CompleteOperation()
        {
            if(!IsFoundry)return false;
            if(PrepareFoundryExploration && (hub || resultCommitted))return false;
            if(s.RoomIndex!=15 || s.Phase!=TrialPhase.Cleared || State.OfferPending || Array.Exists(restoration,v=>!v))return false;
            bool previousMilestone=Save.profile.foundryRestored;var previousRun=Save.run;
            Save.profile.foundryRestored=true;Save.run=null;
            if(!Write()){Save.profile.foundryRestored=previousMilestone;Save.run=previousRun;return false;}
            if(!previousMilestone)restorationNotice=CampaignOperation.Foundry;
            s.Donation.Recover(s.Channels);s.ResetPreview();State.End();Approach=FoundryApproach.Unset;resultCommitted=true;
            hub=true;Overlay=true;Message="Fundición restaurada. Custodia, Ritmo, Lanza y Brasa disponibles para próximos intentos.";if(!previousMilestone)RestorationCommitted?.Invoke(CampaignOperation.Foundry);return true;
        }
        public bool CompleteReservoir()
        {
            if(!IsReservoir || hub || resultCommitted || s.RoomIndex!=ReservoirBossRoom ||
                !Water.CanComplete(s.Phase,State.OfferPending) || Array.IndexOf(State.Capture().paid,7)<0)return false;
            bool previousMilestone=Save.profile.reservoirRestored;var previousRun=Save.run;
            Save.profile.reservoirRestored=true;Save.run=null;
            if(!Write()){Save.profile.reservoirRestored=previousMilestone;Save.run=previousRun;return false;}
            if(!previousMilestone)restorationNotice=CampaignOperation.Reservoir;
            s.Donation.Recover(s.Channels);s.ResetPreview();State.End();Water=default;
            resultCommitted=true;hub=true;Overlay=true;
            Message="Embalse restaurado. Agua en la canaleta. Acumuladora y Resina disponibles.";
            if(RoutePlan.Active)Message+=" Semilla y Retorno se ofrecen en próximas salidas del Embalse.";
            if(!previousMilestone)RestorationCommitted?.Invoke(CampaignOperation.Reservoir);
            return true;
        }

        bool GardenStation=>IsVivero && !hub && !Overlay && !s.Paused && !s.PanelOpen &&
            s.RoomIndex==15 && s.Phase==TrialPhase.Cleared && !State.OfferPending &&
            Array.IndexOf(State.Capture().paid,7)>=0;
        public bool ReleaseViveroDepot()
        {
            if(!GardenStation || Garden.depotReleased || !journey.Vivero.AtDepot(s))return false;
            var old=Garden;Garden=new ViveroProgress{depotReleased=true};
            if(SaveSafe()){DepotCommitted?.Invoke();Message="Depósito liberado. Confirma el regreso en la salida; el distrito todavía no está restaurado.";return true;}
            Garden=old;s.Notify(Message);return false;
        }
        public bool CompleteVivero()
        {
            if(!GardenStation || resultCommitted || !Garden.depotReleased || !journey.Vivero.AtExit(s))return false;
            bool previous=Save.profile.viveroRestored;var pending=Save.run;
            Save.profile.viveroRestored=true;Save.run=null;
            if(!Write()){Save.profile.viveroRestored=previous;Save.run=pending;s.Notify(Message);return false;}
            s.Donation.Recover(s.Channels);s.ResetPreview();State.End();Garden=default;
            hub=true;Overlay=true;resultCommitted=true;
            if(!previous)restorationNotice=CampaignOperation.Vivero;
            Message="Vivero restaurado. Jardín, Cercanía, Satélites e Impulso disponibles para próximas ofertas.";
            if(!previous)RestorationCommitted?.Invoke(CampaignOperation.Vivero);
            return true;
        }

        public bool ChooseEnding(EndingChoice choice)
        {
            if(loadError || choice==EndingChoice.None || !Enum.IsDefined(typeof(EndingChoice),choice) || !Save.profile.HeartReady || !Save.profile.quietudDefeated)return false;
            if(hub && Save.run?.operation==CampaignOperation.Heart && Save.run.session.room==19 && Save.run.session.phase==(int)TrialPhase.Cleared && Save.run.economy.offerPending){Message="Reanuda el intento y resuelve la recompensa de Quietud antes de confirmar el epílogo.";return false;}
            bool victory=!hub && IsHeart && s.RoomIndex==19 && s.Phase==TrialPhase.Cleared && !State.OfferPending && !Overlay && !s.Paused && !s.PanelOpen && journey.Heart.AtExit(s);
            if(!hub && !victory)return false;
            var previous=Save.profile.ending;var pending=Save.run;
            bool hubVictory=hub && pending?.operation==CampaignOperation.Heart && pending.session.room==19 && pending.session.phase==(int)TrialPhase.Cleared && !pending.economy.offerPending;
            if(previous==choice && hub && !hubVictory)return true;
            Save.profile.ending=choice;if(victory || hubVictory)Save.run=null;
            if(!Write()){Save.profile.ending=previous;Save.run=pending;s.Notify(Message);return false;}
            if(hubVictory)State.End();
            if(victory){s.Donation.Recover(s.Channels);s.ResetPreview();State.End();hub=true;Overlay=true;resultCommitted=true;}
            Message="Quietud interrumpida · "+(choice==EndingChoice.Circulation?"circulación":"conservación")+" confirmada. Todas las piezas permanecen disponibles.";
            EndingCommitted?.Invoke(choice);return true;
        }

        public bool ArchiveRecordStationsAvailable=>IsArchive && !hub && !Overlay && !s.Paused && !s.PanelOpen &&
            s.RoomIndex==ArchiveProgress.BossRoom && s.Phase==TrialPhase.Cleared && !State.OfferPending &&
            ArchiveState.fragments==ArchiveProgress.AllFragments;

        bool AtArchiveStation(bool returning)=>ArchiveRecordStationsAvailable &&
            journey.Archive.AtRecordStation(s,returning);

        public bool OpenArchiveRecord()
        {
            if(!AtArchiveStation(false) || ArchiveState.recordOpened)return false;
            var previous=ArchiveState;
            var next=previous;next.recordOpened=true;ArchiveState=next;
            if(SaveSafe()){Message="Registro abierto. Usa el marcador de salida para confirmar el servicio.";return true;}
            ArchiveState=previous;return false;
        }

        public bool CompleteArchive()
        {
            if(resultCommitted || !ArchiveState.recordOpened || !AtArchiveStation(true))return false;
            bool previous=Save.profile.archiveRestored;
            var pending=Save.run;
            Save.profile.archiveRestored=true;Save.run=null;
            if(!Write()){Save.profile.archiveRestored=previous;Save.run=pending;return false;}
            if(!previous)restorationNotice=CampaignOperation.Archive;
            s.Donation.Recover(s.Channels);s.ResetPreview();State.End();
            ArchiveState=default;hub=true;Overlay=true;resultCommitted=true;
            Message="Archivo recuperado. El registro y el proyector están disponibles en el refugio.";
            if(!previous)RestorationCommitted?.Invoke(CampaignOperation.Archive);
            return true;
        }

        public bool WithdrawArchive()
        {
            if(!IsArchive || hub || resultCommitted || !Overlay ||
                s.Phase!=TrialPhase.Entry && s.Phase!=TrialPhase.Cleared && s.Phase!=TrialPhase.Workshop)return false;
            var pending=Save.run;
            Save.run=null;
            if(!Write()){Save.run=pending;return false;}
            s.Donation.Recover(s.Channels);s.ResetPreview();State.End();
            ArchiveState=default;hub=true;Overlay=true;resultCommitted=true;confirmWithdrawal=false;
            Message="Expedición retirada. Se conservan los servicios ya restaurados.";
            return true;
        }

        BuildPiece[] ArchiveWingOffer()
        {
            if(ArchiveState.wing==ArchiveWing.Reading)
                return new[]{new BuildPiece(PieceRole.Shape,(int)ShapeKind.Halo),new BuildPiece(PieceRole.Trigger,(int)TriggerKind.Paso),new BuildPiece(PieceRole.Effect,(int)EffectKind.Escarcha)};
            return new[]{new BuildPiece(PieceRole.Shape,(int)ShapeKind.Lanza),new BuildPiece(PieceRole.Trigger,(int)TriggerKind.Ritmo),new BuildPiece(PieceRole.Effect,(int)EffectKind.Brasa)};
        }

        bool ArchiveWingReward=>IsArchive && s.RoomIndex==13 && State.OfferPending && !State.RelicOffer && State.OfferRoom==5;
        bool ArchiveFormReward=>IsArchive && (s.RoomIndex==12 || s.RoomIndex==14) && Save.profile.reservoirRestored &&
            State.OfferPending && !State.RelicOffer && State.OfferRoom==s.RoomIndex-8;

        public BuildPiece[] CurrentPieceOffer()
        {
            if(ArchiveWingReward)return ArchiveWingOffer();
            var options=State.PieceOffer();
            if(ArchiveFormReward)
                options[0]=new BuildPiece(PieceRole.Shape,(int)(s.RoomIndex==12?ShapeKind.Semilla:ShapeKind.Retorno));
            if(LivingShapeOffer)
                options[0]=new BuildPiece(PieceRole.Shape,(int)(State.OfferRoom%2==0?ShapeKind.Semilla:ShapeKind.Retorno));
            if(!State.EntryOffer || !Save.profile.reservoirRestored)return options;
            return new[]{options[0],options[1],new BuildPiece(PieceRole.Effect,(int)EffectKind.Resina)};
        }
        bool LivingShapeOffer=>IsReservoir && RoutePlan.Active && s.RoomIndex>=8 && s.RoomIndex<ReservoirBossRoom &&
            Save.profile.reservoirRestored && State.OfferPending && !State.RelicOffer && !State.EntryOffer;
        public bool TakeCurrentPiece(int index,int replace=-1)
        {
            bool living=(LivingShapeOffer || ArchiveFormReward) && index==0;
            bool wing=ArchiveWingReward && index>=0 && index<3;
            bool resin=State.EntryOffer && Save.profile.reservoirRestored && index==2;
            if(!living && !resin && !wing)return State.TakePiece(index,replace);
            BuildPiece granted=CurrentPieceOffer()[index];
            // Reuse the normal entry-offer transaction and its slot/replacement validation.
            int destination=State.Reserve.Count<6?State.Reserve.Count:replace;
            if(!State.TakePiece(wing?index:0,replace))return false;
            State.Reserve[destination]=granted;
            return true;
        }

        void Result(bool ok){Message=ok?"Decisión aplicada.":"Sin cambios: revisa saldo, destino, casilla cedida o exclusión de reliquias.";if(ok){Apply();SaveSafe();}}
        void OnApplicationQuit(){SaveSafe();}
        void OnGUI()
        {
            if(!s || !s.Player || (WorldAttached && hub) || H08Exploring || ReservoirExploring)return;
            int depth=GUI.depth;GUI.depth=-2000;
            using(var ui=new ReadableUI())
            {
                if(!Overlay)
                {
                    GUI.Label(new Rect(12,104,ui.Width-24,48),$"{(IsHeart && District==2?"CORAZÓN":IsVivero?(District==0?"FUNDICIÓN":"VIVERO"):District==0?"VIVERO":IsArchive?"ARCHIVO":IsReservoir?"EMBALSE":"FUNDICIÓN")} · remaches {State.Money} · {s.Donation.Law}/{s.Donation.Layout} · revisión {(s.Donation.RevisionUsed?"gastada":"disponible")}");
                    if(!s.InCombat && GUI.Button(new Rect(ui.Width-270,112,258,48),"Decisiones / guardar"))Overlay=true;
                    if(IsReservoir && s.RoomIndex==ReservoirBossRoom && s.InCombat)
                        foreach(var enemy in s.Enemies)
                            if(enemy.Alive && enemy.kind==EnemyKind.BombaMadre)
                                GUI.Label(new Rect(12,154,ui.Width-24,48),$"Bomba madre · {enemy.Health:0}/4000");
                    foreach(var enemy in s.Enemies)if(enemy.Alive && (enemy.kind==EnemyKind.Jardinero || enemy.kind==EnemyKind.Campana || enemy.kind==EnemyKind.Quietud))GUI.Label(new Rect(12,112,ui.Width-24,48),$"{enemy.kind} · {enemy.Health:0}/{(enemy.kind==EnemyKind.Quietud?6000:3500)} · busca la recuperación");
                }
                else
                {
                    ReadableUI.Backdrop(new Rect(8,8,ui.Width-16,ui.Height-16));
                    GUILayout.BeginArea(new Rect(20,16,ui.Width-40,ui.Height-32));scroll=GUILayout.BeginScrollView(scroll);
                    ReadableUI.Title(hub?"REFUGIO · NO SPARK IS YOURS":IsHeart?"INTERRUMPIR QUIETUD · pausa segura":IsVivero?"ABRIR EL VIVERO · pausa segura":IsArchive?"RECUPERAR EL ARCHIVO · pausa segura":IsReservoir?"DEVOLVER EL AGUA · pausa segura":"ENCENDER LA FUNDICIÓN · pausa segura");
                    GUILayout.Label(Message);
                    if(hub)DrawHub();
                    else if(s.Phase==TrialPhase.Defeated)
                    {GUILayout.Label(s.Player.DamageHistory);if(ReadableUI.Button("Volver al refugio")){if(ReturnToRefuge())Message="El perfil permanente se conserva.";}}
                    else
                    {
                        bool reservoirArena=IsReservoir && s.RoomIndex>=8;
                        bool standard=reservoirArena && s.RoomIndex<ReservoirBossRoom;
                        GUILayout.Label(IsHeart && s.RoomIndex>=16?$"Corazón · sala {s.RoomIndex-15}/4 · {State.Money} remaches":reservoirArena?$"Embalse suspendido · {State.Money} remaches":$"{(IsVivero?(District==0?"Fundición de barro":"Vivero de cobre"):District==0?"Vivero de cobre":IsArchive?"Archivo de Ecos":"Fundición de barro")} · principal {Mathf.Min(7,s.RoomIndex%8+1)}/7 + guardián · {State.Money} remaches");
                        if(State.OfferPending)DrawReward();
                        DrawBuild();if(s.Phase==TrialPhase.Workshop)DrawShop();
                        if(IsArchive && District==1)
                        {
                            GUILayout.Label("Ruta "+ArchiveProgress.WingName(ArchiveState.wing)+" · fragmentos "+
                                ((ArchiveState.fragments&1)+((ArchiveState.fragments>>1)&1)+((ArchiveState.fragments>>2)&1))+"/3");
                            GUILayout.Label(s.RoomIndex==ArchiveProgress.BossRoom
                                ?"Resuelve la oferta, abre el registro y confirma el regreso en la salida."
                                :s.Phase==TrialPhase.Workshop?"Ajusta el bastidor. La ruta elegida permanece.":"Sigue el objetivo y avanza en el rombo de salida.");
                        }
                        else if(standard)GUILayout.Label(s.RoomName+" · "+LivingRoute.Label(RoutePlan.plan)+" · semilla "+RoutePlan.seed+"\nResuelve la oferta y vuelve al rombo de salida con E.");
                        else if(reservoirArena)GUILayout.Label(s.Phase==TrialPhase.Cleared
                            ?"Resuelve la oferta. Después, camina hasta un canal de servicio y confirma el regreso."
                            :"Llegaste a la Bomba madre. Prepara el bastidor y entra al combate.");
                        else if(IsVivero && s.RoomIndex==15 && s.Phase==TrialPhase.Cleared)GUILayout.Label("Resuelve la oferta, libera el depósito con E y confirma con E en la salida. Liberarlo no restaura por sí solo el servicio.");
                        else if(IsHeart && (s.RoomIndex>=16 || s.RoomIndex==15 && s.Phase==TrialPhase.Cleared))GUILayout.Label(s.RoomIndex>=16?"Corazón · itinerario fijo. Tras Quietud, confirma el epílogo junto a la salida.":"Vence al guardián y continúa con la misma build. No hay restauración de servicio en esta salida.");
                        else if(s.RoomIndex==15 && s.Phase==TrialPhase.Cleared)DrawRestoration();
                        else DrawRoutes(ui.Width-60);
                        if(!IsFoundry || s.RoomIndex!=15 || s.Phase!=TrialPhase.Cleared)
                            if(ReadableUI.Button(reservoirArena && s.Phase==TrialPhase.Cleared?"Volver a las pasarelas":"Confirmar decisiones y continuar"))if(!Continue())Message="Resuelve la oferta y elige una ruta antes de continuar.";
                        if(ReadableUI.Button("Guardar en este punto seguro"))Message=SaveSafe()?"Punto seguro guardado. Puedes cerrar y reanudar desde el refugio.":"Guardado no disponible aquí.";
                        if(ReadableUI.Button("Guardar y volver al refugio"))ReturnToRefuge();
                        if(IsArchive)
                        {
                            if(!confirmWithdrawal && ReadableUI.Button("Retirarse y cerrar el intento"))confirmWithdrawal=true;
                            else if(confirmWithdrawal)
                            {
                                GUILayout.Label("Se descartan el equipo temporal y los remaches de esta salida.");
                                if(ReadableUI.Button("Confirmar retirada"))WithdrawArchive();
                                if(ReadableUI.Button("Conservar el intento"))confirmWithdrawal=false;
                            }
                        }
                    }
                    GUILayout.EndScrollView();GUILayout.EndArea();
                }
            }
            GUI.depth=depth;
        }
        void DrawHub()
        {
            if(ReadableUI.Button(showHelp?"Cerrar ayuda":"Ayuda: efectos, máquinas y decisiones"))showHelp=!showHelp;
            if(showHelp){PlayerLanguage.Glossary(ref helpDetails);return;}
            if(Save.profile.viveroClue && ReadableUI.Button("Investigar la pista del Vivero · sesión independiente"))ResearchJourney.Launch(s,this,0);
            if(Save.profile.foundryClue && ReadableUI.Button("Investigar la pista de Fundición · sesión independiente"))ResearchJourney.Launch(s,this,1);
            GUILayout.Label("Investigaciones: "+(Save.profile.viveroResearch?"emblema de circuito conseguido":"circuito pendiente")+" / "+(Save.profile.foundryResearch?"emblema de horno conseguido":"horno pendiente"));
            GUILayout.Label("Operación disponible: ENCENDER LA FUNDICIÓN\nVivero → Jardinero → Fundición → Campana → tres válvulas → refugio. La integridad y la build se conservan entre distritos. El taller aparece después del cuarto encuentro de cada distrito.");
            GUILayout.Label($"Hitos permanentes: primer rescate {(Save.profile.firstRescue?"SÍ":"pendiente")} · Fundición restaurada {(Save.profile.foundryRestored?"SÍ":"pendiente")}");
            string[] shells={"Remendadora · 100 integridad / 8 carga/s","Corredora · 80 integridad / esquiva cada 0,85s","Custodia · 120 integridad / 6 carga/s","Acumuladora · 90 integridad / 65 carga / 135 px/s"};
            for(int i=0;i<shells.Length;i++)
            {
                GUI.enabled=Save.profile.CanUse(i) && !loadError;
                if(ReadableUI.Button((Save.profile.shell==i?"[SELECCIONADA] ":"")+shells[i])){Save.profile.Select(i);Write();}
            }
            GUI.enabled=!loadError;
            if(Save.run!=null)
            {
                GUILayout.Label($"Intento suspendido: {(Save.run.session.room<8?"Vivero":Save.run.operation==CampaignOperation.Archive?"Archivo":Save.run.operation==CampaignOperation.Reservoir?"Embalse":"Fundición")} · encuentro {Save.run.session.room%8+1} · {Save.run.session.integrity:0} integridad · {Save.run.economy.money} remaches. Iniciar otra operación sustituye este intento; los hitos permanecen.");
                if(ReadableUI.Button("REANUDAR expedición suspendida"))if(!Resume())Message="No se pudo restaurar el punto seguro; se conserva el archivo.";
            }
            if(ReadableUI.Button("INICIAR Encender la Fundición (sustituye el intento suspendido)"))StartOperation();
            if(ReservoirAvailable && !HasLivingContent && ReadableUI.Button("INICIAR Devolver el agua (sustituye el intento suspendido)"))
                TryStartReservoir();
            if(ReservoirAvailable && HasLivingContent)
                for(int i=0;i<3;i++)
                    if(ReadableUI.Button("Devolver el agua · "+LivingRoute.Label(i)))TryStartReservoir(i);
            if(ArchiveAvailable && ReadableUI.Button("Recuperar el Archivo · iniciar expedición"))TryStartArchive();
            GUI.enabled=true;
            GUILayout.Label("Abrir el Vivero e Interrumpir Quietud están en Expediciones cuando se cumplen sus requisitos. Acumuladora requiere restaurar el Embalse.\nInvestigaciones piloto disponibles al descubrir sus pistas junto al relé. Propuestas revisables; solo conceden emblemas cosméticos únicos.");
            DrawOptions();
        }
        void DrawOptions()
        {
            if(ReadableUI.Button("Texto normal / grande / máximo")){ReadableUI.TextScale=ReadableUI.TextScale>=1.5f?1:ReadableUI.TextScale+.25f;Save.textScale=ReadableUI.TextScale;Write();}
            if(ReadableUI.Button($"Ayuda daño recibido: {Save.damageHelp*100:0}% · cambiar")){Save.damageHelp=Save.damageHelp==1?.75f:Save.damageHelp==.75f?.5f:Save.damageHelp==.5f?.25f:1;Write();}
            if(ReadableUI.Button($"Velocidad de ataques nuevos: {Save.enemyTempo*100:0}% · cambiar")){Save.enemyTempo=Save.enemyTempo==1?.9f:Save.enemyTempo==.9f?.8f:1;Write();}
            if(ReadableUI.Button(ReadableUI.ReduceFlashes?"Destellos reducidos · cambiar":"Destellos normales · cambiar")){ReadableUI.ReduceFlashes=!ReadableUI.ReduceFlashes;Save.reduceFlashes=ReadableUI.ReduceFlashes;Write();}
            GUILayout.Label("Controles: WASD mover · ratón apuntar · clic izquierdo aguja · espacio esquivar · clic derecho canal A · Q canal B · E interactuar/salir · F confirmar cesión · Tab bastidor · Esc pausa. Las decisiones detienen el tiempo; se hacen con botones, sin arrastrar. No hay sacudida de cámara. Reasignación completa y navegación con mando pendientes.");
        }
        static string DescribePiece(BuildPiece piece) =>
            piece.Role==PieceRole.Effect && piece.Value==(int)EffectKind.Resina
                ?"Resina: ralentiza un 30 %. Cedida, activa válvulas que cubren el suelo. Suplemento 3."
                :BetaState.Describe(piece);
        void DrawReward()
        {
            ReadableUI.Title(State.EntryOffer?"EFECTO ADICIONAL INICIAL":State.RelicOffer?"ELIGE UNA RELIQUIA":"ELIGE UNA PIEZA");
            if(State.RelicOffer){var choices=State.RelicChoices();for(int i=0;i<choices.Length;i++)if(ReadableUI.Button("Obtener → ranura "+(targetRelic+1)+" · "+BetaState.RelicText(choices[i])))Result(State.TakeRelic(i,targetRelic));}
            else{var choices=CurrentPieceOffer();for(int i=0;i<choices.Length;i++)if(ReadableUI.Button("Obtener → reserva · "+DescribePiece(choices[i])))Result(TakeCurrentPiece(i,replacement));}
            if(ReadableUI.Button(State.EntryOffer?"Omitir efecto adicional (sin remaches)":"Rechazar la oferta completa · +8 remaches"))Result(State.ResolveOffer(false));
            if(!State.EntryOffer && ReadableUI.Button("Reciclar una opción de la oferta · +"+(State.RelicOffer?10:6)))Result(State.ResolveOffer(true));
        }
        void DrawBuild()
        {
            ReadableUI.Title("BASTIDOR · reserva "+State.Reserve.Count+"/6");
            if(IsFoundry && FoundryApproachEnabled && District==0)
                GUILayout.Label("En Fundición podrás conservar tu efecto o ceder Chispa. Deja una Chispa equipada para tener las dos opciones.");
            for(int c=0;c<2;c++)
            {
                GUILayout.Label($"Canal {(c==0?"A":"B")} · {State.Equipped[c*3].Name} + {State.Equipped[c*3+1].Name} + {State.Equipped[c*3+2].Name}"+(Locked(c)?" · EFECTO CEDIDO PROTEGIDO":""));
                for(int role=0;role<3;role++)
                {int index=c*3+role;GUI.enabled=State.Equipped[index].Real && !(role==2 && Locked(c));if(ReadableUI.Button("Reciclar "+State.Equipped[index].Name+" · +6"))Result(State.RecycleEquipped(index,Locked(c)));GUI.enabled=true;}
            }
            for(int i=0;i<State.Reserve.Count;i++)
            {
                var p=State.Reserve[i];GUILayout.Label("RESERVA "+(i+1)+" · "+DescribePiece(p));
                for(int c=0;c<2;c++)
                {
                    GUI.enabled=!(p.Role==PieceRole.Effect && Locked(c));
                    if(ReadableUI.Button($"Equipar {(c==0?"A":"B")}: {State.Equipped[c*3+(int)p.Role].Name} → {p.Name}")){Result(State.Equip(i,c,Locked(c)));GUI.enabled=true;return;}
                    GUI.enabled=true;
                }
                if(ReadableUI.Button("Reciclar reserva · +6")){Result(State.RecycleReserve(i));replacement=-1;return;}
                if(ReadableUI.Button((replacement==i?"[DESTINO] ":"")+"Reemplazar esta reserva si está llena (recicla anterior +6)"))replacement=i;
            }
            for(int i=0;i<3;i++)
            {
                GUILayout.Label("RELIQUIA "+(i+1)+": "+(State.Relics[i].HasValue?BetaState.RelicText(State.Relics[i].Value):"vacía"));
                if(ReadableUI.Button(targetRelic==i?"[DESTINO seleccionado]":"Elegir esta ranura como destino"))targetRelic=i;
                GUI.enabled=State.Relics[i].HasValue;if(ReadableUI.Button("Reciclar reliquia · +10"))Result(State.RecycleRelic(i));GUI.enabled=true;
            }
        }
        void DrawShop()
        {
            ReadableUI.Title("TALLER · saldo "+State.Money);
            for(int i=0;i<4;i++)
            {
                GUI.enabled=!State.Sold[i] && State.Money>=30;
                if(ReadableUI.Button("Comprar · 30 · "+BetaState.Describe(State.ShopPiece(i)))){State.BeginPurchase();bool ok=State.BuyPiece(i,replacement);State.EndPurchase(ok);Result(ok);}
            }
            GUI.enabled=!State.Sold[4] && State.Money>=55;
            if(ReadableUI.Button("Comprar · 55 · "+BetaState.RelicText(State.ShopRelic))){State.BeginPurchase();bool ok=State.BuyRelic(targetRelic);State.EndPurchase(ok);Result(ok);}
            GUI.enabled=!State.HealUsed && s.Player.Integrity.Value<s.Player.Integrity.Maximum && State.Money>=25;
            if(ReadableUI.Button("Curar 30 integridad · 25 · una vez por distrito")){bool ok=State.BuyHeal();if(ok)s.Player.Integrity.Heal(30);Result(ok);}
            GUI.enabled=State.Money>=15;if(ReadableUI.Button("Renovar cuatro piezas y reliquia · 15 (no repone cura)"))Result(State.Renew());GUI.enabled=true;
            if(State.Has(SupportRelic.TrialChamber) && ReadableUI.Button("Cámara de ensayo · devolver última compra intacta")){if(State.TryRefund(out var previous)){State=previous;Result(true);}else Message="La compra ya fue modificada o no hay una compra retornable. No se devuelven cura ni renovación.";}
            GUILayout.Label("Al continuar se abre el bastidor para conservar, recuperar o ceder Chispa / cambiar trazado. La revisión solo se consume al confirmar un cambio.");
        }
        void DrawRoutes(float width)
        {
            int local=NextLocal,global=District*8+local;
            if(s.RoomIndex%8==7 && s.Phase==TrialPhase.Cleared){GUILayout.Label("Guardián resuelto. Confirma la oferta y pulsa E en la salida para entrar en el siguiente distrito conservando la build.");return;}
            ReadableUI.Title("RUTA · elegir cierra la alternativa");
            for(int r=0;r<(local==7?1:2);r++)
            {
                DrawPreview(global,r,width);
                GUI.enabled=State.Route(local)<0;
                if(ReadableUI.Button(State.Route(local)==r?"[RUTA CONFIRMADA]":"Elegir esta ruta y cerrar la otra")){Result(State.ChooseRoute(local,r));}
                GUI.enabled=true;
            }
            if(local<7)
            {
                GUILayout.Label("POSICIÓN SIGUIENTE TRAS CONVERGER");
                for(int r=0;r<(local+1==7?1:2);r++)DrawPreview(global+1,r,width);
            }
        }
        void DrawPreview(int index,int route,float width)
        {
            var room=journey.Preview(index,route);var objective=journey.PreviewObjective(index,route);
            GUILayout.Label($"{room.DisplayName} · {objective.kind}\nAmenazas: "+string.Join(", ",Array.ConvertAll(room.EnemyKinds,k=>k.ToString()))+$"\nPremio: {(index%8==2 || index%8==7?"reliquias":"piezas")} · trazado {s.PreviewLayout} · ley {s.PreviewLaw}");
            Rect box=GUILayoutUtility.GetRect(Mathf.Min(600,width),180);ReadableUI.Backdrop(box);Color old=GUI.color;
            Func<Vector2,Vector2> p=v=>new Vector2(box.x+(v.x+10)/20*box.width,box.y+(3.8f-v.y)/7.6f*box.height);
            GUI.color=new Color(.45f,.5f,.5f);foreach(var c in room.Cover){Vector2 a=p(new Vector2(c.xMin,c.yMax));GUI.DrawTexture(new Rect(a.x,a.y,c.width/20*box.width,c.height/7.6f*box.height),Texture2D.whiteTexture);}
            var nodes=room.Conductors(s.PreviewLayout);
            for(int i=0;i<4;i+=2)
            {
                Vector2 a=p(nodes[i]),b=p(nodes[i+1]);Matrix4x4 m=GUI.matrix;GUI.color=objective.localPair==i/2?StageVisuals.Amber:StageVisuals.Cyan;
                GUIUtility.RotateAroundPivot(Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg,a);GUI.DrawTexture(new Rect(a.x,a.y,Vector2.Distance(a,b),3),Texture2D.whiteTexture);GUI.matrix=m;
            }
            GUI.color=StageVisuals.Amber;foreach(var v in objective.interactions){var at=p(v);GUI.DrawTexture(new Rect(at.x-5,at.y-5,10,10),Texture2D.whiteTexture);}
            GUI.color=old;
        }
        void DrawRestoration()
        {
            ReadableUI.Title("CAMPANA VENCIDA · RESTAURACIÓN");
            GUILayout.Label("Las tres válvulas seguras abren la restauración. No se concede el hito antes de confirmar las tres. El distrito permanece sin amenazas.");
            for(int i=0;i<3;i++)GUILayout.Label("Válvula segura "+(i+1)+(restoration[i]?" · ABIERTA":" · pendiente: E junto al hexágono de cobre"));
            if(ReadableUI.Button("Volver al recinto seguro y abrir válvulas"))if(!Continue())Message="Resuelve primero la recompensa del guardián.";
            if(ReadableUI.Button("Confirmar restauración y regresar al refugio"))if(!CompleteOperation())Message="Resuelve la oferta y abre las tres válvulas antes de restaurar.";
        }
    }
}
