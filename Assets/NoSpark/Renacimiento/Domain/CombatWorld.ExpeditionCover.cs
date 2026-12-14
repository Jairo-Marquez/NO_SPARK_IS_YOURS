namespace NoSpark.Renacimiento
{
    public enum ExpeditionCoverKind
    {
        None, Crates, Duct, Ceramics, Brace, Grille, Planter, Pillars, Table, Files, Quay
    }

    public sealed partial class CombatWorld
    {
        public (ExpeditionCoverKind kind, Box footprint) ExpeditionCover =>
            Expedition ? (RoomCoverKind(spaceId),new Box(RailA,CartSize)) : default;

        static ExpeditionCoverKind RoomCoverKind(string room) => room switch
        {
            StableIds.Encounter or WorldGraph.FirstDeliveryHall => ExpeditionCoverKind.Crates,
            WorldGraph.ReturnWorkshop => ExpeditionCoverKind.Duct,
            WorldGraph.FoundryStore or WorldGraph.FoundryOvens => ExpeditionCoverKind.Ceramics,
            WorldGraph.FoundryPressure or WorldGraph.EchoTurns => ExpeditionCoverKind.Brace,
            WorldGraph.FoundryRegulation or WorldGraph.Head => ExpeditionCoverKind.Pillars,
            WorldGraph.FoundryMain or WorldGraph.Canal or WorldGraph.ReturnSluice => ExpeditionCoverKind.Grille,
            WorldGraph.Beds => ExpeditionCoverKind.Planter,
            WorldGraph.EchoDepot => ExpeditionCoverKind.Files,
            WorldGraph.FirstDeliveryAntechamber or WorldGraph.DistributionRoom => ExpeditionCoverKind.Table,
            WorldGraph.DispatchDock => ExpeditionCoverKind.Quay,
            _ => ExpeditionCoverKind.None
        };
    }
}
