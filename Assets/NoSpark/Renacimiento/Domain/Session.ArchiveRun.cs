using System;

namespace NoSpark.Renacimiento
{
    public enum ArchivePrompt { None, Enter, Leave, Tool, ReturnPiece }

    public sealed partial class SaveData
    {
        internal const string ArchiveCampaignCompletion = "archive.campaign.completed";
        [System.Runtime.Serialization.OptionalField] public bool ArchiveSpool;
        [System.Runtime.Serialization.OptionalField] public bool FirstDeliveryStarted;
        [System.Runtime.Serialization.OptionalField] public bool FirstDeliveryClosed;
        public bool ArchiveSnapshot => Content==WorldGraph.ArchiveRunContent;

        bool ValidArchiveProgress()
        {
            if(!Irrigated || !WorldGraph.Has(DiscoveredSpaces,WorldGraph.EchoTurns))return false;
            bool inside=WorldGraph.ArchiveRoom(Temporary.Space);
            if(inside && !WorldGraph.Has(DiscoveredSpaces,Temporary.Space))return false;
            bool done=WorldGraph.Has(Restorations,WorldGraph.ArchiveDone);
            if(done!=WorldGraph.Has(ClearedSpaces,WorldGraph.EchoDepot))return false;
            if(ArchiveSpool&&(!inside||WorldGraph.Has(Restorations,WorldGraph.ArchiveRepair)||
                !WorldGraph.Has(DiscoveredSpaces,WorldGraph.EchoWorkshop)))return false;
            if((done||WorldGraph.Has(Restorations,WorldGraph.ArchiveRepair))&&
                !WorldGraph.Has(DiscoveredSpaces,WorldGraph.EchoWorkshop))return false;
            if(FirstDeliveryStarted&&!done)return false;
            if(!FirstDeliveryStarted&&Array.Exists(DiscoveredSpaces,WorldGraph.FirstDeliverySpace))return false;
            if(WorldGraph.Has(DiscoveredSpaces,WorldGraph.FirstDeliveryAntechamber)&&
                !WorldGraph.Has(ClearedSpaces,WorldGraph.FirstDeliveryHall))return false;
            if(FirstDeliveryClosed&&(!FirstDeliveryStarted||!WorldGraph.Has(ClearedSpaces,WorldGraph.FirstDeliveryAntechamber)))return false;
            bool distributionVisited = WorldGraph.Has(DiscoveredSpaces, WorldGraph.DistributionRoom);
            if (distributionVisited && !FirstDeliveryClosed) return false;
            if (WorldGraph.Has(Restorations, WorldGraph.DistributionRestored) &&
                (!distributionVisited || !WorldGraph.Has(ClearedSpaces, WorldGraph.DistributionRoom))) return false;
            bool dockVisited = WorldGraph.Has(DiscoveredSpaces, WorldGraph.DispatchDock);
            if ((dockVisited || WorldGraph.Has(DiscoveredSpaces,WorldGraph.DispatchWalk)) &&
                !WorldGraph.Has(Restorations,WorldGraph.DistributionRestored)) return false;
            bool dispatched=WorldGraph.Has(Restorations,WorldGraph.DispatchDelivered);
            if (dispatched && (!dockVisited || !WorldGraph.Has(ClearedSpaces,WorldGraph.DispatchDock))) return false;
            bool workshop=WorldGraph.Has(DiscoveredSpaces,WorldGraph.ReturnWorkshop);
            bool sluice=WorldGraph.Has(DiscoveredSpaces,WorldGraph.ReturnSluice);
            bool piece=WorldGraph.Has(Restorations,WorldGraph.ReturnPiece);
            bool kept=WorldGraph.Has(Restorations,WorldGraph.ReturnKept);
            bool installed=WorldGraph.Has(Restorations,WorldGraph.ReturnInstalled);
            bool sluiceCleared = WorldGraph.Has(ClearedSpaces,WorldGraph.ReturnSluice);
            bool completed = WorldGraph.Has(Restorations,ArchiveCampaignCompletion);
            bool carried = WorldGraph.Has(Restorations, ReturnInTransit);
            return (!carried || piece && sluice && !kept && !installed) &&
                (!completed || dispatched && (kept || installed || carried) && sluiceCleared) &&
                (!(workshop || sluice) || dispatched) &&
                (!piece || workshop && WorldGraph.Has(ClearedSpaces,WorldGraph.ReturnWorkshop)) &&
                (!(kept || installed) || piece) && !(kept && installed) && (!sluice || kept || installed || carried) &&
                (!sluiceCleared || sluice);
        }
    }

