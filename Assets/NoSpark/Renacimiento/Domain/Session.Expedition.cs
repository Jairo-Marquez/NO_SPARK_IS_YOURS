using System;
namespace NoSpark.Renacimiento
{
    public enum VentilationFind { None, Spool, Echo, SpoolTaken, EchoTaken, Spent }

    public sealed partial class SaveData
    {
        public bool ExpeditionSnapshot => ExpeditionContent;

        [System.Runtime.Serialization.OptionalField]
        public bool SecondOvensCleared;

        [System.Runtime.Serialization.OptionalField]
        public VentilationFind VentilationReward;

        public bool ExpeditionCanalFlow => ExpeditionSnapshot && WorldGraph.Has(Restorations, WorldGraph.CanalFlow);
    }

    public sealed partial class GameSession
    {
        public bool FoundryExpedition { get; private set; }
        public bool TramaFoundry { get; }
        public bool LoomChoicePending { get; private set; }
        public bool ExpeditionLoomRepaired => WorldGraph.Has(State.Restorations, WorldGraph.ExpeditionLoom);
        bool CanChooseExpeditionLoom => State.Temporary.Space == WorldGraph.FoundryRegulation &&
            State.Temporary.TwinNeedle && State.Temporary.TwinNeedleUsed &&
            !State.Temporary.LoomDecisionMade && !ExpeditionLoomRepaired;

        bool ExpeditionRouteOpen(string destination) =>
            RouteOpen(WorldGraph.Edge(State.Temporary.Space, destination, true));
        public bool RepeatPressure => FoundryExpedition && State.ExpeditionCount == 2 &&
            State.Temporary.Space == WorldGraph.FoundryPressure;
        static bool IsSecondOvens(SaveData snapshot, string space) =>
            snapshot.ExpeditionSnapshot && snapshot.ExpeditionCount == 2 && space == WorldGraph.FoundryOvens;

        static bool RoomCleared(SaveData snapshot, string space) =>
            IsSecondOvens(snapshot, space)
                ? snapshot.SecondOvensCleared
                : WorldGraph.Has(snapshot.ClearedSpaces, space);

        public bool SecondNeedleOfferAvailable => FoundryExpedition && State.ExpeditionCount >= 2 &&
            State.Temporary.Space == WorldGraph.FoundryEntry &&
            !State.Temporary.BounceNeedle && !State.Temporary.PiercingNeedle;
        public bool PressureBounceOfferAvailable => FoundryExpedition && State.ExpeditionCount != 2 &&
            State.Temporary.Space == WorldGraph.FoundryPressure &&
            !State.Temporary.BounceNeedle && !State.Temporary.PiercingNeedle;
        readonly string expeditionKey;
        static bool HasVentilationOffer(SaveData data) =>
            data.VentilationReward == VentilationFind.Spool || data.VentilationReward == VentilationFind.Echo;
        static bool HasVentilationReward(SaveData data) =>
            data.VentilationReward == VentilationFind.SpoolTaken || data.VentilationReward == VentilationFind.EchoTaken;

        public bool SpoolOfferAvailable => FoundryExpedition &&
            State.Temporary.Space == WorldGraph.Regulator && State.VentilationReward == VentilationFind.Spool;
        public bool EchoOfferAvailable => FoundryExpedition &&
            State.Temporary.Space == WorldGraph.Regulator && State.VentilationReward == VentilationFind.Echo;
        public bool EchoNeedleEquipped => FoundryExpedition && State.VentilationReward == VentilationFind.EchoTaken;
        public bool CanalFlowRestored => FoundryExpedition && State.ExpeditionCanalFlow;
        public bool CanalWheelInteractionAvailable => FoundryExpedition && State.Temporary.Space == WorldGraph.Canal &&
            Combat.Completed && !CanalFlowRestored && V.Distance(Combat.Player.Position,CanalWheelPosition)<1.1f;
        bool NearVentilationOffer => (SpoolOfferAvailable || EchoOfferAvailable) &&
            V.Distance(Combat.Player.Position, SpoolPosition) < 1.1f;

