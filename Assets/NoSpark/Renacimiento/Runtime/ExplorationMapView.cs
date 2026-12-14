using System;
using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    // Stateless projection of the existing session. Positions are schematic, never world coordinates.
    public static class ExplorationMapView
    {
        public enum PassageState { Conditioned, CombatBlocked, Permitted, LocalOpen, TemporarilyBlocked }

        public static PassageState Passage(GameSession session, Connection edge)
        {
            if (!session.RouteOpen(edge)) return PassageState.Conditioned;
            if (edge.From != session.State.Temporary.Space) return PassageState.Permitted;
            if (!session.FoundryExpedition) return PassageState.LocalOpen;
            return session.DoorInteractionBlock(edge) switch
            {
                DoorAccessBlock.Combat => PassageState.CombatBlocked,
                DoorAccessBlock.None => PassageState.LocalOpen,
                _ => PassageState.TemporarilyBlocked
            };
        }

        // Read the current interaction's availability without applying its proximity test.
        public static (V position, string label, bool active) InteriorAction(GameSession session)
        {
            if (!session.ArchiveRun) return default;
            if (session.ClosingEdition)
            {
                if (session.TowerSignal) return (GameSession.TowerCall, "Brais · banco sureste", true);
                if (session.Ending==StoryEnding.Fight) return (session.Combat.TowerTarget,"Anclaje",true);
                if (session.LoomReady) return (GameSession.LoomPosition, "Instala la Gemela", true);
                if (session.ReaderReady) return (GameSession.ArchiveReaderPosition, "Instala en el lector", true);
                if (session.ReturnBenchAvailable) return (GameSession.ReturnBench, "Instala en el banco", true);
                if (session.WorksExit != null) return default;
            }
            var refuge = session.RefugeAction;
            if (refuge.label != null) return (refuge.position, refuge.label, true);
            if (session.TramaOrientationEdition && session.State.Temporary.Space == WorldGraph.Delivery)
            {
                var orientation = session.PatioOrientation;
                return (orientation.position, orientation.label, orientation.active);
            }
            if (session.ArchiveReturnVisible)
            {
                if (session.ArchiveSiraObjective)
                    return (GameSession.ArchiveReturnSiraPosition, "Habla con Sira junto a la mesa", true);
                if (session.ArchiveReturnResolved)
                    return (GameSession.ArchiveReturnSiraPosition, "Sira · junto a la mesa", false);
            }
            if(session.PathsEdition&&session.State.Temporary.Space==WorldGraph.PathsSeedroom&&
                session.Combat.Completed&&!session.State.PathsPlantsSafe)
                return (GameSession.PathsTray,"Libera la bandeja de plantones",true);
            if (session.WindControlAvailable) return (GameSession.WindControl,"Tensa el paño de señales",true);
            if (session.IrrigationValveAvailable) return (GameSession.IrrigationValve, "Abre la válvula de riego", true);
            if (session.FirstDeliveryDeskAvailable) return (GameSession.FirstDeliveryDesk, "Entrega el sobre en el banco", true);
            if (session.DistributionTableAvailable) return (GameSession.DistributionTable, "Pon en marcha la mesa", true);
            if (session.DispatchReceiverAvailable) return (GameSession.DispatchReceiver, "Entrega el saco en la baliza", true);
            if (session.ReturnPickupAvailable) return (GameSession.ReturnPickup, "Recoge el carrete", true);
            if (session.ReturnBenchAvailable) return (GameSession.ReturnBench, "Conecta la compuerta", true);

            string room = session.State.Temporary.Space;
            if (session.GuidedTwinOfferAvailable)
                return (GameSession.TwinPosition, "Recoge la Aguja Gemela", true);
            if (!session.Combat.Completed) return default;
            if (room == StableIds.Encounter && !session.State.Restored)
                return (session.ServicePosition, "Confirma el alumbrado", true);
            var ventilation = session.ExpeditionVentilationAction;
            if (ventilation.label != null) return (ventilation.position, ventilation.label, true);
            if (room == WorldGraph.Canal && !session.CanalFlowRestored)
                return (GameSession.CanalWheelPosition, "Abre la rueda del Canal", true);
            if (session.ArchiveSpoolOffer)
                return (GameSession.ArchiveSpoolPosition, "Recoge el Carrete de latón", true);
            return default;
        }

        public static Connection UsefulExit(GameSession session)
        {
            if (InteriorAction(session).active) return null;
            return session.ExpeditionNextDoor;
        }

        public static bool DispatchChoices(GameSession session) => session.ArchiveRun &&
            session.State.Temporary.Space == WorldGraph.DistributionRoom &&
            session.DistributionReady && !session.DispatchComplete;

        public static string ObjectiveDestination(GameSession session, Connection next, bool localAction)
        {
            string room = session.State.Temporary.Space;
            if (localAction) return room;
            if (DispatchChoices(session) || next?.To == WorldGraph.DispatchWalk) return WorldGraph.DispatchDock;
            if (next == null) return null;
            if (next.To == WorldGraph.Beds) return Known(session,WorldGraph.Head) ? WorldGraph.Head : next.To;
            if (next.To == WorldGraph.FirstDeliveryHall && Known(session,WorldGraph.FirstDeliveryAntechamber))
                return WorldGraph.FirstDeliveryAntechamber;
            if (session.DispatchComplete && next.To == WorldGraph.FirstDeliveryAntechamber && Known(session,WorldGraph.Delivery))
                return WorldGraph.Delivery;
            return next.To;
        }

        public static bool Visited(GameSession s,string id)=>WorldGraph.Has(s.State.DiscoveredSpaces,id);
        // C08's initial snapshot marks three destinations as known before entering them.
        // Keep the original Visited/Known projection for the minimap and all other consumers.
        internal static bool C08Visited(GameSession session, string room)
        {
            var state = session.State;
            if (room == state.Temporary.Space) return true;
            if (!Visited(session,room)) return false;

            if (room == WorldGraph.FoundryEntry || room == StableIds.Beyond)
            {
                bool foundryApproach = state.ExpeditionCount > 0 ||
                    WorldGraph.C08Sector(state.Temporary.Space) == FoundrySector.Foundry ||
                    Array.Exists(state.DiscoveredSpaces,id => id != WorldGraph.FoundryEntry &&
                        WorldGraph.C08Sector(id) == FoundrySector.Foundry);
                return foundryApproach || room == StableIds.Beyond &&
                    (state.GalleryVisitConfirmed || Visited(session,WorldGraph.Regulator));
            }

            return room != StableIds.Encounter || WorldGraph.Has(state.ClearedSpaces,room);
        }

        public static bool Hidden(Connection e,GameSession s)=>
            WorldGraph.RefugeEdge(e)&&!s.State.AtrioReunited ||e.Id==WorldGraph.ReturnShortcut+".vuelta"&&!s.RouteOpen(e) ||s.ArchiveRun&&((e.RequiredRoute==WorldGraph.FirstDeliveryRoute&&!s.FirstDeliveryStarted)||(e.RequiredRoute==WorldGraph.FirstDeliveryReturn&&e.From==WorldGraph.Delivery&&!s.FirstDeliveryClosed))||e.RequiredRoute==WorldGraph.CanalAccess&&!s.RouteOpen(e)||(e.Id.StartsWith("final.retorno",StringComparison.Ordinal)||e.Id.StartsWith("final.patio",StringComparison.Ordinal))&&!WorldGraph.Has(s.State.Restorations,e.RequiredRoute)||(WorldGraph.EvolutionFact(e.RequiredRoute)||e.RequiredRoute==WorldGraph.SecretPath||e.RequiredRoute==WorldGraph.WaterPost||e.RequiredRoute==WorldGraph.EchoSira||e.RequiredRoute==WorldGraph.EchoService)&&!WorldGraph.Has(s.State.Restorations,e.RequiredRoute);
        public static bool Known(GameSession s,string id)
        {
            if(Visited(s,id))return true;
            foreach(var e in s.Connections)if(e.To==id&&Visited(s,e.From)&&!Hidden(e,s))return true;
            return false;
        }
        public static string District(string id)=>WorldGraph.RefugeSpace(id)?"Refugios":WorldGraph.AtrioSpace(id)?"Atrio":WorldGraph.VigiliaSpace(id)?"Vigilia":WorldGraph.PathsSpace(id)?WorldGraph.PathsGardenSpace(id)?"Hondonada":"Mojones":(WorldGraph.CosturaSpace(id)||WorldGraph.TesituraSpace(id))?"La Costura":WorldGraph.EvolutionSpace(id)?WorldGraph.Label(id).Split('·')[0].Trim().Replace("ó","o"):WorldGraph.FinalSpace(id)?"Corazon":WorldGraph.EcosSpace(id)?"Archivo":id==WorldGraph.Canal?"Canal":id==StableIds.Bank?"Patio":id.StartsWith("world.foundry",StringComparison.Ordinal)?"Fundicion":WorldGraph.ViveroSpace(id)?"Vivero":WorldGraph.ExpansionSpace(id)?"Embalse":"Lavadero";
        public static Vector2 Slot(int i)=>i<5?new Vector2(i,0):i<11?new Vector2(i-5,1):i<14?new Vector2(i-11,2):new Vector2(i-14,3);
        public static string Label(GameSession s,string id)=>Visited(s,id)?WorldGraph.Label(id):Known(s,id)?"Sala conocida\nsin visitar":"";
        static string HistoricalRequirement(Connection e)=>e.RequiredRoute==WorldGraph.East?"alumbrado":e.RequiredRoute==WorldGraph.Shortcuts?"aire":e.RequiredRoute==WorldGraph.OvenRoute?"corriente del horno":e.RequiredRoute==WorldGraph.MainRoute?"circuito":e.RequiredRoute==WorldGraph.FoundryShortcut||e.RequiredRoute==WorldGraph.InternalShortcut?"calor y retorno":e.RequiredRoute==WorldGraph.Conduit?"acople":e.RequiredRoute==WorldGraph.Gate?"compuerta":e.RequiredRoute==WorldGraph.Crossing?"pasarela":e.RequiredRoute==WorldGraph.Water?"agua":e.RequiredRoute==WorldGraph.Irrigation?"riego":"servicio pendiente";
        public static string Requirement(Connection e){
            if(e.RequiredRoute==WorldGraph.RefugeEntry)return "hojas del Atrio cotejadas";
            if(e.RequiredRoute==WorldGraph.RefugeGardenEntry)return "copia de Elba entregada a Mara";
            if(e.RequiredRoute==WorldGraph.RefugeSewingExit)return "registro de plazas acordado";
            if(e.RequiredRoute==WorldGraph.RefugeGardenExit)return "bancal del umbral abierto";
            if(e.RequiredRoute==WorldGraph.RefugeSluiceExit)return "turno de agua fijado";
            if(e.RequiredRoute==WorldGraph.RefugeBridgeExit)return "señal de relevo izada";
            if(e.RequiredRoute==WorldGraph.AtrioEntryGate)return "el Atrio está anotado por Sira";
            if(e.RequiredRoute==WorldGraph.AtrioUpperGate)return "hojas de relevo cotejadas";
            if(e.RequiredRoute==WorldGraph.AtrioOrchardGate)return "matriz de los relevos recuperada";
            if(e.RequiredRoute==WorldGraph.VigiliaLowerAccess)return "calco de las Lucernas leído";
            if(e.RequiredRoute==WorldGraph.VigiliaUpperAccess)return "Cornisa de la Cantera abierta";
            if(e.RequiredRoute==WorldGraph.VigiliaPass)return "Sala de la Bisagra despejada";
            if(e.RequiredRoute==WorldGraph.VigiliaReturnGate)return "registro de evacuación leído";
            if(e.RequiredRoute==WorldGraph.PathsAccess)return "rebosadero abierto";
            if(e.RequiredRoute==WorldGraph.PathsShortcutGate)return "postigo levantado desde la Galería";
            if(e.RequiredRoute==WorldGraph.PathsQuarryGate)return "deslinde despejado";
            if(e.RequiredRoute==WorldGraph.PathsGardenGate)return "plantones de Mara recuperados";
            if(e.Id.StartsWith("costura.guardian",StringComparison.Ordinal))return "acuerdo local y confirmación enviada";
            if(e.Id.StartsWith("costura.lavadero",StringComparison.Ordinal))return "marcas cotejadas y aire";
            if(e.Id.StartsWith("costura.acuerdo",StringComparison.Ordinal))return "pantallas despejadas";
            if(e.Id.StartsWith("costura.continua",StringComparison.Ordinal))return "dos entregas fijadas";
            if(e.RequiredRoute==WorldGraph.CosturaH1)return "usos del remiendo relacionados";
            if(e.RequiredRoute==WorldGraph.CosturaH3)return "huellas de apoyo cotejadas y acuerdo";
            if(e.RequiredRoute==WorldGraph.CosturaClue)return "marcas cotejadas";
            if(e.RequiredRoute==WorldGraph.CosturaRelay)return "taller en servicio";
            if(e.RequiredRoute==WorldGraph.CosturaDistribution)return "reparto local confirmado";
            if(e.RequiredRoute==WorldGraph.CosturaAccord)return "acuerdo de Nara y Sira";
            if(e.RequiredRoute==WorldGraph.ArchiveDone)return "completar la incursión";
            if(e.RequiredRoute==WorldGraph.FirstDeliveryRoute)return "Sira ha entregado el primer sobre";
            if(e.RequiredRoute==WorldGraph.DispatchDelivered)return "envío entregado y baliza encendida";
            if(e.RequiredRoute==WorldGraph.ReturnChosen)return "recoger el carrete del Taller";
            if(e.RequiredRoute==WorldGraph.ReturnInstalled)return "instalar el carrete y despejar la compuerta";
            if(e.RequiredRoute==WorldGraph.DistributionRestored)return "mesa de distribución en marcha";
            if(e.RequiredRoute==WorldGraph.FirstDeliveryReturn)return "precinto del primer reparto";
            if(e.RequiredRoute==WorldGraph.EchoTurn)return "turno verificado";
            if(e.RequiredRoute==WorldGraph.EchoRecord)return "registro recuperado";
            if(e.RequiredRoute==WorldGraph.EchoPermit)return "autorización local";
            if(e.RequiredRoute==WorldGraph.EchoSira)return "cotejo de Sira";
            if(e.RequiredRoute==WorldGraph.EchoSent)return "confirmación enviada";
            if(e.RequiredRoute==WorldGraph.EchoService)return "Archivo en servicio";
            return HistoricalRequirement(e);
        }
        public static List<string> ReturnPath(GameSession s)
        {
            var queue=new Queue<string>();var previous=new Dictionary<string,string>();string start=s.State.Temporary.Space;queue.Enqueue(start);previous[start]=null;
            while(queue.Count>0){string from=queue.Dequeue();if(from==StableIds.Bank)break;foreach(var e in s.Connections)if(e.From==from&&Visited(s,e.To)&&s.RouteOpen(e)&&!Hidden(e,s)&&!previous.ContainsKey(e.To)){previous[e.To]=from;queue.Enqueue(e.To);}}
            var path=new List<string>();if(!previous.ContainsKey(StableIds.Bank))return path;for(string id=StableIds.Bank;id!=null;id=previous[id])path.Insert(0,id);return path;
        }
        public static string ReturnHint(GameSession s)
        {
            var path=ReturnPath(s);if(path.Count==1)return "Patio \u00B7 est\u00E1s en el refugio";
            if(path.Count==0)return "Patio \u00B7 a\u00FAn no hay un regreso conocido y abierto";
            foreach(var e in s.Connections)if(e.From==path[0]&&e.To==path[1])return "Regreso al Patio: "+WorldGraph.Direction(e)+" a "+WorldGraph.Label(path[1])+" \u00B7 "+(path.Count-1)+" pasos conocidos"+(s.Calm||s.Combat.Completed?"":" \u00B7 despeja el encuentro antes de cruzar");
            return "";
        }
    }
}
