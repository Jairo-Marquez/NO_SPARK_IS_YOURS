using System;

namespace NoSpark.Renacimiento
{
    public sealed partial class SaveData
    {
        public bool DownstreamSnapshot => Content == WorldGraph.DownstreamContent || ArchiveSnapshot;

        bool ValidDownstreamProgress()
        {
            if (!ValidDefenseProgress()) return false;
            if (!ExpeditionCanalFlow || !WorldGraph.Has(DiscoveredSpaces, WorldGraph.Delivery)) return false;
            foreach (string room in ClearedSpaces)
                if (WorldGraph.DownstreamSpace(room) && !WorldGraph.Has(DiscoveredSpaces,room)) return false;
            if (WorldGraph.DownstreamSpace(Temporary.Space) && !WorldGraph.Has(DiscoveredSpaces,Temporary.Space) ||
                WorldGraph.DownstreamSpace(Checkpoint) && !WorldGraph.Has(DiscoveredSpaces,Checkpoint)) return false;
            if (WorldGraph.Has(DiscoveredSpaces,WorldGraph.Head) && !WorldGraph.Has(ClearedSpaces,WorldGraph.Beds)) return false;
            return !Irrigated || WorldGraph.Has(ClearedSpaces,WorldGraph.Head);
        }
    }

    public sealed partial class GameSession
    {
        public bool Downstream { get; }
        public static readonly V IrrigationValve = new V(7.25f,1.75f);
        public static readonly V SeedTray = new V(2,2.2f);
        public static readonly V WaterGauge = new V(7.55f,2.82f);
        public static readonly V GraftRack = new V(6.8f,2.65f);

        string ViveroObservation(string room,V at)
        {
            if (!ViveroEdition) return "";
            if (room==WorldGraph.Delivery && V.Distance(at,WaterGauge)<1.08f)
                return State.Irrigated
                    ? "El agua levanta el flotador. Las tres bocas pueden formar cola para llenar sus bandejas."
                    : "Tres marcas grabadas reparten el caudal. El flotador descansa en la primera: aún no entra agua al ramal.";
            if (room==WorldGraph.Grafts && V.Distance(at,GraftRack)<1.08f)
                return "Las horquillas sostienen la unión hasta que prende. Jun deja los tallos del mismo lote en el peldaño con tres muescas.";
            return "";
        }

        internal static V ArrivalAt(Connection reverse, CombatWorld combat)
        {
            V inward=WorldGraph.DoorInward(reverse);
            V centered=WorldGraph.DoorArrival(reverse);
            V side=V.Perpendicular(inward)*.74f;
            float radius=combat.Player.Radius+.02f;
            bool Clear(V p)
            {
                if (combat.Footprint != null && !combat.Footprint.Contains(p,radius)) return false;
                var cover=combat.ExpeditionCover;
                if (cover.kind!=ExpeditionCoverKind.None && cover.footprint.Contains(p,radius)) return false;
                if (combat.HasCart && new Box(combat.CartPosition,combat.CartSize).Contains(p,radius)) return false;
                if (combat.Room!=null) return !Array.Exists(combat.Room.Solids,b=>b.Contains(p,radius));
                return !new Box(combat.CoverFirst,new V(1.2f,1)).Contains(p,radius) &&
                    !new Box(combat.CoverSecond,new V(1.2f,1)).Contains(p,radius);
            }
            if (Clear(centered)) return centered;
            if (Clear(centered+side)) return centered+side;
            if (Clear(centered-side)) return centered-side;
            V near=reverse.Door+inward*.42f;
            return Clear(near) ? near : combat.Footprint?.Entry ?? combat.Player.Position;
        }

        bool DownstreamRouteOpen(Connection edge)
        {
            if (!Downstream) return false;
            switch (edge.RequiredRoute)
            {
                case WorldGraph.CanalFlow: return CanalFlowRestored;
                case WorldGraph.Irrigation: return State.Irrigated;
                case WorldGraph.ArchiveDone: return ArchiveFinished;
                case WorldGraph.FirstDeliveryRoute: return FirstDeliveryStarted;
                case WorldGraph.FirstDeliveryReturn: return FirstDeliveryClosed;
                case WorldGraph.DistributionRestored: return DistributionReady;
                case WorldGraph.DispatchDelivered: return DispatchComplete;
                case WorldGraph.ReturnChosen: return CanCrossWorkshop;
                case WorldGraph.ReturnInstalled: return ReturnGateInstalled &&
                    ((!ClosingEdition && edge.From!=WorldGraph.Delivery) || WorldGraph.Has(State.ClearedSpaces,WorldGraph.ReturnSluice));
                case WorldGraph.GraftPass: return WorldGraph.Has(State.DiscoveredSpaces, WorldGraph.Grafts);
                default: return false;
            }
        }

        bool DownstreamTrip(Connection edge) => Downstream &&
            (WorldGraph.DownstreamSpace(edge.From) || WorldGraph.DownstreamSpace(edge.To));

        public bool IrrigationValveAvailable => Downstream && State.Temporary.Space == WorldGraph.Head &&
            Combat.Completed && !State.Irrigated;

