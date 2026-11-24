using System;
namespace NoSpark.Renacimiento
{
    public static partial class WorldGraph
    {
        public const string ExpansionContent="r08.1";
        public const string Delivery="world.trama.vivero.delivery",Beds="world.trama.vivero.beds",Head="world.trama.vivero.head",Rim="world.trama.reservoir.rim",Gates="world.trama.reservoir.gates",Spillway="world.trama.reservoir.spillway",Gallery="world.trama.reservoir.gallery",Bridge="world.trama.reservoir.bridge",Pump="world.trama.reservoir.pump",Distributor="world.trama.reservoir.distributor";
        public const string Conduit="world.trama.service.conduit",Gate="world.trama.service.gate",Crossing="world.trama.service.bridge",Water="world.trama.service.water",Irrigation="world.trama.service.irrigation";
        public const string SecretPath="world.trama.discovery.path",Memory="world.trama.discovery.memory",WaterPost="world.trama.discovery.waterpost";
        static readonly SpaceDefinition[] expansionSpaces={new SpaceDefinition(Delivery,"Vivero · patio de sobres"),new SpaceDefinition(Beds,"Vivero · bancales de cobre",true),new SpaceDefinition(Head,"Vivero · cabecera de riego",true),new SpaceDefinition(Rim,"Embalse · cornisa del Desborde"),new SpaceDefinition(Gates,"Embalse · patio de compuertas",true),new SpaceDefinition(Spillway,"Embalse · aliviadero",true),new SpaceDefinition(Gallery,"Embalse · galería de mantenimiento",true),new SpaceDefinition(Bridge,"Embalse · pasarela suspendida",true),new SpaceDefinition(Pump,"Embalse · Bomba madre",true),new SpaceDefinition(Distributor,"Embalse · distribuidor de agua")};
        static readonly FoundryRoom[] expansionRooms={
            new FoundryRoom(Delivery,new V(-4,2),new V(3,-2),new V(3,2),new Box(new V(-5,4),new V(5,1)),new Box(new V(6,-3),new V(4,1))),
            new FoundryRoom(Beds,new V(-4,1),new V(1,-3),new V(1,3),new Box(new V(-3,3),new V(5,1.3f)),new Box(new V(3,-3),new V(5,1.3f)),new Box(new V(6,3),new V(2,2))),
            new FoundryRoom(Head,new V(-4,1.5f),new V(2,-2),new V(2,2),new Box(new V(-2,4),new V(4,1)),new Box(new V(5,-3),new V(3,2))),
            new FoundryRoom(Rim,new V(-4,2),new V(2,-2),new V(2,2),new Box(new V(0,4),new V(12,1)),new Box(new V(3,-4),new V(8,1))),
            new FoundryRoom(Gates,new V(-5,1),new V(1,-3),new V(1,3),new Box(new V(-3,3),new V(3,1)),new Box(new V(3,-3),new V(4,1))),
            new FoundryRoom(Spillway,new V(-5,0),new V(1,-3),new V(1,3),new Box(new V(0,3.5f),new V(8,1)),new Box(new V(0,-3.5f),new V(8,1))),
            new FoundryRoom(Gallery,new V(-5,2),new V(2,-3),new V(2,3),new Box(new V(-2,2.8f),new V(2,3)),new Box(new V(4,-2.8f),new V(2,3))),
            new FoundryRoom(Bridge,new V(-5,1),new V(0,-2.5f),new V(0,2.5f),new Box(new V(-3,3.5f),new V(5,1)),new Box(new V(3,-3.5f),new V(5,1))),
            new FoundryRoom(Pump,new V(-4,2.5f),new V(1,-3),new V(1,3),new Box(new V(-2,-2.5f),new V(1.5f,2)),new Box(new V(5,4),new V(4,1)),new Box(new V(7,-4),new V(3,1))),
            new FoundryRoom(Distributor,new V(-4,1.5f),new V(1,-2),new V(1,2),new Box(new V(1,4),new V(7,1)),new Box(new V(5,-3.5f),new V(5,1)))};
        static Connection[] expansionConnections;static SpaceDefinition[] allExpansionSpaces;
        public static bool ExpansionSpace(string id)=>Array.Exists(expansionSpaces,s=>s.Id==id);
        public static bool ViveroSpace(string id)=>id==Delivery||id==Beds||id==Head;
        public static FoundryRoom ExpansionLayout(string id)=>Array.Find(expansionRooms,r=>r.Id==id);
        public static SpaceDefinition[] ExpandedSpaces {
            get{if(allExpansionSpaces==null){var original=SpacesFor(true);allExpansionSpaces=new SpaceDefinition[original.Length+expansionSpaces.Length];original.CopyTo(allExpansionSpaces,0);expansionSpaces.CopyTo(allExpansionSpaces,original.Length);}return allExpansionSpaces;}
        }
        public static Connection[] ExpandedConnections {
            get {
                if(expansionConnections!=null)return expansionConnections;
                var list=new System.Collections.Generic.List<Connection>(ConnectionsFor(true));
                AddExpansionEdge(list,"fundicion.vivero",FoundryEntry,Delivery,new V(-11.7f,0),new V(-11.7f,0),FoundryShortcut);
                AddExpansionEdge(list,"vivero.bancales",Delivery,Beds,new V(11.7f,0),new V(-11.7f,0));
                AddExpansionEdge(list,"vivero.cabecera",Beds,Head,new V(11.7f,0),new V(-11.7f,0));
                AddExpansionEdge(list,"vivero.embalse",Head,Rim,new V(11.7f,0),new V(-11.7f,0),Conduit);
                AddExpansionEdge(list,"embalse.compuertas",Rim,Gates,new V(11.7f,0),new V(-11.7f,0));
                AddExpansionEdge(list,"embalse.aliviadero",Gates,Spillway,new V(11.7f,0),new V(-11.7f,0),Gate);
                AddExpansionEdge(list,"embalse.pasarela",Spillway,Bridge,new V(11.7f,0),new V(-11.7f,0));
                AddExpansionEdge(list,"embalse.galeria",Gates,Gallery,new V(0,-5.7f),new V(-11.7f,0));
                AddExpansionEdge(list,"galeria.pasarela",Gallery,Bridge,new V(11.7f,0),new V(0,5.7f),Gate);
                AddExpansionEdge(list,"pasarela.bomba",Bridge,Pump,new V(11.7f,0),new V(-11.7f,0),Crossing);
                AddExpansionEdge(list,"bomba.distribuidor",Pump,Distributor,new V(11.7f,0),new V(-11.7f,0));
                AddExpansionEdge(list,"atajo.embalse",Gates,Bridge,new V(0,5.7f),new V(0,-5.7f),Crossing);
                AddExpansionEdge(list,"agua.vivero",Distributor,Head,new V(0,-5.7f),new V(0,5.7f),Water);
                AddExpansionEdge(list,"agua.patio",Distributor,StableIds.Bank,new V(0,5.7f),new V(-8.1f,0),Water);
                AddExpansionEdge(list,"riego.entrega",Head,Delivery,new V(0,-5.7f),new V(0,5.7f),Irrigation);
                AddExpansionEdge(list,"secreto.bancales",Beds,Delivery,new V(0,-5.7f),new V(0,-5.7f),SecretPath);
                AddExpansionEdge(list,"puesto.agua",Distributor,Beds,new V(11.7f,0),new V(0,5.7f),WaterPost);
                return expansionConnections=list.ToArray();
            }
        }
        static void AddExpansionEdge(System.Collections.Generic.List<Connection> list,string id,string a,string b,V da,V db,string requirement=""){
            list.Add(new Connection(id,a,b,da,requirement));list.Add(new Connection(id+".vuelta",b,a,db,requirement));
        }
        public static bool ExpansionService(string id)=>id==Conduit||id==Gate||id==Crossing||id==Water||id==Irrigation||id==SecretPath||id==Memory||id==WaterPost;
        public static bool ValidateExpansion(){
            if(!ValidateFoundry())return false;
            if(!SetValid(Array.ConvertAll(ExpandedSpaces,x=>x.Id),x=>!string.IsNullOrEmpty(x))||!SetValid(Array.ConvertAll(ExpandedConnections,x=>x.Id),x=>!string.IsNullOrEmpty(x)))return false;
            foreach(var e in ExpandedConnections)if(Find(e.From)==null||Find(e.To)==null||!Array.Exists(ExpandedConnections,r=>r.From==e.To&&r.To==e.From)||e.RequiredRoute!=""&&!KnownRoute(e.RequiredRoute,true)&&!ExpansionService(e.RequiredRoute))return false;
            return ExpandedSpaces.Length==21;
        }
    }
    public interface IExpansionPhysics { void ExpansionBarrier(bool enabled); }
}
