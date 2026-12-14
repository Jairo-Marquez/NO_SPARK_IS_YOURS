using System;
using System.Linq;

namespace NoSpark.Renacimiento
{
    public static partial class WorldGraph
    {
        const string PathsPrefix="world.trama.mojones.";
        public const string PathsJunction=PathsPrefix+"cruce", PathsMarks=PathsPrefix+"mojonera",
            PathsEntry=PathsPrefix+"banco", PathsRun=PathsPrefix+"cortes", PathsBoss=PathsPrefix+"deslinde",
            PathsOverlook=PathsPrefix+"cornisa", PathsOrchard=PathsPrefix+"huertos", PathsGlass=PathsPrefix+"galeria",
            PathsSeedroom=PathsPrefix+"semillero", PathsTerrace=PathsPrefix+"plantones";
        public const string PathsAccess="mojones.senal", PathsShortcutGate="mojones.postigo",
            PathsQuarryGate="mojones.deslinde", PathsGardenGate="mojones.plantones";
        public const string PathsQuarryName="Cantera del Umbral", PathsGardenName="Semillero de la Hondonada";
        public const string PathsQuarryDoor="mojones.mojonera.banco", PathsGardenDoor="mojones.huertos.semillero";
        public const string PathsCartography="world.discover.mojones.marcas", PathsShortcut="world.service.mojones.postigo",
            PathsPlantStock="world.service.mojones.plantones";

        static readonly SpaceDefinition[] pathsSpaces={
            new(PathsJunction,"Cruce de los Mojones"),new(PathsMarks,"Estación de mojones"),
            new(PathsEntry,"Cantera · Banco de cal",true),new(PathsRun,"Cantera · Patio de cortes",true),
            new(PathsBoss,"Cantera · Sala de deslinde",true),new(PathsOverlook,"Cornisa de las piedras"),
            new(PathsOrchard,"Huertos de la Hondonada"),new(PathsGlass,"Galería de las lucernas"),
            new(PathsSeedroom,"Hondonada · Semillero de las contraventanas",true),new(PathsTerrace,"Terraza de plantones")
        };

        static RoomFootprint PathsShape(float west,float east,float south,float north,float shoulder)
        {
            return new RoomFootprint(new V(-west+1.35f,0),new[]{
                new V(-west,-south+1.35f),new V(-5,-south+1.35f),new V(-5,-south),
                new V(5,-south),new V(5,-south+1.2f),new V(east,-south+1.2f),
                new V(east,north-1.5f),new V(shoulder,north-1.5f),new V(shoulder,north),
                new V(-4,north),new V(-4,north-1.35f),new V(-west,north-1.35f)});
        }

        static readonly RoomFootprint[] pathsShapes={
            PathsShape(14.5f,14,5.7f,6.4f,5),PathsShape(11,10.8f,5,5.9f,4),
            PathsShape(10.5f,11,4.8f,5.7f,5),PathsShape(12,12,5.6f,5.8f,6),
            PathsShape(12,12.7f,5.8f,5.8f,5),PathsShape(11,12,4.5f,5.1f,5),
            PathsShape(13.5f,13,5.7f,6,6),PathsShape(9.5f,11,5,5.8f,5),
            PathsShape(11.5f,11.2f,5.4f,5.6f,5),PathsShape(10,11,4.8f,6,5)
        };
        static SpaceDefinition PathsDefinition(string id)=>Array.Find(pathsSpaces,s=>s.Id==id);
        public static bool PathsSpace(string id)=>PathsDefinition(id)!=null;
        public static bool PathsGardenSpace(string id)=>id==PathsOrchard||id==PathsGlass||id==PathsSeedroom||id==PathsTerrace;
        public static bool PathsDungeon(string id)=>id==PathsEntry||id==PathsRun||id==PathsBoss||id==PathsSeedroom;
        public static bool PathsFact(string id)=>id==PathsCartography||id==PathsShortcut||id==PathsPlantStock;
        public static bool PathsEdge(Connection edge)=>edge!=null&&(PathsSpace(edge.From)||PathsSpace(edge.To));
        public static RoomFootprint PathsFootprint(string id)
        {
            for(int i=0;i<pathsSpaces.Length;i++)
                if(pathsSpaces[i].Id==id) return pathsShapes[i];
            return null;
        }

        static readonly Box[] pathsEntryCover={new(new V(-1.5f,1.9f),new V(2.4f,1.30f))};
        static readonly Box[] pathsRunCover={new(new V(-1.2f,-2.25f),new V(2.2f,1.1f)),new(new V(4.3f,2.22f),new V(2.28f,1.2f))};
        static readonly Box[] pathsBossCover={new(new V(-1.8f,-2.72f),new V(1.42f,1.52f)),new(new V(-1.8f,2.72f),new V(1.42f,1.52f)),
            new(new V(7.1f,-2.74f),new V(1.2f,1.30f)),new(new V(7.1f,2.74f),new V(1.2f,1.30f))};
        public static ReadOnlySpan<Box> PathsObstacles(string id)=>id switch
        {
            PathsEntry=>pathsEntryCover,PathsRun=>pathsRunCover,PathsBoss=>pathsBossCover,_=>Array.Empty<Box>()
        };
        public static Box SeedShutter(bool north)=>new(new V(-1.7f,north?2.4f:-2.4f),new V(1.35f,5.35f));

