using System;
using System.Linq;

namespace NoSpark.Renacimiento
{
    public enum RescueReviewStart { Passage, Refuge, Dungeon, Gallery }

    public static partial class WorldGraph
    {
        public const string RescueRefuge = "trama.rescate.refugio";
        public const string RescueDungeon = "trama.rescate.dependencia";
        internal const string GalleryEntry = "trama.rescate.inicio.galeria";
        internal const string RescueStarted = "trama.rescate.inicio";
        internal const string RescueLoan = "trama.rescate.prestamo";
        internal const string RescueFound = "trama.rescate.hallazgo";
        internal const string RescueGift = "trama.rescate.regalo";

        internal static bool RescueFact(string id) => id == GalleryEntry || id == RescueStarted || id == RescueLoan ||
            id == RescueFound || id == RescueGift;
        public static bool RescueRoom(string id) => id == RescueRefuge || id == RescueDungeon;
        static readonly SpaceDefinition[] rescueNodes = {
            new SpaceDefinition(RescueRefuge,"Refugio del Farol"),
            new SpaceDefinition(RescueDungeon,"Dependencia del Umbral",true)
        };
        static SpaceDefinition RescueDefinition(string id) => Array.Find(rescueNodes,node=>node.Id==id);

        static readonly RoomFootprint rescuePassage = new RoomFootprint(new V(-10,0),
            new V(-11,-2),new V(-5,-2),new V(-5,-3.35f),new V(3,-3.35f),new V(3,-2),
            new V(11,-2),new V(11,2.2f),new V(5,2.2f),new V(5,3.7f),
            new V(-7,3.7f),new V(-7,2.2f),new V(-11,2.2f));
        static readonly RoomFootprint rescueGallery = new RoomFootprint(new V(-8.5f,0),
            new V(-10,-3.5f),new V(-3,-3.5f),new V(-3,-5),new V(5,-5),new V(5,-2.6f),
            new V(10,-2.6f),new V(10,3.8f),new V(5,3.8f),new V(5,5),new V(-4,5),
            new V(-4,2.7f),new V(-10,2.7f));
        static readonly RoomFootprint rescueWater = new RoomFootprint(new V(-8.5f,0),
            new V(-10,-5),new V(1,-5),new V(1,-2),new V(10,-2),new V(10,3),
            new V(3,3),new V(3,4.35f),new V(-10,4.35f));
        static readonly RoomFootprint refuge = new RoomFootprint(new V(-7.4f,0),
            new V(-9,-3),new V(-3,-3),new V(-3,-4.5f),new V(4,-4.5f),new V(4,-2.5f),
            new V(9,-2.5f),new V(9,2.65f),new V(3,2.65f),new V(3,4.5f),
            new V(-5,4.5f),new V(-5,2.65f),new V(-9,2.65f));
        static readonly RoomFootprint dungeon = new RoomFootprint(new V(-5.7f,0),
            new V(-6.8f,-2.4f),new V(-3.5f,-2.4f),new V(-3.5f,-1.35f),new V(-1.7f,-1.35f),
            new V(-1.7f,-3.6f),new V(2.8f,-3.6f),new V(2.8f,-1.5f),new V(4.65f,-1.5f),
            new V(4.65f,-2.1f),new V(8.2f,-2.1f),new V(8.2f,2.65f),new V(4.65f,2.65f),
            new V(4.65f,1.6f),new V(2.8f,1.6f),new V(2.8f,3.45f),new V(-1.7f,3.45f),
            new V(-1.7f,1.48f),new V(-3.5f,1.48f),new V(-3.5f,2.6f),new V(-6.8f,2.6f));

        public static RoomFootprint RescueFootprint(string id) => id switch
        {
            ArrivalPassage => rescuePassage, ArrivalGallery => rescueGallery, ArrivalWater => rescueWater,
            RescueRefuge => refuge, RescueDungeon => dungeon, _ => null
        };

        static readonly Box[] cisternWater={new Box(new V(-4.8f,-2.0f),new V(6.6f,2.8f))};
        public static ReadOnlySpan<Box> RescueObstacles(string room) =>
            room==ArrivalWater ? cisternWater : Array.Empty<Box>();

        static Connection RescueLink(string name,string from,string to,V marker)
        {
            return new Connection("rescate."+name,from,to,marker,footprint:RescueFootprint(from));
        }