    public sealed partial class GameSession
    {
        public bool ArchiveRun { get; }
        public bool InsideArchive => ArchiveRun&&WorldGraph.ArchiveRoom(State.Temporary.Space);
        public bool ArchiveFinished => ArchiveRun&&WorldGraph.Has(State.Restorations,WorldGraph.ArchiveDone);
        public bool ArchiveRestoredReader => ArchiveRun&&WorldGraph.Has(State.Restorations,WorldGraph.ArchiveRepair);
        public bool FirstDeliveryStarted => ArchiveRun&&State.FirstDeliveryStarted;
        public bool FirstDeliveryClosed => ArchiveRun&&State.FirstDeliveryClosed;
        public bool DistributionReady => ArchiveRun && WorldGraph.Has(State.Restorations,WorldGraph.DistributionRestored);
        public bool DispatchComplete => ArchiveRun && WorldGraph.Has(State.Restorations,WorldGraph.DispatchDelivered);
        public bool ReturnPieceFound => WorldGraph.Has(State.Restorations,WorldGraph.ReturnPiece);
        public bool ReturnGateInstalled => WorldGraph.Has(State.Restorations,WorldGraph.ReturnInstalled);
        public bool ReturnPieceKept => WorldGraph.Has(State.Restorations,WorldGraph.ReturnKept);
        public bool ReturnDecisionMade => ReturnGateInstalled || ReturnPieceKept;
        public bool ReturnBounce => (ReturnPieceKept || ClosingEdition && ReturnGateInstalled) && WorldGraph.ReturnSpace(State.Temporary.Space) && !State.Temporary.PiercingNeedle;
        public static readonly V ReturnPickup=new V(-5.2f,1.15f), ReturnBench=new V(-2.65f,1.65f);
        bool InClearedReturnWorkshop => State.Temporary.Space==WorldGraph.ReturnWorkshop && Combat.Completed;
        public bool ReturnPickupAvailable => InClearedReturnWorkshop && !ReturnPieceFound;
        bool ReturnPickupNear => ReturnPickupAvailable && V.Distance(Combat.Player.Position,ReturnPickup)<1.15f;
        public bool ReturnBenchAvailable => InClearedReturnWorkshop && ReturnPieceFound && (ClosingEdition ? !ReturnGateInstalled : !ReturnDecisionMade);
        bool ReturnBenchNear => ReturnBenchAvailable && V.Distance(Combat.Player.Position,ReturnBench)<1.2f;
        public static readonly V DispatchReceiver = new V(8.4f,2.2f);
        public bool DispatchReceiverAvailable => DistributionReady && !DispatchComplete &&
            State.Temporary.Space==WorldGraph.DispatchDock && Combat.Completed;
        bool DispatchReceiverNear => DispatchReceiverAvailable && V.Distance(Combat.Player.Position,DispatchReceiver)<1.25f;
        public static string DispatchRouteHint(string edge) =>
            edge==WorldGraph.ReturnAccess ? "Taller · sigue la luz de la baliza" :
            edge==WorldGraph.ReturnPass ? "Compuerta · Rondador y Tensor" :
            edge==WorldGraph.ReturnShortcut ? "Atajo hidráulico al Patio" :
            edge==WorldGraph.ReturnPass+".vuelta" ? "Regreso por el Embarcadero" :
            edge==WorldGraph.DispatchDirect ? "Paso directo · muelle expuesto" :
            edge==WorldGraph.DispatchDetour ? "Rodeo · entrada tras el mamparo" :
            edge==WorldGraph.DispatchCovered ? "Embarcadero · entrada cubierta" :
            edge==WorldGraph.DispatchDirect+".vuelta" ? "Regreso · Mesa de distribución" : null;
        public static readonly V DistributionTable = new V(8.5f,-1.35f);
        public bool DistributionTableAvailable => ArchiveRun && FirstDeliveryClosed && !DistributionReady &&
            State.Temporary.Space==WorldGraph.DistributionRoom && Combat.Completed;
        bool DistributionTableNear => DistributionTableAvailable && V.Distance(Combat.Player.Position,DistributionTable)<1.25f;
        public string FirstDeliveryVariant => ArchiveRestoredReader
            ? "Sello del lector · marca azul hacia la Antesala del Telar"
            : "Indicación manuscrita · hilo rojo hacia la Antesala del Telar";
        public bool ArchiveRetreat(Connection edge)=>InsideArchive&&edge?.Id==WorldGraph.ArchiveExit&&!ArchiveFinished;
        public bool ArchiveSpoolOffer => InsideArchive&&State.Temporary.Space==WorldGraph.EchoWorkshop&&!State.ArchiveSpool&&!ArchiveRestoredReader;
        public ArchivePrompt PendingArchivePrompt { get; private set; }
        public static readonly V ArchiveSpoolPosition=new V(-4.1f,1.4f), ArchiveReaderPosition=new V(6,1.9f);
        public string SpaceLabel(string id)=>ArchiveRun?WorldGraph.ArchiveLabel(id):WorldGraph.Label(id);
        public string DoorDestination(Connection edge)
        {
            string dungeon=DungeonAccessName(edge);
            if(dungeon!=null)return "Mazmorra · "+dungeon;
            if (ArchiveRun && edge.Id == WorldGraph.ArchiveEntry)
                return TramaOrientationEdition ? WorldGraph.ArchiveName : "Mazmorra · " + WorldGraph.ArchiveName;
            return SpaceLabel(edge.To);
        }
        public static readonly V ArchiveReturnSiraPosition=new V(-7.9f,3.35f);
        public bool ArchiveReturnVisible => ArchiveFinished&&State.Temporary.Space==WorldGraph.Delivery;
        public bool ArchiveReturnResolved => CanCrossWorkshop &&
            WorldGraph.Has(State.ClearedSpaces,WorldGraph.ReturnSluice);
        public bool ArchiveCampaignCompleted => ArchiveRun && WorldGraph.Has(State.Restorations,SaveData.ArchiveCampaignCompletion);
        public bool ArchiveSiraObjective => ArchiveReturnVisible && !ArchiveCampaignCompleted &&
            (!FirstDeliveryStarted || DispatchComplete);
        public string ArchiveReturnReading => ArchiveReturnResolved && DeliveryEdition ? RepartoSiraReading :
            ArchiveReturnResolved ? ReturnGateInstalled ? "Sira: Oí abrirse la compuerta. El agua ya trae el retorno bajo el Patio."
                : "Sira: El carrete te sirvió en la compuerta. Dejé libre el paso por el Embarcadero."
            : DispatchComplete
            ? "Sira: Ya llegó el acuse del Embarcadero. Jun puede avisar a los destinatarios."
            : DistributionReady
            ? "Sira: Lleva el saco de Jun al Embarcadero por la Antesala y la Mesa. Vuelve por la Mesa y baja al Patio."
            : FirstDeliveryClosed ? "Sira: El precinto abrió la mesa de distribución. Toma el paso de vuelta a la Antesala y sube al norte."
            : ArchiveRestoredReader
            ?"Sira: El lector estampa el destino. Jun ya recibe los sobres marcados."
            :"Sira: El lector sigue sin carrete. Marco los destinos a mano para Jun.";