        static Connection PathsLink(string id,string from,string to,float x,float y,string gate="")=>new(
            "mojones."+id,from,to,new V(x,y),gate,PathsFootprint(from)??CisternFootprint(from)??WindFootprint(from)??ArchiveFootprint(from));

        static readonly Connection[] pathsLinks={
            PathsLink("calices.cruce",CisternRefuge,PathsJunction,3.42f,5.07f,PathsAccess),
            PathsLink("cruce.calices",PathsJunction,CisternRefuge,-13.8f,0),
            PathsLink("cruce.mojonera",PathsJunction,PathsMarks,1.2f,5.65f),
            PathsLink("mojonera.cruce",PathsMarks,PathsJunction,-10.25f,0),
            PathsLink("cruce.huertos",PathsJunction,PathsOrchard,13.25f,0),
            PathsLink("huertos.cruce",PathsOrchard,PathsJunction,-12.75f,0),
            PathsLink("mojonera.banco",PathsMarks,PathsEntry,10.08f,0),
            PathsLink("banco.mojonera",PathsEntry,PathsMarks,-9.77f,0),
            PathsLink("banco.cortes",PathsEntry,PathsRun,10.23f,0),
            PathsLink("cortes.banco",PathsRun,PathsEntry,-11.24f,0),
            PathsLink("cortes.deslinde",PathsRun,PathsBoss,11.25f,0),
            PathsLink("deslinde.cortes",PathsBoss,PathsRun,-11.24f,0),
            PathsLink("deslinde.cornisa",PathsBoss,PathsOverlook,11.95f,0,PathsQuarryGate),
            PathsLink("cornisa.deslinde",PathsOverlook,PathsBoss,-10.26f,0,PathsQuarryGate),
            PathsLink("cornisa.mirador",PathsOverlook,WindLookout,11.23f,0,PathsQuarryGate),
            PathsLink("mirador.cornisa",WindLookout,PathsOverlook,7.4f,0,PathsQuarryGate),
            PathsLink("huertos.galeria",PathsOrchard,PathsGlass,12.25f,0),
            PathsLink("galeria.huertos",PathsGlass,PathsOrchard,-8.75f,0),
            PathsLink("galeria.mojonera",PathsGlass,PathsMarks,-.8f,4.98f,PathsShortcutGate),
            PathsLink("mojonera.galeria",PathsMarks,PathsGlass,0,-4.24f,PathsShortcutGate),
            PathsLink("huertos.semillero",PathsOrchard,PathsSeedroom,.3f,5.22f),
            PathsLink("semillero.huertos",PathsSeedroom,PathsOrchard,-10.78f,0),
            PathsLink("semillero.plantones",PathsSeedroom,PathsTerrace,10.46f,0,PathsGardenGate),
            PathsLink("plantones.semillero",PathsTerrace,PathsSeedroom,-9.24f,0,PathsGardenGate),
            PathsLink("plantones.injertos",PathsTerrace,Grafts,10.26f,0,PathsGardenGate),
            PathsLink("injertos.plantones",Grafts,PathsTerrace,6.4f,1.0f,PathsGardenGate),
            PathsLink("plantones.huertos",PathsTerrace,PathsOrchard,1,5.25f,PathsGardenGate),
            PathsLink("huertos.plantones",PathsOrchard,PathsTerrace,0,-4.95f,PathsGardenGate)
        };

        static SpaceDefinition[] pathsCampaignSpaces;
        public static SpaceDefinition[] PathsCampaignSpaces=>pathsCampaignSpaces??=CisternCampaignSpaces.Concat(pathsSpaces).ToArray();
        static Connection[] pathsCampaignConnections;
        public static Connection[] PathsCampaignConnections=>pathsCampaignConnections??=CisternCampaignConnections.Concat(pathsLinks).ToArray();
        public static bool ValidatePathsCampaign()=>ValidateCisternCampaign() &&
            SetValid(PathsCampaignSpaces.Select(s=>s.Id).ToArray(),id=>Find(id)!=null) &&
            SetValid(PathsCampaignConnections.Select(e=>e.Id).ToArray(),id=>!string.IsNullOrWhiteSpace(id)) &&
            pathsLinks.All(e=>Find(e.From)!=null&&Find(e.To)!=null&&
                pathsLinks.Any(pair=>pair.To==e.From&&pair.From==e.To)&&
                PathsCampaignConnections.All(other=>other==e||other.From!=e.From||
                    V.Distance(e.Door,other.Door)>=2*GameSession.DoorUseRadius));
    }
}
