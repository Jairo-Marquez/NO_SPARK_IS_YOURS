using System;
using System.Linq;

namespace NoSpark.Renacimiento
{
    public static partial class WorldGraph
    {
        const string VigiliaPrefix="world.trama.vigilia.";
        public const string VigiliaEaves=VigiliaPrefix+"alar", VigiliaAsh=VigiliaPrefix+"ceniza",
            VigiliaAtrium=VigiliaPrefix+"atrio", VigiliaBench=VigiliaPrefix+"banco",
            VigiliaPlatform=VigiliaPrefix+"anden", VigiliaMarkers=VigiliaPrefix+"marcadores",
            VigiliaRest=VigiliaPrefix+"llaves", VigiliaSide=VigiliaPrefix+"turnos",
            VigiliaBoss=VigiliaPrefix+"bisagra", VigiliaExit=VigiliaPrefix+"deriva";
        public const string VigiliaDungeonName="Estación de Vigilia", VigiliaEntrance="vigilia.atrio.banco",
            VigiliaUpperAccess="vigilia.cornisa.disponible", VigiliaLowerAccess="vigilia.calco.disponible",
            VigiliaPass="vigilia.bisagra.despejada", VigiliaReturnGate="vigilia.registro.entendido";
        public const string VigiliaLedger="world.discover.vigilia.registro", VigiliaChalk="world.discover.vigilia.marcas",
            VigiliaSideProof="world.discover.vigilia.turnos", VigiliaSiraMark="world.service.vigilia.mapa";
        public const string VigiliaDestination="Atrio de las Dos Torres";

        static readonly SpaceDefinition[] vigiliaSpaces={
            new(VigiliaEaves,"Vigilia · Camino del Alar"),new(VigiliaAsh,"Vigilia · Patio de la Ceniza"),
            new(VigiliaAtrium,"Vigilia · Andén de las Dos Puertas"),new(VigiliaBench,"Vigilia · Banco de los Espejos"),
            new(VigiliaPlatform,"Vigilia · Andén de Carga",true),new(VigiliaMarkers,"Vigilia · Sala de Marcadores",true),
            new(VigiliaRest,"Vigilia · Descanso de las Llaves"),new(VigiliaSide,"Vigilia · Archivo de Turnos",true),
            new(VigiliaBoss,"Vigilia · Sala de la Bisagra",true),new(VigiliaExit,"Vigilia · Puerta de la Deriva")
        };

        static RoomFootprint VigiliaFoot(float west,float east,float south,float north,float wing)
        {
            return new RoomFootprint(new V(-west+1.3f,0),new[]{
                new V(-west,-south+1.46f),new V(-6,-south+1.46f),new V(-6,-south),new V(wing,-south),
                new V(wing,-south+1.15f),new V(east,-south+1.15f),new V(east,north-1.4f),
                new V(6,north-1.4f),new V(6,north),new V(-3.8f,north),new V(-3.8f,north-1.35f),
                new V(-west,north-1.35f)});
        }

        static readonly RoomFootprint[] vigiliaShapes={
            VigiliaFoot(15.2f,14,5.9f,6.6f,5),VigiliaFoot(11.5f,13,5.9f,5.9f,5.6f),
            VigiliaFoot(12.2f,14,6.2f,6.3f,5.6f),VigiliaFoot(10.6f,11.6f,5,5.3f,4.6f),
            VigiliaFoot(11,11.5f,5.1f,5.2f,5.1f),VigiliaFoot(11.6f,12,5.4f,5.55f,6),
            VigiliaFoot(10.2f,11.4f,5.5f,5.6f,5.7f),VigiliaFoot(10.6f,11.6f,5.15f,5.25f,4.1f),
            VigiliaFoot(12,12.4f,5.9f,6.1f,6.35f),VigiliaFoot(11.8f,12.1f,5.3f,6,5.1f)
        };

        static SpaceDefinition VigiliaDefinition(string room)=>Array.Find(vigiliaSpaces,s=>s.Id==room);
        public static bool VigiliaSpace(string room)=>VigiliaDefinition(room)!=null;
        public static bool VigiliaInterior(string id)=>VigiliaSpace(id)&&id!=VigiliaEaves&&id!=VigiliaAsh&&id!=VigiliaAtrium;
        public static bool VigiliaHasMirrors(string id)=>id==VigiliaBench||id==VigiliaPlatform||id==VigiliaMarkers||id==VigiliaSide||id==VigiliaBoss;
        public static bool VigiliaEdge(Connection edge)=>edge!=null&&(VigiliaSpace(edge.From)||VigiliaSpace(edge.To));
        public static bool VigiliaFact(string id)=>id==VigiliaLedger||id==VigiliaChalk||id==VigiliaSideProof||id==VigiliaSiraMark||id==GameSession.VigiliaRestFact;

        public static RoomFootprint VigiliaFootprint(string room)
        {
            for(int i=0;i<vigiliaSpaces.Length;i++) if(vigiliaSpaces[i].Id==room)return vigiliaShapes[i];
            return null;
        }

        public static V VigiliaBossOrigin=>new(5.2f,0);
        public static V VigiliaMirrorCenter(int index)=>new(-1.25f,index==0?2.25f:-2.25f);
        public static V VigiliaAnchor(int index)=>new(4.55f,index==0?4.38f:-4.38f);
        public static V VigiliaLamp(int index)=>new(-6.35f,index==0?2.45f:-2.55f);
        public static V VigiliaMirrorSize=>new(2.05f,.21f);

