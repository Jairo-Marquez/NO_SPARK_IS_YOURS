using System;
using System.Collections.Generic;

namespace NoSpark.Renacimiento
{
    public sealed partial class SaveData
    {
        // These facts use schema 2. The bridge fact exists only after crossing with an
        // uninstalled spool. A cancelled interaction never writes a choice.
        internal const string ReturnInTransit = "trama.retorno.en_transito";
        internal const string SealedTowers = "trama.dos_torres.cierre";
        public bool TowersClosed => WorldGraph.Has(Restorations, SealedTowers);
        public int InstalledWorks =>
            (WorldGraph.Has(Restorations, WorldGraph.ExpeditionLoom) ? 1 : 0) +
            (WorldGraph.Has(Restorations, WorldGraph.ArchiveRepair) ? 1 : 0) +
            (WorldGraph.Has(Restorations, WorldGraph.ReturnInstalled) ? 1 : 0);

        internal bool ValidWorks()
        {
            if (Temporary.ReaderBounce && (!ArchiveSnapshot || !WorldGraph.ArchiveRoom(Temporary.Space) ||
                ArchiveSpool || !WorldGraph.Has(Restorations, WorldGraph.ArchiveRepair))) return false;
            return !TowersClosed || ArchiveSnapshot && AtrioReunited && InstalledWorks == 3 &&
                WorldGraph.Has(DiscoveredSpaces, WorldGraph.AtrioSquare) &&
                WorldGraph.Has(DiscoveredSpaces, StableIds.Bank) && RescueGift;
        }
    }

    public sealed partial class GameSession
    {
        public bool ClosingEdition => TramaOrientationEdition && RefugeEdition;
        public bool ReaderReady => InsideArchive && State.Temporary.Space == WorldGraph.EchoWorkshop &&
            State.ArchiveSpool && !ArchiveRestoredReader;
        public bool SpareAtLoom => ClosingEdition && !State.Temporary.TwinNeedle && !ExpeditionLoomRepaired &&
            WorldGraph.Has(State.Restorations, WorldGraph.Circuit) &&
            (State.TesaSupportRestored || State.Temporary.LoomDecisionMade || State.ExpeditionCount > 1);
        public bool LoomReady => CanChooseExpeditionLoom && (!ClosingEdition || Combat.Completed);
        bool AtLoom => LoomReady && V.Distance(Combat.Player.Position, LoomPosition) < 1.1f;
        bool CanCrossWorkshop => ReturnDecisionMade || ClosingEdition && ReturnPieceFound;
        public bool TowersReady => ClosingEdition && State.AtrioReunited && State.InstalledWorks == 3 &&
            !State.TowersClosed;

        public string WorksProgress => State.TowersClosed ? "Las dos torres siguen encendidas" :
            "Instalaciones " + State.InstalledWorks + "/3";
        public string WorksDestination => !ClosingEdition || !State.AtrioReunited || State.TowersClosed ? null :
            !ExpeditionLoomRepaired ? WorldGraph.FoundryRegulation :
            !ArchiveRestoredReader ? WorldGraph.EchoWorkshop :
            !ReturnGateInstalled ? WorldGraph.ReturnWorkshop : WorldGraph.AtrioSquare;

        // Follow the real directed graph. The same route calculation serves the two
        // starts and the map. It never grants a route or bypasses a local encounter.
        long worksRevision = -1;
        Connection worksExit;
        public Connection WorksExit
        {
            get
            {
                if (WorksDestination == null || WorksDestination == State.Temporary.Space ||
                    !Calm && !Combat.Completed) return null;
                if (worksRevision == State.Revision) return worksExit;
                worksRevision = State.Revision;
                worksExit = null;
                var first = new Dictionary<string, Connection> { [State.Temporary.Space] = null };
                var waiting = new Queue<string>();
                waiting.Enqueue(State.Temporary.Space);
                while (waiting.Count != 0)
                {
                    var room = waiting.Dequeue();
                    foreach (var edge in Connections)
                    {
                        if (edge.From != room || first.ContainsKey(edge.To) || !RouteOpen(edge)) continue;
                        // A failed foundry incursion may have reactivated Campana. The
                        // internal shortcut still reaches the loom without requiring a rematch.
                        if (edge.To == WorldGraph.FoundryMain && State.HeatRestored &&
                            !WorldGraph.Has(State.ClearedSpaces, WorldGraph.FoundryMain)) continue;
                        first.Add(edge.To, first[room] ?? edge);
                        if (edge.To == WorksDestination) return worksExit = first[edge.To];
                        waiting.Enqueue(edge.To);
                    }
                }
                return null;
            }
        }

        string WorksObjective()
        {
            if (!ClosingEdition || State.TowersClosed) return null;
            string room = State.Temporary.Space;
            if (room == WorldGraph.FoundryRegulation && Combat.Completed && !ExpeditionLoomRepaired)
            {
                if (SpareAtLoom) return "En el telar de Regulación queda una Gemela de recambio. Acércate a instalarla.";
                if (LoomReady) return "Instala la Gemela en el telar del norte. Mantendrás el doble disparo.";
                if (State.Temporary.TwinNeedle) return "Prueba el doble disparo. Después instala la Gemela en el telar del norte.";
                return "Busca la Aguja Gemela en el Almacén. El atajo sur lleva a la entrada de Fundición.";
            }
            if (ReaderReady)
                return "Instala el Carrete de latón en el lector del este. Mantendrás Rebote en la Casa.";
            if (ArchiveSpoolOffer) return "Recoge el Carrete de latón a la izquierda y llévalo al lector de Sira.";
            if (ReturnBenchAvailable)
                return "Instala el Carrete de retorno en el banco. El atajo se abre al despejar la compuerta.";
            if (room == WorldGraph.ReturnWorkshop && ReturnPickupAvailable)
                return "Recoge el Carrete de retorno junto al banco del Taller.";
            if (WorksDestination == null || !Calm && !Combat.Completed) return null;
            string goal = WorksDestination switch
            {
                WorldGraph.FoundryRegulation => "telar de Regulación",
                WorldGraph.EchoWorkshop => "lector de la Casa de las Fichas",
                WorldGraph.ReturnWorkshop => "banco del Taller de la compuerta",
                _ => "Plaza de las Dos Torres"
            };
            if (WorksExit is Connection next)
                return next.To==WorksDestination ? WorksProgress + " · Sigue hacia " + SpaceLabel(next.To) + "." :
                    WorksProgress + " · " + goal + ". Sigue hacia " + SpaceLabel(next.To) + ".";
            return null;
        }
    }
}
