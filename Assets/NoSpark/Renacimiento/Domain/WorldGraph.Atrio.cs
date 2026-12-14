using System;
using System.Linq;

namespace NoSpark.Renacimiento
{
    public static partial class WorldGraph
    {
        const string AtrioPrefix="world.trama.atriotorres.";
        public const string AtrioBridge=AtrioPrefix+"puente", AtrioWalk=AtrioPrefix+"paseo",
            AtrioSquare=AtrioPrefix+"plaza", AtrioPorch=AtrioPrefix+"portico", AtrioTable=AtrioPrefix+"mesa",
            AtrioTower=AtrioPrefix+"torre_baja", AtrioGuides=AtrioPrefix+"guias", AtrioPit=AtrioPrefix+"foso",
            AtrioBoss=AtrioPrefix+"alzador", AtrioUpper=AtrioPrefix+"paso_alto", AtrioWells=AtrioPrefix+"pozos",
            AtrioSeals=AtrioPrefix+"sellos";
        public const string AtrioEntryGate="atriotorres.mapa", AtrioUpperGate="atriotorres.paso", AtrioOrchardGate="atriotorres.postigo";
        public const string AtrioDungeonName="Torre Baja · Izado del Paso Alto", AtrioDungeonDoor="atriotorres.torre.guias";
        public const string AtrioArrivals="world.discover.atriotorres.llegadas", AtrioAgreement="world.service.atriotorres.relevo",
            AtrioMatrix="world.discover.atriotorres.matriz", AtrioMaraCopy="world.service.atriotorres.copia", AtrioSiraReport="world.discover.atriotorres.sira";

        static readonly SpaceDefinition[] atrioSpaces={
            new(AtrioBridge,"Atrio · Puente del Arribo"),new(AtrioWalk,"Atrio · Paseo del Relevo"),
            new(AtrioSquare,"Atrio · Plaza de las Dos Torres"),new(AtrioPorch,"Atrio · Pórtico de los Alojamientos"),
            new(AtrioTable,"Atrio · Mesa de Relevo"),new(AtrioTower,"Atrio · Torre Baja"),
            new(AtrioGuides,"Atrio · Sala de Guías",true),new(AtrioPit,"Atrio · Foso de Izado",true),
            new(AtrioBoss,"Atrio · Cámara del Alzador",true),new(AtrioUpper,"Atrio · Paso Alto"),
            new(AtrioWells,"Atrio · Galería de los Pozos",true),new(AtrioSeals,"Atrio · Depósito de Sellos"),
        };

        static RoomFootprint AtrioFoot(float west,float east,float south,float north,float bay)
            =>new(new V(-west+1.25f,0),new[]{
                new V(-west,-south+1.2f),new V(-bay,-south+1.2f),new V(-bay,-south),new V(bay,-south),
                new V(bay,-south+1.2f),new V(east,-south+1.2f),new V(east,north-1.2f),new V(bay+1,north-1.2f),
                new V(bay+1,north),new V(-bay+1,north),new V(-bay+1,north-1.2f),new V(-west,north-1.2f)});

        static readonly RoomFootprint[] atrioShapes={
            AtrioFoot(12,12,5.45f,5.6f,4.6f),AtrioFoot(11.5f,12,5.55f,5.6f,4.1f),
            AtrioFoot(13,13,6.65f,6.65f,6.9f),AtrioFoot(12,12,5.65f,6,5.4f),
            AtrioFoot(10.8f,11.5f,5.35f,5.65f,5.25f),AtrioFoot(11.8f,12,5.5f,5.7f,5.6f),
            AtrioFoot(10.8f,11.5f,5.5f,5.75f,5.2f),AtrioFoot(11.5f,12,5.8f,6,5.7f),
            AtrioFoot(12.3f,13.3f,6.2f,6.5f,6.6f),AtrioFoot(11,11.5f,5.5f,5.8f,5.2f),
            AtrioFoot(11,11.4f,5.55f,5.7f,5.4f),AtrioFoot(10.55f,11,5.4f,5.65f,4.75f),
        };

        static SpaceDefinition AtrioDefinition(string room)=>Array.Find(atrioSpaces,s=>s.Id==room);
        public static bool AtrioSpace(string room)=>AtrioDefinition(room)!=null;
        public static bool AtrioEdge(Connection edge)=>edge!=null&&(AtrioSpace(edge.From)||AtrioSpace(edge.To));
        public static bool AtrioFact(string id)=>id is AtrioArrivals or AtrioAgreement or AtrioMatrix or AtrioMaraCopy or AtrioSiraReport;
        public static bool AtrioInterior(string room)=>room!=AtrioBridge&&room!=AtrioWalk&&room!=AtrioSquare&&room!=AtrioUpper;
        public static RoomFootprint AtrioFootprint(string room)
        {
            for(int i=0;i<atrioSpaces.Length;i++)if(atrioSpaces[i].Id==room)return atrioShapes[i];
            return null;
        }