        bool DownstreamInteractionAvailable => DownstreamInteraction != "";
        string DownstreamInteraction
        {
            get
            {
                if (!Downstream) return "";
                string room = State.Temporary.Space;
                V p = Combat.Player.Position;
                if (room == WorldGraph.Delivery && V.Distance(p, JunPosition) < 1.15f) return "E · hablar con Jun";
                if (room == WorldGraph.Grafts && V.Distance(p, SeedTray) < 1.15f) return "E · revisar la bandeja de injertos";
                if (IrrigationValveAvailable && V.Distance(p,IrrigationValve) < 1.15f)
                    return "E · abrir la válvula de riego";
                if (ViveroObservation(room,p)!="")
                    return room==WorldGraph.Grafts ? "E · examinar el bastidor de injerto" : "E · mirar el flotador";
                return "";
            }
        }

        bool TryDownstreamInteraction(out bool result)
        {
            result = false;
            if (!DownstreamInteractionAvailable) return false;
            string room = State.Temporary.Space;
            string observation=ViveroObservation(room,Combat.Player.Position);
            if (observation!="" && V.Distance(Combat.Player.Position,room==WorldGraph.Delivery?JunPosition:SeedTray)>=1.15f)
            {
                Emit("vivero.inspect",observation);
                result=true;
                return true;
            }
            if (room == WorldGraph.Delivery)
            {
                Emit("jun.attention", State.Irrigated
                    ? ArchiveRun?(ArchiveFinished?(ArchiveRestoredReader?"Jun: Reconozco el sello del lector. Estos brotes van a los bancales del este.":"Jun: Sira escribe cada destino. Le acerco los sobres mientras seca la tinta."):"Jun: Sigue el tubo al noroeste. Sira necesita agua en la Casa de las Fichas."):"Jun: Huele a tierra mojada. Venían por sobres. Ahora se llevarán brotes."
                    : RefugeEdition
                        ? "Jun: La válvula de cabecera sigue cerrada. Mis raíces necesitan agua, y la Casa de las Fichas también. Sira marca allí los sobres. Sigue el ramal del noroeste cuando vuelva el riego."
                        : "Jun: Tesa me hacía llegar los sobres por el conducto. Ahora suena el agua, pero la válvula de cabecera sigue cerrada. Tengo raíces esperando.");
                result = true;
            }
            else if (room == WorldGraph.Grafts)
            {
                Emit("jun.attention", State.Irrigated
                    ? "Los injertos recién regados comparten una sola bandeja. Jun ha dejado sitio para otra mano."
                    : "Los sobres cuelgan fuera del goteo. Junto a la bandeja se abre una escalera al paso de servicio del Lavadero.");
                result = true;
            }
            else
            {
                var next = State.Copy();
                ConfirmRoom(next);
                next.Restorations = WorldGraph.Add(next.Restorations, WorldGraph.Irrigation);
                result = Commit(next);
                if (result) Emit("restoration.confirmed", WorldGraph.Irrigation);
            }
            return true;
        }

        string DownstreamObjective()
        {
            if (!Downstream || !CanalFlowRestored) return null;
            string room = State.Temporary.Space;
            if (room == StableIds.Bank) return State.Irrigated
                ? "El Vivero ya recibe agua. El Canal queda al oeste y el Lavadero, al este."
                : "Sigue el agua al oeste, hasta el conducto que sale del Canal. El Lavadero sigue al este.";
            if (room == WorldGraph.Canal) return ArchiveRun?"Sigue el conducto al este. El umbral sur vuelve al Patio.":"Sigue el conducto de agua hacia el este. Al oeste puedes volver al Patio.";
            if (room == WorldGraph.Delivery) return State.Irrigated
                ? "Jun prepara los brotes. Vuelve al Patio por el conducto oeste."
                : "El agua pasa bajo los sobres de Jun. Sigue el cauce al este o sube al taller de injertos.";
            if (room == WorldGraph.Grafts) return ArchiveRun?"Taller de Jun. La escalera al Lavadero baja por el sur. Los sobres quedan al oeste.":"Taller de Jun. El paso alto lleva al Lavadero y el umbral oeste vuelve a los sobres.";
            if (room == WorldGraph.Beds) return Combat.Completed
                ? "El agua sigue hacia la cabecera, al este."
                : ViveroEdition ? "La Sembradora marca tres cápsulas por turno. Cambia de surco y acércate al cesto."
                : "El tensor marca dónde tensará el cable. Pasa a otro bancal cuando marque el tuyo.";
            if (room == WorldGraph.Head) return State.Irrigated
                ? "Riego abierto. El paso sur baja al patio de sobres."
                : Combat.Completed ? "Abre la válvula de cobre junto al repartidor de agua."
                      : ViveroEdition ? "La franja del Tensor cae primero. La violeta de la Cruceta llega después. Usa los lados del tabique."
                      : ArchiveRun ? "La Cruceta cubre la franja violeta. Rodéala por el otro lado del tabique y córtale el apoyo al Tensor."
                        : "Despeja la cabecera. La Cruceta dispara en cruz mientras el tensor corta el bancal.";
            return null;
        }
    }
}