        public static V VigiliaMirrorAxis(int index,bool aimed)
        {
            V center=VigiliaMirrorCenter(index);
            V incoming=(center-VigiliaBossOrigin).normalized;
            V outgoing=aimed?(VigiliaAnchor(index)-center).normalized:new V(.28f,index==0?-.96f:.96f).normalized;
            return V.Perpendicular((incoming-outgoing).normalized);
        }

        static readonly Box[] vigiliaAndenCover={new(new V(3.4f,-2.95f),new V(1.18f,1.01f))};
        static readonly Box[] vigiliaMarkerCover={new(new V(-4.65f,3.52f),new V(1.43f,1.26f)),
            new(new V(5.1f,-2.9f),new V(1.42f,.88f))};
        static readonly Box[] vigiliaSideCover={new(new V(2.6f,2.77f),new V(2.1f,.9f))};
        static readonly Box[] vigiliaBossCover={new(new V(-7.5f,0),new V(.85f,1.79f))};
        public static ReadOnlySpan<Box> VigiliaObstacles(string id)=>id switch
        {
            VigiliaPlatform=>vigiliaAndenCover,VigiliaMarkers=>vigiliaMarkerCover,
            VigiliaSide=>vigiliaSideCover,VigiliaBoss=>vigiliaBossCover,_=>Array.Empty<Box>()
        };

        static Connection VigiliaLink(string id,string a,string b,float x,float y,string gate="")=>new(
            "vigilia."+id,a,b,new V(x,y),gate,VigiliaFootprint(a)??PathsFootprint(a)??ArchiveFootprint(a));
        static readonly Connection[] vigiliaLinks={
            VigiliaLink("cornisa.alar",PathsOverlook,VigiliaEaves,1.0f,4.30f,VigiliaUpperAccess),
            VigiliaLink("alar.cornisa",VigiliaEaves,PathsOverlook,-14.44f,0),
            VigiliaLink("lucernas.ceniza",PathsGlass,VigiliaAsh,10.2f,0,VigiliaLowerAccess),
            VigiliaLink("ceniza.lucernas",VigiliaAsh,PathsGlass,-10.74f,0),
            VigiliaLink("alar.atrio",VigiliaEaves,VigiliaAtrium,13.24f,0),
            VigiliaLink("atrio.alar",VigiliaAtrium,VigiliaEaves,-11.43f,0,VigiliaUpperAccess),
            VigiliaLink("ceniza.atrio",VigiliaAsh,VigiliaAtrium,12.24f,0),
            VigiliaLink("atrio.ceniza",VigiliaAtrium,VigiliaAsh,0,-5.46f,VigiliaLowerAccess),
            VigiliaLink("atrio.banco",VigiliaAtrium,VigiliaBench,13.24f,0),
            VigiliaLink("banco.atrio",VigiliaBench,VigiliaAtrium,-9.84f,0),
            VigiliaLink("banco.anden",VigiliaBench,VigiliaPlatform,10.84f,0),
            VigiliaLink("anden.banco",VigiliaPlatform,VigiliaBench,-10.24f,0),
            VigiliaLink("anden.marcadores",VigiliaPlatform,VigiliaMarkers,10.74f,0),
            VigiliaLink("marcadores.anden",VigiliaMarkers,VigiliaPlatform,-10.84f,0),
            VigiliaLink("marcadores.llaves",VigiliaMarkers,VigiliaRest,11.24f,0),
            VigiliaLink("llaves.marcadores",VigiliaRest,VigiliaMarkers,-9.45f,0),
            VigiliaLink("llaves.turnos",VigiliaRest,VigiliaSide,.8f,4.84f),
            VigiliaLink("turnos.llaves",VigiliaSide,VigiliaRest,-9.84f,0),
            VigiliaLink("llaves.bisagra",VigiliaRest,VigiliaBoss,10.64f,0),
            VigiliaLink("bisagra.llaves",VigiliaBoss,VigiliaRest,-11.24f,0),
            VigiliaLink("bisagra.deriva",VigiliaBoss,VigiliaExit,11.64f,0,VigiliaPass),
            VigiliaLink("deriva.bisagra",VigiliaExit,VigiliaBoss,-11.04f,0,VigiliaPass),
            VigiliaLink("deriva.sobres",VigiliaExit,Delivery,11.34f,0,VigiliaReturnGate),
            VigiliaLink("sobres.deriva",Delivery,VigiliaExit,-3.0f,-5.7f,VigiliaReturnGate)
        };

        static SpaceDefinition[] vigiliaCampaignSpaces;
        static Connection[] vigiliaCampaignConnections;
        public static SpaceDefinition[] VigiliaCampaignSpaces=>vigiliaCampaignSpaces??=PathsCampaignSpaces.Concat(vigiliaSpaces).ToArray();
        public static Connection[] VigiliaCampaignConnections=>vigiliaCampaignConnections??=PathsCampaignConnections.Concat(vigiliaLinks).ToArray();

        public static bool ValidateVigiliaCampaign()=>ValidatePathsCampaign()&&
            SetValid(VigiliaCampaignSpaces.Select(s=>s.Id).ToArray(),id=>Find(id)!=null)&&
            SetValid(VigiliaCampaignConnections.Select(e=>e.Id).ToArray(),id=>!string.IsNullOrWhiteSpace(id))&&
            vigiliaLinks.All(e=>Find(e.From)!=null&&Find(e.To)!=null&&
                vigiliaLinks.Any(pair=>pair.To==e.From&&pair.From==e.To)&&
                VigiliaCampaignConnections.All(other=>other==e||other.From!=e.From||
                    V.Distance(e.Door,other.Door)>=2*GameSession.DoorUseRadius));
    }
}