        static readonly Box[] atrioGuidesCover={new(new V(1.9f,3.3f),new V(2.6f,1.15f))};
        static readonly Box[] atrioPitCover={new(new V(-2.8f,2.85f),new V(1.9f,1.35f)),new(new V(3.1f,-3.0f),new V(2.15f,1.1f))};
        public static ReadOnlySpan<Box> AtrioObstacles(string room)=>room switch
        {
            AtrioGuides=>atrioGuidesCover,AtrioPit=>atrioPitCover,_=>Array.Empty<Box>()
        };

        static Connection AtrioLink(string id,string a,string b,float x,float y,string gate="")=>new(
            "atriotorres."+id,a,b,new V(x,y),gate,AtrioFootprint(a)??VigiliaFootprint(a)??PathsFootprint(a)??ArchiveFootprint(a));
        static readonly Lazy<Connection[]> atrioLinks=new(()=>new[]{
            AtrioLink("sobres.puente",Delivery,AtrioBridge,11.7f,3.1f,AtrioEntryGate),
            AtrioLink("puente.sobres",AtrioBridge,Delivery,-11.24f,0),
            AtrioLink("deriva.paseo",VigiliaExit,AtrioWalk,1.5f,5.24f,AtrioEntryGate),
            AtrioLink("paseo.deriva",AtrioWalk,VigiliaExit,-10.74f,0),
            AtrioLink("puente.plaza",AtrioBridge,AtrioSquare,11.24f,0),
            AtrioLink("plaza.puente",AtrioSquare,AtrioBridge,-12.24f,0),
            AtrioLink("paseo.plaza",AtrioWalk,AtrioSquare,11.24f,0),
            AtrioLink("plaza.paseo",AtrioSquare,AtrioWalk,-2f,-5.89f),
            AtrioLink("plaza.portico",AtrioSquare,AtrioPorch,-3f,5.89f),
            AtrioLink("portico.plaza",AtrioPorch,AtrioSquare,-11.24f,0),
            AtrioLink("portico.mesa",AtrioPorch,AtrioTable,11.24f,0),
            AtrioLink("mesa.portico",AtrioTable,AtrioPorch,-10.04f,0),
            AtrioLink("mesa.plaza",AtrioTable,AtrioSquare,0,-4.59f),
            AtrioLink("plaza.mesa",AtrioSquare,AtrioTable,0,5.89f),
            AtrioLink("plaza.torre",AtrioSquare,AtrioTower,12.24f,0),
            AtrioLink("torre.plaza",AtrioTower,AtrioSquare,-11.04f,0),
            AtrioLink("torre.guias",AtrioTower,AtrioGuides,11.24f,0),
            AtrioLink("guias.torre",AtrioGuides,AtrioTower,-10.04f,0),
            AtrioLink("guias.foso",AtrioGuides,AtrioPit,10.74f,0),
            AtrioLink("foso.guias",AtrioPit,AtrioGuides,-10.74f,0),
            AtrioLink("foso.alzador",AtrioPit,AtrioBoss,11.24f,0),
            AtrioLink("alzador.foso",AtrioBoss,AtrioPit,-11.54f,0),
            AtrioLink("alzador.alto",AtrioBoss,AtrioUpper,12.54f,0,AtrioUpperGate),
            AtrioLink("alto.alzador",AtrioUpper,AtrioBoss,-10.24f,0,AtrioUpperGate),
            AtrioLink("alto.plaza",AtrioUpper,AtrioSquare,10.74f,0,AtrioUpperGate),
            AtrioLink("plaza.alto",AtrioSquare,AtrioUpper,3.0f,5.89f,AtrioUpperGate),
            AtrioLink("portico.pozos",AtrioPorch,AtrioWells,0,-4.89f),
            AtrioLink("pozos.portico",AtrioWells,AtrioPorch,-10.24f,0),
            AtrioLink("pozos.sellos",AtrioWells,AtrioSeals,10.64f,0),
            AtrioLink("sellos.pozos",AtrioSeals,AtrioWells,-9.79f,0),
            AtrioLink("sellos.huertos",AtrioSeals,PathsOrchard,10.24f,0,AtrioOrchardGate),
            AtrioLink("huertos.sellos",PathsOrchard,AtrioSeals,3.65f,5.12f,AtrioOrchardGate)
        });

        static SpaceDefinition[] atrioCampaign;
        static Connection[] atrioRoutes;
        public static SpaceDefinition[] AtrioCampaignSpaces=>atrioCampaign??=VigiliaCampaignSpaces.Concat(atrioSpaces).ToArray();
        public static Connection[] AtrioCampaignConnections=>atrioRoutes??=VigiliaCampaignConnections.Concat(atrioLinks.Value).ToArray();
        public static bool ValidateAtrioCampaign()=>ValidateVigiliaCampaign()&&
            SetValid(AtrioCampaignSpaces.Select(s=>s.Id).ToArray(),id=>Find(id)!=null)&&
            SetValid(AtrioCampaignConnections.Select(e=>e.Id).ToArray(),id=>!string.IsNullOrWhiteSpace(id))&&
            atrioLinks.Value.All(e=>Find(e.From)!=null&&Find(e.To)!=null&&
                atrioLinks.Value.Any(pair=>pair.To==e.From&&pair.From==e.To)&&
                AtrioCampaignConnections.All(other=>other==e||other.From!=e.From||
                    V.Distance(e.Door,other.Door)>=2*GameSession.DoorUseRadius));
    }
}