        bool PrepareVentilationFind(SaveData data)
        {
            if (!FoundryExpedition || data.VentilationReward != VentilationFind.None ||
                !data.TesaSupportRestored || data.ExpeditionCount < 1) return false;

            if (data.Temporary.SplinterSpool)
            {
                data.VentilationReward = VentilationFind.SpoolTaken;
                return true;
            }

            if (data.Temporary.Space != StableIds.Beyond && data.Temporary.Space != WorldGraph.Regulator)
                return false;

            unchecked
            {
                // The profile ID provides the seed. Whichever route is taken next, the roll is saved in the arrival.
                uint roll = 2166136261u;
                foreach (char c in expeditionKey) roll = (roll ^ c) * 16777619u;
                roll += (uint)data.ExpeditionCount * 0x9e3779b9u;
                roll = (roll ^ (roll >> 16)) * 0x7feb352du;
                roll = (roll ^ (roll >> 15)) * 0x846ca68bu;
                roll ^= roll >> 16;
                data.VentilationReward = (roll & 1) == 0 ? VentilationFind.Spool : VentilationFind.Echo;
            }
            return true;
        }
        public bool LastEmberOffered => FoundryExpedition && !State.Temporary.CursedEmber &&
            State.Temporary.Space == (State.ExpeditionCount % 2 == 0 ? WorldGraph.FoundryRegulation : WorldGraph.FoundryOvens);
        public bool LastEmberOfferInRange => LastEmberOffered &&
            V.Distance(Combat.Player.Position, LastEmberPosition) < 1.1f;

        public bool ExpeditionInteractionAvailable
        {
            get
            {
                if (!FoundryExpedition || LoomChoicePending || Safe) return LoomChoicePending;
                if (ArchiveInteractionAvailable||DownstreamInteractionAvailable) return true;
                string room = State.Temporary.Space;
                if (room == WorldGraph.Canal) return CanalWheelInteractionAvailable;
                if (SpoolOfferAvailable || EchoOfferAvailable) return NearVentilationOffer;
                if (room == WorldGraph.FoundryStore && !State.Temporary.TwinNeedle)
                    return V.Distance(Combat.Player.Position, TwinPosition) < 1.1f;
                if (SecondNeedleOfferAvailable)
                    return V.Distance(Combat.Player.Position, SecondBouncePosition) < 1.1f || V.Distance(Combat.Player.Position, PiercingPosition) < 1.1f;
                if (PressureBounceOfferAvailable)
                    return V.Distance(Combat.Player.Position, BouncePosition) < 1.1f;
                if (LastEmberOffered) return LastEmberOfferInRange;
                if (CanChooseExpeditionLoom) return V.Distance(Combat.Player.Position, LoomPosition) < 1.1f;
                return false;
            }
        }

        public string ExpeditionInteractionLabel
        {
            get
            {
                if (LoomChoicePending) return "Instalar o conservar la Aguja Gemela";
                if (ArchiveInteractionAvailable) return ArchiveToolContext;
                if (DownstreamInteractionAvailable) return DownstreamInteraction;
                string room = State.Temporary.Space;
                if (room == WorldGraph.Canal && CanalWheelInteractionAvailable) return "E · asegurar la rueda de distribución";
                if (SpoolOfferAvailable) return "E · recoger Carrete astillado";
                if (EchoOfferAvailable) return "E · recoger Aguja de Eco";
                if (room == WorldGraph.FoundryStore && !State.Temporary.TwinNeedle) return "E \u00B7 recoger Aguja Gemela";
                if (SecondNeedleOfferAvailable)
                    return V.Distance(Combat.Player.Position, SecondBouncePosition) < 1.1f ? "E \u00B7 elegir Rebote" : "E \u00B7 elegir Aguja Perforante";
                if (PressureBounceOfferAvailable) return "E \u00B7 recoger Rebote";
                if (LastEmberOffered) return "E \u00B7 Aceptar";
                if (room == WorldGraph.FoundryRegulation) return "E \u00B7 abrir telar";
                return "E \u00B7 interactuar";
            }
        }