        static readonly Connection[] rescueLinks = {
            RescueLink("pasillo.galeria",ArrivalPassage,ArrivalGallery,new V(10.25f,0)),
            RescueLink("galeria.pasillo",ArrivalGallery,ArrivalPassage,new V(-9.25f,0)),
            RescueLink("galeria.aljibe",ArrivalGallery,ArrivalWater,new V(9.25f,0)),
            RescueLink("aljibe.galeria",ArrivalWater,ArrivalGallery,new V(-9.25f,0)),
            RescueLink("aljibe.refugio",ArrivalWater,RescueRefuge,new V(9.25f,0)),
            RescueLink("refugio.aljibe",RescueRefuge,ArrivalWater,new V(-8.25f,0)),
            RescueLink("refugio.dependencia",RescueRefuge,RescueDungeon,new V(.3f,-3.75f)),
            RescueLink("dependencia.refugio",RescueDungeon,RescueRefuge,new V(-6.05f,0)),
            RescueLink("refugio.patio",RescueRefuge,StableIds.Bank,new V(8.25f,0)),
            RescueLink("patio.refugio",StableIds.Bank,RescueRefuge,new V(-8.1f,2.45f))
        };
        static SpaceDefinition[] rescueCampaign;
        static Connection[] rescueConnections;
        public static SpaceDefinition[] CampaignWithRescue => rescueCampaign ??=
            CampaignWithArrival.Concat(rescueNodes).ToArray();
        public static Connection[] ConnectionsWithRescue => rescueConnections ??=
            ArchiveRunConnections.Concat(rescueLinks).ToArray();

        public static bool ValidateRescue() =>
            SetValid(CampaignWithRescue.Select(node=>node.Id).ToArray(),id=>Find(id)!=null) &&
            SetValid(ConnectionsWithRescue.Select(edge=>edge.Id).ToArray(),id=>!string.IsNullOrEmpty(id)) &&
            rescueLinks.All(edge=>Find(edge.From)!=null && Find(edge.To)!=null &&
                rescueLinks.Any(back=>back.From==edge.To && back.To==edge.From) &&
                ConnectionsWithRescue.All(other=>other==edge || other.From!=edge.From ||
                    V.Distance(other.Door,edge.Door)>=2*GameSession.DoorUseRadius));
    }

    public sealed partial class SaveData
    {
        public bool RescueStarted => WorldGraph.Has(Restorations,WorldGraph.RescueStarted);
        public bool RescueLoan => WorldGraph.Has(Restorations,WorldGraph.RescueLoan);
        public bool RescueFound => WorldGraph.Has(Restorations,WorldGraph.RescueFound);
        public bool RescueGift => WorldGraph.Has(Restorations,WorldGraph.RescueGift);

        public bool StartsInGallery => WorldGraph.Has(Restorations,WorldGraph.GalleryEntry);

        bool ValidRescue()
        {
            bool gallery=WorldGraph.Has(DiscoveredSpaces,WorldGraph.ArrivalGallery);
            bool water=WorldGraph.Has(DiscoveredSpaces,WorldGraph.ArrivalWater);
            bool refuge=WorldGraph.Has(DiscoveredSpaces,WorldGraph.RescueRefuge);
            bool dungeon=WorldGraph.Has(DiscoveredSpaces,WorldGraph.RescueDungeon);
            bool cleared=WorldGraph.Has(ClearedSpaces,WorldGraph.RescueDungeon);
            bool crossing=WorldGraph.Has(DiscoveredSpaces,WorldGraph.RescueCrossing);
            bool cell=WorldGraph.Has(DiscoveredSpaces,WorldGraph.RescueCell);
            bool crossingCleared=WorldGraph.Has(ClearedSpaces,WorldGraph.RescueCrossing);
            if (crossing&&!dungeon || crossingCleared&&!crossing || cell&&(!crossing||!crossingCleared&&!RescueFound)) return false;
            if (ArrivalSearch || ArrivalKeeper || ArrivalNeedle || water&&!gallery || refuge&&!water ||
                RescueLoan&&!refuge || dungeon&&!RescueLoan || cleared&&!dungeon ||
                RescueFound&&!cleared || RescueGift&&!RescueFound ||
                WorldGraph.Has(DiscoveredSpaces,StableIds.Bank)&&!RescueGift) return false;
            return RescueGift || Content==WorldGraph.ExpeditionContent && ExpeditionCount==0 &&
                Equipment.Needle==(int)NeedleKind.Thrown && UnlockedRoutes.Length==0 &&
                ClearedSpaces.All(id=>id==WorldGraph.RescueDungeon||id==WorldGraph.RescueCrossing) &&
                Restorations.All(id=>id==WorldGraph.ArrivalStarted || WorldGraph.RescueFact(id)) &&
                DiscoveredSpaces.All(id=>WorldGraph.ArrivalRoom(id)||WorldGraph.RescueRoom(id)||WorldGraph.RescueDepth(id));
        }
    }

    public sealed partial class GameSession
    {
        public bool RescueEdition { get; }
        public bool RescueActive => ArrivalActive && State.RescueStarted;
        public bool RescueLoanInUse => RescueActive && State.RescueLoan && !State.RescueGift &&
            IsRescueInterior;
        public bool CanUseNeedle => HasNeedle || RescueLoanInUse;
        public static readonly V RescueParentPosition = new V(-2.45f,2.35f);
        public static readonly V RescueChildPosition = new V(6.6f,.58f);

