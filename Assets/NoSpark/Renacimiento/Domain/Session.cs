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
    }
    [Serializable] public sealed partial class SaveData
    {
        public int Schema=2;public string Content=StableIds.Content;public long Revision;
        public string[] Restorations=Array.Empty<string>(),UnlockedRoutes=Array.Empty<string>(),DiscoveredSpaces=new[]{StableIds.Bank},ClearedSpaces=Array.Empty<string>();
        public EquipmentData Equipment=new EquipmentData();public TemporaryData Temporary=new TemporaryData();public string Checkpoint=StableIds.Encounter;public int ExpeditionCount;
        public bool Restored=>WorldGraph.Has(Restorations,StableIds.Lighting);
        public bool AirRestored=>WorldGraph.Has(Restorations,WorldGraph.Air);
        public SaveData Copy()=>new SaveData{Schema=Schema,Content=Content,Revision=Revision,ArchiveSpool=ArchiveSpool,FirstDeliveryStarted=FirstDeliveryStarted,FirstDeliveryClosed=FirstDeliveryClosed,ExpeditionCount=ExpeditionCount,SecondOvensCleared=SecondOvensCleared,VentilationReward=VentilationReward,Restorations=(string[])Restorations.Clone(),UnlockedRoutes=(string[])UnlockedRoutes.Clone(),DiscoveredSpaces=(string[])DiscoveredSpaces.Clone(),ClearedSpaces=(string[])ClearedSpaces.Clone(),Equipment=new EquipmentData{Needle=Equipment.Needle,Pulse=Equipment.Pulse},Temporary=new TemporaryData{Space=Temporary.Space,Integrity=Temporary.Integrity,EncounterCleared=Temporary.EncounterCleared,TwinNeedle=Temporary.TwinNeedle,BounceNeedle=Temporary.BounceNeedle,PiercingNeedle=Temporary.PiercingNeedle,CursedEmber=Temporary.CursedEmber,SplinterSpool=Temporary.SplinterSpool,TwinNeedleUsed=Temporary.TwinNeedleUsed,LoomDecisionMade=Temporary.LoomDecisionMade},Checkpoint=Checkpoint};
        public bool Valid()=>ValidForContent();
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
        public GameSession(IWorldPhysics physics,ISnapshotRepository repository,bool tacticalEntrance=false,bool despertar=false,bool sinergia=false,bool vinculo=false,bool vinculoAdventure=false,bool vinculoNarrative=false,bool foundryCampaign=false,bool expansion=false,bool ecos=false,bool finalCampaign=false,bool evolution=false,bool pulso=false,bool costura=false,bool latidoVivo=false,bool tesitura=false,bool expedition=false,string expeditionKey="",bool tramaFoundry=false,bool downstream=false,bool archiveRun=false)
        {
            this.physics=physics??throw new ArgumentNullException(nameof(physics));this.repository=repository??throw new ArgumentNullException(nameof(repository));this.expeditionKey=expeditionKey??"";Tesitura=tesitura;LatidoVivo=latidoVivo||tesitura;Costura=costura||LatidoVivo;Pulso=pulso||Costura;Evolution=evolution||Pulso;FinalCampaign=finalCampaign||Evolution;Ecos=ecos||FinalCampaign;Expansion=expansion||Ecos;foundryCampaign|=Expansion||expedition;FoundryCampaign=foundryCampaign;FoundryExpedition=expedition;TramaFoundry=expedition&&tramaFoundry;Downstream=TramaFoundry&&downstream;ArchiveRun=Downstream&&archiveRun;VinculoNarrative=vinculoNarrative||foundryCampaign;VinculoAdventure=vinculoAdventure||VinculoNarrative;Vinculo=vinculo||VinculoAdventure;TacticalEntrance=tacticalEntrance;Despertar=despertar||Vinculo;SinergiaVentilation=Despertar&&(sinergia||Vinculo);
            if(!(Tesitura?WorldGraph.ValidateTesitura():Costura?WorldGraph.ValidateCostura():Evolution?WorldGraph.ValidateEvolution():FinalCampaign?WorldGraph.ValidateFinal():Ecos?WorldGraph.ValidateEcos():Expansion?WorldGraph.ValidateExpansion():ArchiveRun?WorldGraph.ValidateArchiveRun():Downstream?WorldGraph.ValidateDownstream():FoundryExpedition?WorldGraph.ValidateExpedition():FoundryCampaign?WorldGraph.ValidateFoundry():WorldGraph.Validate()))throw new InvalidOperationException("Invalid connected world");
            State=repository.Load();if(!State.Valid()||State.FoundryContent!=FoundryCampaign||State.ExpansionContent!=Expansion||State.EcosContent!=Ecos||State.FinalContent!=FinalCampaign||State.EvolutionContent!=Evolution||State.CosturaContent!=Costura||State.TesituraContent!=Tesitura||State.DownstreamSnapshot&&!Downstream||State.ArchiveSnapshot&&!ArchiveRun)throw new InvalidOperationException("Invalid or foreign campaign content; no migration");
            if(State.Temporary.Integrity<=0){var d=State.Copy();d.Temporary.Space=d.Checkpoint;d.Temporary.Integrity=100;d.Temporary.EncounterCleared=RoomCleared(d,d.Checkpoint);if(FoundryExpedition)ClearExpeditionItems(d);State=repository.Commit(d,State.Revision);}
            if(FoundryExpedition&&State.VentilationReward==VentilationFind.None&&State.TesaSupportRestored)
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
            Combat?.Close();Generation++;sequence=0;completedReported=false;servicePrimed=false;preparation=0;LoomChoicePending=false;PendingArchivePrompt=ArchivePrompt.None;
            Combat=new CombatWorld(physics,Emit,Calm,(NeedleKind)State.Equipment.Needle,(PulseForm)State.Equipment.Pulse,WorldGraph.FoundryLayout(State.Temporary.Space)?.Entry??new V(-7.6f,0),TacticalEntrance&&State.Temporary.Space==StableIds.Encounter,Despertar,State.Temporary.Space,SinergiaVentilation,FoundryCampaign,repeatPressure:RepeatPressure,repeatOvens:IsSecondOvens(State,State.Temporary.Space),tramaFoundry:TramaFoundry,archiveRun:ArchiveRun){PulsoEnabled=Pulso,LatidoVivoEnabled=LatidoVivo};
            if (arrivalDoor!=null) Combat.Player.Position=ArrivalAt(arrivalDoor,Combat);
            if(FoundryExpedition)ApplyExpeditionLoadout();
            Combat.Integrity.Restore(State.Temporary.Integrity);Combat.Player.Health=State.Temporary.Integrity;
            if(RoomCleared(State,State.Temporary.Space)){
                foreach(var e in Combat.Enemies)e.Health=0;
                // A cleared encounter does not need another save on the next tick.
                if(State.Temporary.Space==WorldGraph.Canal||Downstream&&WorldGraph.DownstreamSpace(State.Temporary.Space)||InsideArchive||IsSecondOvens(State,State.Temporary.Space)||Tesitura&&State.Temporary.EncounterCleared)completedReported=true;
            }
            ComposeVinculo();foundryCycleEligible=false;ComposeExpansion();ResetEcos();ResetFinal();evolutionGraftCycle=false;if(Costura)ResetCostura();tesituraMarks=0;tesituraResponseLeft=0;
            Emit("space.entered",WorldGraph.Label(State.Temporary.Space));RhythmArrival();
        }
        bool Commit(SaveData next)
        {try{State=repository.Commit(next,State.Revision);Error="";return true;}catch(Exception ex) when(ex is System.IO.IOException||ex is UnauthorizedAccessException||ex is InvalidOperationException){Error=ex.GetType().Name+": "+ex.Message;Emit("save.failed",Error);return false;}}
        public void SetPaused(bool value){if(disposed)return;Paused=value;Emit("pause",value.ToString());}
        public bool Select(NeedleKind needle,PulseForm pulse)
        {
            if(disposed||!Safe||Vinculo&&pulse!=PulseForm.Original||!Enum.IsDefined(typeof(NeedleKind),needle)||!Enum.IsDefined(typeof(PulseForm),pulse)){Emit("equipment.rejected","only safe preparation");return false;}
            var d=State.Copy();d.Equipment.Needle=(int)needle;d.Equipment.Pulse=(int)pulse;if(!Commit(d))return false;Combat.Select(needle,pulse);Emit("equipment.selected",needle+"/"+pulse);return true;
        }
        // The old receiver controls remain available for legacy campaigns and the local ventilation repair.
        public bool AllowsHeartInputs => !FoundryExpedition || EnvironmentalWork && Combat.Completed;

        public Rejection Execute(Command c)
        {
            if(disposed)return Rejection.Unavailable;
            if(c.SessionId!=Id||c.Generation!=Generation||c.Sequence<=sequence){Emit("command.rejected","stale generation/sequence");return Rejection.StaleGeneration;}
            sequence=c.Sequence;if(Paused){Emit("command.rejected","paused");return Rejection.Paused;}
            if(c.Kind==CommandKind.Interact)return Interact()?Rejection.None:Rejection.Unavailable;
            if(Calm&&!EnvironmentalWork){Emit("command.rejected","safe space");return Rejection.Unsafe;}
            if (!AllowsHeartInputs && c.Kind is (CommandKind.Recover or CommandKind.Transfer or CommandKind.Order or CommandKind.Pulse))
                return Rejection.Unavailable;
            return Combat.Request(c.Kind,c.Target)?Rejection.None:Rejection.Unavailable;
        }
        public void Step(float dt,FrameInput input)
        {
            N.Time(dt);if(disposed||Paused||Defeated||PendingArchivePrompt!=ArchivePrompt.None)return;Tick++;if(Tesitura)tesituraResponseLeft=N.Max(0,tesituraResponseLeft-dt);if(Safe)preparation+=dt;
            if (!AllowsHeartInputs)
                input.Recover = input.Transfer = input.Order = input.Pulse = false;
            bool repartoWasWorking=Combat.Reparto.Busy;bool ecosWasActive=Combat.Bellows.Phase==WorkPhase.Working;bool working=Combat.Bellows.Busy;StepVinculoBefore();Combat.Step(dt,input,Calm&&!EnvironmentalWork);
            if(Defeated&&HasVentilationReward(State)){PersistVentilationDefeat();return;}
            PersistExpeditionUsage();StepVinculo(dt,input);StepFoundry(working);StepExpedition(working);StepExpansion(dt,working);StepEcos(dt,ecosWasActive);StepFinal(dt,working,input);StepEvolution(working);StepCostura(repartoWasWorking);
            if(State.Temporary.Space==WorldGraph.Regulator&&Combat.Completed&&!State.AirRestored&&working&&!Combat.Bellows.Busy&&ReferenceEquals(Combat.Heart.Host,Combat.Bellows)&&(!Vinculo||RegulatorMechanism.Prepared&&vinculoCycleEligible))
            {servicePrimed=true;RestoreService();}
            if(!Calm&&Combat.Completed&&!completedReported){completedReported=!FoundryCampaign;var next=State.Copy();string completedSpace=State.Temporary.Space;ConfirmRoom(next);if(Commit(next)){completedReported=true;Emit("encounter.complete",completedSpace,amount:Combat.Elapsed);}}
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
        public bool RouteOpen(Connection edge)=>edge!=null&&(!Tesitura||TesituraRouteOpen(edge))&&(!Costura||CosturaRouteOpen(edge))&&(!edge.Id.StartsWith("evolution.atajo.carta",StringComparison.Ordinal)||State.FinalRestored)&&(edge.RequiredRoute==WorldGraph.CanalAccess?FoundryExpedition&&State.TesaSupportRestored:(WorldGraph.DownstreamGate(edge.RequiredRoute)||WorldGraph.ArchiveRoute(edge.RequiredRoute))&&Downstream?DownstreamRouteOpen(edge):edge.RequiredRoute==""||WorldGraph.Has(State.UnlockedRoutes,edge.RequiredRoute));
        public bool CanalReturn(Connection edge)=>FoundryExpedition&&edge!=null&&edge.From==WorldGraph.Canal&&edge.To==StableIds.Bank;
        public bool Travel(string destination) => TravelCore(destination,false);
        bool TravelCore(string destination,bool confirmedArchiveDoor)
        {
            if(disposed||Paused||Defeated||(!confirmedArchiveDoor&&!Combat.ClocksReady))return false;
            var edge=Expansion||Downstream?Array.Find(Connections,e=>e.From==State.Temporary.Space&&e.To==destination):FoundryExpedition?WorldGraph.ExpeditionEdge(State.Temporary.Space,destination):WorldGraph.Edge(State.Temporary.Space,destination,FoundryCampaign);
            if(ArchiveDoorPrompt(edge)!=ArchivePrompt.None&&!confirmedArchiveDoor)return false;
            bool retreat=confirmedArchiveDoor&&edge?.Id==WorldGraph.ArchiveExit||Tesitura&&State.Temporary.Space==WorldGraph.CosturaKiln&&destination==WorldGraph.CosturaWorkshop||Costura&&(State.Temporary.Space==WorldGraph.CosturaScreens&&destination==WorldGraph.CosturaDestinations||State.Temporary.Space==WorldGraph.CosturaGuardian&&destination==WorldGraph.CosturaAgreement);
            if(!RouteOpen(edge)||!Calm&&!Combat.Completed&&!retreat&&!CanalReturn(edge)){Emit("travel.rejected",edge==null?"no connection":!RouteOpen(edge)?"route locked":"encounter unresolved");return false;}
            var d=State.Copy();ConfirmRoom(d);d.Temporary.Space=destination;d.Temporary.Integrity=destination==StableIds.Bank?100:Combat.Integrity.Value;d.Temporary.EncounterCleared=RoomCleared(d,destination);d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,destination);d.Checkpoint=destination;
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
            bool deliverSupport=FoundryCampaign&&destination==StableIds.Bank&&d.HeatRestored&&!State.TesaSupportRestored;
            if(deliverSupport)d.Restorations=WorldGraph.Add(d.Restorations,WorldGraph.TesaRepair);
            var arrival = Downstream && !deliverSupport
                ? Array.Find(Connections, c => c.From == edge.To && c.To == edge.From)
                : null;
            float prepared=Safe?preparation:0;if(!Commit(d))return false;Emit("travel.confirmed",edge.Id,amount:prepared);Compose(arrival);
            if(FoundryExpedition&&deliverSupport)Emit("expedition.support.delivered",WorldGraph.TesaRepair);
            return true;
        }
        public bool RestoreService()
        {
            string space=State.Temporary.Space;bool air=space==WorldGraph.Regulator;string id=air?WorldGraph.Air:StableIds.Lighting;
            if(disposed||Paused||space!=StableIds.Encounter&&!air||!Combat.Completed||Defeated)return false;
            if(WorldGraph.Has(State.Restorations,id)){Emit("restoration.already_confirmed",id);return true;}
            if(air?!servicePrimed:!Combat.ClocksReady)return false;
            if(Vinculo&&air&&!RegulatorMechanism.Prepared)return false;
            var next=State.Copy();ConfirmRoom(next);next.Restorations=WorldGraph.Add(next.Restorations,id);next.UnlockedRoutes=WorldGraph.Add(next.UnlockedRoutes,air?WorldGraph.Shortcuts:WorldGraph.East);next.Temporary.Integrity=Combat.Integrity.Value;
            Emit("restoration.pending",id);if(!Commit(next))return false;
            if(air){Combat.Request(CommandKind.Recover);servicePrimed=false;if(Vinculo){RegulatorMechanism.Confirm();SyncVinculoPhysics();}}Emit("restoration.confirmed",id);return true;
        }
        public bool Retry()
        {if(disposed||!Defeated)return false;var d=State.Copy();d.Temporary.Space=d.Checkpoint;d.Temporary.Integrity=100;d.Temporary.EncounterCleared=RoomCleared(d,d.Checkpoint);if(FoundryExpedition)ClearExpeditionItems(d);if(!Commit(d))return false;Paused=false;Compose();Emit("retry.nearby");return true;}
        public V ServicePosition=>State.Temporary.Space==WorldGraph.Regulator?Combat.BellowsPosition:new V(5.8f,2.6f);
        public bool HasService=>State.Temporary.Space==StableIds.Encounter||State.Temporary.Space==WorldGraph.Regulator;
        public bool Interact()
        {
            if(disposed||Paused||Defeated)return false;V p=Combat.Player.Position;
            if(PendingArchivePrompt!=ArchivePrompt.None)return false;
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
                if(State.Temporary.Space!=WorldGraph.Regulator||State.AirRestored||servicePrimed)return RestoreService();
                if(!Combat.Completed){Emit("restoration.rejected","encounter unresolved");return false;}
                if(Combat.Heart.Location==HeartLocation.Frame)return Combat.Request(CommandKind.Transfer,"Fuelle");
                if(ReferenceEquals(Combat.Heart.Host,Combat.Bellows))return Combat.Request(CommandKind.Order);return false;
            }
            foreach(var edge in Connections)if(edge.From==State.Temporary.Space&&V.Distance(p,edge.Door)<DoorUseRadius){
                var prompt=ArchiveDoorPrompt(edge);
                if(prompt==ArchivePrompt.None)return Travel(edge.To);
                PendingArchivePrompt=prompt;Emit("archive.prompt",prompt.ToString());return true;
            }return false;
        }
        public bool AtDoor {get{if(ArchiveInteractionAvailable||ExpeditionInteractionAvailable||TesituraInteractionAvailable||LatidoVivo&&PulsoInspectionAvailable||CosturaInteractionAvailable||EvolutionInteractionAvailable||FinalInteractionAvailable||EcosInteractionAvailable||ExpansionInteractionAvailable||VinculoInteractionAvailable)return true;if(HasService&&V.Distance(Combat.Player.Position,ServicePosition)<1.1f)return true;foreach(var c in Connections)if(c.From==State.Temporary.Space&&V.Distance(Combat.Player.Position,c.Door)<DoorUseRadius)return true;return false;}}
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
        public string Objective=>Tesitura?TesituraObjective:Costura?CosturaObjective:Evolution?EvolutionObjective:FinalCampaign?FinalObjective:Ecos?EcosObjective:Expansion?ExpansionObjective:FoundryCampaign?FoundryObjective:VinculoAdventure?VinculoObjective:Despertar?DespertarObjective:Safe?"Elige equipo y explora el Lavadero. El progreso confirmado permanece.":State.Temporary.Space==StableIds.Encounter?(State.Restored?"Alumbrado activo. Este: galerÃ­a; oeste: Patio.":"Despeja la entrada. E en control Ã¡mbar noreste: restaura alumbrado."):State.Temporary.Space==WorldGraph.Regulator?(State.AirRestored?"VentilaciÃ³n activa. Regresa por galerÃ­a y usa su paso sur.":Combat.Completed?"E junto al Fuelle: prestar; despuÃ©s E o F: arrancar. Recuperar antes cancela.":"Despeja ventilaciÃ³n. DespuÃ©s arranca el Fuelle para restaurar el servicio."):State.Temporary.Space==StableIds.Beyond?(State.AirRestored?"Sur: paso de servicio abierto, atajos al Patio y a la entrada.":"Este: ventilaciÃ³n. Su restauraciÃ³n abrirÃ¡ el paso sur y los atajos."):"Paso restaurado: oeste entrada; este galerÃ­a; sur Patio. Sin repoblar encuentros.";
        public void Dispose(){if(disposed)return;disposed=true;Combat.Close();repository.Dispose();Emit("session.closed");Changed=null;}
    }
}

