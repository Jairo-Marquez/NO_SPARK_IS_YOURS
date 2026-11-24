using System;
using System.Collections.Generic;
namespace NoSpark.Renacimiento {
 public static partial class WorldGraph {
  public const string CosturaContent="r13.0-costura-core",CosturaEntrance="candidate.trama1.space.01",CosturaGallery="candidate.trama1.space.02",CosturaWorkshop="candidate.trama1.space.03",CosturaDestinations="candidate.trama1.space.04",CosturaScreens="candidate.trama1.space.05",CosturaAgreement="candidate.trama1.space.06",CosturaGuardian="candidate.trama1.space.07",CosturaContinuation="candidate.trama1.space.08";
  public const string CosturaClue="candidate.trama1.fact.costura",CosturaDistribution="candidate.trama1.fact.reparto",CosturaAccord="candidate.trama1.fact.acuerdo",CosturaRelay="candidate.trama1.fact.relevo",CosturaMesa="candidate.trama1.priority.mesa",CosturaTendal="candidate.trama1.priority.tendal";
  // Preserve the original four definition slots; new rooms are appended, never substituted.
  static readonly SpaceDefinition[] costuraSpaces={new SpaceDefinition(CosturaWorkshop,"La Costura · Banco de moldes abiertos"),new SpaceDefinition(CosturaScreens,"La Costura · Pasillo de pantallas",true),new SpaceDefinition(CosturaAgreement,"La Costura · Patio de acuerdos"),new SpaceDefinition(CosturaGuardian,"La Costura · Cámara del reparto",true),new SpaceDefinition(CosturaEntrance,"La Costura · Umbral de los retales"),new SpaceDefinition(CosturaGallery,"La Costura · Galería de costuras"),new SpaceDefinition(CosturaDestinations,"La Costura · Mesa de destinos"),new SpaceDefinition(CosturaContinuation,"La Costura · Taller que continúa")};
  static readonly FoundryRoom[] costuraRooms=Array.ConvertAll(costuraSpaces,s=>new FoundryRoom(s.Id,new V(-5,2.8f),s.Id==CosturaScreens?new V(-5,-1.8f):new V(-1,-4),s.Id==CosturaScreens?new V(-5,1.8f):new V(-1,-2),new Box(new V(-5,4.5f),new V(3,1)),new Box(new V(6,-4.5f),new V(3,1))));
  public static bool CosturaSpace(string id)=>Array.Exists(costuraSpaces,s=>s.Id==id);
  public static bool CosturaFact(string id)=>id==CosturaClue||id==CosturaDistribution||id==CosturaAccord||id==CosturaRelay||id==CosturaMesa||id==CosturaTendal;
  public static SpaceDefinition CosturaDefinition(string id)=>Array.Find(costuraSpaces,s=>s.Id==id);
  public static FoundryRoom CosturaLayout(string id)=>Array.Find(costuraRooms,s=>s.Id==id);
  static SpaceDefinition[] allCosturaSpaces;static Connection[] allCosturaConnections;
  public static SpaceDefinition[] CosturaSpaces {get{if(allCosturaSpaces==null){var a=new List<SpaceDefinition>(EvolutionSpaces);a.AddRange(costuraSpaces);allCosturaSpaces=a.ToArray();}return allCosturaSpaces;}}
  public static Connection[] CosturaConnections {get{if(allCosturaConnections!=null)return allCosturaConnections;var a=new List<Connection>(EvolutionConnections);
   AddExpansionEdge(a,"costura.entrada",FoundryStore,CosturaEntrance,new V(0,-5.7f),new V(-11.7f,0),FoundryShortcut);
   AddExpansionEdge(a,"costura.retales",CosturaEntrance,CosturaGallery,new V(11.7f,0),new V(-11.7f,0));
   AddExpansionEdge(a,"costura.moldes",CosturaGallery,CosturaWorkshop,new V(11.7f,0),new V(-11.7f,0),CosturaClue);
   AddExpansionEdge(a,"costura.destinos",CosturaWorkshop,CosturaDestinations,new V(11.7f,0),new V(-11.7f,0));
   AddExpansionEdge(a,"costura.pantallas",CosturaDestinations,CosturaScreens,new V(11.7f,0),new V(-11.7f,0),CosturaDistribution);
   AddExpansionEdge(a,"costura.acuerdo",CosturaScreens,CosturaAgreement,new V(11.7f,0),new V(-11.7f,0));
   AddExpansionEdge(a,"costura.guardian",CosturaAgreement,CosturaGuardian,new V(11.7f,0),new V(-11.7f,0),CosturaAccord);
   AddExpansionEdge(a,"costura.regreso",CosturaAgreement,EchoWorkshop,new V(0,-5.7f),new V(6,5.7f),CosturaAccord);
   AddExpansionEdge(a,"costura.continua",CosturaGuardian,CosturaContinuation,new V(11.7f,0),new V(-11.7f,0));
   AddExpansionEdge(a,"costura.sobres",CosturaContinuation,Delivery,new V(11.7f,0),new V(-6,5.7f),CosturaRelay);
   AddExpansionEdge(a,"costura.atajo",CosturaWorkshop,CosturaAgreement,new V(0,5.7f),new V(0,5.7f),CosturaAccord);
   AddExpansionEdge(a,"costura.lavadero",CosturaGallery,Passage,new V(0,-5.7f),new V(6,3.6f),CosturaClue);
   return allCosturaConnections=a.ToArray();}}
  public static bool ValidateCostura(){
   if(!ValidateEvolution()||CosturaSpaces.Length!=46||CosturaConnections.Length!=132)return false;
   if(!SetValid(Array.ConvertAll(CosturaSpaces,s=>s.Id),x=>!string.IsNullOrEmpty(x))||!SetValid(Array.ConvertAll(CosturaConnections,e=>e.Id),x=>!string.IsNullOrEmpty(x)))return false;
   foreach(var e in CosturaConnections){if(Find(e.From)==null||Find(e.To)==null||!Array.Exists(CosturaConnections,r=>r.From==e.To&&r.To==e.From&&r.RequiredRoute==e.RequiredRoute))return false;
    if(e.Id.StartsWith("costura.",StringComparison.Ordinal))foreach(var other in CosturaConnections)if(other.Id!=e.Id&&other.From==e.From&&V.Distance(other.Door,e.Door)<2.2f)return false;
   }
   return true;
  }
 }
}