        public static SaveData StartRescue(RescueReviewStart start=RescueReviewStart.Passage)
        {
            var seed=StartArrival();
            seed.Restorations=WorldGraph.Add(seed.Restorations,WorldGraph.RescueStarted);
            if (start==RescueReviewStart.Passage) return seed;
            if (start==RescueReviewStart.Gallery)
            {
                seed.Restorations=WorldGraph.Add(seed.Restorations,WorldGraph.GalleryEntry);
                seed.DiscoveredSpaces=new[]{WorldGraph.ArrivalGallery};
                seed.Temporary.Space=seed.Checkpoint=WorldGraph.ArrivalGallery;
                return seed;
            }
            seed.DiscoveredSpaces=new[]{WorldGraph.ArrivalPassage,WorldGraph.ArrivalGallery,
                WorldGraph.ArrivalWater,WorldGraph.RescueRefuge};
            seed.Temporary.Space=seed.Checkpoint=WorldGraph.RescueRefuge;
            if (start!=RescueReviewStart.Dungeon) return seed;
            seed.Restorations=WorldGraph.Add(seed.Restorations,WorldGraph.RescueLoan);
            seed.DiscoveredSpaces=WorldGraph.Add(seed.DiscoveredSpaces,WorldGraph.RescueDungeon);
            seed.Temporary.Space=seed.Checkpoint=WorldGraph.RescueDungeon;
            seed.Temporary.EncounterCleared=false;
            return seed;
        }

        bool ArrivalRouteOpen(Connection edge)
        {
            if (State.StartsInGallery && (edge.From==WorldGraph.ArrivalPassage || edge.To==WorldGraph.ArrivalPassage)) return false;
            if (!RescueActive) return HasNeedle || edge.To==StableIds.Bank || WorldGraph.ArrivalRoom(edge.To);
            if (WorldGraph.RescueInterior(edge.To)) return State.RescueLoan;
            return HasNeedle || WorldGraph.ArrivalRoom(edge.To) || edge.To==WorldGraph.RescueRefuge;
        }

        public bool NearRescueParent => RescueActive && !State.RescueGift && State.Temporary.Space==WorldGraph.RescueRefuge &&
            V.Distance(Combat.Player.Position,ExpandedRescue?FatherPosition:RescueParentPosition)<1.35f;
        public bool NearRescueChild => RescueActive && !State.RescueFound && State.Temporary.Space==(ExpandedRescue?WorldGraph.RescueCell:WorldGraph.RescueDungeon) &&
            V.Distance(Combat.Player.Position,ExpandedRescue?RescueCellChild:RescueChildPosition)<1.35f;
        string RescueObjective => IsRescueInterior
            ? State.RescueFound ? "Regresa al refugio con la niña." : "Avanza por la dependencia. Busca a la niña al fondo."
            : State.Temporary.Space==WorldGraph.RescueRefuge
                ? State.RescueGift ? "Sigue al este hacia el Patio del Nudo." : State.RescueFound ? "Vuelve con su padre junto al farol."
                : State.RescueLoan ? "Baja por la puerta iluminada. Busca a la niña." : "Habla con el hombre junto al farol."
                : null;

        bool ConfirmRescueTask()
        {
            string fact, kind, message;
            if (NearRescueChild)
            {
                if (!Combat.Completed)
                {
                    Emit("rescue.child","Aquí estoy. Esa cosa está entre los dos.");
                    return true;
                }
                fact=WorldGraph.RescueFound;kind="rescue.child";
                message="¿Mi padre está ahí fuera? Llévame con él. Conozco el camino de vuelta.";
            }
            else if (!State.RescueLoan)
            {
                fact=WorldGraph.RescueLoan;kind="rescue.loan";
                message="Mi hija bajó por la lámpara de su madre. No ha vuelto. Toma mi aguja. Yo… no consigo bajar.";
            }
            else if (!State.RescueFound)
            {
                Emit("rescue.parent","La puerta de abajo lleva a la dependencia. Se llevó la lámpara pequeña.");
                return true;
            }
            else
            {
                if (DaughterAccompanying && V.Distance(DaughterPosition,FatherPosition)>1.85f)
                {
                    Emit("rescue.parent","Estoy aquí. Ven, cariño.");
                    return true;
                }
                fact=WorldGraph.RescueGift;kind="rescue.gift";
                message="Ya estás aquí. Ven, hija. Y tú, Miga, quédate la aguja. Quiero que la tengas.";
            }

            var next=State.Copy();
            ConfirmRoom(next);
            next.Restorations=WorldGraph.Add(next.Restorations,fact);
            if (!Commit(next)) return false;
            if (fact==WorldGraph.RescueFound) BeginDaughterEscort();
            Emit(kind,message);
            return true;
        }
    }
}
