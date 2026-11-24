using System;
namespace NoSpark.Renacimiento {
 public sealed partial class SaveData {
  public bool TesituraContent=>Content==WorldGraph.TesituraContent;
  bool ValidTesitura(){
   if(Schema!=2||Restorations==null||UnlockedRoutes==null||DiscoveredSpaces==null||ClearedSpaces==null||Temporary==null||Equipment==null)return false;
   var core=Copy();core.Content=WorldGraph.CosturaContent;
   core.Restorations=Array.FindAll(Restorations,x=>!WorldGraph.TesituraFact(x));core.UnlockedRoutes=Array.FindAll(UnlockedRoutes,x=>!WorldGraph.TesituraFact(x));
   core.DiscoveredSpaces=Array.FindAll(DiscoveredSpaces,x=>!WorldGraph.TesituraSpace(x));core.ClearedSpaces=Array.FindAll(ClearedSpaces,x=>!WorldGraph.TesituraSpace(x));
   if(WorldGraph.TesituraSpace(core.Temporary.Space))core.Temporary.Space=StableIds.Bank;if(WorldGraph.TesituraSpace(core.Checkpoint))core.Checkpoint=StableIds.Bank;
   if(!core.Valid()||!WorldGraph.SetValid(Restorations,x=>WorldGraph.TesituraFact(x)||WorldGraph.Has(core.Restorations,x))||!WorldGraph.SetValid(UnlockedRoutes,x=>WorldGraph.TesituraFact(x)||WorldGraph.Has(core.UnlockedRoutes,x)))return false;
   if(!WorldGraph.SetValid(DiscoveredSpaces,x=>Array.Exists(WorldGraph.TesituraSpaces,s=>s.Id==x))||!WorldGraph.SetValid(ClearedSpaces,x=>Array.Exists(WorldGraph.TesituraSpaces,s=>s.Id==x&&s.Encounter)))return false;
   if(!Array.Exists(WorldGraph.TesituraSpaces,s=>s.Id==Temporary.Space)||!Array.Exists(WorldGraph.TesituraSpaces,s=>s.Id==Checkpoint))return false;
   foreach(string id in WorldGraph.TesituraFindings){if(WorldGraph.Has(Restorations,id)!=WorldGraph.Has(UnlockedRoutes,id))return false;string room=id==WorldGraph.CosturaH1?WorldGraph.CosturaAttic:id==WorldGraph.CosturaH2?WorldGraph.CosturaKiln:id==WorldGraph.CosturaH3?WorldGraph.CosturaLookout:WorldGraph.CosturaNote;if(WorldGraph.Has(Restorations,id)&&!WorldGraph.Has(DiscoveredSpaces,room))return false;}
   if(WorldGraph.Has(Restorations,WorldGraph.CosturaH2)&&!WorldGraph.Has(ClearedSpaces,WorldGraph.CosturaKiln))return false;
   foreach(string id in new[]{WorldGraph.CosturaAttic,WorldGraph.CosturaKiln,WorldGraph.CosturaLookout,WorldGraph.CosturaNote}){
    bool seen=WorldGraph.Has(DiscoveredSpaces,id);if((Temporary.Space==id||Checkpoint==id||WorldGraph.Has(ClearedSpaces,id))&&!seen)return false;if(!seen)continue;
    if(!WorldGraph.Has(Restorations,WorldGraph.CosturaClue)||!WorldGraph.Has(DiscoveredSpaces,WorldGraph.CosturaGallery))return false;
    if(id==WorldGraph.CosturaAttic)continue;
    if(id==WorldGraph.CosturaKiln){if(!WorldGraph.Has(DiscoveredSpaces,WorldGraph.CosturaWorkshop)&&!WorldGraph.Has(Restorations,WorldGraph.CosturaH1))return false;continue;}
    if(id==WorldGraph.CosturaLookout&&(!WorldGraph.Has(ClearedSpaces,WorldGraph.CosturaScreens)||!WorldGraph.Has(Restorations,WorldGraph.Water)))return false;
    if(id==WorldGraph.CosturaNote&&!WorldGraph.Has(Restorations,WorldGraph.CosturaAccord))return false;
   }return true;
  }
 }
 public sealed partial class GameSession {
  public bool Tesitura {get;}
  public static readonly V TesituraFirst=new V(-6,1),TesituraSecond=new V(6,-1),TesituraLookTrace=new V(0,-3);
  int tesituraMarks;string tesituraResponse="";float tesituraResponseLeft;
  public int TesituraMarks=>tesituraMarks;
  public string TesituraResponse=>tesituraResponseLeft>0?tesituraResponse:"";
  public bool TesituraRevealed=>State.Temporary.Space==WorldGraph.CosturaLookout&&Combat.Cart.Position>.8f&&Combat.Heart.Location==HeartLocation.Frame||WorldGraph.Has(State.Restorations,WorldGraph.CosturaH3);
  public V TesituraRegionPoint=>State.Temporary.Space==WorldGraph.Delivery?JunPosition+new V(1.8f,0):State.Temporary.Space==WorldGraph.EchoWorkshop?SiraPosition+new V(1.8f,0):State.Temporary.Space==WorldGraph.CosturaContinuation?CosturaDesk+new V(3.3f,0):State.Temporary.Space==WorldGraph.Relay?EvolutionDesk+new V(3.3f,0):new V(-4,-1.8f);
  public bool TesituraRegionRoom=>State.Temporary.Space==StableIds.Bank||State.Temporary.Space==StableIds.Beyond||State.Temporary.Space==WorldGraph.FoundryEntry||State.Temporary.Space==WorldGraph.Delivery||State.Temporary.Space==WorldGraph.Rim||State.Temporary.Space==WorldGraph.EchoWorkshop||State.Temporary.Space==WorldGraph.Relay||State.Temporary.Space==WorldGraph.CosturaContinuation;
  public bool TesituraInteractionAvailable=>Tesitura&&(WorldGraph.TesituraSpace(State.Temporary.Space)&&(V.Distance(Combat.Player.Position,TesituraFirst)<1.1f||V.Distance(Combat.Player.Position,TesituraSecond)<1.1f||State.Temporary.Space==WorldGraph.CosturaLookout&&V.Distance(Combat.Player.Position,TesituraLookTrace)<1.1f||CosturaNearCart)||TesituraRegionRoom&&V.Distance(Combat.Player.Position,TesituraRegionPoint)<1.1f);
  void TesituraSay(string text){tesituraResponse=text;tesituraResponseLeft=7;Emit("tesitura.response",text);}
  bool TesituraRouteOpen(Connection e){if(e.Id.StartsWith("tesitura.mirador",StringComparison.Ordinal))return WorldGraph.Has(State.ClearedSpaces,WorldGraph.CosturaScreens);if(e.Id.StartsWith("tesitura.manos",StringComparison.Ordinal))return WorldGraph.Has(State.Restorations,WorldGraph.CosturaAccord);return true;}
  bool ConfirmTesitura(string fact){if(WorldGraph.Has(State.Restorations,fact))return true;var d=State.Copy();ConfirmRoom(d);d.Restorations=WorldGraph.Add(d.Restorations,fact);d.UnlockedRoutes=WorldGraph.Add(d.UnlockedRoutes,fact);if(!d.Valid()||!Commit(d))return false;Emit("tesitura.confirmed",fact);return true;}
  bool TryTesituraInteraction(out bool result){result=false;if(!TesituraInteractionAvailable)return false;string room=State.Temporary.Space;V p=Combat.Player.Position;
   if(!WorldGraph.TesituraSpace(room)){result=true;TesituraSay(TesituraRegionText);return true;}
   if(CosturaNearCart){if(Combat.Heart.Location==HeartLocation.Frame)result=Combat.Request(CommandKind.Transfer,"Carro");else if(ReferenceEquals(Combat.Heart.Host,Combat.Cart)&&!Combat.Cart.Busy)result=Combat.Request(CommandKind.Order);return true;}
   if(!Combat.Completed){TesituraSay("La muestra queda a salvo detrás del abrigo. Despeja al Portero o vuelve al Banco de moldes; R sigue disponible.");return true;}
   bool first=V.Distance(p,TesituraFirst)<1.1f;
   if(room==WorldGraph.CosturaAttic){tesituraMarks|=first?1:2;result=tesituraMarks==3?ConfirmTesitura(WorldGraph.CosturaH1):true;if(!result){TesituraSay("La comparación no se confirmó. La tela sigue en sus apoyos y el paso oriental conserva su estado anterior.");return true;}TesituraSay(tesituraMarks==3?"El mismo remiendo sujetó una manga y después un sobre. Miga deja la tela desplegada: la abertura oriental vuelve al Horno, sin borrar el primer uso.":first?"El retal conserva un puño estrecho. Las puntadas siguen hacia el soporte del otro lado.":"El soporte lleva la misma costura, ensanchada para sostener sobres. Mira también el puño del oeste.");return true;}
   if(room==WorldGraph.CosturaKiln){result=ConfirmTesitura(WorldGraph.CosturaH2);TesituraSay(result?"La prueba sostiene el peso sin ocultar la grieta. Miga aparta el molde nuevo y deja el remendado en el apoyo. Tesa podrá conservar su pieza y dejar la reparación a la vista.":"La prueba no quedó registrada. La pieza permanece en su apoyo.");return true;}
   if(room==WorldGraph.CosturaLookout){if(!TesituraRevealed){result=true;TesituraSay("El Carro tapa las marcas del apoyo. Puedes prestarle el latido, moverlo al otro tope y recuperarlo para mirar lo que queda debajo.");return true;}result=ConfirmTesitura(WorldGraph.CosturaH3);TesituraSay(result?"Bajo la guía aparecen dos apoyos de manos; el metal solo continuó el trayecto que alguien sostuvo. Miga deja el paso libre. La nota al este puede registrar ambas tareas, sin atribuir un origen.":"Las huellas siguen visibles; el registro no se confirmó.");return true;}
   result=ConfirmTesitura(WorldGraph.CosturaH4);TesituraSay(result?(State.CosturaPriority==1?"Sira deja escrito: «Hoy, Nara recibe los moldes». ":"Sira deja escrito: «Hoy, Jun recibe las telas». ")+"La línea del primer autor permanece vacía. Miga sujeta la hoja y la devuelve a la mesa; nadie necesita completarla para continuar.":"La nota no se confirmó. La línea antigua sigue vacía.");return true;
  }
  public string TesituraRegionText {get{string room=State.Temporary.Space;
   if(room==StableIds.Bank)return WorldGraph.Has(State.Restorations,WorldGraph.CosturaH2)?"Tesa acerca su pieza: «Esta. La grieta me dice dónde apoyar la mano». Miga aparta el molde nuevo. El remiendo y el temblor permanecen; el cuenco espera cuando tú quieras.":State.TesaSupportRestored?"Tesa elige el lado del apoyo que no le roza la mano. Miga gira la tela y deja ese borde a su alcance.":"Miga alisa la manta sin mover la mano detenida. Tesa señala un borde: ese queda libre.";
   if(room==StableIds.Beyond)return State.AirRestored?"El aire levanta solo el paño ya seco. Miga cambia su pinza de borde; la tela usada queda como apoyo de los sobres, no como un trofeo.":"Miga prueba la tela húmeda y devuelve la pinza al mismo sitio. Sin aire, el tejido aún pesa.";
   if(room==WorldGraph.FoundryEntry)return State.HeatRestored?"Las pinzas quedan abiertas al final de cada turno. Miga aproxima una base remendada al calor y la deja donde otra mano podrá tomarla.":"La pieza reparada espera fuera de la boca fría. Miga conserva el hueco de la pinza, sin fingir un servicio encendido.";
   if(room==WorldGraph.Delivery)return WorldGraph.Has(State.Restorations,WorldGraph.CosturaH1)?"Jun ajusta el sobre al paño que antes fue una manga: «No hace falta borrar su forma». Miga sostiene el borde y lo suelta cuando Jun lo recibe.":State.Irrigated?"Jun deja un sobre abierto junto a los brotes. Miga lo sujeta mientras escurre el agua; Jun termina el doblez.":"Jun protege el último sobre del suelo húmedo. Miga ofrece el borde seco de la tela; las raíces siguen esperando riego.";
   if(room==WorldGraph.Rim)return State.WaterRestored?"La línea de cal permanece sobre el cauce recuperado. Miga limpia solo el tramo del asidero: la señal del Desborde sigue visible para la siguiente mano.":"Dos huellas de apoyo flanquean la marca de agua. Miga comprueba el asidero, sin borrar hasta dónde llegó el Desborde.";
   if(room==WorldGraph.EchoWorkshop)return WorldGraph.Has(State.Restorations,WorldGraph.CosturaH4)?"Sira acerca la copia del turno de hoy. La casilla del origen sigue vacía: «Esto sí lo vimos». Miga mantiene el papel mientras seca la tinta.":"Sira deja un espacio junto al registro comprobado. Miga sujeta la ficha mientras ella distingue lo observado de lo que todavía no sabe.";
   if(room==WorldGraph.CosturaContinuation)return WorldGraph.Has(State.Restorations,WorldGraph.CosturaH3)?"Nara sostiene un extremo y el mecanismo continúa desde allí. Miga se aparta: el apoyo humano sigue presente, aunque la guía ya trabaje.":"Nara recibe la bandeja por su borde reparado. Miga deja las patas fuera de la guía; Jun prepara la siguiente tarea.";
   return "El regulador termina su ciclo sin pedir el latido. Miga retira la pata del mando y escucha el trabajo que sigue por sí mismo. El freno de sobrecarga permanece.";
  }}
  public string TesituraPrompt=>!TesituraInteractionAvailable?"":CosturaNearCart?"E · prestar / ordenar Carro · R recupera":WorldGraph.TesituraSpace(State.Temporary.Space)?"E · observar y dejar en uso":"E · compartir la tarea";
  public string TesituraObjective {get{string room=State.Temporary.Space;if(room==WorldGraph.CosturaAttic)return "Sigue el remiendo entre el puño del oeste y el soporte del este. Puedes volver a Galería.";if(room==WorldGraph.CosturaKiln)return Combat.Completed?"La muestra reparada espera en el apoyo. Puedes conservarla y regresar al Banco de moldes.":"El Portero protege el frente. Los apoyos y el Carro ofrecen dos aproximaciones laterales; puedes retirarte al oeste.";if(room==WorldGraph.CosturaLookout)return TesituraRevealed?"La guía dejó las huellas descubiertas. Acércate al apoyo inferior; vuelve a Pantallas cuando quieras.":"El Carro cubre las marcas del apoyo inferior. Muévelo y recupera el latido para observar; no hay amenaza.";if(room==WorldGraph.CosturaNote)return "Registra quién continúa hoy. La línea del origen puede seguir vacía; vuelve al Patio de acuerdos.";return CosturaObjective;}}
 }
}
