using System;
using System.Linq;

namespace NoSpark.Renacimiento
{
    public static partial class WorldGraph
    {
        public const string CisternTrail="world.trama.cisternas.acequia", CisternRefuge="world.trama.cisternas.calices",
            CisternDrying="world.trama.cisternas.secadero", CisternArch="world.trama.cisternas.aforos",
            CisternVessels="world.trama.cisternas.vasos", CisternWell="world.trama.cisternas.pozo",
            CisternSpillway="world.trama.cisternas.rebosadero", CisternGallery="world.trama.cisternas.retorno";
        public const string CisternStart="cisternas.senal", CisternLowPass="cisternas.cota.baja",
            CisternHighPass="cisternas.cota.alta", CisternRescuedPass="cisternas.ivo",
            CisternReturn="cisternas.vuelta", CisternDungeonEntry="cisternas.entrada";
        public const string CisternLow="world.service.cisternas.cota.baja", CisternRescue="world.service.cisternas.ivo",
            CisternRestored="world.service.cisternas.rebosadero", CisternSecret="world.discover.cisternas.cuenta";
        public const string CisternName="Cisternas del Eco";

        static readonly SpaceDefinition[] cisternSpaces={
            new SpaceDefinition(CisternTrail,"Cisternas · Acequia Alta"),
            new SpaceDefinition(CisternRefuge,"Cisternas · Patio de los Cálices"),
            new SpaceDefinition(CisternDrying,"Cisternas · Secadero de cuentas"),
            new SpaceDefinition(CisternArch,"Cisternas · Arco de Aforos",true),
            new SpaceDefinition(CisternVessels,"Cisternas · Los Vasos",true),
            new SpaceDefinition(CisternWell,"Cisternas · Pozo de Ivo"),
            new SpaceDefinition(CisternSpillway,"Cisternas · Rebosadero",true),
            new SpaceDefinition(CisternGallery,"Cisternas · Galería de retorno")
        };

        static RoomFootprint CisternPlant(float x,float y,params float[] xy)
        {
            var points=new V[xy.Length/2];
            for(int i=0;i<points.Length;i++) points[i]=new V(xy[2*i],xy[2*i+1]);
            return new RoomFootprint(new V(x,y),points);
        }

        static readonly RoomFootprint cisternTrail=CisternPlant(-14.7f,0,
            -16,-2.7f,-7,-2.7f,-7,-4.5f,4,-4.5f,4,-2.4f,16,-2.4f,16,2.6f,6,2.6f,6,5.0f,-4,5.0f,-4,2.6f,-16,2.6f);
        static readonly RoomFootprint cisternRefuge=CisternPlant(-10,0,
            -11,-3.5f,-7,-3.5f,-7,-5.2f,8,-5.2f,8,-3.0f,12,-3.0f,12,3.1f,5,3.1f,5,5.8f,-4,5.8f,-4,3.3f,-11,3.3f);
        static readonly RoomFootprint cisternDrying=CisternPlant(-7,0,
            -8,-2.6f,-4,-2.6f,-4,-4.6f,4,-4.6f,4,-2.4f,8,-2.4f,8,2.0f,5,2.0f,5,4.7f,-3,4.7f,-3,2.7f,-8,2.7f);
        static readonly RoomFootprint cisternArch=CisternPlant(-10.6f,0,
            -12,-2.5f,-6,-2.5f,-6,-4.1f,6,-4.1f,6,-3.0f,12,-3.0f,12,3.0f,4,3.0f,4,4.4f,-4,4.4f,-4,2.5f,-12,2.5f);
        static readonly RoomFootprint cisternVessels=CisternPlant(-10.6f,0,
            -12,-3.8f,-6,-3.8f,-6,-5.4f,7,-5.4f,7,-3.3f,12,-3.3f,12,2.7f,7,2.7f,7,5.4f,-6,5.4f,-6,3.2f,-12,3.2f);
        static readonly RoomFootprint cisternWell=CisternPlant(-8.1f,0,
            -9.2f,-2.8f,-5,-2.8f,-5,-4.0f,3,-4.0f,3,-2.8f,9.2f,-2.8f,9.2f,2.8f,5,2.8f,5,5.2f,-2.2f,5.2f,-2.2f,2.6f,-9.2f,2.6f);
        static readonly RoomFootprint cisternSpillway=CisternPlant(-10.9f,0,
            -12,-3.5f,-8,-3.5f,-8,-5.3f,7,-5.3f,7,-3.1f,12,-3.1f,12,3.7f,8,3.7f,8,5.6f,-6,5.6f,-6,3.2f,-12,3.2f);
        static readonly RoomFootprint cisternGallery=CisternPlant(-8,0,
            -9,-3,-4,-3,-4,-4.8f,4,-4.8f,4,-3,10,-3,10,3.2f,4,3.2f,4,4.7f,-4,4.7f,-4,3,-9,3);

        static SpaceDefinition CisternDefinition(string room)=>Array.Find(cisternSpaces,s=>s.Id==room);
        public static bool CisternSpace(string room)=>CisternDefinition(room)!=null;
        public static bool CisternFact(string fact)=>fact==CisternLow||fact==CisternRescue||fact==CisternRestored||fact==CisternSecret;
        public static bool CisternEdge(Connection edge)=>edge!=null&&(CisternSpace(edge.From)||CisternSpace(edge.To));
        public static RoomFootprint CisternFootprint(string room)=>room switch
        {
            CisternTrail=>cisternTrail,CisternRefuge=>cisternRefuge,CisternDrying=>cisternDrying,CisternArch=>cisternArch,
            CisternVessels=>cisternVessels,CisternWell=>cisternWell,CisternSpillway=>cisternSpillway,CisternGallery=>cisternGallery,_=>null
        };

