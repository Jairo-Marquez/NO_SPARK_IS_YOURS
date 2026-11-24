using System;
using System.Collections.Generic;
namespace NoSpark.Renacimiento
{
    public static partial class WorldGraph
    {
        public const string EvolutionContent="r11.1",Tendal="world.evolution.tendal",Molds="world.evolution.moldes",Grafts="world.evolution.injertos",Weights="world.evolution.contrapesos",Letter="world.evolution.carta",Relay="world.evolution.relevo";
        public static readonly string[] EvolutionDiscoveries={"world.evolution.fact.remiendo","world.evolution.fact.molde","world.evolution.fact.etiqueta","world.evolution.fact.contrapeso","world.evolution.fact.carta","world.evolution.fact.relevo"};
        static readonly SpaceDefinition[] evolutionSpaces={new SpaceDefinition(Tendal,"Lavadero · Tendal de sobres",true),new SpaceDefinition(Molds,"Fundición · Patio de moldes",true),new SpaceDefinition(Grafts,"Vivero · Taller de injertos"),new SpaceDefinition(Weights,"Embalse · Contrapesos",true),new SpaceDefinition(Letter,"Archivo · Carta no enviada"),new SpaceDefinition(Relay,"Corazón · Galería del relevo")};
        static readonly FoundryRoom[] evolutionRooms={
            new FoundryRoom(Tendal,new V(-5,2),new V(1,-3),new V(1,3),new Box(new V(-2,3),new V(4,1)),new Box(new V(4,-2.5f),new V(3,2))),
            new FoundryRoom(Molds,new V(-5,2),new V(0,-3),new V(0,3),new Box(new V(-3,3),new V(2,2)),new Box(new V(3,-3),new V(2,2))),
            new FoundryRoom(Grafts,new V(-5,2),new V(3,-2),new V(3,2),new Box(new V(-2,4),new V(5,1)),new Box(new V(5,-3),new V(4,1))),
            new FoundryRoom(Weights,new V(-5,2),new V(0,-3),new V(0,3),new Box(new V(-3,3),new V(3,1)),new Box(new V(3,-3),new V(3,1))),
            new FoundryRoom(Letter,new V(-5,2),new V(3,-2),new V(3,2),new Box(new V(-2,4),new V(5,1)),new Box(new V(5,-3),new V(4,1))),
            new FoundryRoom(Relay,new V(-5,2),new V(3,-2),new V(3,2),new Box(new V(-2,4),new V(5,1)),new Box(new V(5,-3),new V(4,1)))};
        static SpaceDefinition[] allEvolutionSpaces;static Connection[] allEvolutionConnections;
        public static bool EvolutionSpace(string id)=>Array.Exists(evolutionSpaces,s=>s.Id==id);
        public static bool EvolutionFact(string id)=>Array.IndexOf(EvolutionDiscoveries,id)>=0;
        public static SpaceDefinition EvolutionDefinition(string id)=>Array.Find(evolutionSpaces,s=>s.Id==id);
        public static FoundryRoom EvolutionLayout(string id)=>Array.Find(evolutionRooms,r=>r.Id==id);
        public static int EvolutionIndex(string id)=>Array.FindIndex(evolutionSpaces,s=>s.Id==id);
        public static string EvolutionGate(int i)=>i==0?Shortcuts:i==1?FoundryShortcut:i==2?Irrigation:i==3?Water:i==4?EchoSent:FinalService;
        public static SpaceDefinition[] EvolutionSpaces {get{if(allEvolutionSpaces==null){var a=new List<SpaceDefinition>(FinalSpaces);a.AddRange(evolutionSpaces);allEvolutionSpaces=a.ToArray();}return allEvolutionSpaces;}}
        public static Connection[] EvolutionConnections {get{
            if(allEvolutionConnections!=null)return allEvolutionConnections;var a=new List<Connection>(FinalConnections);
            AddExpansionEdge(a,"evolution.tendal",Passage,Tendal,new V(0,3.6f),new V(-11.7f,0),Shortcuts);
            AddExpansionEdge(a,"evolution.moldes",FoundryStore,Molds,new V(0,5.7f),new V(-11.7f,0),FoundryShortcut);
            AddExpansionEdge(a,"evolution.injertos",Delivery,Grafts,new V(6,5.7f),new V(-11.7f,0),Irrigation);
            AddExpansionEdge(a,"evolution.contrapesos",Gates,Weights,new V(6,5.7f),new V(-11.7f,0),Water);
            AddExpansionEdge(a,"evolution.carta",EchoWorkshop,Letter,new V(0,5.7f),new V(-11.7f,0),EchoSent);
            AddExpansionEdge(a,"evolution.relevo",FinalRegulators,Relay,new V(0,5.7f),new V(-11.7f,0),FinalService);
            AddExpansionEdge(a,"evolution.atajo.molde",Tendal,Molds,new V(11.7f,0),new V(0,-5.7f),EvolutionDiscoveries[1]);
            AddExpansionEdge(a,"evolution.atajo.carta",Letter,Relay,new V(11.7f,0),new V(0,-5.7f),EvolutionDiscoveries[4]);
            return allEvolutionConnections=a.ToArray();
        }}
        public static bool ValidateEvolution(){
            if(!ValidateFinal()||EvolutionSpaces.Length!=38||EvolutionConnections.Length!=108)return false;
            if(!SetValid(Array.ConvertAll(EvolutionSpaces,s=>s.Id),x=>!string.IsNullOrEmpty(x))||!SetValid(Array.ConvertAll(EvolutionConnections,e=>e.Id),x=>!string.IsNullOrEmpty(x)))return false;
            foreach(var e in EvolutionConnections){
                if(Find(e.From)==null||Find(e.To)==null||!Array.Exists(EvolutionConnections,r=>r.From==e.To&&r.To==e.From)||e.RequiredRoute!=""&&!KnownRoute(e.RequiredRoute,true)&&!ExpansionService(e.RequiredRoute)&&!EcosFact(e.RequiredRoute)&&!FinalFact(e.RequiredRoute)&&!EvolutionFact(e.RequiredRoute))return false;
                if(e.Id.StartsWith("evolution.",StringComparison.Ordinal))foreach(var o in EvolutionConnections)if(o.Id!=e.Id&&o.From==e.From&&V.Distance(o.Door,e.Door)<2.2f)return false;
            }
            return true;
        }
    }
}