        public static readonly V FirstDeliveryDesk=new V(6.15f,2.25f);
        public V FirstDeliveryGuide => ArchiveRestoredReader ? new V(-2.8f,2.15f) : new V(-2.8f,-3.3f);
        public bool FirstDeliveryDeskAvailable => FirstDeliveryStarted&&!FirstDeliveryClosed&&
            State.Temporary.Space==WorldGraph.FirstDeliveryAntechamber&&Combat.Completed;
        bool FirstDeliveryDeskNear => FirstDeliveryDeskAvailable && V.Distance(Combat.Player.Position,FirstDeliveryDesk)<1.2f;
        bool ArchiveToolNear(V p)=>ArchiveSpoolOffer&&V.Distance(p,ArchiveSpoolPosition)<1.1f;
        bool ArchiveReaderNear(V p)=>InsideArchive&&State.Temporary.Space==WorldGraph.EchoWorkshop&&
            State.ArchiveSpool&&V.Distance(p,ArchiveReaderPosition)<1.1f;
        bool ArchiveSiraNear=>ArchiveReturnVisible&&V.Distance(Combat.Player.Position,ArchiveReturnSiraPosition)<1.2f;
        bool ArchiveInteractionAvailable=>ArchiveToolNear(Combat.Player.Position)||ArchiveReaderNear(Combat.Player.Position)||ArchiveSiraNear||FirstDeliveryDeskNear||DistributionTableNear||DispatchReceiverNear||ReturnPickupNear||ReturnBenchNear||RepartoInspectionNear;
        string ArchiveToolContext=>ReturnPickupNear?"E · recoger el carrete de retorno":ReturnBenchNear?"E / X · instalar el Carrete de retorno":DispatchReceiverNear?"E · entregar el saco de Jun":DistributionTableNear?"E · poner en marcha la mesa":FirstDeliveryDeskNear?"E · entregar el sobre en la Antesala del Telar":ArchiveSiraNear?"E · hablar con Sira":ArchiveToolNear(Combat.Player.Position)?"E · recoger el Carrete de latón":ArchiveReaderNear(Combat.Player.Position)?"E / X · instalar el Carrete de latón": "E · leer "+RepartoInspectionLabel;

