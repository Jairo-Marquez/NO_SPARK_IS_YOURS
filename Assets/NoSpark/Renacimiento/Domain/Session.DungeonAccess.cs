namespace NoSpark.Renacimiento
{
    public enum DoorAccessBlock { None, Condition, Combat, Action, Escort, Confirmation, Inactive }

    public sealed partial class GameSession
    {
        enum DoorUse { Interact, Travel, Confirm }

        public bool DungeonAccessEdition { get; }
        public bool TramaOrientationEdition { get; }
        Connection pendingArchiveDoor;

        // The permanent permission is meaningful for every room. Temporary conditions
        // can only be evaluated in the current room, assuming the player reaches the door.
        // The map itself pauses input, so the reading describes the door on resuming.
        public DoorAccessBlock DoorInteractionBlock(Connection edge)
        {
            if (!RouteOpen(edge)) return DoorAccessBlock.Condition;
            if (edge.From != State.Temporary.Space) return DoorAccessBlock.None;
            if (disposed || Defeated) return DoorAccessBlock.Inactive;
            if (PendingArchivePrompt != ArchivePrompt.None || OpenPowerOffer != ExpeditionOfferSite.None)
                return DoorAccessBlock.Confirmation;
            return CheckDoorUse(edge, DoorUse.Interact);
        }

        DoorAccessBlock CheckDoorUse(Connection edge, DoorUse use)
        {
            if (Ending==StoryEnding.Fight) return DoorAccessBlock.Combat;
            if (Ending==StoryEnding.SaveAgain) return DoorAccessBlock.Confirmation;
            var prompt = ArchiveDoorPrompt(edge);
            bool dungeonEntry = prompt == ArchivePrompt.Enter && edge.Id != WorldGraph.ArchiveEntry;
            // The legacy archive entry and the withdrawal prompt retain their own confirmation rules.
            if (use == DoorUse.Interact && prompt != ArchivePrompt.None && !(dungeonEntry && DungeonAccessEdition))
                return DoorAccessBlock.None;
            if ((use != DoorUse.Confirm || dungeonEntry) && !Combat.ClocksReady)
                return DoorAccessBlock.Action;
            if (use == DoorUse.Travel && prompt != ArchivePrompt.None)
                return DoorAccessBlock.Confirmation;
            if (!RouteOpen(edge)) return DoorAccessBlock.Condition;
            if (!Calm && !Combat.Completed && (use == DoorUse.Interact && dungeonEntry || !DoorRetreatAllowed(edge, use)))
                return DoorAccessBlock.Combat;
            return RescueEscortReady(edge) ? DoorAccessBlock.None : DoorAccessBlock.Escort;
        }

        bool DoorRetreatAllowed(Connection edge, DoorUse use) =>
            RefugeRetreat(edge) || AtrioRetreat(edge) || VigiliaRetreat(edge) || PathsRetreat(edge) ||
            RescueRetreat(edge) || CanalReturn(edge) || use == DoorUse.Confirm && edge.Id == WorldGraph.ArchiveExit ||
            Tesitura && edge.From == WorldGraph.CosturaKiln && edge.To == WorldGraph.CosturaWorkshop ||
            Costura && (edge.From == WorldGraph.CosturaScreens && edge.To == WorldGraph.CosturaDestinations ||
                edge.From == WorldGraph.CosturaGuardian && edge.To == WorldGraph.CosturaAgreement);

        public string DungeonAccessName(Connection edge)
        {
            if(!DungeonAccessEdition||edge==null)return null;
            return edge.Id switch
            {
                "rescate-ampliado.refugio.dependencia" => WorldGraph.Label(WorldGraph.RescueDungeon),
                "patio.entrada" => "Lavadero",
                "galeria.fundicion" when !TramaOrientationEdition => "Fundición",
                "patio.canal" => "Canal",
                "vivero.bancales" => "Bancales",
                WorldGraph.ArchiveEntry when !TramaOrientationEdition => WorldGraph.ArchiveName,
                WorldGraph.WindDungeonEntry when WindEdition => WorldGraph.WindDungeonName,
                WorldGraph.CisternDungeonEntry when CisternEdition => WorldGraph.CisternName,
                WorldGraph.AtrioDungeonDoor when AtrioEdition => WorldGraph.AtrioDungeonName,
                "refugios.llaves.esclusa" when RefugeEdition => "Esclusa de Cal",
                "refugios.caseta.pasarela" when RefugeEdition => "Pasarela de las cuerdas",
                WorldGraph.VigiliaEntrance when VigiliaEdition => WorldGraph.VigiliaDungeonName,
                WorldGraph.PathsQuarryDoor when PathsEdition => WorldGraph.PathsQuarryName,
                WorldGraph.PathsGardenDoor when PathsEdition => WorldGraph.PathsGardenName,
                _ => null
            };
        }

        public string PendingDungeonName => PendingArchivePrompt==ArchivePrompt.Enter
            ? DungeonAccessName(pendingArchiveDoor) : null;
    }
}