        public Connection ExpeditionNextDoor
        {
            get
            {
                if (!ArchiveRun) return null;
                string room = State.Temporary.Space;
                string destination = null;
                switch (room)
                {
                    case StableIds.Bank:
                        if (ArchiveFinished) break;
                        if (State.TesaSupportRestored) destination = WorldGraph.Canal;
                        else if (!WorldGraph.Has(State.Restorations, WorldGraph.ExpeditionCeramic))
                            destination = StableIds.Encounter;
                        break;
                    case WorldGraph.Canal:
                        if (CanalFlowRestored) destination = WorldGraph.Delivery;
                        break;
                    case WorldGraph.Delivery:
                        if (ArchiveFinished && FirstDeliveryStarted && !FirstDeliveryClosed) destination = WorldGraph.FirstDeliveryHall;
                        else if (FirstDeliveryClosed && !DispatchComplete) destination = WorldGraph.FirstDeliveryAntechamber;
                        else if (!ArchiveFinished)
                            destination = State.Irrigated ? WorldGraph.EchoTurns : WorldGraph.Beds;
                        break;
                    case WorldGraph.Beds:
                        destination = WorldGraph.Head;
                        break;
                    case WorldGraph.Head:
                        if (State.Irrigated) destination = WorldGraph.Delivery;
                        break;
                    case WorldGraph.Grafts:
                        destination = WorldGraph.Delivery;
                        break;
                    case WorldGraph.EchoTurns:
                        destination = WorldGraph.EchoWorkshop;
                        break;
                    case WorldGraph.EchoWorkshop:
                        if (State.ArchiveSpool || ArchiveRestoredReader) destination = WorldGraph.EchoDepot;
                        break;
                    case WorldGraph.EchoDepot:
                        if (ArchiveFinished) destination = WorldGraph.Delivery;
                        break;
                    case WorldGraph.FirstDeliveryHall:
                        if (Combat.Completed) destination = WorldGraph.FirstDeliveryAntechamber;
                        break;
                    case WorldGraph.FirstDeliveryAntechamber:
                        if (Combat.Completed && FirstDeliveryClosed)
                            destination = DispatchComplete ? WorldGraph.Delivery : WorldGraph.DistributionRoom;
                        break;
                    case WorldGraph.DistributionRoom:
                        if (DispatchComplete) destination = WorldGraph.FirstDeliveryAntechamber;
                        break;
                    case WorldGraph.DispatchWalk:
                        destination = WorldGraph.DispatchDock;
                        break;
                    case WorldGraph.DispatchDock:
                        if (DispatchComplete) destination = ReturnDecisionMade ? WorldGraph.DistributionRoom : WorldGraph.ReturnWorkshop;
                        break;
                    case WorldGraph.ReturnWorkshop:
                        if (ReturnDecisionMade) destination = WorldGraph.Has(State.ClearedSpaces,WorldGraph.ReturnSluice)
                            ? WorldGraph.DispatchDock : WorldGraph.ReturnSluice;
                        break;
                    case WorldGraph.ReturnSluice:
                        if (Combat.Completed) destination = ReturnGateInstalled ? WorldGraph.Delivery : WorldGraph.ReturnWorkshop;
                        break;
                    case StableIds.Encounter: destination = StableIds.Beyond; break;
                    case StableIds.Beyond:
                        destination = ExpeditionRouteOpen(WorldGraph.FoundryEntry) ? WorldGraph.FoundryEntry : WorldGraph.Regulator;
                        break;
                    case WorldGraph.Regulator: destination = StableIds.Beyond; break;
                    case WorldGraph.Passage: destination = StableIds.Beyond; break;
                    case WorldGraph.FoundryEntry: destination = WorldGraph.FoundryStore; break;
                    case WorldGraph.FoundryStore:
                        if (State.Temporary.TwinNeedle) destination = WorldGraph.FoundryPressure;
                        break;
                    case WorldGraph.FoundryPressure: destination = WorldGraph.FoundryOvens; break;
                    case WorldGraph.FoundryOvens: destination = WorldGraph.FoundryRegulation; break;
                    case WorldGraph.FoundryRegulation: destination = WorldGraph.FoundryMain; break;
                    case WorldGraph.FoundryMain: destination = StableIds.Bank; break;
                }
                if (destination == null) return null;
                Connection edge = Array.Find(Connections, e => e.From == room && e.To == destination);
                return RouteOpen(edge) && (Calm || Combat.Completed || CanalReturn(edge) || ArchiveRetreat(edge))
                    ? edge : null;
            }
        }

