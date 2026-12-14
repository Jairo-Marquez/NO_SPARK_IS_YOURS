using System;
using System.Collections.Generic;

namespace NoSpark.Renacimiento
{
    public static partial class WorldGraph
    {
        public const string ArchiveRunContent="r08.3-casa-fichas";
        public const string ArchiveName="Casa de las Fichas";
        public const string ArchiveEntry="fichas.entrada", ArchiveExit="fichas.entrada.vuelta";
        public const string ArchiveShortcut="fichas.atajo", ArchiveShortcutBack="fichas.atajo.vuelta";
        public const string ArchiveDone="world.expedition.fichas.resuelta", ArchiveRepair="world.expedition.fichas.lector";
        public const string FirstDeliveryHall="world.expedition.primer_reparto", FirstDeliveryAntechamber="world.expedition.primer_reparto.antesala", FirstDeliveryRoute="world.expedition.primer_reparto.abierto", FirstDeliveryReturn="world.expedition.primer_reparto.regreso";

        public const string DistributionRoom = "world.expedition.primer_reparto.distribucion";
        public const string DistributionRestored = "world.expedition.primer_reparto.mesa";
        public const string DistributionDoor = "fichas.distribucion";

        public const string DispatchDock = "world.expedition.embarcadero";
        public const string DispatchWalk = "world.expedition.embarcadero.pasarela";
        public const string DispatchDelivered = "world.expedition.embarcadero.entregado";
        public const string DispatchDirect = "fichas.embarcadero";
        public const string DispatchDetour = "fichas.pasarela";
        public const string DispatchCovered = "fichas.embarcadero.resguardo";

        public const string ReturnWorkshop = "world.expedition.retorno.taller";
        public const string ReturnSluice = "world.expedition.retorno.compuerta";
        public const string ReturnPiece = "world.expedition.retorno.carrete";
        public const string ReturnKept = "world.expedition.retorno.conservado";
        public const string ReturnInstalled = "world.expedition.retorno.instalado";
        public const string ReturnAccess = "fichas.retorno.taller";
        public const string ReturnPass = "fichas.retorno.compuerta";
        public const string ReturnShortcut = "fichas.retorno.patio";
        public const string ReturnChosen = "fichas.retorno.decision";

        public static bool ReturnSpace(string room) => room==ReturnWorkshop || room==ReturnSluice;
        public static bool ReturnRoute(string gate) => gate==DispatchDelivered || gate==ReturnChosen || gate==ReturnInstalled;
        public static bool DispatchSpace(string room) => room == DispatchDock || room == DispatchWalk;
        public static bool ArchiveRoom(string room) => room==EchoTurns||room==EchoWorkshop||room==EchoDepot||FirstDeliverySpace(room)||DispatchSpace(room)||ReturnSpace(room);
        public static bool FirstDeliverySpace(string room) => room==FirstDeliveryHall||room==FirstDeliveryAntechamber||room==DistributionRoom;
        public static bool ArchiveRoute(string gate) => gate==ArchiveDone||gate==FirstDeliveryRoute||gate==FirstDeliveryReturn||gate==DistributionRestored||ReturnRoute(gate);
        public static bool ArchiveRunValidSpace(string room) => DownstreamValidSpace(room)||ArchiveRoom(room);
        public static string ArchiveLabel(string room) =>
            room==EchoTurns ? "Casa de las Fichas · Sala de turnos" :
            room==EchoWorkshop ? "Casa de las Fichas · Taller de Sira" :
            room==EchoDepot ? "Casa de las Fichas · Cámara de lectura" :
            room==FirstDeliveryHall ? "Archivo · Galería del primer reparto" :
            room==FirstDeliveryAntechamber ? "Archivo · Antesala del Telar" :
            room==DistributionRoom ? "Archivo · Mesa de distribución" :
            room==DispatchDock ? "Embarcadero de sobres" : room==DispatchWalk ? "Pasarela de servicio" : Label(room);

