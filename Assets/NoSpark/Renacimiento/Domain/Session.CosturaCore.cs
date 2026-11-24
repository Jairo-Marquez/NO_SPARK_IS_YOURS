using System;
namespace NoSpark.Renacimiento {
 public sealed partial class GameSession {
  int costuraMarks;
  public bool CosturaComparedFirst=>(costuraMarks&1)!=0||WorldGraph.Has(State.Restorations,WorldGraph.CosturaClue);
  public bool CosturaComparedSecond=>(costuraMarks&2)!=0||WorldGraph.Has(State.Restorations,WorldGraph.CosturaClue);
  public bool CosturaMoldAligned=>Combat.CosturaRoom&&State.Temporary.Space==WorldGraph.CosturaWorkshop&&Combat.ScreenOrientation==1;
  bool CosturaCoreReadingRoom=>State.Temporary.Space==WorldGraph.CosturaEntrance||State.Temporary.Space==WorldGraph.CosturaGallery||State.Temporary.Space==WorldGraph.CosturaWorkshop;
  bool CosturaCoreInteractionAvailable=>Costura&&CosturaCoreReadingRoom&&(V.Distance(Combat.Player.Position,CosturaCluePosition)<1.1f||V.Distance(Combat.Player.Position,CosturaClothPosition)<1.1f);
  bool CosturaRouteOpen(Connection edge){
   if(edge.Id.StartsWith("costura.acuerdo",StringComparison.Ordinal))return WorldGraph.Has(State.ClearedSpaces,WorldGraph.CosturaScreens);
   if(edge.Id.StartsWith("costura.continua",StringComparison.Ordinal))return WorldGraph.Has(State.ClearedSpaces,WorldGraph.CosturaGuardian);
   if(edge.Id.StartsWith("costura.guardian",StringComparison.Ordinal))return WorldGraph.Has(State.Restorations,WorldGraph.EchoSent);
   if(edge.Id.StartsWith("costura.lavadero",StringComparison.Ordinal))return State.AirRestored;
   return true;
  }
  bool TryCosturaCoreInteraction(out bool result){
   result=false;if(!CosturaCoreInteractionAvailable)return false;
   bool first=V.Distance(Combat.Player.Position,CosturaCluePosition)<1.1f;
   string room=State.Temporary.Space;result=true;
   if(room==WorldGraph.CosturaEntrance){
    Emit("costura.message",first?"Nara dejó una bandeja apoyada: el borde remendado cabe en una mesa y también sostiene tela. Ningún servicio está apagado; falta acordar su uso.":"Jun: «El sobre conserva el destino anterior. Si necesita otro apoyo, lo cambiamos aquí; no hace falta borrar lo que ya sirvió». Las marcas continúan al este.");return true;
   }
   if(room==WorldGraph.CosturaGallery){
    costuraMarks|=first?1:2;
    if(costuraMarks==3){result=ConfirmCostura(WorldGraph.CosturaClue);Emit("costura.message",result?"Las marcas se corresponden al girar la pieza: no fue una entrega equivocada. El molde al este permite comprobar el segundo apoyo; al sur queda el paso de Lavadero.":"No se conservó la comparación. Puedes volver a mirar; el retorno sigue libre.");}
    else Emit("costura.message",first?"Dos puntadas cortas en el borde; una larga en el apoyo. La tela del sur conserva la otra mitad de la marca.":"La tela tiene una marca horizontal y dos puntadas cortas. Compárala con la pieza del norte; ambas están al alcance, sin moverlas de aquí.");
    return true;
   }
   Emit("costura.message",CosturaMoldAligned?"El apoyo horizontal coincide: el hueco deja pasar la tela y sostiene el remiendo. La misma pieza puede servir a ambos oficios. Nara espera al este para decidir el primer reparto.":"Así el apoyo tapa la costura larga. Prueba la otra orientación con la palanca o golpeando un tirador; no consume material y puedes volver a girarlo.");return true;
  }
  string CosturaCorePrompt {get{
   if(!CosturaCoreInteractionAvailable)return "";
   return State.Temporary.Space==WorldGraph.CosturaEntrance?"E · observar un uso":State.Temporary.Space==WorldGraph.CosturaGallery?"E · comparar la marca":"E · comprobar el encaje";
  }}
  string CosturaCoreObjective {get{
   string room=State.Temporary.Space;
   if(room==WorldGraph.CosturaEntrance)return "Sigue los dos usos del remiendo. Puedes volver al Almacén cuando quieras.";
   if(room==WorldGraph.CosturaGallery)return WorldGraph.Has(State.Restorations,WorldGraph.CosturaClue)?"Marcas cotejadas. Comprueba el molde al este; Lavadero queda al sur.":costuraMarks==0?"Compara la pieza del norte con la tela del sur.":CosturaComparedFirst?"La tela del sur conserva la otra marca.":"La pieza del norte conserva la otra marca.";
   if(room==WorldGraph.CosturaWorkshop)return CosturaMoldAligned?"El apoyo encaja. Mesa de destinos al este; el acuerdo abrirá el atajo norte.":"Prueba el apoyo giratorio: palanca o aguja en cualquiera de los tiradores. Comprueba la pieza al oeste.";
   if(room==WorldGraph.CosturaContinuation)return WorldGraph.Has(State.Restorations,WorldGraph.CosturaRelay)?"Nara y Jun continúan la tarea. Salida al Vivero al este; Tesa conserva su remiendo.":"Las entregas están listas. Inicia el ciclo del receptor para que el taller tome el relevo.";
   return "";
  }}
 }
}
