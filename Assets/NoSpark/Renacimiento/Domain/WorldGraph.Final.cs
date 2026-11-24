using System;
using System.Collections.Generic;
namespace NoSpark.Renacimiento
{
    public static partial class WorldGraph
    {
        public const string FinalContent="r10.1",FinalThreshold="world.final.threshold",FinalRegulators="world.final.regulators",FinalLoom="world.final.loom",FinalQuiet="world.final.quiet";
        public const string FinalLocal="world.final.fact.local",FinalCertificate="world.final.fact.certificate",FinalReleased="world.final.fact.released",FinalService="world.final.fact.service";
        public static readonly string[] FinalFacts={FinalLocal,FinalCertificate,FinalReleased,FinalService};
        static readonly SpaceDefinition[] finalSpaces={new SpaceDefinition(FinalThreshold,"Corazón · Umbral"),new SpaceDefinition(FinalRegulators,"Corazón · Cámara de reguladores"),new SpaceDefinition(FinalLoom,"Corazón · Telar Central"),new SpaceDefinition(FinalQuiet,"Corazón · Núcleo de Quietud",true)};
        static readonly FoundryRoom[] finalRooms={
            new FoundryRoom(FinalThreshold,new V(-5,-2),new V(4,-2),new V(4,2),new Box(new V(-3,2),new V(2,4)),new Box(new V(3,-2.5f),new V(5,1.2f))),
            new FoundryRoom(FinalRegulators,new V(-5,2),new V(6,-2),new V(6,2),new Box(new V(0,1),new V(7,1.4f)),new Box(new V(6,-3),new V(2,1))),
            new FoundryRoom(FinalLoom,new V(-5,0),new V(5,-2),new V(5,2),new Box(new V(-2,3.3f),new V(3,2.2f)),new Box(new V(3,-3.3f),new V(3,2.2f))),
            new FoundryRoom(FinalQuiet,new V(-4,2),new V(0,-3),new V(0,3),new Box(new V(-4,-3.6f),new V(2.5f,1)),new Box(new V(4,4.5f),new V(4,1)))};
        static SpaceDefinition[] allFinalSpaces;static Connection[] allFinalConnections;
        public static bool FinalSpace(string id)=>Array.Exists(finalSpaces,s=>s.Id==id);
        public static bool FinalFact(string id)=>Array.IndexOf(FinalFacts,id)>=0;
        public static SpaceDefinition FinalDefinition(string id)=>Array.Find(finalSpaces,s=>s.Id==id);
        public static FoundryRoom FinalLayout(string id)=>Array.Find(finalRooms,r=>r.Id==id);
        public static SpaceDefinition[] FinalSpaces {get{if(allFinalSpaces==null){var a=new List<SpaceDefinition>(EcosSpaces);a.AddRange(finalSpaces);allFinalSpaces=a.ToArray();}return allFinalSpaces;}}
        public static Connection[] FinalConnections {get{
            if(allFinalConnections!=null)return allFinalConnections;var a=new List<Connection>(EcosConnections);
            AddExpansionEdge(a,"final.entrada",EchoAntechamber,FinalThreshold,new V(11.7f,0),new V(-11.7f,0),EchoService);
            AddExpansionEdge(a,"final.local",FinalThreshold,FinalRegulators,new V(11.7f,0),new V(-11.7f,0));
            AddExpansionEdge(a,"final.telar",FinalRegulators,FinalLoom,new V(11.7f,0),new V(-11.7f,0),FinalLocal);
            AddExpansionEdge(a,"final.nucleo",FinalLoom,FinalQuiet,new V(11.7f,0),new V(-11.7f,0),FinalCertificate);
            AddExpansionEdge(a,"final.retorno",FinalRegulators,StableIds.Bank,new V(0,-5.7f),new V(5.5f,-3.6f),FinalLocal);
            AddExpansionEdge(a,"final.patio",FinalQuiet,StableIds.Bank,new V(0,-5.7f),new V(5.5f,3.6f),FinalService);
            return allFinalConnections=a.ToArray();
        }}
        public static bool ValidateFinal(){
            if(!ValidateEcos()||FinalSpaces.Length!=32||FinalConnections.Length!=92)return false;
            if(!SetValid(Array.ConvertAll(FinalSpaces,s=>s.Id),x=>!string.IsNullOrEmpty(x))||!SetValid(Array.ConvertAll(FinalConnections,e=>e.Id),x=>!string.IsNullOrEmpty(x)))return false;
            foreach(var e in FinalConnections){
                if(Find(e.From)==null||Find(e.To)==null||!Array.Exists(FinalConnections,r=>r.From==e.To&&r.To==e.From)||e.RequiredRoute!=""&&!KnownRoute(e.RequiredRoute,true)&&!ExpansionService(e.RequiredRoute)&&!EcosFact(e.RequiredRoute)&&!FinalFact(e.RequiredRoute))return false;
                if(e.Id.StartsWith("final.",StringComparison.Ordinal))foreach(var other in FinalConnections)if(other.Id!=e.Id&&other.From==e.From&&V.Distance(other.Door,e.Door)<2.2f)return false;
            }
            return true;
        }
    }
}
