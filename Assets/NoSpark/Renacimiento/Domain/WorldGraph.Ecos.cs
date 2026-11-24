using System;
using System.Collections.Generic;
namespace NoSpark.Renacimiento
{
    public static partial class WorldGraph
    {
        public const string EcosContent="r09.1";
        public const string EchoEntrance="world.ecos.umbral",EchoTurns="world.ecos.turns",EchoMemories="world.ecos.memories",EchoAuthorization="world.ecos.authorizations",EchoWorkshop="world.ecos.workshop",EchoDepot="world.ecos.depot",EchoAntechamber="world.ecos.antechamber";
        public const string EchoFiche="world.ecos.fact.fiche",EchoTurn="world.ecos.fact.turn",EchoRecord="world.ecos.fact.record",EchoPermit="world.ecos.fact.permit",EchoSira="world.ecos.fact.sira",EchoSent="world.ecos.fact.sent",EchoService="world.ecos.fact.service";
        public static readonly string[] EcosFacts={EchoFiche,EchoTurn,EchoRecord,EchoPermit,EchoSira,EchoSent,EchoService};
        static readonly SpaceDefinition[] ecosSpaces={new SpaceDefinition(EchoEntrance,"Archivo · Umbral de los registros"),new SpaceDefinition(EchoTurns,"Archivo · Sala de turnos",true),new SpaceDefinition(EchoMemories,"Archivo · Galería de memorias",true),new SpaceDefinition(EchoAuthorization,"Archivo · Cámara de autorizaciones",true),new SpaceDefinition(EchoWorkshop,"Archivo · Taller de Sira"),new SpaceDefinition(EchoDepot,"Archivo · Depósito de confirmaciones",true),new SpaceDefinition(EchoAntechamber,"Archivo · Antesala del Telar")};
        static readonly FoundryRoom[] ecosRooms={
            new FoundryRoom(EchoEntrance,new V(-3,2),new V(2,-2),new V(2,2),new Box(new V(-2,4.4f),new V(6,1)),new Box(new V(5,-3.8f),new V(4,1.2f))),
            new FoundryRoom(EchoTurns,new V(-4,1),new V(1,-3),new V(1,3),new Box(new V(-3,3.4f),new V(6,1.2f)),new Box(new V(4,-3.4f),new V(5,1.2f))),
            new FoundryRoom(EchoMemories,new V(-4,1),new V(1,-2.8f),new V(1,2.8f),new Box(new V(-2,3),new V(2,3)),new Box(new V(5,-2.5f),new V(2,3))),
            new FoundryRoom(EchoAuthorization,new V(2,0),new V(0,-3),new V(0,3),new Box(new V(-2,3.8f),new V(6,1)),new Box(new V(6,-3.8f),new V(4,1))),
            new FoundryRoom(EchoWorkshop,new V(-3,-2),new V(4,-2),new V(4,2),new Box(new V(-4,3.8f),new V(4,1.2f)),new Box(new V(5,-3.5f),new V(5,1))),
            new FoundryRoom(EchoDepot,new V(-4,1),new V(1,-3),new V(1,3),new Box(new V(-1,3.8f),new V(6,1)),new Box(new V(5,-3.8f),new V(5,1))),
            new FoundryRoom(EchoAntechamber,new V(-3,-2),new V(2,-2),new V(2,2),new Box(new V(0,4.4f),new V(9,1)),new Box(new V(5,-3.8f),new V(5,1)))};
        static SpaceDefinition[] fullEcosSpaces;static Connection[] fullEcosConnections;
        public static bool EcosSpace(string id)=>Array.Exists(ecosSpaces,s=>s.Id==id);
        public static bool EcosFact(string id)=>Array.IndexOf(EcosFacts,id)>=0;
        public static FoundryRoom EcosLayout(string id)=>Array.Find(ecosRooms,r=>r.Id==id);
        public static SpaceDefinition EcosDefinition(string id)=>Array.Find(ecosSpaces,s=>s.Id==id);
        public static SpaceDefinition[] EcosSpaces {get {if(fullEcosSpaces==null){var a=new List<SpaceDefinition>(ExpandedSpaces);a.AddRange(ecosSpaces);fullEcosSpaces=a.ToArray();}return fullEcosSpaces;}}
        public static Connection[] EcosConnections {get {
            if(fullEcosConnections!=null)return fullEcosConnections;var a=new List<Connection>(ExpandedConnections);
            AddExpansionEdge(a,"ecos.entrada",Distributor,EchoEntrance,new V(-7.5f,5.7f),new V(-11.7f,0),Irrigation);
            AddExpansionEdge(a,"ecos.turnos",EchoEntrance,EchoTurns,new V(11.7f,0),new V(-11.7f,0));
            AddExpansionEdge(a,"ecos.memorias",EchoTurns,EchoMemories,new V(11.7f,0),new V(-11.7f,0),EchoTurn);
            AddExpansionEdge(a,"ecos.autorizaciones",EchoMemories,EchoAuthorization,new V(11.7f,0),new V(-11.7f,0),EchoRecord);
            AddExpansionEdge(a,"ecos.taller",EchoAuthorization,EchoWorkshop,new V(11.7f,0),new V(-11.7f,0),EchoPermit);
            AddExpansionEdge(a,"ecos.deposito",EchoWorkshop,EchoDepot,new V(11.7f,0),new V(-11.7f,0),EchoSira);
            AddExpansionEdge(a,"ecos.antesala",EchoDepot,EchoAntechamber,new V(11.7f,0),new V(-11.7f,0),EchoSent);
            AddExpansionEdge(a,"ecos.atajo",EchoAntechamber,EchoEntrance,new V(0,-5.7f),new V(0,5.7f),EchoService);
            AddExpansionEdge(a,"ecos.patio",EchoWorkshop,StableIds.Bank,new V(0,-5.7f),new V(-8.1f,-2.7f),EchoSira);
            return fullEcosConnections=a.ToArray();
        }}
        public static bool ValidateEcos(){
            if(!ValidateExpansion()||EcosSpaces.Length!=28||EcosConnections.Length!=80)return false;
            if(!SetValid(Array.ConvertAll(EcosSpaces,s=>s.Id),x=>!string.IsNullOrEmpty(x))||!SetValid(Array.ConvertAll(EcosConnections,e=>e.Id),x=>!string.IsNullOrEmpty(x)))return false;
            foreach(var e in EcosConnections)if(Find(e.From)==null||Find(e.To)==null||!Array.Exists(EcosConnections,r=>r.From==e.To&&r.To==e.From)||e.RequiredRoute!=""&&!KnownRoute(e.RequiredRoute,true)&&!ExpansionService(e.RequiredRoute)&&!EcosFact(e.RequiredRoute))return false;
            foreach(var e in EcosConnections)if(e.Id.StartsWith("ecos.",StringComparison.Ordinal))foreach(var other in EcosConnections)if(other.Id!=e.Id&&other.From==e.From&&V.Distance(other.Door,e.Door)<2.2f)return false;
            return true;
        }
    }
}
