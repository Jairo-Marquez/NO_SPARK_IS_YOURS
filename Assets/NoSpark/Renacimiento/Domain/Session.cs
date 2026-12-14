using System;
using System.Collections.Generic;
namespace NoSpark.Renacimiento
{
    [Serializable] public sealed class EquipmentData {public int Needle=1;public int Pulse;}
    [Serializable] public sealed class TemporaryData
    {
        public string Space=StableIds.Bank;
        public float Integrity=100;
        public bool EncounterCleared,TwinNeedle,BounceNeedle,PiercingNeedle,CursedEmber;
        [System.Runtime.Serialization.OptionalField] public bool SplinterSpool;
        public bool TwinNeedleUsed,LoomDecisionMade;
        [System.Runtime.Serialization.OptionalField] public int ExpeditionNumber;
        [System.Runtime.Serialization.OptionalField] public ExpeditionPowerOffer[] PowerOffers;
        [System.Runtime.Serialization.OptionalField] public StoryRelics Relics;
        [System.Runtime.Serialization.OptionalField] public bool EchoNeedle;
        [System.Runtime.Serialization.OptionalField] public bool Mampara,Lastre;
        [System.Runtime.Serialization.OptionalField] public bool ReaderBounce;

        internal TemporaryData Copy()
        {
            var copy = (TemporaryData)MemberwiseClone();
            copy.Relics=Relics?.Copy();
            if (PowerOffers != null) copy.PowerOffers = Array.ConvertAll(PowerOffers, offer => offer?.Copy());
            return copy;
        }
    }
    [Serializable] public sealed partial class SaveData
    {
        public int Schema=2;public string Content=StableIds.Content;public long Revision;
        public string[] Restorations=Array.Empty<string>(),UnlockedRoutes=Array.Empty<string>(),DiscoveredSpaces=new[]{StableIds.Bank},ClearedSpaces=Array.Empty<string>();
        [System.Runtime.Serialization.OptionalField] public bool GalleryVisitConfirmed;
        public EquipmentData Equipment=new EquipmentData();public TemporaryData Temporary=new TemporaryData();public string Checkpoint=StableIds.Encounter;public int ExpeditionCount;
        public bool Restored=>WorldGraph.Has(Restorations,StableIds.Lighting);
        public bool AirRestored=>WorldGraph.Has(Restorations,WorldGraph.Air);
        public SaveData Copy()=>new SaveData{Schema=Schema,Content=Content,Revision=Revision,ArchiveSpool=ArchiveSpool,FirstDeliveryStarted=FirstDeliveryStarted,FirstDeliveryClosed=FirstDeliveryClosed,ExpeditionCount=ExpeditionCount,SecondOvensCleared=SecondOvensCleared,VentilationReward=VentilationReward,Restorations=(string[])Restorations.Clone(),UnlockedRoutes=(string[])UnlockedRoutes.Clone(),DiscoveredSpaces=(string[])DiscoveredSpaces.Clone(),ClearedSpaces=(string[])ClearedSpaces.Clone(),Equipment=new EquipmentData{Needle=Equipment.Needle,Pulse=Equipment.Pulse},Temporary=Temporary.Copy(),Checkpoint=Checkpoint,GalleryVisitConfirmed=GalleryVisitConfirmed};
        public bool Valid()=>
            (!GalleryVisitConfirmed || ExpeditionContent && DiscoveredSpaces != null && WorldGraph.Has(DiscoveredSpaces,StableIds.Beyond)) &&
            ValidForContent();
    }
    public interface ISnapshotRepository:IDisposable {SaveData Load();SaveData Commit(SaveData candidate,long expectedRevision);bool Recovered {get;}}
    public sealed partial class GameSession:IDisposable
    {
        readonly ISnapshotRepository repository;readonly IWorldPhysics physics;readonly HashSet<string> rhythmArrivals=new HashSet<string>();bool disposed;long sequence;bool completedReported,servicePrimed;float preparation;
        public string Id {get;}=Guid.NewGuid().ToString("N");public int Generation {get;private set;}public long Tick {get;private set;}
        public SaveData State {get;private set;}public CombatWorld Combat {get;private set;}public bool Paused {get;private set;}
        public string Error {get;private set;}="";public bool Safe=>State.Temporary.Space==StableIds.Bank;public bool Calm=>!WorldGraph.Find(State.Temporary.Space).Encounter||EnvironmentalWork;public bool Defeated=>Combat.Defeated;
        public bool ServicePrimed=>servicePrimed;
        public OrientationSnapshot Orientation=>NarrativeOrientation.Build(this);
        public event Action<Fact> Changed;
        // Review selection is immutable for this session and never serialized into campaign data.
        public bool TacticalEntrance {get;}public bool Despertar {get;}public bool SinergiaVentilation {get;}
        readonly bool surfaceRicochet, sectorDiscovery, renacerCombat, alternateCampanaFlank, repertory, dockBoss;
        public bool ViveroEdition { get; }
        public bool RenacerExpansion {get;}
        public bool BrassArchiveEdition { get; }
        public GameSession(IWorldPhysics physics,ISnapshotRepository repository,bool tacticalEntrance=false,bool despertar=false,bool sinergia=false,bool vinculo=false,bool vinculoAdventure=false,bool vinculoNarrative=false,bool foundryCampaign=false,bool expansion=false,bool ecos=false,bool finalCampaign=false,bool evolution=false,bool pulso=false,bool costura=false,bool latidoVivo=false,bool tesitura=false,bool expedition=false,string expeditionKey="",bool tramaFoundry=false,bool downstream=false,bool archiveRun=false,bool surfaceRicochet=false,bool sectorDiscovery=false,bool renacerCombat=false,bool randomPowerOffers=false,bool renacerExpansion=false,bool alternateCampanaFlank=false,bool arrivalEdition=false,bool rescueEdition=false,bool expandedRescueEdition=false,bool brassArchiveEdition=false,bool deliveryEdition=false,bool dungeonAccessEdition=false,bool repertory=false,bool dockBoss=false,bool viveroEdition=false,bool windEdition=false,bool cisternEdition=false,bool pathsEdition=false,bool vigiliaEdition=false,bool atrioEdition=false,bool refugeEdition=false,bool foundryIncursionR28=false,bool tramaOrientationEdition=false)
        {
            this.physics=physics??throw new ArgumentNullException(nameof(physics));this.repository=repository??throw new ArgumentNullException(nameof(repository));this.expeditionKey=expeditionKey??"";Tesitura=tesitura;LatidoVivo=latidoVivo||tesitura;Costura=costura||LatidoVivo;Pulso=pulso||Costura;Evolution=evolution||Pulso;FinalCampaign=finalCampaign||Evolution;Ecos=ecos||FinalCampaign;Expansion=expansion||Ecos;foundryCampaign|=Expansion||expedition;FoundryCampaign=foundryCampaign;FoundryExpedition=expedition;TramaFoundry=expedition&&tramaFoundry;Downstream=TramaFoundry&&downstream;ArchiveRun=Downstream&&archiveRun;VinculoNarrative=vinculoNarrative||foundryCampaign;VinculoAdventure=vinculoAdventure||VinculoNarrative;Vinculo=vinculo||VinculoAdventure;TacticalEntrance=tacticalEntrance;Despertar=despertar||Vinculo;SinergiaVentilation=Despertar&&(sinergia||Vinculo);
            BrassArchiveEdition=brassArchiveEdition&&ArchiveRun;
            DeliveryEdition=deliveryEdition&&ArchiveRun;
            DungeonAccessEdition=dungeonAccessEdition&&ArchiveRun;
            TramaOrientationEdition=tramaOrientationEdition&&DungeonAccessEdition;
            this.surfaceRicochet=surfaceRicochet;
            this.sectorDiscovery=sectorDiscovery&&ArchiveRun;
            this.renacerCombat=renacerCombat&&ArchiveRun;
            this.repertory=repertory&&FoundryExpedition&&TramaFoundry;
            this.dockBoss=dockBoss&&ArchiveRun&&DeliveryEdition;
            ViveroEdition=viveroEdition&&ArchiveRun&&Downstream;
            expeditionPowerOffers=expedition&&randomPowerOffers;
            RenacerExpansion=ArchiveRun&&renacerExpansion;
            this.alternateCampanaFlank=RenacerExpansion&&alternateCampanaFlank;
            ExpandedRescueEdition=expandedRescueEdition&&ArchiveRun;
            RescueEdition=(rescueEdition||ExpandedRescueEdition)&&ArchiveRun;
            WindEdition=windEdition&&ExpandedRescueEdition&&DungeonAccessEdition;
            CisternEdition=cisternEdition&&WindEdition;
            PathsEdition=pathsEdition&&CisternEdition;
            VigiliaEdition=vigiliaEdition&&PathsEdition;
            AtrioEdition=atrioEdition&&VigiliaEdition;
            RefugeEdition=refugeEdition&&AtrioEdition;
            FoundryIncursionR28=foundryIncursionR28&&FoundryExpedition;
            if(RefugeEdition?!WorldGraph.ValidateRefugeCampaign():AtrioEdition?!WorldGraph.ValidateAtrioCampaign():VigiliaEdition?!WorldGraph.ValidateVigiliaCampaign():PathsEdition?!WorldGraph.ValidatePathsCampaign():CisternEdition?!WorldGraph.ValidateCisternCampaign():WindEdition&&!WorldGraph.ValidateWindCampaign())throw new InvalidOperationException("Invalid regional campaign graph");
            ArrivalEdition=(arrivalEdition||RescueEdition)&&ArchiveRun;
            if(ArrivalEdition&&!WorldGraph.ValidateArrival() || RescueEdition&&!WorldGraph.ValidateRescue() || ExpandedRescueEdition&&!WorldGraph.ValidateExpandedRescue())throw new InvalidOperationException("Invalid Trama arrival graph");
            if(!(Tesitura?WorldGraph.ValidateTesitura():Costura?WorldGraph.ValidateCostura():Evolution?WorldGraph.ValidateEvolution():FinalCampaign?WorldGraph.ValidateFinal():Ecos?WorldGraph.ValidateEcos():Expansion?WorldGraph.ValidateExpansion():ArchiveRun?WorldGraph.ValidateArchiveRun():Downstream?WorldGraph.ValidateDownstream():FoundryExpedition?WorldGraph.ValidateExpedition():FoundryCampaign?WorldGraph.ValidateFoundry():WorldGraph.Validate()))throw new InvalidOperationException("Invalid connected world");
            State=repository.Load();if(!State.Valid()||State.ArrivalStarted&&!ArrivalEdition||State.RescueStarted&&!RescueEdition||!ExpandedRescueEdition&&Array.Exists(State.DiscoveredSpaces,WorldGraph.RescueDepth)||State.FoundryContent!=FoundryCampaign||State.ExpansionContent!=Expansion||State.EcosContent!=Ecos||State.FinalContent!=FinalCampaign||State.EvolutionContent!=Evolution||State.CosturaContent!=Costura||State.TesituraContent!=Tesitura||State.DownstreamSnapshot&&!Downstream||State.ArchiveSnapshot&&!ArchiveRun||State.ContainsWindProgress&&!WindEdition||State.ContainsCisternProgress&&!CisternEdition||State.ContainsPathsProgress&&!PathsEdition||State.ContainsVigiliaProgress&&!VigiliaEdition||State.ContainsAtrioProgress&&!AtrioEdition||State.ContainsRefugeProgress&&!RefugeEdition)throw new InvalidOperationException("Invalid or foreign campaign content; no migration");
            if(State.Temporary.Integrity<=0)State=repository.Commit(RetrySnapshot(),State.Revision);
            if(!ClosingEdition&&FoundryExpedition&&State.VentilationReward==VentilationFind.None&&State.TesaSupportRestored)
            {
                var arrival=State.Copy();
                if(PrepareVentilationFind(arrival))State=repository.Commit(arrival,State.Revision);
            }
            Compose();
        }
        void Emit(string kind,string detail="",long execution=0,float amount=0)
        {
            if(Vinculo&&kind=="order.accepted"&&detail=="Fuelle")vinculoCycleEligible=RegulatorMechanism!=null&&RegulatorMechanism.Prepared;
            if(Vinculo&&(kind=="recover.accepted"||kind=="transfer.accepted"))vinculoCycleEligible=false;
            ObserveFoundryFact(kind,detail);ObserveExpansion(kind,detail);ObserveEcos(kind);ObserveFinal(kind,detail);ObserveEvolution(kind,detail);ObserveCostura(kind,detail);Changed?.Invoke(new Fact(kind,detail,State.Temporary.Space,Id,Generation,Tick,execution,amount));
        }
        void Compose(Connection arrivalDoor = null)
        {
            Combat?.Close();Generation++;sequence=0;completedReported=false;servicePrimed=false;preparation=0;LoomChoicePending=false;foundryDefeatSaveAttempted=false;PendingArchivePrompt=ArchivePrompt.None;pendingArchiveDoor=null;ClosePowerOffer();
            string room=State.Temporary.Space;
            bool cleared=RoomCleared(State,room)||ExpandedRescue&&room==WorldGraph.RescueCrossing&&State.RescueFound;
            bool renacerRoom=renacerCombat && State.ExpeditionCount==1 &&
                (room==WorldGraph.FoundryPressure || room==WorldGraph.FoundryOvens);
            Combat=new CombatWorld(physics,Emit,Calm,(NeedleKind)State.Equipment.Needle,(PulseForm)State.Equipment.Pulse,WorldGraph.FoundryLayout(State.Temporary.Space)?.Entry??new V(-7.6f,0),TacticalEntrance&&State.Temporary.Space==StableIds.Encounter,Despertar,State.Temporary.Space,SinergiaVentilation,FoundryCampaign,repeatPressure:RepeatPressure,repeatOvens:IsSecondOvens(State,State.Temporary.Space),tramaFoundry:TramaFoundry,archiveRun:ArchiveRun,expedition:FoundryExpedition,surfaceRicochet:surfaceRicochet,renacerCombat:renacerRoom&&!cleared,renacerExpansion:RenacerExpansion,alternateCampanaFlank:alternateCampanaFlank,allowDodge:!ArrivalEdition,rescueArrival:RescueActive, expandedRescue:ExpandedRescue,brassArchive:BrassArchiveEdition,repartoEdition:DeliveryEdition,repertoryVisit:repertory && !cleared ? State.ExpeditionCount : 0,dockBoss:dockBoss&&!cleared,viveroEdition:ViveroEdition&&!cleared,windEdition:WindEdition&&!cleared,cisternEdition:CisternEdition,pathsEdition:PathsEdition,vigiliaEdition:VigiliaEdition,atrioEdition:AtrioEdition,refugeEdition:RefugeEdition,refugeVisit:State.ExpeditionCount,intenseRegulation:FoundryIncursionR28,
                recoverFirstDeliveryKeeper:TramaOrientationEdition && !cleared,
                recoverReturnWorkshopCross:TramaOrientationEdition && !cleared && room==WorldGraph.ReturnWorkshop)
            {PulsoEnabled=Pulso,LatidoVivoEnabled=LatidoVivo};
            if (arrivalDoor!=null) Combat.Player.Position=ArrivalAt(arrivalDoor,Combat);
            else if (Combat.Footprint!=null) Combat.Player.Position=Combat.Footprint.Entry;
            RejoinRescueCompanion(arrivalDoor);
            if(FoundryExpedition)ApplyExpeditionLoadout();
            if(TramaOrientationEdition)Combat.LoadRelics(State.Temporary);
            Combat.Integrity.Restore(State.Temporary.Integrity);Combat.Player.Health=State.Temporary.Integrity;
            if(cleared){
                foreach(var e in Combat.Enemies)e.Health=0;
                // A cleared encounter does not need another save on the next tick.
                if (ClosingEdition || FoundryExpedition && room == StableIds.Encounter && State.Temporary.EncounterCleared)
                    completedReported = true;
                if (FoundryExpedition && (room is WorldGraph.FoundryRegulation or WorldGraph.FoundryMain))
                    completedReported = true;
                if (RepeatPressure ||
                    (repertory && (CombatWorld.RepertoryRoom(room, State.ExpeditionCount) ||
                        (room == WorldGraph.FoundryStore && State.ExpeditionCount == 4))) ||
                    (FoundryExpedition && room == WorldGraph.FoundryStore && State.ExpeditionCount is 1 or 2))
                    completedReported = true;
                if(renacerRoom||WorldGraph.WindSpace(room)||WorldGraph.CisternSpace(room)||WorldGraph.PathsSpace(room)||WorldGraph.VigiliaSpace(room)||WorldGraph.AtrioSpace(room)||WorldGraph.RefugeSpace(room)||WorldGraph.RescueInterior(room)||State.Temporary.Space==WorldGraph.Canal||Downstream&&WorldGraph.DownstreamSpace(State.Temporary.Space)||InsideArchive||IsSecondOvens(State,State.Temporary.Space)||Tesitura&&State.Temporary.EncounterCleared)completedReported=true;
            }
            ComposeVinculo();foundryCycleEligible=false;ComposeExpansion();ResetEcos();ResetFinal();evolutionGraftCycle=false;if(Costura)ResetCostura();tesituraMarks=0;tesituraResponseLeft=0;
            Emit("space.entered",WorldGraph.Label(State.Temporary.Space));RhythmArrival();
        }
        bool Commit(SaveData next,bool explicitRelics=false)
        {
            if(!explicitRelics&&Combat?.LiveRelics!=null&&next.Temporary.Relics!=null)
            {
                next.Temporary.Relics=Combat.LiveRelics.Copy();
                if(!Defeated&&next.Temporary.Space==State.Temporary.Space&&next.Temporary.Integrity==State.Temporary.Integrity)
                    next.Temporary.Integrity=Combat.Integrity.Value;
            }
            try{State=repository.Commit(next,State.Revision);Error="";return true;}catch(Exception ex) when(ex is System.IO.IOException||ex is UnauthorizedAccessException||ex is InvalidOperationException){Error=ex.GetType().Name+": "+ex.Message;Emit("save.failed",Error);return false;}}
        public void SetPaused(bool value){if(disposed)return;if(value)ClosePowerOffer();Paused=value;Emit("pause",value.ToString());}
        public bool Select(NeedleKind needle,PulseForm pulse)
        {
            if(disposed||Ending!=StoryEnding.None||!Safe||!HasNeedle||Vinculo&&pulse!=PulseForm.Original||!Enum.IsDefined(typeof(NeedleKind),needle)||!Enum.IsDefined(typeof(PulseForm),pulse)){Emit("equipment.rejected","only safe preparation");return false;}
            var d=State.Copy();d.Equipment.Needle=(int)needle;d.Equipment.Pulse=(int)pulse;if(!Commit(d))return false;Combat.Select(needle,pulse);Emit("equipment.selected",needle+"/"+pulse);return true;
        }
        public bool AllowsHeartInputs => !FoundryExpedition;