        bool TryArchiveTool(out bool handled)
        {
            handled=false;
            if(!ArchiveInteractionAvailable)return false;
            if (ReturnPickupNear)
            {
                var found=State.Copy();
                found.Restorations=WorldGraph.Add(found.Restorations,WorldGraph.ReturnPiece);
                found.Temporary.Integrity=Combat.Integrity.Value;
                handled=Commit(found);
                if (handled) Emit("archive.return.piece","Carrete de retorno recogido. El banco está junto al soporte.");
                return true;
            }
            if (ReturnBenchNear)
            {
                PendingArchivePrompt=ArchivePrompt.ReturnPiece;
                Emit("archive.prompt","return-piece");
                handled=true;
                return true;
            }
            if (DispatchReceiverNear)
            {
                var nextDispatch = State.Copy();
                nextDispatch.Restorations = WorldGraph.Add(nextDispatch.Restorations,WorldGraph.DispatchDelivered);
                nextDispatch.Temporary.Integrity = Combat.Integrity.Value;
                handled = Commit(nextDispatch);
                if (handled) Emit("archive.dispatch.delivered","Saco recibido. La baliza encendida señala el Taller de la compuerta al este.");
                return true;
            }
            if (DistributionTableNear)
            {
                var distribution = State.Copy();
                distribution.Restorations = WorldGraph.Add(distribution.Restorations, WorldGraph.DistributionRestored);
                distribution.Temporary.Integrity = Combat.Integrity.Value;
                handled = Commit(distribution);
                if (handled) Emit("archive.distribution.ready","La mesa gira. Los destinos salen hacia Jun y Sira. Regresa por el sur.");
                return true;
            }
            if(FirstDeliveryDeskNear)
            {
                var nextDelivery=State.Copy();
                nextDelivery.FirstDeliveryClosed=true;
                nextDelivery.Temporary.Integrity=Combat.Integrity.Value;
                handled=Commit(nextDelivery);
                if(handled)Emit("archive.delivery.closed",ArchiveRestoredReader
                    ? "El sello abre el precinto. Se enciende el regreso al sur."
                    : "La nota queda en el registro. Se enciende el regreso al sur.");
                return true;
            }
            if(ArchiveSiraNear)
            {
                if(!FirstDeliveryStarted)
                {
                    var deliveryState=State.Copy();deliveryState.FirstDeliveryStarted=true;deliveryState.Temporary.Integrity=Combat.Integrity.Value;
                    handled=Commit(deliveryState);
                    if(handled)Emit("archive.delivery.started",FirstDeliveryVariant);
                    return true;
                }
                if (ArchiveReturnResolved && !ArchiveCampaignCompleted)
                {
                    var completed = State.Copy();
                    completed.Restorations = WorldGraph.Add(completed.Restorations,SaveData.ArchiveCampaignCompletion);
                    completed.Temporary.Integrity = Combat.Integrity.Value;
                    if (!Commit(completed)) return true;
                    Emit(SaveData.ArchiveCampaignCompletion,ReturnGateInstalled?"instalar":ReturnPieceKept?"conservar":"pendiente");
                }
                Emit("archive.return.read",ArchiveReturnReading);
                handled=true;
                return true;
            }
            if(RepartoInspectionNear && !ArchiveReaderNear(Combat.Player.Position))
            {
                Emit("archive.reparto.inspect",RepartoInspectionText);
                handled=true;
                return true;
            }
            if(ArchiveReaderNear(Combat.Player.Position))
            {
                PendingArchivePrompt=ArchivePrompt.Tool;
                Emit("archive.prompt","tool");
                handled=true;
                return true;
            }
            var next=State.Copy();
            next.ArchiveSpool=true;
            next.Temporary.Integrity=Combat.Integrity.Value;
            handled=Commit(next);
            if(handled){ApplyExpeditionLoadout();Emit("archive.spool","laton");}
            return true;
        }