        static readonly Box[] archCover={new Box(new V(-2.8f,1.78f),new V(1.8f,1.3f)),
            new Box(new V(4.0f,-2.05f),new V(2.7f,1.24f))};
        public static ReadOnlySpan<Box> CisternObstacles(string room)=>room==CisternArch?archCover:Array.Empty<Box>();

        // The two water states close different crossings. The crank is west of either volume.
        public static Box CisternFloodBarrier(bool low)=>low?
            new Box(new V(-.8f,2.34f),new V(1.6f,6.18f)):new Box(new V(-.8f,-2.37f),new V(1.6f,6.24f));
        public static Box CisternHinge(bool north)=>new Box(new V(-1.9f,north?2.35f:-2.35f),new V(2.30f,2.55f));

        static Connection CisternLink(string id,string from,string to,V threshold,string gate="")=>
            new Connection("cisternas."+id,from,to,threshold,gate,
                CisternFootprint(from)??WindFootprint(from)??ArchiveFootprint(from));

        static readonly Connection[] cisternLinks={
            CisternLink("veletas.acequia",WindCourt,CisternTrail,new V(-1.7f,-4.95f),CisternStart),
            CisternLink("acequia.veletas",CisternTrail,WindCourt,new V(-15.25f,0)),
            CisternLink("acequia.calices",CisternTrail,CisternRefuge,new V(15.22f,0)),
            CisternLink("calices.acequia",CisternRefuge,CisternTrail,new V(-10.30f,0)),
            CisternLink("acequia.secadero",CisternTrail,CisternDrying,new V(1.5f,4.22f)),
            CisternLink("secadero.acequia",CisternDrying,CisternTrail,new V(-7.18f,0)),
            CisternLink("calices.secadero",CisternRefuge,CisternDrying,new V(-.4f,5.02f)),
            CisternLink("secadero.calices",CisternDrying,CisternRefuge,new V(0,-3.84f)),
            CisternLink("entrada",CisternRefuge,CisternArch,new V(11.24f,0)),
            CisternLink("aforos.calices",CisternArch,CisternRefuge,new V(-11.24f,0)),
            CisternLink("aforos.vasos",CisternArch,CisternVessels,new V(11.24f,0)),
            CisternLink("vasos.aforos",CisternVessels,CisternArch,new V(-11.24f,0)),
            CisternLink("vasos.pozo",CisternVessels,CisternWell,new V(11.24f,-1.5f),CisternLowPass),
            CisternLink("pozo.vasos",CisternWell,CisternVessels,new V(-8.46f,0)),
            CisternLink("vasos.secadero",CisternVessels,CisternDrying,new V(4.9f,4.76f),CisternHighPass),
            CisternLink("secadero.vasos",CisternDrying,CisternVessels,new V(7.22f,0),CisternHighPass),
            CisternLink("pozo.rebosadero",CisternWell,CisternSpillway,new V(8.48f,0),CisternRescuedPass),
            CisternLink("rebosadero.pozo",CisternSpillway,CisternWell,new V(-11.27f,0)),
            CisternLink("rebosadero.retorno",CisternSpillway,CisternGallery,new V(3.8f,4.83f),CisternReturn),
            CisternLink("retorno.rebosadero",CisternGallery,CisternSpillway,new V(-8.27f,0),CisternReturn),
            CisternLink("retorno.calices",CisternGallery,CisternRefuge,new V(0,-4.08f),CisternReturn),
            CisternLink("calices.retorno",CisternRefuge,CisternGallery,new V(1,-4.45f),CisternReturn),
            CisternLink("retorno.sobres",CisternGallery,Delivery,new V(9.24f,0),CisternReturn),
            CisternLink("sobres.retorno",Delivery,CisternGallery,new V(-9.85f,-5.7f),CisternReturn)
        };

        static SpaceDefinition[] cisternCampaignSpaces;
        static Connection[] cisternCampaignConnections;
        public static SpaceDefinition[] CisternCampaignSpaces=>cisternCampaignSpaces??=WindCampaignSpaces.Concat(cisternSpaces).ToArray();
        public static Connection[] CisternCampaignConnections=>cisternCampaignConnections??=WindCampaignConnections.Concat(cisternLinks).ToArray();

        public static bool ValidateCisternCampaign()=>ValidateWindCampaign() &&
            SetValid(CisternCampaignSpaces.Select(s=>s.Id).ToArray(),id=>Find(id)!=null) &&
            SetValid(CisternCampaignConnections.Select(e=>e.Id).ToArray(),id=>!string.IsNullOrWhiteSpace(id)) &&
            cisternLinks.All(e=>Find(e.From)!=null&&Find(e.To)!=null &&
                cisternLinks.Any(other=>other.From==e.To&&other.To==e.From) &&
                CisternCampaignConnections.All(other=>other==e||other.From!=e.From||
                    V.Distance(other.Door,e.Door)>=2*GameSession.DoorUseRadius));
    }
}