        public string ExpeditionDoorLabel(Connection edge) =>
            (ArchiveRun && edge.Id == WorldGraph.ArchiveEntry ? "Noroeste" : WorldGraph.Direction(edge)) + " · " + DoorDestination(edge);

        public string ExpeditionDoorPrerequisite(Connection edge) =>
            ArchiveRun && edge.Id == WorldGraph.ArchiveEntry && !State.Irrigated
                ? "Ve al este a Bancales. En Cabecera, abre la válvula de riego."
                : null;

        string ExpeditionNextInstruction(Connection edge)
        {
            string step = ExpeditionDoorLabel(edge);
            switch (edge.Id)
            {
                case "fundicion.patio": return "La pieza cerámica está lista. " + step;
                case WorldGraph.ArchiveEntry: return step + ". Acércate al umbral y pulsa E / X.";
                case "vivero.bancales": return step + ". Sigue hasta Cabecera y abre la válvula de riego.";
                case WorldGraph.ArchiveShortcut: return step + ". Jun y Sira esperan junto a la mesa.";
                case "fichas.reparto": return step + (ArchiveRestoredReader
                    ? ". El sello azul abre la Galería del primer reparto."
                    : ". La indicación manuscrita sigue el hilo rojo hacia la Galería del primer reparto.");
                case "fichas.sello": return step + ". La Antesala del Telar conserva el cambio.";
                case "fichas.regreso": return step + ". El precinto ya muestra el regreso al Patio de sobres.";
                case "fichas.camara": return step + (ArchiveRestoredReader
                    ? ". El lector ya marca los sobres."
                    : ". Puedes instalar el Carrete en el lector o llevar su rebote a la Cámara.");
                default: return step;
            }
        }

