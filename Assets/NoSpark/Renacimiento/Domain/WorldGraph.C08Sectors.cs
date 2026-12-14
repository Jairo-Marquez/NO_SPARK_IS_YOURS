namespace NoSpark.Renacimiento
{
    public enum FoundrySector
    {
        None, PatioLavadero, Foundry, Canal, Nursery, Archive, Dispatch, Wind, Cisterns
    }

    public static partial class WorldGraph
    {
        // The same six territories shown by C08's Mundo and Zona views.
        public static FoundrySector C08Sector(string room)
        {
            switch (room)
            {
                case ArrivalPassage:
                case ArrivalGallery:
                case ArrivalWater:
                case RescueRefuge:
                case RescueDungeon:
                case RescueCrossing:
                case RescueCell:
                case StableIds.Bank:
                case StableIds.Encounter:
                case StableIds.Beyond:
                case Regulator:
                case Passage: return FoundrySector.PatioLavadero;
                case FoundryEntry:
                case FoundryStore:
                case FoundryPressure:
                case FoundryOvens:
                case FoundryRegulation:
                case FoundryMain: return FoundrySector.Foundry;
                case Canal: return FoundrySector.Canal;
                case Delivery:
                case Beds:
                case Head:
                case Grafts: return FoundrySector.Nursery;
                case EchoTurns:
                case EchoWorkshop:
                case EchoDepot: return FoundrySector.Archive;
                case FirstDeliveryHall:
                case FirstDeliveryAntechamber:
                case DistributionRoom:
                case DispatchWalk:
                case DispatchDock:
                case ReturnWorkshop:
                case ReturnSluice: return FoundrySector.Dispatch;
                default: return CisternSpace(room)?FoundrySector.Cisterns:WindSpace(room)?FoundrySector.Wind:FoundrySector.None;
            }
        }

        public static string C08SectorName(FoundrySector sector)
        {
            switch (sector)
            {
                case FoundrySector.PatioLavadero: return "Patio y Lavadero";
                case FoundrySector.Foundry: return "Fundición";
                case FoundrySector.Canal: return "Canal";
                case FoundrySector.Nursery: return "Vivero";
                case FoundrySector.Archive: return ArchiveName;
                case FoundrySector.Dispatch: return "Reparto y retorno";
                case FoundrySector.Cisterns: return "Cisternas del Eco";
                case FoundrySector.Wind: return "Alto de las Cometas";
                default: return string.Empty;
            }
        }
    }
}