        static SpaceDefinition[] archiveSpaces;
        static Connection[] archiveConnections;
        static readonly SpaceDefinition firstDeliveryDefinition = new SpaceDefinition(FirstDeliveryHall,"Archivo · Galería del primer reparto",true);
        static readonly FoundryRoom firstDeliveryRoom = new FoundryRoom(FirstDeliveryHall,new V(-3,1),new V(-1,-3),new V(-1,3),new Box(new V(-3.5f,3.65f),new V(3.25f,1.15f)),new Box(new V(3,-3.7f),new V(3.4f,1.3f)),new Box(new V(6.6f,2.6f),new V(1.2f,2.1f)));
        static readonly SpaceDefinition firstDeliveryAntechamberDefinition = new SpaceDefinition(FirstDeliveryAntechamber,"Archivo · Antesala del Telar",true);
        static readonly FoundryRoom firstDeliveryAntechamber = new FoundryRoom(FirstDeliveryAntechamber,new V(6,3),new V(-1,-3),new V(-1,3),
            new Box(new V(-3.2f,2.7f),new V(2.8f,1.25f)),new Box(new V(3.5f,-3.6f),new V(2.7f,1.3f)),
            new Box(new V(1.7f,.8f),new V(1.1f,2.1f)),new Box(new V(6.1f,3.45f),new V(2f,1.2f)));
        static readonly SpaceDefinition distributionDefinition = new SpaceDefinition(DistributionRoom, "Archivo · Mesa de distribución", true);
        public static readonly Box DistributionDesk = new Box(new V(8.9f,-.4f),new V(2.72f,1.2f));
        static readonly FoundryRoom distributionLayout = new FoundryRoom(DistributionRoom, new V(-6,-4.7f), new V(-4.25f,2.35f), new V(0,3),
            new Box(new V(-7.65f,2.45f),new V(2.65f,1.05f)),
            new Box(new V(1,-2.45f),new V(2.8f,.85f)),
            DistributionDesk,
            new Box(new V(-3.35f,-1.7f),new V(.7f,2)));
        static readonly SpaceDefinition dispatchDockDefinition = new SpaceDefinition(DispatchDock, "Embarcadero de sobres", true);
        static readonly SpaceDefinition dispatchWalkDefinition = new SpaceDefinition(DispatchWalk, "Pasarela de servicio", false);
        static readonly FoundryRoom dispatchDockLayout = new FoundryRoom(DispatchDock, new V(-10.94f,0), V.zero, V.zero,
            new Box(new V(1f,1.65f),new V(2.1f,6.3f)),
            new Box(new V(8.1f,-3.8f),new V(2.9f,1.2f)));
        static readonly FoundryRoom dispatchWalkLayout = new FoundryRoom(DispatchWalk, new V(-6,-4.94f), V.zero, V.zero,
            new Box(new V(-2.4f,1.6f),new V(4.2f,1.2f)),
            new Box(new V(4.7f,-2.7f),new V(4.8f,1.45f)));
        static readonly SpaceDefinition returnWorkshopDefinition = new SpaceDefinition(ReturnWorkshop,"Taller de la compuerta",true);
        static readonly SpaceDefinition returnSluiceDefinition = new SpaceDefinition(ReturnSluice,"Compuerta de retorno",true);
        static readonly FoundryRoom returnWorkshopLayout = new FoundryRoom(ReturnWorkshop,new V(0,3.6f),new V(0,3.6f),new V(0,3.6f),
            new Box(new V(-1f,3.8f),new V(3f,1f)),
            new Box(new V(3f,-3.5f),new V(4f,1.2f)));
        static readonly FoundryRoom returnSluiceLayout = new FoundryRoom(ReturnSluice,new V(0,3.8f),new V(0,3.8f),new V(0,3.8f),
            new Box(new V(7.15f,-.65f),new V(.52f,3f)),
            new Box(new V(7f,-3.05f),new V(7f,.52f)));
        public static SpaceDefinition ArchiveDefinition(string id)=>id==FirstDeliveryHall?firstDeliveryDefinition:
            id==FirstDeliveryAntechamber?firstDeliveryAntechamberDefinition:id==DistributionRoom?distributionDefinition:
            id==DispatchDock?dispatchDockDefinition:id==DispatchWalk?dispatchWalkDefinition:
            id==ReturnWorkshop?returnWorkshopDefinition:id==ReturnSluice?returnSluiceDefinition:null;
        public static FoundryRoom ArchiveLayout(string id)=>id==FirstDeliveryHall?firstDeliveryRoom:
            id==FirstDeliveryAntechamber?firstDeliveryAntechamber:id==DistributionRoom?distributionLayout:
            id==DispatchDock?dispatchDockLayout:id==DispatchWalk?dispatchWalkLayout:
            id==ReturnWorkshop?returnWorkshopLayout:id==ReturnSluice?returnSluiceLayout:null;
        public static SpaceDefinition[] ArchiveRunSpaces => archiveSpaces??(archiveSpaces=ArchiveRunNodes());
        public static Connection[] ArchiveRunConnections => archiveConnections??(archiveConnections=ArchiveRunLinks());
        static SpaceDefinition[] ArchiveRunNodes()
        {
            var nodes=new List<SpaceDefinition>(DownstreamSpaces);
            foreach(string room in new[]{EchoTurns,EchoWorkshop,EchoDepot,FirstDeliveryHall,FirstDeliveryAntechamber,DistributionRoom,DispatchWalk,DispatchDock,ReturnWorkshop,ReturnSluice})
                nodes.Add(new SpaceDefinition(room,ArchiveLabel(room),Find(room).Encounter));
            return nodes.ToArray();
        }
        static Connection[] ArchiveRunLinks()
        {
            var links=new List<Connection>(DownstreamConnections);
            for(int i=0;i<links.Count;i++)
            {
                var edge=links[i];
                V door;
                switch(edge.Id)
                {
                    case "injertos.servicio": door=new V(0,-5.7f);break;
                    case "patio.paso": door=new V(5.7f,3.6f);break;
                    case "vivero.retorno.vuelta": door=new V(0,5.7f);break;
                    case "canal.patio": door=new V(0,-5.7f);break;
                    default: continue;
                }
                links[i]=new Connection(edge.Id,edge.From,edge.To,door,edge.RequiredRoute);
            }
            var east=new V(11.7f,0);
            var west=-east;
            AddExpansionEdge(links,ArchiveEntry,Delivery,EchoTurns,new V(-9.5f,5.7f),west,Irrigation);
            AddExpansionEdge(links,"fichas.taller",EchoTurns,EchoWorkshop,east,west);
            AddExpansionEdge(links,"fichas.camara",EchoWorkshop,EchoDepot,east,west);
            AddExpansionEdge(links,ArchiveShortcut,EchoDepot,Delivery,new V(0,-5.7f),new V(-6.75f,5.7f),ArchiveDone);
            AddExpansionEdge(links,"fichas.reparto",Delivery,FirstDeliveryHall,new V(-6,-5.7f),new V(-11.7f,0),FirstDeliveryRoute);
            AddExpansionEdge(links,"fichas.sello",FirstDeliveryHall,FirstDeliveryAntechamber,new V(11.7f,0),new V(-11.7f,0));
            AddExpansionEdge(links,"fichas.regreso",FirstDeliveryAntechamber,Delivery,new V(0,-5.7f),new V(10,5.7f),FirstDeliveryReturn);
            AddExpansionEdge(links,DistributionDoor,FirstDeliveryAntechamber,DistributionRoom,new V(-7.5f,5.7f),new V(-6,-5.7f),FirstDeliveryReturn);
            AddExpansionEdge(links,DispatchDirect,DistributionRoom,DispatchDock,new V(11.7f,-.2f),west,DistributionRestored);
            AddExpansionEdge(links,DispatchDetour,DistributionRoom,DispatchWalk,new V(-6f,5.7f),new V(-6f,-5.7f),DistributionRestored);
            AddExpansionEdge(links,DispatchCovered,DispatchWalk,DispatchDock,new V(11.7f,2.6f),new V(6f,5.7f),DistributionRestored);
            AddExpansionEdge(links,ReturnAccess,DispatchDock,ReturnWorkshop,new V(11.7f,2.2f),west,DispatchDelivered);
            AddExpansionEdge(links,ReturnPass,ReturnWorkshop,ReturnSluice,east,west,ReturnChosen);
            AddExpansionEdge(links,ReturnShortcut,ReturnSluice,Delivery,east,new V(4.65f,-5.7f),ReturnInstalled);
            for(int i=0;i<links.Count;i++)
            {
                var edge=links[i];
                var footprint=ArchiveFootprint(edge.From);
                if(footprint!=null)
                    links[i]=new Connection(edge.Id,edge.From,edge.To,edge.Door,edge.RequiredRoute,footprint);
            }
            return links.ToArray();
        }
        public static bool ValidateArchiveRun() => ValidateDownstream() &&
            ValidateFoundryGraph(ArchiveRunSpaces,ArchiveRunConnections,true,downstream:true,archive:true);
    }
}