        public Rejection Execute(Command c)
        {
            if(disposed)return Rejection.Unavailable;
            if(c.SessionId!=Id||c.Generation!=Generation||c.Sequence<=sequence){Emit("command.rejected","stale generation/sequence");return Rejection.StaleGeneration;}
            sequence=c.Sequence;if(Paused){Emit("command.rejected","paused");return Rejection.Paused;}
            if(OpenPowerOffer!=ExpeditionOfferSite.None)return Rejection.Unavailable;
            if(c.Kind==CommandKind.Interact)return Interact()?Rejection.None:Rejection.Unavailable;
            if(!CanUseNeedle||Calm&&!EnvironmentalWork){Emit("command.rejected","safe space");return Rejection.Unsafe;}
            if (!AllowsHeartInputs && c.Kind is (CommandKind.Recover or CommandKind.Transfer or CommandKind.Order or CommandKind.Pulse))
                return Rejection.Unavailable;
            return Combat.Request(c.Kind,c.Target)?Rejection.None:Rejection.Unavailable;
        }
        public void Step(float dt,FrameInput input)
        {
            N.Time(dt);
            if(disposed)return;
            if(Defeated){PersistFoundryDefeat();return;}
            if(Paused||PendingArchivePrompt!=ArchivePrompt.None||OpenPowerOffer!=ExpeditionOfferSite.None||ClosingEdition&&LoomChoicePending)return;
            Tick++;if(Tesitura)tesituraResponseLeft=N.Max(0,tesituraResponseLeft-dt);if(Safe)preparation+=dt;
            if (Ending!=StoryEnding.None) { StepEnding(dt,input); return; }
            if (!CanUseNeedle)
            {
                input.Fire=false;
                Combat.Step(dt,input,true);
                StepDaughter(dt);
                return;
            }
            if (!AllowsHeartInputs)
                input.Recover = input.Transfer = input.Order = input.Pulse = false;
            if (FoundryIncursionR28 && (TesaReading || LoomChoicePending)) input.Fire=false;
            bool repartoWasWorking=Combat.Reparto.Busy;bool ecosWasActive=Combat.Bellows.Phase==WorkPhase.Working;bool working=Combat.Bellows.Busy;StepVinculoBefore();Combat.Step(dt,input,Calm&&!EnvironmentalWork,allowSafeNeedle:FoundryIncursionR28);
            if (Defeated && PersistFoundryDefeat()) return;
            StepDaughter(dt);
            ConfirmDefenseVictory();
            if(Defeated&&(HasVentilationReward(State)||RandomPowerOffers&&(Combat.SplinterSpool||Combat.EchoNeedle))){PersistVentilationDefeat();return;}
            PersistExpeditionUsage();StepVinculo(dt,input);StepFoundry(working);StepExpedition(working);StepExpansion(dt,working);StepEcos(dt,ecosWasActive);StepFinal(dt,working,input);StepEvolution(working);StepCostura(repartoWasWorking);
            if(!FoundryExpedition&&State.Temporary.Space==WorldGraph.Regulator&&Combat.Completed&&!State.AirRestored&&working&&!Combat.Bellows.Busy&&ReferenceEquals(Combat.Heart.Host,Combat.Bellows)&&(!Vinculo||RegulatorMechanism.Prepared&&vinculoCycleEligible))
            {servicePrimed=true;RestoreService();}
            if(!Calm&&Combat.Completed&&!completedReported&&!(ClosingEdition&&Error!=""&&PendingFoundryWork)){completedReported=!FoundryCampaign;var next=State.Copy();string completedSpace=State.Temporary.Space;ConfirmRoom(next);PrepareRelicClear(next,false);if(Commit(next,true)){ApplyRelicClear();completedReported=true;Emit("encounter.complete",completedSpace,amount:Combat.Elapsed);}}
        }
        void ConfirmRoom(SaveData d)
        {
            if(Calm||!Combat.Completed)return;
            string space=State.Temporary.Space;
            d.ClearedSpaces=WorldGraph.Add(d.ClearedSpaces,space);
            if(IsSecondOvens(d,space))d.SecondOvensCleared=true;
            if(ArchiveRun&&space==WorldGraph.EchoDepot)d.Restorations=WorldGraph.Add(d.Restorations,WorldGraph.ArchiveDone);
            if(d.Temporary.Space==space){
                d.Temporary.EncounterCleared=true;
                d.Temporary.Integrity=Combat.Integrity.Value;
            }
        }
        public const float DoorUseRadius=1.1f;
        public bool RouteOpen(Connection edge)=>WorldGraph.RefugeEdge(edge)?RefugeRouteOpen(edge):WorldGraph.AtrioEdge(edge)?AtrioRouteOpen(edge):WorldGraph.VigiliaEdge(edge)?VigiliaRouteOpen(edge):WorldGraph.PathsEdge(edge)?PathsRouteOpen(edge):WorldGraph.CisternEdge(edge)?CisternRouteOpen(edge):WorldGraph.WindLink(edge)?WindRouteOpen(edge):edge!=null&&ArrivalRouteOpen(edge)&&(!Tesitura||TesituraRouteOpen(edge))&&(!Costura||CosturaRouteOpen(edge))&&(!edge.Id.StartsWith("evolution.atajo.carta",StringComparison.Ordinal)||State.FinalRestored)&&(edge.RequiredRoute==WorldGraph.CanalAccess?FoundryExpedition&&State.TesaSupportRestored:(WorldGraph.DownstreamGate(edge.RequiredRoute)||WorldGraph.ArchiveRoute(edge.RequiredRoute))&&Downstream?DownstreamRouteOpen(edge):edge.RequiredRoute==""||WorldGraph.Has(State.UnlockedRoutes,edge.RequiredRoute));
        public bool CanalReturn(Connection edge)=>FoundryExpedition&&edge!=null&&edge.From==WorldGraph.Canal&&edge.To==StableIds.Bank;
        public bool Travel(string destination) => TravelCore(destination,false);
        bool TravelCore(string destination,bool confirmedArchiveDoor)
        {
            if(disposed||Paused||Defeated||Ending!=StoryEnding.None||OpenPowerOffer!=ExpeditionOfferSite.None||ClosingEdition&&(LoomChoicePending||PendingArchivePrompt!=ArchivePrompt.None))return false;
            var edge=Expansion||Downstream?Array.Find(Connections,e=>e.From==State.Temporary.Space&&e.To==destination):FoundryExpedition?WorldGraph.ExpeditionEdge(State.Temporary.Space,destination):WorldGraph.Edge(State.Temporary.Space,destination,FoundryCampaign);
            switch (CheckDoorUse(edge, confirmedArchiveDoor ? DoorUse.Confirm : DoorUse.Travel))
            {
                case DoorAccessBlock.None: break;
                case DoorAccessBlock.Condition:
                    Emit("travel.rejected", edge == null ? "no connection" : "route locked");
                    return false;
                case DoorAccessBlock.Combat:
                    Emit("travel.rejected", "encounter unresolved");
                    return false;
                case DoorAccessBlock.Escort:
                    Emit("rescue.escort", "Espera junto al umbral a que llegue la niña.");
                    return false;
                default: return false;
            }
            if (!ConfirmDefenseVictory()) return false;
            var before = State;
            var d=State.Copy();ConfirmRoom(d);d.Temporary.Space=destination;d.Temporary.Integrity=destination==StableIds.Bank?100:Combat.Integrity.Value;d.Temporary.EncounterCleared=RoomCleared(d,destination);d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,destination);d.Checkpoint=destination;
            // The expedition seed already knows the Gallery. Only a committed arrival confirms that visit.
            if (sectorDiscovery && destination == StableIds.Beyond &&
                WorldGraph.Has(before.DiscoveredSpaces,StableIds.Beyond) &&
                !WorldGraph.Has(before.DiscoveredSpaces,WorldGraph.Regulator) &&
                before.ExpeditionCount == 0)
                d.GalleryVisitConfirmed = true;
            if (Downstream && !d.DownstreamSnapshot && WorldGraph.DownstreamSpace(destination)) d.Content = WorldGraph.DownstreamContent;
            UpdateArchiveTravel(d,edge);
            if(FoundryExpedition&&destination!=WorldGraph.Canal&&!CanalReturn(edge)&&!DownstreamTrip(edge))
            {
                if(destination==WorldGraph.FoundryEntry&&State.Temporary.Space==StableIds.Beyond)BeginExpedition(d);
                if(destination==StableIds.Bank)
                {
                    ClearExpeditionItems(d);
                    d.VentilationReward=VentilationFind.None;
                }
                else PrepareVentilationFind(d);
            }
            if (expeditionPowerOffers && destination == StableIds.Bank)
            {
                if (d.Temporary.ExpeditionNumber > 1) ClearExpeditionItems(d);
                d.Temporary.ExpeditionNumber = 0;
                d.Temporary.PowerOffers = null;
                d.Temporary.Relics=null;
            }
            bool deliverSupport=FoundryCampaign&&destination==StableIds.Bank&&d.HeatRestored&&!State.TesaSupportRestored;
            if(deliverSupport)d.Restorations=WorldGraph.Add(d.Restorations,WorldGraph.TesaRepair);
            var arrival = Downstream && !deliverSupport
                ? Array.Find(Connections, c => c.From == edge.To && c.To == edge.From)
                : null;
            float prepared=Safe?preparation:0;
            if(!Commit(d))return false;
            var sector = sectorDiscovery ? FirstC08Sector(before, State) : FoundrySector.None;
            Emit("travel.confirmed",edge.Id,amount:prepared);
            Compose(arrival);
            if (sector != FoundrySector.None)
                Emit("sector.discovered", WorldGraph.C08SectorName(sector));
            if (TramaOrientationEdition)
            {
                if (State.ExpeditionCount > before.ExpeditionCount)
                    Emit("expedition.started", WorldGraph.C08SectorName(FoundrySector.Foundry), amount:State.ExpeditionCount);
                if (edge.Id == WorldGraph.ArchiveEntry && !ArchiveFinished)
                    Emit("archive.started", WorldGraph.ArchiveName);
            }
            if(FoundryExpedition&&deliverSupport)Emit("expedition.support.delivered",WorldGraph.TesaRepair);
            return true;
        }
        static FoundrySector FirstC08Sector(SaveData before, SaveData after)
        {
            string destination = after.Temporary.Space;
            var sector = WorldGraph.C08Sector(destination);
            if (sector == FoundrySector.None || WorldGraph.C08Sector(before.Temporary.Space) == sector ||
                !WorldGraph.Has(after.DiscoveredSpaces, destination))
                return FoundrySector.None;

            // The map seeds FoundryEntry before the campaign has visited it. The first
            // real approach from the Lavadero commits the existing expedition counter.
            if (sector == FoundrySector.Foundry && before.ExpeditionCount > 0)
                return FoundrySector.None;
            foreach (string visited in before.DiscoveredSpaces)
                if (visited != WorldGraph.FoundryEntry && WorldGraph.C08Sector(visited) == sector)
                    return FoundrySector.None;
            return sector;
        }

