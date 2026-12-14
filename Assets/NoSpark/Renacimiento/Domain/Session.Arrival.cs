using System;
using System.Linq;

namespace NoSpark.Renacimiento
{
    public static partial class WorldGraph
    {
        public const string ArrivalPassage = "trama.llegada.pasillo";
        public const string ArrivalGallery = "trama.llegada.galeria";
        public const string ArrivalWater = "trama.llegada.aljibe";
        internal const string ArrivalStarted = "trama.llegada.confirmada";
        internal const string ArrivalSearch = "trama.llegada.busqueda";
        internal const string ArrivalKeeper = "trama.llegada.guardavia";
        internal const string ArrivalNeedle = "trama.llegada.aguja";

        public static bool ArrivalRoom(string id) => id == ArrivalPassage || id == ArrivalGallery || id == ArrivalWater;
        internal static bool ArrivalFact(string id) => id == ArrivalStarted || id == ArrivalSearch ||
            id == ArrivalKeeper || id == ArrivalNeedle || RescueFact(id);
        static readonly SpaceDefinition[] ArrivalNodes = {
            new SpaceDefinition(ArrivalPassage,"Pasillo de las Puertas"),
            new SpaceDefinition(ArrivalGallery,"Galería de los claros"),
            new SpaceDefinition(ArrivalWater,"Aljibe de las lámparas")
        };
        static SpaceDefinition ArrivalDefinition(string id) => Array.Find(ArrivalNodes,node => node.Id == id);
        static readonly Connection[] ArrivalLinks = {
            new Connection("llegada.pasillo.galeria",ArrivalPassage,ArrivalGallery,new V(8.1f,0)),
            new Connection("llegada.galeria.pasillo",ArrivalGallery,ArrivalPassage,new V(-8.1f,0)),
            new Connection("llegada.galeria.aljibe",ArrivalGallery,ArrivalWater,new V(8.1f,0)),
            new Connection("llegada.aljibe.galeria",ArrivalWater,ArrivalGallery,new V(-8.1f,0)),
            new Connection("llegada.aljibe.patio",ArrivalWater,StableIds.Bank,new V(8.1f,0)),
            new Connection("llegada.patio.aljibe",StableIds.Bank,ArrivalWater,new V(-8.1f,2.45f))
        };
        static SpaceDefinition[] arrivedSpaces;
        static Connection[] arrivedConnections;
        public static SpaceDefinition[] CampaignWithArrival => arrivedSpaces ??= ArchiveRunSpaces.Concat(ArrivalNodes).ToArray();
        public static Connection[] ConnectionsWithArrival => arrivedConnections ??= ArchiveRunConnections.Concat(ArrivalLinks).ToArray();

        public static bool ValidateArrival()
        {
            if (!ValidateArchiveRun() || !SetValid(CampaignWithArrival.Select(node=>node.Id).ToArray(),id=>Find(id)!=null) ||
                !SetValid(ConnectionsWithArrival.Select(edge=>edge.Id).ToArray(),id=>!string.IsNullOrEmpty(id))) return false;
            return ArrivalNodes.All(node=>!node.Encounter) &&
                ArrivalLinks.All(edge=>Find(edge.From)!=null && Find(edge.To)!=null &&
                    ArrivalLinks.Any(back=>back.From==edge.To && back.To==edge.From) &&
                    ConnectionsWithArrival.All(other=>other==edge || other.From!=edge.From ||
                        V.Distance(other.Door,edge.Door)>=2*GameSession.DoorUseRadius));
        }
    }

    public sealed partial class SaveData
    {
        public bool ArrivalStarted => WorldGraph.Has(Restorations,WorldGraph.ArrivalStarted);
        public bool ArrivalSearch => WorldGraph.Has(Restorations,WorldGraph.ArrivalSearch);
        public bool ArrivalKeeper => WorldGraph.Has(Restorations,WorldGraph.ArrivalKeeper);
        public bool ArrivalNeedle => WorldGraph.Has(Restorations,WorldGraph.ArrivalNeedle);