        public ArchivePrompt ArchiveDoorPrompt(Connection edge)
        {
            if(!ArchiveRun||edge==null||!RouteOpen(edge))return ArchivePrompt.None;
            if (DungeonAccessName(edge) != null || !TramaOrientationEdition && edge.Id == WorldGraph.ArchiveEntry)
                return ArchivePrompt.Enter;
            if(edge.Id==WorldGraph.ArchiveExit&&!ArchiveFinished)return ArchivePrompt.Leave;
            return ArchivePrompt.None;
        }

        public void ResolveArchivePrompt(bool accept,bool cancel=false)
        {
            var prompt=PendingArchivePrompt;
            if(prompt==ArchivePrompt.None||disposed||Paused)return;
            var selectedDoor=pendingArchiveDoor;
            pendingArchiveDoor=null;
            PendingArchivePrompt=ArchivePrompt.None;
            if(cancel||!accept&&(ClosingEdition||prompt!=ArchivePrompt.ReturnPiece)){Emit("archive.choice.cancel",prompt.ToString());return;}
            if (prompt==ArchivePrompt.ReturnPiece)
            {
                if (!ReturnBenchNear) return;
                var choice=State.Copy();
                if (ClosingEdition)
                    choice.Restorations=Array.FindAll(choice.Restorations,
                        fact => fact != WorldGraph.ReturnKept && fact != SaveData.ReturnInTransit);
                choice.Restorations=WorldGraph.Add(choice.Restorations,accept?WorldGraph.ReturnInstalled:WorldGraph.ReturnKept);
                choice.Temporary.Integrity=Combat.Integrity.Value;
                if (Commit(choice))
                {
                    ApplyExpeditionLoadout();
                    Emit("archive.return.choice",accept?"instalar":"conservar");
                    Emit("archive.return.effect",!accept?"Rebote activo en este tramo. Regreso por el Embarcadero.":
                        ArchiveReturnResolved?"Compuerta conectada. El atajo al Patio está abierto.":
                        "Compuerta conectada. Despeja la sala para abrir el atajo al Patio.");
                }
                return;
            }
            if(prompt==ArchivePrompt.Tool)
            {
                if(!ArchiveReaderNear(Combat.Player.Position))return;
                var next=State.Copy();
                next.ArchiveSpool=false;
                next.Temporary.ReaderBounce=ClosingEdition;
                next.Temporary.Integrity=Combat.Integrity.Value;
                next.Restorations=WorldGraph.Add(next.Restorations,WorldGraph.ArchiveRepair);
                if(Commit(next)){ApplyExpeditionLoadout();Emit("restoration.confirmed",WorldGraph.ArchiveRepair);}
                return;
            }
            if(selectedDoor==null || selectedDoor.From!=State.Temporary.Space ||
                V.Distance(Combat.Player.Position,selectedDoor.Door)>=DoorUseRadius ||
                ArchiveDoorPrompt(selectedDoor)!=prompt)return;
            if(TravelCore(selectedDoor.To,true)&&prompt==ArchivePrompt.Enter)
            {
                if(selectedDoor.Id==WorldGraph.ArchiveEntry)Emit("archive.started",WorldGraph.ArchiveName);
                else Emit("dungeon.entered",DungeonAccessName(selectedDoor));
            }
        }