        public string ExpeditionObjective
        {
            get
            {
                if (DistributionReady)
                {
                    string roomId=State.Temporary.Space;
                    if (roomId==WorldGraph.Delivery || roomId==WorldGraph.FirstDeliveryAntechamber ||
                        roomId==WorldGraph.DistributionRoom || WorldGraph.DispatchSpace(roomId) || WorldGraph.ReturnSpace(roomId))
                        return ArchiveObjective();
                }
                if (ExpeditionNextDoor is Connection next &&
                    (next.Id == "fundicion.patio" || Downstream &&
                        (DownstreamTrip(next) || InsideArchive || next.To == WorldGraph.Canal)))
                    return ExpeditionNextInstruction(next);
                string downstream = ArchiveObjective()??DownstreamObjective();
                if (downstream != null) return downstream;
                if (Safe)
                {
                    if (State.TesaSupportRestored)
                        return CanalFlowRestored
                            ? "El agua ya mueve la rueda del canal al oeste. Para otra expedición a Fundición, cruza al Lavadero por el este."
                            : "Historia: sigue el agua hasta el umbral oeste. Otra expedición a Fundición: sal por el este hacia el Lavadero.";
                    if (WorldGraph.Has(State.Restorations, WorldGraph.ExpeditionCeramic))
                        return "La pieza est\u00E1 en el taller. Habla con Tesa y prepara otra entrada cuando quieras.";
                    return "Tesa necesita una pieza cerámica. Sal al este del Patio, hacia el Lavadero.";
                }

                string room = State.Temporary.Space;
                if (room == WorldGraph.Canal)
                {
                    if (CanalFlowRestored) return "La rueda envía agua bajo el barrio. La puerta oeste vuelve al Patio.";
                    if (Combat.Completed) return "La bomba ha cedido. Acércate al mando de la rueda y abre la compuerta con E.";
                    return "La bomba atasca la compuerta. Esquiva la descarga y dispara cuando el cierre quede expuesto.";
                }
                if (room == StableIds.Encounter)
                {
                    if (!Combat.Completed) return "Despeja la entrada del Lavadero para seguir a la Galería.";
                    return ExpeditionRouteOpen(StableIds.Beyond)
                        ? "Cruza la puerta este hacia la Galería."
                        : "Confirma el alumbrado en el control ámbar para abrir la puerta de Galería.";
                }
                if (room == WorldGraph.Passage)
                    return "Galería al este. Patio al sur.";
                if (room == StableIds.Beyond)
                {
                    if (!ExpeditionRouteOpen(WorldGraph.FoundryEntry))
                        return "Recupera la ventilación al este para abrir el paso norte a la Fundición.";
                    return HasVentilationOffer(State)
                        ? "Fundición al norte. El desvío de Ventilación está al este."
                        : "Cruza la puerta norte hacia la Fundición.";
                }
                if (SpoolOfferAvailable)
                    return "Carrete astillado. Cada aguja principal suelta dos astillas laterales al dañar.";
                if (EchoOfferAvailable)
                    return "Aguja de Eco. El primer impacto dañino de cada descarga deja una marca. Un instante después, golpea a los enemigos cercanos.";
                if (room == WorldGraph.Regulator)
                    return "Vuelve al oeste hacia la Galería. Desde allí, la Fundición queda al norte.";
                if (room == WorldGraph.FoundryEntry)
                    return SecondNeedleOfferAvailable
                        ? "Elige Rebote o Aguja Perforante antes del almacén."
                        : "Cruza la puerta este hacia el almacén. Allí espera la Aguja Gemela.";
                if (room == WorldGraph.FoundryStore)
                {
                    if (!State.Temporary.TwinNeedle)
                        return "Busca la Aguja Gemela y equ\u00EDpala con E. Caminar encima no la acepta.";
                    if (!Combat.Completed) return "Despeja el almacén para abrir el paso a Presión.";
                    return State.ExpeditionCount >= 2
                        ? "La Aguja Gemela abre dos trayectorias. Sigue al este hacia los corredores de presi\u00F3n."
                        : "La Aguja Gemela abre dos trayectorias. Sigue al este y busca una pared para el Rebote.";
                }
                if (room == WorldGraph.FoundryPressure)
                {
                    if (Combat.Completed)
                        return PressureBounceOfferAvailable
                            ? "Hornos al este. Puedes recoger Rebote junto al carro antes de cruzar."
                            : "El corredor queda libre. Sigue al este hacia Hornos.";
                    if (RepeatPressure)
                        return "Despeja Presión. Al acabar el combate se abre la salida este hacia Hornos.";
                    if (TramaFoundry) return "El Portero cubre el frente. Despeja Presión para abrir la salida este.";
                    if (State.Temporary.PiercingNeedle) return "Busca una l\u00EDnea que atraviese a dos enemigos.";
                    return State.Temporary.BounceNeedle
                        ? "Cada aguja rebota una vez. Prueba la pared norte antes de seguir."
                        : "El Rebote est\u00E1 junto al carro. Confirma con E para recogerlo.";
                }
                if (room == WorldGraph.FoundryOvens)
                    return Combat.Completed && ExpeditionRouteOpen(WorldGraph.FoundryRegulation)
                        ? "El paso está abierto. Cruza al este hacia Regulación."
                        : "Despeja Hornos para abrir la puerta este hacia Regulación.";
                if (room == WorldGraph.FoundryRegulation)
                {
                    if (LoomChoicePending)
                        return "Conserva el doble disparo o deja Gemela para poner en marcha dos lanzaderas en el telar.";
                    if (!Combat.Completed || !ExpeditionRouteOpen(WorldGraph.FoundryMain))
                        return "Despeja Regulación para abrir la puerta este hacia la cámara principal.";
                    if (CanChooseExpeditionLoom)
                        return "Cámara principal al este. Puedes acercarte al telar y pulsar E para decidir sobre Gemela.";
                    return "Cámara principal al este. El atajo sur vuelve a la entrada de Fundición.";
                }
                if (room == WorldGraph.FoundryMain)
                {
                    if (ExpeditionRouteOpen(StableIds.Bank))
                        return "La pieza cerámica está lista. Vuelve por el atajo sur al taller.";
                    return State.Temporary.TwinNeedle
                        ? "La Campana guarda la pieza. Usa las dos trayectorias y la cobertura."
                        : "La Campana guarda la pieza. Espera su apertura y usa la cobertura.";
                }
                return "Recupera la pieza y vuelve a casa.";
            }
        }

