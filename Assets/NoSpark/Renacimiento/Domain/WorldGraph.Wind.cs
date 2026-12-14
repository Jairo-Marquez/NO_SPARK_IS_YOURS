using System;
using System.Linq;

namespace NoSpark.Renacimiento
{
    public static partial class WorldGraph
    {
        public const string WindEscarpment="world.trama.viento.escarpa", WindCourt="world.trama.viento.veletas",
            WindLookout="world.trama.viento.mirador", WindPortal="world.trama.viento.portal",
            WindGallery="world.trama.viento.ojetes", WindSails="world.trama.viento.velas",
            WindCounterweight="world.trama.viento.contrapeso";
        public const string WindStartRoute="viento.reparto", WindGuardianRoute="viento.contrapeso",
            WindShortcut="viento.salida", WindDungeonEntry="viento.umbral",
            WindRestored="world.service.viento.signal", WindCache="world.discover.viento.reserva";
        public const string WindDungeonName="Telar del Viento";

        static readonly SpaceDefinition[] windSpaces={
            new SpaceDefinition(WindEscarpment,"Alto de las Cometas · Escarpa de los hilos"),
            new SpaceDefinition(WindCourt,"Alto de las Cometas · Patio de las Veletas"),
            new SpaceDefinition(WindLookout,"Alto de las Cometas · Mirador de las cuerdas"),
            new SpaceDefinition(WindPortal,"Telar del Viento · Portal"),
            new SpaceDefinition(WindGallery,"Telar del Viento · Galería de los Ojetes",true),
            new SpaceDefinition(WindSails,"Telar del Viento · Cámara de las Velas",true),
            new SpaceDefinition(WindCounterweight,"Telar del Viento · Sala del Contrapeso",true)
        };

        static readonly RoomFootprint windEscarpmentShape=new RoomFootprint(new V(-15.8f,0),
            new V(-17,-2.8f),new V(-8,-2.8f),new V(-8,-4.4f),new V(3,-4.4f),
            new V(3,-6),new V(17,-6),new V(17,2.7f),new V(10,2.7f),
            new V(10,5.6f),new V(-1,5.6f),new V(-1,2.7f),new V(-17,2.7f));
        static readonly RoomFootprint windCourtShape=new RoomFootprint(new V(-9.8f,0),
            new V(-11,-2.9f),new V(-6,-2.9f),new V(-6,-5.6f),new V(9,-5.6f),
            new V(9,-2.8f),new V(13,-2.8f),new V(13,2.8f),new V(5,2.8f),
            new V(5,6),new V(-3,6),new V(-3,3.1f),new V(-11,3.1f));
        static readonly RoomFootprint windLookoutShape=new RoomFootprint(new V(-7.1f,0),
            new V(-8.4f,-2.2f),new V(-4,-2.2f),new V(-4,-4.3f),new V(4,-4.3f),
            new V(4,-1.6f),new V(8.3f,-1.6f),new V(8.3f,2.3f),new V(5.2f,2.3f),
            new V(5.2f,5.4f),new V(-2.3f,5.4f),new V(-2.3f,2.2f),new V(-8.4f,2.2f));
        static readonly RoomFootprint windPortalShape=new RoomFootprint(new V(-7.5f,0),
            new V(-8.7f,-2.4f),new V(-4.2f,-2.4f),new V(-4.2f,-3.8f),new V(3.2f,-3.8f),
            new V(3.2f,-2.35f),new V(8.7f,-2.35f),new V(8.7f,2.35f),new V(4.3f,2.35f),
            new V(4.3f,4.2f),new V(-3.5f,4.2f),new V(-3.5f,2.5f),new V(-8.7f,2.5f));
        static readonly RoomFootprint windGalleryShape=new RoomFootprint(new V(-9.5f,0),
            new V(-10.8f,-2.7f),new V(-5.7f,-2.7f),new V(-5.7f,-4.6f),new V(2.5f,-4.6f),
            new V(2.5f,-3.4f),new V(10.8f,-3.4f),new V(10.8f,2.7f),new V(4.3f,2.7f),
            new V(4.3f,4.4f),new V(-4.2f,4.4f),new V(-4.2f,2.6f),new V(-10.8f,2.6f));
        static readonly RoomFootprint windSailsShape=new RoomFootprint(new V(-10.7f,0),
            new V(-12,-2.8f),new V(-6.5f,-2.8f),new V(-6.5f,-4.9f),new V(5.4f,-4.9f),
            new V(5.4f,-3.1f),new V(12,-3.1f),new V(12,2.8f),new V(6.2f,2.8f),
            new V(6.2f,4.8f),new V(-7.3f,4.8f),new V(-7.3f,2.6f),new V(-12,2.6f));
        static readonly RoomFootprint windCounterweightShape=new RoomFootprint(new V(-10.7f,0),
            new V(-12,-3),new V(-7.2f,-3),new V(-7.2f,-4.9f),new V(6,-4.9f),
            new V(6,-3.1f),new V(12,-3.1f),new V(12,3.15f),new V(6.3f,3.15f),
            new V(6.3f,5.1f),new V(-6.7f,5.1f),new V(-6.7f,2.8f),new V(-12,2.8f));

