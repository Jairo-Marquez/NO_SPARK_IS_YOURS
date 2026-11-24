using System;
namespace NoSpark.Renacimiento
{
    // Immutable authored room data, consumed by the existing world/session/physics authorities.
    public sealed class FoundryRoom
    {
        public readonly string Id;public readonly V Bellows,RailA,RailB;public readonly Box[] Solids;
        public FoundryRoom(string id,V bellows,V railA,V railB,params Box[] solids){Id=id;Bellows=bellows;RailA=railA;RailB=railB;Solids=solids;}
        public V Entry=>new V(-11,0);
    }
    public static partial class WorldGraph
    {
        public const string FoundryContent="r07.1",ExpeditionContent="r08.1-expedicion-fundicion",FoundryEntry="world.foundry.entry",FoundryStore="world.foundry.store",FoundryPressure="world.foundry.pressure",FoundryOvens="world.foundry.ovens",FoundryRegulation="world.foundry.regulation",FoundryMain="world.foundry.main";
        public const string Draft="world.service.foundry.draft",Circuit="world.service.foundry.circuit",Heat="world.service.foundry.heat",TesaRepair="world.service.tesa.ceramic_support",ExpeditionCeramic="world.expedition.ceramic_piece",ExpeditionLoom="world.expedition.loom_repaired";
        public const string OvenRoute="world.route.foundry.ovens",MainRoute="world.route.foundry.main",FoundryShortcut="world.route.foundry.return",InternalShortcut="world.route.foundry.internal";
        // First story outlet after the ceramic support. It belongs to the expedition
        // projection and is kept separate from the later Expansion campaign.
        public const string Canal="world.trama.canal.first",CanalAccess="world.route.trama.canal",CanalFlow="world.service.trama.canal_flow";
        static readonly SpaceDefinition[] foundrySpaces={new SpaceDefinition(FoundryEntry,"Fundici\u00F3n \u00B7 entrada"),new SpaceDefinition(FoundryStore,"Fundici\u00F3n \u00B7 almac\u00E9n de cer\u00E1mica",true),new SpaceDefinition(FoundryPressure,"Fundici\u00F3n \u00B7 corredores de presi\u00F3n",true),new SpaceDefinition(FoundryOvens,"Fundici\u00F3n \u00B7 zona de hornos",true),new SpaceDefinition(FoundryRegulation,"Fundici\u00F3n \u00B7 c\u00E1mara de regulaci\u00F3n",true),new SpaceDefinition(FoundryMain,"Fundici\u00F3n \u00B7 c\u00E1mara principal",true)};
        static readonly Connection[] foundryConnections={
            new Connection("galeria.fundicion",StableIds.Beyond,FoundryEntry,new V(0,3.6f),Shortcuts),new Connection("fundicion.galeria",FoundryEntry,StableIds.Beyond,new V(0,-5.7f),Shortcuts),
            new Connection("fundicion.entrada.almacen",FoundryEntry,FoundryStore,new V(11.7f,0)),new Connection("fundicion.almacen.entrada",FoundryStore,FoundryEntry,new V(-11.7f,0)),
            new Connection("fundicion.almacen.corredores",FoundryStore,FoundryPressure,new V(11.7f,0)),new Connection("fundicion.corredores.almacen",FoundryPressure,FoundryStore,new V(-11.7f,0)),
            new Connection("fundicion.corredores.hornos",FoundryPressure,FoundryOvens,new V(11.7f,0)),new Connection("fundicion.hornos.corredores",FoundryOvens,FoundryPressure,new V(-11.7f,0)),
            new Connection("fundicion.hornos.regulacion",FoundryOvens,FoundryRegulation,new V(11.7f,0),OvenRoute),new Connection("fundicion.regulacion.hornos",FoundryRegulation,FoundryOvens,new V(-11.7f,0),OvenRoute),
            new Connection("fundicion.regulacion.campana",FoundryRegulation,FoundryMain,new V(11.7f,0),MainRoute),new Connection("fundicion.campana.regulacion",FoundryMain,FoundryRegulation,new V(-11.7f,0),MainRoute),
            new Connection("fundicion.atajo.interno",FoundryRegulation,FoundryEntry,new V(0,-5.7f),InternalShortcut),new Connection("fundicion.atajo.interno.vuelta",FoundryEntry,FoundryRegulation,new V(0,5.7f),InternalShortcut),
            new Connection("fundicion.patio",FoundryMain,StableIds.Bank,new V(0,-5.7f),FoundryShortcut),new Connection("patio.fundicion",StableIds.Bank,FoundryMain,new V(0,3.6f),FoundryShortcut)};
        static readonly FoundryRoom[] rooms={
            new FoundryRoom(FoundryEntry,new V(-2,2),new V(2,-2),new V(2,2),new Box(new V(0,3.5f),new V(5,1)),new Box(new V(5,-2.8f),new V(3,1.5f))),
            new FoundryRoom(FoundryStore,new V(-3,2),new V(2,-3),new V(2,2),new Box(new V(-4,3),new V(2,3)),new Box(new V(1,-3),new V(4,1)),new Box(new V(6,2.8f),new V(2,4))),
            new FoundryRoom(FoundryPressure,new V(-3,0),new V(3,-3),new V(3,3),new Box(new V(0,3),new V(7,1)),new Box(new V(0,-3),new V(7,1)),new Box(new V(7,1.8f),new V(1,2))),
            new FoundryRoom(FoundryOvens,new V(-3,1.25f),new V(3,-2.5f),new V(3,2.5f),new Box(new V(1,3.5f),new V(3,2)),new Box(new V(5,-3),new V(3,2)),new Box(new V(-6,-3.5f),new V(2,1.8f))),
            new FoundryRoom(FoundryRegulation,new V(-2,1.25f),new V(2.5f,-2),new V(2.5f,2),new Box(new V(-1,4),new V(5,1)),new Box(new V(6,-2.8f),new V(3,1.5f))),
            new FoundryRoom(FoundryMain,new V(-3,2.5f),new V(1,-3),new V(1,3),new Box(new V(-3,-2),new V(1,2)),new Box(new V(4,4.5f),new V(4,1)),new Box(new V(7,-3.8f),new V(2,2)))};
        static readonly SpaceDefinition[] canalSpaces={new SpaceDefinition(Canal,"Canal · rueda de distribución",true)};
        static readonly FoundryRoom[] canalRooms={new FoundryRoom(Canal,new V(-3,2),new V(2,-3),new V(2,3),new Box(new V(-1,3.6f),new V(4,1)),new Box(new V(1,-3.5f),new V(5,1)),new Box(new V(1,0),new V(1.2f,3.3f)))};
        static SpaceDefinition[] expeditionSpaces;static Connection[] expeditionConnections;
        public static FoundryRoom FoundryLayout(string id)=>Array.Find(rooms,r=>r.Id==id)??Array.Find(canalRooms,r=>r.Id==id)??ExpansionLayout(id)??EcosLayout(id)??ArchiveLayout(id)??FinalLayout(id)??EvolutionLayout(id)??CosturaLayout(id)??TesituraLayout(id);
        // The north face returns a shallow shot over the screen. The south side leads to the firing lane.
        internal static readonly FoundryRoom RepeatPressureLayout = new FoundryRoom(
            FoundryPressure, new V(-3,0), new V(3,-3), new V(3,3),
            new Box(new V(1.2f,3),new V(10,1)),
            new Box(new V(0,-3),new V(7,1)),
            new Box(new V(3.2f,1),new V(.6f,1.3f)));
        static SpaceDefinition[] campaignSpaces;static Connection[] campaignConnections;
        public static SpaceDefinition[] SpacesFor(bool campaign){if(!campaign)return Spaces;if(campaignSpaces!=null)return campaignSpaces;var a=new SpaceDefinition[Spaces.Length+foundrySpaces.Length];Spaces.CopyTo(a,0);foundrySpaces.CopyTo(a,Spaces.Length);return campaignSpaces=a;}
        public static Connection[] ConnectionsFor(bool campaign){if(!campaign)return Connections;if(campaignConnections!=null)return campaignConnections;var a=new Connection[Connections.Length+foundryConnections.Length];Connections.CopyTo(a,0);foundryConnections.CopyTo(a,Connections.Length);return campaignConnections=a;}
        public static bool ValidSpace(string id,bool campaign)=>Array.Exists(SpacesFor(campaign),s=>s.Id==id);
        public static Connection Edge(string from,string to,bool campaign)=>Array.Find(ConnectionsFor(campaign),c=>c.From==from&&c.To==to);
        public static SpaceDefinition[] ExpeditionSpaces {
            get {
                if(expeditionSpaces!=null)return expeditionSpaces;
                var list=new System.Collections.Generic.List<SpaceDefinition>(SpacesFor(true));list.AddRange(canalSpaces);return expeditionSpaces=list.ToArray();
            }
        }
        public static Connection[] ExpeditionConnections {
            get {
                if(expeditionConnections!=null)return expeditionConnections;
                var list=new System.Collections.Generic.List<Connection>(ConnectionsFor(true));
                list.Add(new Connection("patio.canal",StableIds.Bank,Canal,new V(-8.1f,0),CanalAccess));
                // In Casa de las Fichas the Patio threshold is west while the
                // Canal threshold is the southern end of the room.
                list.Add(new Connection("canal.patio",Canal,StableIds.Bank,new V(0,-5.7f)));
                return expeditionConnections=list.ToArray();
            }
        }
        public static bool ExpeditionValidSpace(string id)=>Array.Exists(ExpeditionSpaces,s=>s.Id==id);
        public static Connection ExpeditionEdge(string from,string to)=>Array.Find(ExpeditionConnections,c=>c.From==from&&c.To==to);
        public static bool KnownRestoration(string id,bool campaign)=>id==StableIds.Lighting||id==Air||campaign&&(id==Draft||id==Circuit||id==Heat||id==TesaRepair||id==ExpeditionCeramic||id==ExpeditionLoom);
        public static bool KnownRoute(string id,bool campaign)=>id==East||id==Shortcuts||campaign&&(id==OvenRoute||id==MainRoute||id==FoundryShortcut||id==InternalShortcut);
        public static string Direction(Connection c)
        {
            if (c.RequiredRoute==DistributionRestored || ReturnRoute(c.RequiredRoute))
            {
                V normal=DoorInward(c);
                return normal.y<0?"Norte":normal.y>0?"Sur":normal.x>0?"Oeste":"Este";
            }
            return c.Door.y>0?"Norte":c.Door.y<0?"Sur":c.Door.x<0?"Oeste":"Este";
        }
        public static string TransitionKind(Connection c)
        {
            if(c==null)return "puerta";
            if(c.Id=="patio.canal"||c.Id=="canal.patio")return "giro";
            if(c.RequiredRoute==ReturnInstalled)return "atajo";
            if(ReturnRoute(c.RequiredRoute))return "puerta";
            if(c.RequiredRoute==Shortcuts||c.RequiredRoute==FoundryShortcut||c.RequiredRoute==InternalShortcut||
               c.RequiredRoute==CanalAccess||c.RequiredRoute==GraftPass||c.RequiredRoute==ArchiveDone||c.RequiredRoute==FirstDeliveryRoute||c.RequiredRoute==FirstDeliveryReturn)return "atajo";
            if(System.Math.Abs(c.Door.y)>=5f)return "escalera";
            if(c.Door.x!=0&&c.Door.y!=0)return "giro";
            return "puerta";
        }
        public static bool ValidateExpedition()=>ValidateFoundry()&&ValidateFoundryGraph(ExpeditionSpaces,ExpeditionConnections,true);
        public static bool ValidateFoundry()
            =>ValidateFoundryGraph(SpacesFor(true),ConnectionsFor(true),false);
        static bool ValidateFoundryGraph(SpaceDefinition[] s,Connection[] c,bool expedition,bool downstream=false,bool archive=false)
        {
            if(!SetValid(Array.ConvertAll(s,x=>x.Id),id=>!string.IsNullOrEmpty(id))||!SetValid(Array.ConvertAll(c,x=>x.Id),id=>!string.IsNullOrEmpty(id)))return false;
            foreach(var e in c)
                if(!Array.Exists(s,n=>n.Id==e.From)||!Array.Exists(s,n=>n.Id==e.To)||!Array.Exists(c,r=>r.To==e.From&&r.From==e.To)||
                   e.RequiredRoute!=""&&!KnownRoute(e.RequiredRoute,true)&&!(expedition&&e.RequiredRoute==CanalAccess)&&!(downstream&&DownstreamGate(e.RequiredRoute))&&!(archive&&ArchiveRoute(e.RequiredRoute)))return false;
            var reached=new[]{StableIds.Bank};for(int i=0;i<s.Length;i++)foreach(var e in c)if(Has(reached,e.From))reached=Add(reached,e.To);return reached.Length==s.Length;
        }
    }
}