        public static readonly V TwinPosition = new V(-5.8f, -2.2f);
        public static readonly V BouncePosition = new V(5.2f, 2.2f);
        public static readonly V LoomPosition = new V(-1.8f, 3.1f);
        public static readonly V LastEmberPosition = new V(6.5f, -2.1f);
        public static readonly V SecondBouncePosition = new V(-4.2f, 2.2f);
        public static readonly V PiercingPosition = new V(-4.2f, -2.2f);
        public static readonly V SpoolPosition = new V(-4.6f,-1.65f);
        public static readonly V CanalWheelPosition = new V(5.4f,2.8f);

        void ApplyExpeditionLoadout()
        {
            var item = State.Temporary;
            Combat.ConfigureExpedition(item.TwinNeedle,item.BounceNeedle||ReturnBounce||InsideArchive&&State.ArchiveSpool&&!item.PiercingNeedle,item.PiercingNeedle,item.CursedEmber,item.SplinterSpool,EchoNeedleEquipped);
        }

        void BeginExpedition(SaveData next)
        {
            next.ExpeditionCount++;
            // Start the second-visit encounter once, keeping the clear during return trips.
            if (next.ExpeditionCount == 2)
                next.ClearedSpaces = Array.FindAll(next.ClearedSpaces, id => id != WorldGraph.FoundryPressure);
        }

        public void ResolveLoomChoice(bool install)
        {
            if (!FoundryExpedition || !LoomChoicePending || disposed || Paused || Defeated) return;
            var d = State.Copy();
            d.Temporary.Integrity = Combat.Integrity.Value;
            d.Temporary.LoomDecisionMade = true;
            if (install)
            {
                d.Temporary.TwinNeedle = false;
                d.Restorations = WorldGraph.Add(d.Restorations, WorldGraph.ExpeditionLoom);
            }
            if (!Commit(d)) return;
            LoomChoicePending = false;
            ApplyExpeditionLoadout();
            Emit("loom.choice.confirmed", install ? "installed" : "kept");
        }

        void StepExpedition(bool wasWorking)
        {
            if (!FoundryExpedition || Safe || !Combat.Completed) return;
            string room = State.Temporary.Space, id = null, route = null;
            if (room == WorldGraph.FoundryOvens) { id = WorldGraph.Draft; route = WorldGraph.OvenRoute; }
            else if (room == WorldGraph.FoundryRegulation) { id = WorldGraph.Circuit; route = WorldGraph.MainRoute; }
            else if (room == WorldGraph.FoundryMain) { id = WorldGraph.Heat; route = WorldGraph.FoundryShortcut; }
            if (id != null && !WorldGraph.Has(State.Restorations, id))
            {
                var d = State.Copy();
                ConfirmRoom(d);
                d.Restorations = WorldGraph.Add(d.Restorations, id);
                d.UnlockedRoutes = WorldGraph.Add(d.UnlockedRoutes, route);
                if (room == WorldGraph.FoundryRegulation) d.UnlockedRoutes = WorldGraph.Add(d.UnlockedRoutes, WorldGraph.InternalShortcut);
                if (room == WorldGraph.FoundryMain) d.Restorations = WorldGraph.Add(d.Restorations, WorldGraph.ExpeditionCeramic);
                if (Commit(d)) Emit("expedition.reward", id);
            }
        }