        void UpdateArchiveTravel(SaveData next,Connection edge)
        {
            if(!ArchiveRun)return;
            if(ClosingEdition && edge.Id==WorldGraph.ReturnPass && !ReturnDecisionMade)
                next.Restorations=WorldGraph.Add(next.Restorations, SaveData.ReturnInTransit);
            if(WorldGraph.ArchiveRoom(edge.To))next.Content=WorldGraph.ArchiveRunContent;
            if(!WorldGraph.ArchiveRoom(edge.From)||WorldGraph.ArchiveRoom(edge.To))return;
            next.ArchiveSpool=false;
            next.Temporary.ReaderBounce=false;
            if(edge.Id!=WorldGraph.ArchiveExit||ArchiveFinished)return;
            next.ClearedSpaces=Array.FindAll(next.ClearedSpaces,id=>!WorldGraph.ArchiveRoom(id));
        }

        string ArchiveObjective()
        {
            if(!ArchiveRun||!State.Irrigated)return null;
            string reparto=RepartoObjective();
            if(reparto!=null)return reparto;
            switch(State.Temporary.Space)
            {
                case WorldGraph.Delivery:
                    if (FirstDeliveryStarted && !FirstDeliveryClosed) return "El primer reparto está abierto. Sigue la marca hacia la Galería del primer reparto.";
                    if (ArchiveCampaignCompleted) return ClosingEdition ? "Reparto completado. Sigue los paños del Alto." : "Campaña completada";
                    if (ArchiveReturnResolved) return "Vuelve con Sira junto a la mesa para cerrar el reparto.";
                    if (DispatchComplete) return "Sira tiene el acuse del Embarcadero. Habla con ella junto a la mesa.";
                    if (DistributionReady) return "Lleva el saco de Jun al Embarcadero de sobres. Noreste por la Antesala y la Mesa. Regreso por la Mesa y el sur de la Antesala.";
                    if (FirstDeliveryClosed) return "Lleva el reparto a la mesa. Vuelve a la Antesala por el paso del noreste.";
                    return ArchiveFinished ? (ArchiveRestoredReader?"Jun recibe sobres sellados por el lector. Habla con Sira junto a la mesa.":"Habla con Sira junto a la mesa. Tiene un sobre marcado a mano.") :
                        "Jun señala la tubería al noroeste. Alimenta la Casa de las Fichas.";
                case WorldGraph.EchoTurns: return Combat.Completed?"Taller al este. La salida oeste permite abandonar la incursión.":Combat.CasaTurnos
                    ? "Despeja Turnos. La mesa baja cubre el cruce. El carril norte y el paso sur llevan al Taller."
                    : BrassArchiveEdition ? "Flanquea al Guardavía al replegarse. Las bocas del estante anuncian los piquetes." : "Sal del carril. Dispara de lado cuando se abran las placas del Guardavía.";
                case WorldGraph.EchoWorkshop: return ArchiveRestoredReader?"El lector ya marca los sobres. Cámara de lectura al este.":"Instala el Carrete de latón en el lector de Sira. Rebote seguirá activo durante esta incursión.";
                case WorldGraph.EchoDepot: return Combat.Completed?"La salida sur vuelve a Jun por el atajo.":BrassArchiveEdition ? "Recupera las fichas de salida. Esquiva los cajones y apunta a la bisagra cuando se abra." : "Lee el cable y la franja violeta. Cambia de lado o elimina primero la Cruceta.";
                case WorldGraph.FirstDeliveryHall: return Combat.Completed
                    ? "Este · Antesala del Telar. Lleva el sobre al banco de recepción."
                    : (ArchiveRestoredReader ? "Sello azul al norte. Sal del carril del Guardavía y dispara al recuperar el aliento."
                        : "La nota de Sira marca el hilo rojo. Sal de la cobertura cuando el Guardavía avise y busca el lateral.");
                case WorldGraph.FirstDeliveryAntechamber: return Combat.Completed
                    ? (FirstDeliveryClosed ? (DispatchComplete ? "Sur · vuelve con el acuse al Patio de sobres." : DistributionReady ? "Norte · Mesa de distribución. Allí eliges cómo entrar al Embarcadero." : "Norte · el sobre abrió el paso a la Mesa de distribución.") : "Entrega el sobre en el banco iluminado de la Antesala.")
                    : "Dos avisos escalonados cubren la Antesala. Cambia de blanco y cruza el hueco cuando la franja se apague.";
                case WorldGraph.DistributionRoom:
                    if (DispatchComplete) return "Sur · Antesala. Su salida sur te lleva a Sira en el Patio de sobres.";
                    if (DistributionReady) return "Embarcadero de sobres. Este · muelle expuesto. Norte · rodeo tras el mamparo. Regreso por esta mesa y la Antesala.";
                    return Combat.Completed ? "Pon en marcha la mesa iluminada al este." :
                        "Tensor y Cruceta se turnan. Sal de cada aviso y dispara durante la apertura.";
                case WorldGraph.DispatchWalk:
                    return "Este · Embarcadero de sobres. La pasarela desemboca detrás del mamparo.";
                case WorldGraph.DispatchDock:
                    if (DispatchComplete) return !ReturnDecisionMade
                        ? "Sigue la baliza al este hacia el Taller de la compuerta. Oeste · regreso por la Mesa y la Antesala."
                        : "Oeste · Mesa de distribución. Sur de la Antesala · Patio de sobres.";
                    
                    return Combat.Completed ? "Entrega el saco en la baliza apagada del este." :
                        Combat.Custodio!=null ? "Custodio de la baliza · sal de la estacha y busca el costado libre." :
                        "El Rondador busca tu flanco. Corta el aviso con una aguja o sal del carril cuando se lance.";
                case WorldGraph.ReturnWorkshop:
                    if (!Combat.Completed) return "Recupera el carrete. Sal de la cruz anunciada y alcanza la leva abierta.";
                    if (!ReturnPieceFound) return "Recoge el carrete que dejó la Cruceta.";
                    if (!ReturnGateInstalled) return "Instala el Carrete de retorno en el banco. Despeja la compuerta para abrir el atajo.";
                    return WorldGraph.Has(State.ClearedSpaces,WorldGraph.ReturnSluice)
                        ? "Oeste · Embarcadero. Vuelve por la Mesa y la Antesala."
                        : "Este · Compuerta de retorno.";
                case WorldGraph.ReturnSluice:
                    if (!Combat.Completed) return ReturnBounce
                        ? "Rondador y Tensor. La placa sur devuelve la aguja detrás del mamparo."
                        : "Rondador y Tensor. Rodea el mamparo por el norte para buscar la leva abierta.";
                    return ReturnGateInstalled ? "Compuerta en marcha. Este · atajo al Patio de sobres."
                        : "Oeste · vuelve al banco del Taller para conectar la compuerta.";
                default: return null;
            }
        }
    }
}
