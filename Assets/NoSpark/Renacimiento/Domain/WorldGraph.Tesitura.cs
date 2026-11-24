using System;
using System.Collections.Generic;
namespace NoSpark.Renacimiento {
 public static partial class WorldGraph {
  public const string TesituraContent="r14.0-tesitura",CosturaAttic="candidate.trama1.space.09",CosturaKiln="candidate.trama1.space.10",CosturaLookout="candidate.trama1.space.11",CosturaNote="candidate.trama1.space.12";
  public const string CosturaH1="candidate.trama1.fact.hallazgo.01",CosturaH2="candidate.trama1.fact.hallazgo.02",CosturaH3="candidate.trama1.fact.hallazgo.03",CosturaH4="candidate.trama1.fact.hallazgo.04";
  public static readonly string[] TesituraFindings={CosturaH1,CosturaH2,CosturaH3,CosturaH4};
  static readonly SpaceDefinition[] tesituraSpaces={new SpaceDefinition(CosturaAttic,"La Costura · Desván de los remiendos"),new SpaceDefinition(CosturaKiln,"La Costura · Horno de pruebas",true),new SpaceDefinition(CosturaLookout,"La Costura · Mirador de las manos"),new SpaceDefinition(CosturaNote,"La Costura · Mesa de la nota incompleta")};
  static readonly FoundryRoom[] tesituraRooms={
   new FoundryRoom(CosturaAttic,new V(-5,3),new V(0,-3),new V(0,3),new Box(new V(-3,3),new V(5,.6f)),new Box(new V(4,-3),new V(4,.6f))),
   new FoundryRoom(CosturaKiln,new V(-6,4),new V(-2,-3),new V(-2,3),new Box(new V(3,2),new V(3,.7f)),new Box(new V(3,-2),new V(3,.7f))),
   new FoundryRoom(CosturaLookout,new V(-6,4),new V(0,-3),new V(0,3),new Box(new V(-4,4.5f),new V(4,.6f)),new Box(new V(5,-4.5f),new V(4,.6f))),
   new FoundryRoom(CosturaNote,new V(-6,4),new V(0,-3),new V(0,3),new Box(new V(-4,4.5f),new V(4,.6f)),new Box(new V(5,-4.5f),new V(4,.6f)))};
  public static bool TesituraSpace(string id)=>Array.Exists(tesituraSpaces,s=>s.Id==id);
  public static bool TesituraFact(string id)=>Has(TesituraFindings,id);
  public static SpaceDefinition TesituraDefinition(string id)=>Array.Find(tesituraSpaces,s=>s.Id==id);
  public static FoundryRoom TesituraLayout(string id)=>Array.Find(tesituraRooms,s=>s.Id==id);
  static SpaceDefinition[] allTesituraSpaces;static Connection[] allTesituraConnections;
  public static SpaceDefinition[] TesituraSpaces {get{if(allTesituraSpaces==null){var a=new List<SpaceDefinition>(CosturaSpaces);a.AddRange(tesituraSpaces);allTesituraSpaces=a.ToArray();}return allTesituraSpaces;}}
  public static Connection[] TesituraConnections {get{if(allTesituraConnections!=null)return allTesituraConnections;var a=new List<Connection>(CosturaConnections);
   AddExpansionEdge(a,"tesitura.desvan",CosturaGallery,CosturaAttic,new V(0,5.7f),new V(-11.7f,0),CosturaClue);
   AddExpansionEdge(a,"tesitura.horno",CosturaWorkshop,CosturaKiln,new V(0,-5.7f),new V(-11.7f,0));
   AddExpansionEdge(a,"tesitura.mirador",CosturaScreens,CosturaLookout,new V(0,-5.7f),new V(-11.7f,0),Water);
   AddExpansionEdge(a,"tesitura.nota",CosturaAgreement,CosturaNote,new V(6,5.7f),new V(-11.7f,0),CosturaAccord);
   AddExpansionEdge(a,"tesitura.uso",CosturaAttic,CosturaKiln,new V(11.7f,0),new V(0,5.7f),CosturaH1);
   AddExpansionEdge(a,"tesitura.manos",CosturaLookout,CosturaNote,new V(11.7f,0),new V(0,-5.7f),CosturaH3);
   return allTesituraConnections=a.ToArray();}}
  public static bool ValidateTesitura(){
   if(!ValidateCostura()||TesituraSpaces.Length!=50||TesituraConnections.Length!=144)return false;
   if(!SetValid(Array.ConvertAll(TesituraSpaces,s=>s.Id),id=>!string.IsNullOrEmpty(id))||!SetValid(Array.ConvertAll(TesituraConnections,e=>e.Id),id=>!string.IsNullOrEmpty(id)))return false;
   foreach(var e in TesituraConnections){if(Find(e.From)==null||Find(e.To)==null||!Array.Exists(TesituraConnections,r=>r.From==e.To&&r.To==e.From&&r.RequiredRoute==e.RequiredRoute))return false;
    if(e.Id.StartsWith("tesitura.",StringComparison.Ordinal))foreach(var other in TesituraConnections)if(other.Id!=e.Id&&other.From==e.From&&V.Distance(other.Door,e.Door)<2.2f)return false;
   }return true;
  }
 }
}