        public static RoomFootprint WindFootprint(string room)=>room switch
        {
            WindEscarpment=>windEscarpmentShape, WindCourt=>windCourtShape, WindLookout=>windLookoutShape,
            WindPortal=>windPortalShape, WindGallery=>windGalleryShape, WindSails=>windSailsShape,
            WindCounterweight=>windCounterweightShape, _=>null
        };

        static readonly Box[] windGalleryCover={
            new Box(new V(-1.85f,1.4f),new V(2.25f,1.0f)),
            new Box(new V(1.5f,-2.2f),new V(1.15f,1.3f))
        };
        static readonly Box[] windSailsCover={
            new Box(new V(-2.8f,1.6f),new V(2.5f,1.05f)),
            new Box(new V(.7f,-2.55f),new V(2.7f,1.05f)),
            new Box(new V(4.2f,2.35f),new V(1.05f,1.5f))
        };
        static readonly Box[] windCounterweightCover={
            new Box(new V(-2.8f,2.15f),new V(1.3f,1.4f)),
            new Box(new V(-2.8f,-2.15f),new V(1.3f,1.4f))
        };
        public static ReadOnlySpan<Box> WindObstacles(string room)=>room switch
        {
            WindGallery=>windGalleryCover, WindSails=>windSailsCover,
            WindCounterweight=>windCounterweightCover, _=>Array.Empty<Box>()
        };
        static SpaceDefinition WindDefinition(string room)=>Array.Find(windSpaces,s=>s.Id==room);
        public static bool WindSpace(string room)=>WindDefinition(room)!=null;
        public static bool IsWindDungeon(string room)=>room==WindPortal||room==WindGallery||room==WindSails||room==WindCounterweight;
        public static bool WindLink(Connection edge)=>edge!=null && (WindSpace(edge.From)||WindSpace(edge.To));
        public static bool WindFact(string fact)=>fact==WindRestored||fact==WindCache;

        static Connection WindEdge(string id,string from,string to,V marker,string gate="")=>
            new Connection(id,from,to,marker,gate,WindFootprint(from)??ArchiveFootprint(from));
        static readonly Connection[] windLinks={
            WindEdge("viento.patio.escarpa",Delivery,WindEscarpment,new V(1.7f,-5.7f),WindStartRoute),
            WindEdge("viento.escarpa.patio",WindEscarpment,Delivery,new V(-16.25f,0)),
            WindEdge("viento.escarpa.veletas",WindEscarpment,WindCourt,new V(16.25f,0)),
            WindEdge("viento.veletas.escarpa",WindCourt,WindEscarpment,new V(-10.25f,0)),
            WindEdge("viento.escarpa.mirador",WindEscarpment,WindLookout,new V(5,4.85f)),
            WindEdge("viento.mirador.escarpa",WindLookout,WindEscarpment,new V(-7.65f,0)),
            WindEdge("viento.veletas.mirador",WindCourt,WindLookout,new V(1,5.25f)),
            WindEdge("viento.mirador.veletas",WindLookout,WindCourt,new V(0,-3.55f)),
            WindEdge(WindDungeonEntry,WindCourt,WindPortal,new V(12.25f,0)),
            WindEdge("viento.portal.veletas",WindPortal,WindCourt,new V(-7.95f,0)),
            WindEdge("viento.portal.galeria",WindPortal,WindGallery,new V(7.95f,0)),
            WindEdge("viento.galeria.portal",WindGallery,WindPortal,new V(-10.05f,0)),
            WindEdge("viento.galeria.velas",WindGallery,WindSails,new V(10.05f,0)),
            WindEdge("viento.velas.galeria",WindSails,WindGallery,new V(-11.25f,0)),
            WindEdge("viento.velas.contrapeso",WindSails,WindCounterweight,new V(11.25f,0),WindGuardianRoute),
            WindEdge("viento.contrapeso.velas",WindCounterweight,WindSails,new V(-11.25f,0)),
            WindEdge("viento.contrapeso.veletas",WindCounterweight,WindCourt,new V(3,4.35f),WindShortcut),
            WindEdge("viento.veletas.contrapeso",WindCourt,WindCounterweight,new V(6,-4.85f),WindShortcut),
        };
        static SpaceDefinition[] windCampaignSpaces;
        static Connection[] windCampaignLinks;
        public static SpaceDefinition[] WindCampaignSpaces=>windCampaignSpaces??=ExpandedRescueSpaces.Concat(windSpaces).ToArray();
        public static Connection[] WindCampaignConnections=>windCampaignLinks??=ExpandedRescueConnections.Concat(windLinks).ToArray();

        public static bool ValidateWindCampaign()=>ValidateExpandedRescue() &&
            SetValid(WindCampaignSpaces.Select(s=>s.Id).ToArray(),id=>Find(id)!=null) &&
            SetValid(WindCampaignConnections.Select(e=>e.Id).ToArray(),id=>!string.IsNullOrEmpty(id)) &&
            windLinks.All(edge=>Find(edge.From)!=null&&Find(edge.To)!=null &&
                windLinks.Any(reverse=>reverse.From==edge.To&&reverse.To==edge.From) &&
                WindCampaignConnections.All(other=>other==edge||other.From!=edge.From||
                    V.Distance(other.Door,edge.Door)>=2*GameSession.DoorUseRadius));
    }
}