        internal bool ValidArrival()
        {
            if (!ArrivalStarted) return !Restorations.Any(WorldGraph.ArrivalFact);
            bool passage=WorldGraph.Has(DiscoveredSpaces,WorldGraph.ArrivalPassage);
            if (StartsInGallery && (!RescueStarted || passage || !WorldGraph.Has(DiscoveredSpaces,WorldGraph.ArrivalGallery))) return false;
            if (!ExpeditionContent || (!StartsInGallery && !passage) ||
                !WorldGraph.Has(DiscoveredSpaces,Temporary.Space) || !WorldGraph.Has(DiscoveredSpaces,Checkpoint)) return false;
            if (RescueStarted) return ValidRescue();
            if (Restorations.Any(WorldGraph.RescueFact)) return false;

            bool gallery = WorldGraph.Has(DiscoveredSpaces,WorldGraph.ArrivalGallery);
            bool water = WorldGraph.Has(DiscoveredSpaces,WorldGraph.ArrivalWater);
            bool patio = WorldGraph.Has(DiscoveredSpaces,StableIds.Bank);
            if (water && !gallery || patio && !water || ArrivalSearch && !patio ||
                ArrivalKeeper && !ArrivalSearch || ArrivalNeedle && !ArrivalKeeper) return false;

            return ArrivalNeedle || Content==WorldGraph.ExpeditionContent && ExpeditionCount==0 &&
                ClearedSpaces.Length==0 && UnlockedRoutes.Length==0 && Restorations.All(WorldGraph.ArrivalFact) &&
                DiscoveredSpaces.All(id=>WorldGraph.ArrivalRoom(id)||id==StableIds.Bank);
        }
    }

    public sealed partial class GameSession
    {
        public static SaveData StartArrival(bool reviewAtTesa=false)
        {
            string space=reviewAtTesa?StableIds.Bank:WorldGraph.ArrivalPassage;
            return new SaveData
            {
                Content=WorldGraph.ExpeditionContent,
                Restorations=new[]{WorldGraph.ArrivalStarted},
                DiscoveredSpaces=reviewAtTesa ? new[]{WorldGraph.ArrivalPassage,WorldGraph.ArrivalGallery,WorldGraph.ArrivalWater,StableIds.Bank} :
                    new[]{WorldGraph.ArrivalPassage},
                Equipment=new EquipmentData{Needle=(int)NeedleKind.Thrown,Pulse=(int)PulseForm.Original},
                Temporary=new TemporaryData{Space=space,Integrity=100,EncounterCleared=true},
                Checkpoint=space
            };
        }

        public bool ArrivalEdition { get; }
        public bool ArrivalActive => ArrivalEdition && State.ArrivalStarted;
        public bool HasNeedle => !ArrivalActive || (RescueActive ? State.RescueGift : State.ArrivalNeedle);
        public static readonly V ArrivalKeeperPosition = new V(-3.9f,-2.1f);
        public const string ArrivalWelcome = "Soy Tesa. Dejé una lámpara en el Aljibe. Quien la cuida no ha vuelto. ¿Puedes mirar junto al agua?";
        public const string ArrivalFound = "Estoy bien. La escalera cedió y tuve que bajar a la orilla. Dile a Tesa que vuelvo por la galería.";
        public const string ArrivalReward = "Gracias por encontrarle. Toma mi aguja de trabajo. También sirve para defenderte en el Lavadero.";
        public bool ArrivalTaskAvailable => RescueActive ? NearRescueParent || NearRescueChild : ArrivalActive && !HasNeedle &&
            (NearTesa || State.ArrivalSearch && !State.ArrivalKeeper && State.Temporary.Space==WorldGraph.ArrivalWater &&
                V.Distance(Combat.Player.Position,ArrivalKeeperPosition)<1.25f);

        public string ArrivalObjective
        {
            get
            {
                if (RescueActive) return RescueObjective;
                if (HasNeedle) return null;
                if (State.ArrivalKeeper) return "Vuelve con Tesa al Patio del Nudo.";
                if (State.ArrivalSearch) return "Busca a quien cuida la lámpara junto al agua del Aljibe.";
                return Safe ? "Habla con Tesa junto al taller." : string.Empty;
            }
        }

        bool ConfirmArrivalTask()
        {
            if (RescueActive) return ConfirmRescueTask();
            var next=State.Copy();
            string fact, line;
            if (NearTesa && !State.ArrivalSearch) { fact=WorldGraph.ArrivalSearch; line=ArrivalWelcome; }
            else if (!NearTesa) { fact=WorldGraph.ArrivalKeeper; line=ArrivalFound; }
            else if (State.ArrivalKeeper) { fact=WorldGraph.ArrivalNeedle; line=ArrivalReward; }
            else
            {
                Emit("arrival.dialogue", "Busca junto al agua, al oeste del Patio. Allí se queda la lámpara encendida.");
                return true;
            }
            next.Restorations=WorldGraph.Add(next.Restorations,fact);
            if (fact==WorldGraph.ArrivalNeedle) next.Equipment.Needle=(int)NeedleKind.Thrown;
            if (!Commit(next)) return false;
            if (fact==WorldGraph.ArrivalNeedle) Combat.Select(NeedleKind.Thrown,PulseForm.Original);
            Emit(fact==WorldGraph.ArrivalNeedle ? "arrival.needle" : "arrival.dialogue",line);
            return true;
        }
    }
}