        public bool RestoreService()
        {
            string space=State.Temporary.Space;bool air=space==WorldGraph.Regulator;string id=air?WorldGraph.Air:StableIds.Lighting;
            if(disposed||Paused||space!=StableIds.Encounter&&!air||!Combat.Completed||Defeated)return false;
            if(air&&FoundryExpedition)
            {
                if(!NearExpeditionVentilation)return false;
            }
            else
            {
                if(WorldGraph.Has(State.Restorations,id)){Emit("restoration.already_confirmed",id);return true;}
                if(air?!servicePrimed:!Combat.ClocksReady)return false;
                if(Vinculo&&air&&!RegulatorMechanism.Prepared)return false;
            }
            var next=State.Copy();ConfirmRoom(next);next.Restorations=WorldGraph.Add(next.Restorations,id);next.UnlockedRoutes=WorldGraph.Add(next.UnlockedRoutes,air?WorldGraph.Shortcuts:WorldGraph.East);next.Temporary.Integrity=Combat.Integrity.Value;
            Emit("restoration.pending",id);if(!Commit(next))return false;
            if(air){if(!FoundryExpedition)Combat.Request(CommandKind.Recover);servicePrimed=false;if(Vinculo){RegulatorMechanism.Confirm();SyncVinculoPhysics();}}Emit("restoration.confirmed",id);return true;
        }
        public bool Retry()
        {
            if(disposed||!Defeated)return false;
            if (Ending==StoryEnding.Fight)
            {
                var retry=State.Copy();
                retry.Temporary.Integrity=retry.Temporary.CursedEmber ? 20 : 100;
                if (!Commit(retry,true)) return false;
                Paused=false;
                Compose();
                StartTowerFight();
                Emit("retry.nearby");
                return true;
            }
            if(!Commit(RetrySnapshot(),true))return false;
            Paused=false;
            Compose();
            Emit("retry.nearby");
            return true;
        }
        public V ServicePosition=>State.Temporary.Space==WorldGraph.Regulator?Combat.BellowsPosition:new V(5.8f,2.6f);
        public bool HasService=>State.Temporary.Space==StableIds.Encounter||State.Temporary.Space==WorldGraph.Regulator;
        public bool Interact()
        {
            if(disposed||Paused||Defeated)return false;V p=Combat.Player.Position;
            if(PendingArchivePrompt!=ArchivePrompt.None||OpenPowerOffer!=ExpeditionOfferSite.None)return false;
            if(Ending!=StoryEnding.None || NearTowerCall)return InteractEnding();
            if(ArrivalTaskAvailable)return ConfirmArrivalTask();
            if(!HasNeedle)return InteractDoor(p);
            if(RefugeInteract(out bool refugeResult))return refugeResult;
            if(AtrioInteract(out bool atrioResult))return atrioResult;
            if(VigiliaInteract(out bool vigiliaResult))return vigiliaResult;
            if(TryPathsInteraction(out bool pathsResult))return pathsResult;
            if(TryCisternInteraction(out bool cisternResult))return cisternResult;
            if(TryWindInteraction(out bool windResult))return windResult;
            if(DefenseInteractionAvailable)return ActivateDefense();
            if(TryArchiveTool(out bool archiveResult))return archiveResult;
            if(TryDownstreamInteraction(out bool downstreamResult))return downstreamResult;
            if(TryExpeditionInteraction(out bool expeditionResult))return expeditionResult;
            if(TryTesituraInteraction(out bool tesituraResult))return tesituraResult;
            if(TryCosturaInteraction(out bool costuraResult))return costuraResult;
            if(TryPulsoInteraction(out bool pulsoResult))return pulsoResult;
            if(TryEvolutionInteraction(out bool evolutionResult))return evolutionResult;
            if(TryFinalInteraction(out bool finalResult))return finalResult;
            if(TryEcosInteraction(out bool ecosResult))return ecosResult;
            if(TryExpansionInteraction(out bool expansionResult))return expansionResult;
            if(TryVinculoInteraction(out bool handled))return handled;
            if(HasService&&V.Distance(p,ServicePosition)<1.1f){
                if(State.Temporary.Space!=WorldGraph.Regulator||FoundryExpedition||State.AirRestored||servicePrimed)return RestoreService();
                if(!Combat.Completed){Emit("restoration.rejected","encounter unresolved");return false;}
                if(Combat.Heart.Location==HeartLocation.Frame)return Combat.Request(CommandKind.Transfer,"Fuelle");
                if(ReferenceEquals(Combat.Heart.Host,Combat.Bellows))return Combat.Request(CommandKind.Order);return false;
            }
            return InteractDoor(p);
        }
        bool InteractDoor(V p)
        {
            foreach(var edge in Connections)if(edge.From==State.Temporary.Space&&V.Distance(p,edge.Door)<DoorUseRadius){
                var prompt=ArchiveDoorPrompt(edge);
                if(prompt==ArchivePrompt.None)return Travel(edge.To);
                if (CheckDoorUse(edge, DoorUse.Interact) != DoorAccessBlock.None) return false;
                pendingArchiveDoor=edge;
                PendingArchivePrompt=prompt;Emit("archive.prompt",prompt.ToString());return true;
            }return false;
        }
        public bool AtDoor {get{if(Ending!=StoryEnding.None)return NearSeat;if(NearTowerCall)return true;if(RefugeInteractionLabel!=null||AtrioInteractionLabel!=null||VigiliaInteractionLabel!=null||PathsInteractionLabel!=null||CisternInteractionLabel!=null||WindInteractionLabel!=null||ArrivalTaskAvailable||DefenseInteractionAvailable||ArchiveInteractionAvailable||ExpeditionInteractionAvailable||TesituraInteractionAvailable||LatidoVivo&&PulsoInspectionAvailable||CosturaInteractionAvailable||EvolutionInteractionAvailable||FinalInteractionAvailable||EcosInteractionAvailable||ExpansionInteractionAvailable||VinculoInteractionAvailable)return true;if(HasService&&V.Distance(Combat.Player.Position,ServicePosition)<1.1f)return true;foreach(var c in Connections)if(c.From==State.Temporary.Space&&V.Distance(Combat.Player.Position,c.Door)<DoorUseRadius)return true;return false;}}
        public bool AvailableRouteRestored=>FinalCampaign?State.FinalRestored:Ecos?State.ArchiveRestored:Expansion?State.Irrigated:FoundryCampaign?State.HeatRestored&&State.TesaSupportRestored:VinculoAdventure?State.AirRestored:State.Restored&&State.AirRestored&&State.DiscoveredSpaces.Length==WorldGraph.Spaces.Length;
        public bool RouteCompleted=>AvailableRouteRestored&&Safe;
        public string DiscoveryLabel(string id)=>WorldGraph.Has(State.DiscoveredSpaces,id)?WorldGraph.Label(id):"Sin explorar";
        string DespertarObjective {
            get {
                if(RouteCompleted)return "Recorrido disponible completado. El Patio vuelve a respirar. Puedes seguir explorando; tu progreso permanece.";
                if(AvailableRouteRestored)return "Ambos servicios restaurados y cinco lugares conocidos. Regresa al Patio para cerrar este recorrido.";
                if(Safe)return State.Restored?"El alumbrado permanece. Explora la galerÃ­a al este y devuelve el aire al Lavadero.":"Prepara tu aguja en el banco y entra al Lavadero por el umbral este.";
                if(State.Temporary.Space==StableIds.Encounter)return !Combat.Completed?"Amenazas en la entrada. Despeja las lÃ­neas de tiro; las mÃ¡quinas son alternativas.":!State.Restored?"Entrada despejada. Restaura el alumbrado en el control Ã¡mbar del noreste (E / X).":"Alumbrado restaurado. Sigue al este hacia la galerÃ­a; puedes volver al Patio por el oeste.";
                if(State.Temporary.Space==WorldGraph.Regulator)return !Combat.Completed?"VentilaciÃ³n: rompe las lÃ­neas anunciadas y abandona el suelo marcado.":!State.AirRestored?"Sin amenazas. Junto al Fuelle: E / X para prestar, F / RB para ordenar; deja terminar el trabajo.":"El aire vuelve. Regresa al oeste por la galerÃ­a y busca el paso de servicio al sur.";
                if(State.Temporary.Space==StableIds.Beyond)return State.AirRestored?"Atajo restaurado: el umbral sur lleva al paso de servicio y al Patio.":"Un respiro entre salas. ContinÃºa al este para alcanzar ventilaciÃ³n.";
                return "Paso de servicio descubierto. Sur: Patio; oeste: entrada; este: galerÃ­a. El progreso confirmado permanece.";
            }
        }
        public string Objective=>ArrivalObjective??TowerObjective()??WorksObjective()??RefugeObjective()??PatioOrientation.objective??AtrioObjective()??VigiliaObjective()??PathsObjective()??CisternObjective()??WindObjective()??(Tesitura?TesituraObjective:Costura?CosturaObjective:Evolution?EvolutionObjective:FinalCampaign?FinalObjective:Ecos?EcosObjective:Expansion?ExpansionObjective:FoundryCampaign?FoundryObjective:VinculoAdventure?VinculoObjective:Despertar?DespertarObjective:Safe?"Elige equipo y explora el Lavadero. El progreso confirmado permanece.":State.Temporary.Space==StableIds.Encounter?(State.Restored?"Alumbrado activo. Este: galerÃ­a; oeste: Patio.":"Despeja la entrada. E en control Ã¡mbar noreste: restaura alumbrado."):State.Temporary.Space==WorldGraph.Regulator?(State.AirRestored?"VentilaciÃ³n activa. Regresa por galerÃ­a y usa su paso sur.":Combat.Completed?"E junto al Fuelle: prestar; despuÃ©s E o F: arrancar. Recuperar antes cancela.":"Despeja ventilaciÃ³n. DespuÃ©s arranca el Fuelle para restaurar el servicio."):State.Temporary.Space==StableIds.Beyond?(State.AirRestored?"Sur: paso de servicio abierto, atajos al Patio y a la entrada.":"Este: ventilaciÃ³n. Su restauraciÃ³n abrirÃ¡ el paso sur y los atajos."):"Paso restaurado: oeste entrada; este galerÃ­a; sur Patio. Sin repoblar encuentros.");
        public void Dispose(){if(disposed)return;disposed=true;Combat.Close();repository.Dispose();Emit("session.closed");Changed=null;}
    }
}