        public bool TryExpeditionInteraction(out bool handled)
        {
            handled = false;
            if (!FoundryExpedition) return false;
            if (LoomChoicePending) { handled = true; return true; }
            string room = State.Temporary.Space;

            if (CanalWheelInteractionAvailable)
            {
                var next = State.Copy();
                ConfirmRoom(next);
                next.Restorations = WorldGraph.Add(next.Restorations,WorldGraph.CanalFlow);
                handled = Commit(next);
                if (handled) Emit("canal.flow.confirmed",WorldGraph.CanalFlow);
                return true;
            }

            if (NearVentilationOffer)
            {
                bool spool = SpoolOfferAvailable;
                var d = State.Copy();
                d.VentilationReward = spool ? VentilationFind.SpoolTaken : VentilationFind.EchoTaken;
                d.Temporary.SplinterSpool = spool;
                if (!Commit(d)) return true;
                ApplyExpeditionLoadout();
                handled = true;
                Emit("expedition.item", spool ? "Carrete astillado" : "Aguja de Eco");
                return true;
            }

            if (room == WorldGraph.FoundryStore && !State.Temporary.TwinNeedle && V.Distance(Combat.Player.Position, TwinPosition) < 1.1f)
            {
                var d = State.Copy();
                d.Temporary.TwinNeedle = true;
                if (!Commit(d)) return true;
                ApplyExpeditionLoadout();
                handled = true; Emit("expedition.item", "Aguja Gemela"); return true;
            }

            if (SecondNeedleOfferAvailable)
            {
                bool piercing = V.Distance(Combat.Player.Position, PiercingPosition) < 1.1f;
                bool bounce = V.Distance(Combat.Player.Position, SecondBouncePosition) < 1.1f;
                if (!piercing && !bounce) return false;
                var d = State.Copy();
                d.Temporary.PiercingNeedle = piercing;
                d.Temporary.BounceNeedle = bounce;
                if (!Commit(d)) return true;
                ApplyExpeditionLoadout();
                handled = true; Emit("expedition.item", piercing ? "Aguja Perforante" : "Rebote"); return true;
            }

            if (PressureBounceOfferAvailable && V.Distance(Combat.Player.Position, BouncePosition) < 1.1f)
            {
                var d = State.Copy();
                d.Temporary.BounceNeedle = true;
                if (!Commit(d)) return true;
                ApplyExpeditionLoadout();
                handled = true; Emit("expedition.item", "Rebote"); return true;
            }

            if (LastEmberOfferInRange)
            {
                var d = State.Copy();
                d.Temporary.CursedEmber = true; d.Temporary.Integrity = 20;
                if (!Commit(d)) return true;
                Combat.Integrity.Restore(20);
                ApplyExpeditionLoadout();
                handled = true; Emit("expedition.item", "Ultima Brasa"); return true;
            }

            if (CanChooseExpeditionLoom && V.Distance(Combat.Player.Position, LoomPosition) < 1.1f)
            {
                LoomChoicePending = true; handled = true; Emit("loom.choice", "Instalar o conservar la Aguja Gemela"); return true;
            }
            return false;
        }

        void ClearExpeditionItems(SaveData d)
        {
            d.Temporary.TwinNeedle = false;
            d.Temporary.BounceNeedle = false;
            d.Temporary.PiercingNeedle = false;
            d.Temporary.CursedEmber = false;
            d.Temporary.SplinterSpool = false;
            if (HasVentilationReward(d)) d.VentilationReward = VentilationFind.Spent;
            d.Temporary.TwinNeedleUsed = false;
            d.Temporary.LoomDecisionMade = false;
        }

        void PersistVentilationDefeat()
        {
            if (!HasVentilationReward(State)) return;
            var d = State.Copy();
            d.Temporary.Integrity = 0;
            ClearExpeditionItems(d);
            if (Commit(d)) ApplyExpeditionLoadout();
        }

        void PersistExpeditionUsage()
        {
            if (!FoundryExpedition || !State.Temporary.TwinNeedle || State.Temporary.TwinNeedleUsed || !Combat.TwinNeedleUsed) return;
            var d = State.Copy();
            d.Temporary.TwinNeedleUsed = true;
            Commit(d);
        }
    }
}
