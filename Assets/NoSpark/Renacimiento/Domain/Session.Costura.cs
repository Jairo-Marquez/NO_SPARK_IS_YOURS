using System;
namespace NoSpark.Renacimiento {
 public sealed partial class SaveData {
  public bool CosturaContent=>Content==WorldGraph.CosturaContent||TesituraContent;
  public int CosturaPriority=>WorldGraph.Has(Restorations,WorldGraph.CosturaMesa)?1:WorldGraph.Has(Restorations,WorldGraph.CosturaTendal)?2:0;
  bool ValidCostura(){
   if(Schema!=2||Restorations==null||UnlockedRoutes==null||DiscoveredSpaces==null||ClearedSpaces==null||Temporary==null||Equipment==null)return false;
   var core=Copy();core.Content=WorldGraph.EvolutionContent;
   core.Restorations=Array.FindAll(Restorations,x=>!WorldGraph.CosturaFact(x));core.UnlockedRoutes=Array.FindAll(UnlockedRoutes,x=>!WorldGraph.CosturaFact(x));
   core.DiscoveredSpaces=Array.FindAll(DiscoveredSpaces,x=>!WorldGraph.CosturaSpace(x));core.ClearedSpaces=Array.FindAll(ClearedSpaces,x=>!WorldGraph.CosturaSpace(x));
   if(WorldGraph.CosturaSpace(core.Temporary.Space))core.Temporary.Space=StableIds.Bank;if(WorldGraph.CosturaSpace(core.Checkpoint))core.Checkpoint=StableIds.Bank;
   if(!core.Valid()||!WorldGraph.SetValid(Restorations,x=>WorldGraph.CosturaFact(x)||WorldGraph.Has(core.Restorations,x))||!WorldGraph.SetValid(UnlockedRoutes,x=>WorldGraph.CosturaFact(x)||WorldGraph.Has(core.UnlockedRoutes,x)))return false;
   if(!WorldGraph.SetValid(DiscoveredSpaces,x=>Array.Exists(WorldGraph.CosturaSpaces,s=>s.Id==x))||!WorldGraph.SetValid(ClearedSpaces,x=>Array.Exists(WorldGraph.CosturaSpaces,s=>s.Id==x&&s.Encounter)))return false;
   if(!Array.Exists(WorldGraph.CosturaSpaces,s=>s.Id==Temporary.Space)||!Array.Exists(WorldGraph.CosturaSpaces,s=>s.Id==Checkpoint))return false;
   foreach(var f in new[]{WorldGraph.CosturaClue,WorldGraph.CosturaDistribution,WorldGraph.CosturaAccord,WorldGraph.CosturaRelay,WorldGraph.CosturaMesa,WorldGraph.CosturaTendal})if(WorldGraph.Has(Restorations,f)!=WorldGraph.Has(UnlockedRoutes,f))return false;
   bool clue=WorldGraph.Has(Restorations,WorldGraph.CosturaClue),reparto=WorldGraph.Has(Restorations,WorldGraph.CosturaDistribution),accord=WorldGraph.Has(Restorations,WorldGraph.CosturaAccord),relay=WorldGraph.Has(Restorations,WorldGraph.CosturaRelay);
   if(WorldGraph.Has(Restorations,WorldGraph.CosturaMesa)&&WorldGraph.Has(Restorations,WorldGraph.CosturaTendal)||reparto!=(CosturaPriority!=0)||reparto&&!clue)return false;
   bool screens=WorldGraph.Has(ClearedSpaces,WorldGraph.CosturaScreens),guardian=WorldGraph.Has(ClearedSpaces,WorldGraph.CosturaGuardian);
   if(clue&&!WorldGraph.Has(DiscoveredSpaces,WorldGraph.CosturaGallery)||reparto&&!WorldGraph.Has(DiscoveredSpaces,WorldGraph.CosturaDestinations))return false;
   if(accord&&(!screens||!WorldGraph.Has(DiscoveredSpaces,WorldGraph.CosturaAgreement)||!WorldGraph.Has(Restorations,WorldGraph.EchoSira)))return false;
   if(relay&&(!guardian||!WorldGraph.Has(DiscoveredSpaces,WorldGraph.CosturaContinuation)))return false;
   foreach(var definition in WorldGraph.CosturaSpaces){string id=definition.Id;if(!WorldGraph.CosturaSpace(id))continue;
    bool visited=WorldGraph.Has(DiscoveredSpaces,id);
    if((Temporary.Space==id||Checkpoint==id||WorldGraph.Has(ClearedSpaces,id))&&!visited)return false;
    if(!visited)continue;
    if(!WorldGraph.Has(UnlockedRoutes,WorldGraph.FoundryShortcut)||!WorldGraph.Has(DiscoveredSpaces,WorldGraph.CosturaEntrance))return false;
    if(id==WorldGraph.CosturaEntrance)continue;
    if(!WorldGraph.Has(DiscoveredSpaces,WorldGraph.CosturaGallery))return false;
    if(id==WorldGraph.CosturaGallery)continue;
    if(!clue||!WorldGraph.Has(DiscoveredSpaces,WorldGraph.CosturaWorkshop))return false;
    if(id==WorldGraph.CosturaWorkshop)continue;
    if(!WorldGraph.Has(DiscoveredSpaces,WorldGraph.CosturaDestinations))return false;
    if(id==WorldGraph.CosturaDestinations)continue;
    if(!reparto||!WorldGraph.Has(DiscoveredSpaces,WorldGraph.CosturaScreens))return false;
    if(id==WorldGraph.CosturaScreens)continue;
    if(!screens||!WorldGraph.Has(DiscoveredSpaces,WorldGraph.CosturaAgreement))return false;
    if(id==WorldGraph.CosturaAgreement)continue;
    if(!accord||!WorldGraph.Has(Restorations,WorldGraph.EchoSent)||!WorldGraph.Has(DiscoveredSpaces,WorldGraph.CosturaGuardian))return false;
    if(id==WorldGraph.CosturaContinuation&&!guardian)return false;
   }
   return true;
  }
 }
 public sealed partial class GameSession {
  public bool Costura {get;}
  public static readonly V CosturaDesk=new V(-6,-2),CosturaCluePosition=new V(-7,2),CosturaLever=new V(-1,-2.7f);
  public int CosturaPreparedPriority {get;private set;}=1;
  public static readonly V CosturaTesaPiece=new V(-3,-1);
  public static readonly V CosturaClothPosition=new V(-7,-4.8f);
  public bool CosturaHasDesk=>State.Temporary.Space==WorldGraph.CosturaDestinations||State.Temporary.Space==WorldGraph.CosturaAgreement||State.Temporary.Space==WorldGraph.CosturaContinuation;
  public bool CosturaNearCart=>Costura&&Combat.CosturaRoom&&Combat.HasCart&&V.Distance(Combat.Player.Position,Combat.CartPosition)<1.5f&&V.Distance(Combat.Player.Position,Combat.CartPosition)<V.Distance(Combat.Player.Position,CosturaLever);
  public bool CosturaInteractionAvailable=>Costura&&(CosturaCoreInteractionAvailable||Safe&&WorldGraph.Has(State.Restorations,WorldGraph.CosturaRelay)&&V.Distance(Combat.Player.Position,CosturaTesaPiece)<1.1f||WorldGraph.CosturaSpace(State.Temporary.Space)&&(CosturaNearCart||CosturaHasDesk&&V.Distance(Combat.Player.Position,CosturaDesk)<1.1f||State.Temporary.Space==WorldGraph.CosturaDestinations&&(V.Distance(Combat.Player.Position,CosturaCluePosition)<1.1f||V.Distance(Combat.Player.Position,CosturaClothPosition)<1.1f)||Combat.CosturaHasScreen&&V.Distance(Combat.Player.Position,CosturaLever)<1.1f));
  public bool PrepareCosturaPriority(int priority){
   if(!Costura||State.Temporary.Space!=WorldGraph.CosturaDestinations||priority<1||priority>2||!WorldGraph.Has(State.Restorations,WorldGraph.CosturaClue)||Combat.Reparto.Busy||Combat.Heart.Location!=HeartLocation.Frame||V.Distance(Combat.Player.Position,priority==1?CosturaCluePosition:CosturaClothPosition)>=1.1f)return false;
   CosturaPreparedPriority=priority;Emit("costura.message",priority==1?"Mesa preparada · moldes para apoyar el remiendo.":"Tendal preparado · telas para preparar los sobres.");return true;
  }
  bool costuraCycle;
  void ResetCostura(){costuraMarks=0;costuraCycle=false;CosturaPreparedPriority=State.CosturaPriority==0?1:State.CosturaPriority;Combat.ConfigureCostura(State.CosturaPriority);}
  void ObserveCostura(string kind,string detail){if(!Costura)return;if(kind=="order.accepted"&&detail=="Reparto")costuraCycle=true;if(kind=="recover.accepted"||kind=="transfer.accepted"||kind=="costura.stapled")costuraCycle=false;}
  bool ConfirmCostura(string fact,int priority=0){
   if(WorldGraph.Has(State.Restorations,fact)&&(priority==0||State.CosturaPriority==priority))return true;
   if(priority!=0&&State.Temporary.Space==WorldGraph.CosturaDestinations&&CartWork.Overlaps(new Box(new V(-7,priority==1?-3.6f:3.6f),new V(3,.35f)),Combat.Player.Position,Combat.Player.Radius+.04f)){Emit("costura.message","El cierre está ocupado. Sal del nicho para cambiar el reparto.");return false;}
   var d=State.Copy();ConfirmRoom(d);
   if(priority!=0){d.Restorations=Array.FindAll(d.Restorations,x=>x!=WorldGraph.CosturaMesa&&x!=WorldGraph.CosturaTendal);d.UnlockedRoutes=Array.FindAll(d.UnlockedRoutes,x=>x!=WorldGraph.CosturaMesa&&x!=WorldGraph.CosturaTendal);string p=priority==1?WorldGraph.CosturaMesa:WorldGraph.CosturaTendal;d.Restorations=WorldGraph.Add(d.Restorations,p);d.UnlockedRoutes=WorldGraph.Add(d.UnlockedRoutes,p);}
   d.Restorations=WorldGraph.Add(d.Restorations,fact);d.UnlockedRoutes=WorldGraph.Add(d.UnlockedRoutes,fact);
   if(!d.Valid()||!Commit(d))return false;Combat.ConfigureCostura(State.CosturaPriority);Emit("costura.confirmed",fact);return true;
  }
  void StepCostura(bool wasWorking){
   if(!Costura||!WorldGraph.CosturaSpace(State.Temporary.Space)||!costuraCycle||!wasWorking||Combat.Reparto.Busy)return;costuraCycle=false;
   if(!ReferenceEquals(Combat.Heart.Host,Combat.Reparto)||!Combat.Completed)return;
   bool first=State.Temporary.Space==WorldGraph.CosturaDestinations,finish=State.Temporary.Space==WorldGraph.CosturaContinuation;
   if(!first&&!finish)return;
   if(first&&!WorldGraph.Has(State.Restorations,WorldGraph.CosturaClue))return;
   if(ConfirmCostura(first?WorldGraph.CosturaDistribution:WorldGraph.CosturaRelay,CosturaPreparedPriority)){Combat.Request(CommandKind.Recover);CosturaPreparedPriority=State.CosturaPriority==0?1:State.CosturaPriority;Emit("costura.message",State.CosturaPriority==1?"Moldes en la Mesa. Nicho norte abierto. El Tendal continúa a mano.":"Telas en el Tendal. Nicho sur abierto. La Mesa continúa a mano.");}
   else Emit("costura.message","No se confirmó. R para recuperar; conserva el reparto anterior.");
  }
  bool TryCosturaInteraction(out bool result){
   result=false;if(TryCosturaCoreInteraction(out result))return true;if(!CosturaInteractionAvailable)return false;string room=State.Temporary.Space;V p=Combat.Player.Position;
   if(Safe){result=true;Emit("costura.message",(State.FinalRestored?"Después del relevo de la ciudad, ":"Mientras la aventura continúa, ")+"Tesa acerca la pieza por decisión propia: «Deja este remiendo. Quiero usarla así». La mano vuelve a detenerse. "+(State.CosturaPriority==1?"Nara dejó preparada la reparación en la Mesa.":"Jun dejó secar el soporte en el Tendal.")+" El cuenco y los cuidados permanecen.");return true;}
   if(CosturaNearCart){
    if(Combat.Heart.Location==HeartLocation.Frame)result=Combat.Request(CommandKind.Transfer,"Carro");
    else if(ReferenceEquals(Combat.Heart.Host,Combat.Cart)&&!Combat.Cart.Busy)result=Combat.Request(CommandKind.Order);
    return true;
   }
   if(Combat.CosturaHasScreen&&V.Distance(p,CosturaLever)<1.1f){result=Combat.TryRotateCostura();return true;}
   if(!Combat.Completed){Emit("costura.message","El receptor espera hasta despejar la sala. R sigue disponible.");return true;}
   if(V.Distance(p,CosturaCluePosition)<1.1f){
    if(room==WorldGraph.CosturaDestinations){result=ConfirmCostura(WorldGraph.CosturaClue);if(result)PrepareCosturaPriority(1);Emit("costura.message","Nara: «Conservamos el remiendo. ¿Moldes para la Mesa o telas para el Tendal?»");}
    else {result=true;Emit("costura.message",State.CosturaPriority==1?"Nicho de moldes: la pieza conserva su remiendo. Tesa ha pedido conservarlo, no sustituirlo.":"Nicho de telas: los sobres se preparan sin borrar el destino anterior. Tesa conserva aire, calor, apoyo y agua.");}return true;
   }
   if(room==WorldGraph.CosturaDestinations&&V.Distance(p,CosturaClothPosition)<1.1f){
    if(!WorldGraph.Has(State.Restorations,WorldGraph.CosturaClue)){Emit("costura.message","Primero, la pieza remendada al norte.");return true;}
    result=PrepareCosturaPriority(2);if(!result)Emit("costura.message","R para recuperar antes de cambiar de destino.");return true;
   }
   if(room==WorldGraph.CosturaAgreement){
    if(!WorldGraph.Has(State.Restorations,WorldGraph.EchoSira)){Emit("costura.message","Nara: «Podemos preparar el trabajo. Falta cotejarlo con Sira en el Archivo; la aventura principal sigue allí».");return true;}
    result=ConfirmCostura(WorldGraph.CosturaAccord);Emit("costura.message","Nara: «Queda registrado. Dos entregas al este; después, el ciclo de servicio».");return true;
   }
   if(room==WorldGraph.CosturaDestinations&&!WorldGraph.Has(State.Restorations,WorldGraph.CosturaClue)){Emit("costura.message","Nara: «Mira la pieza marcada al norte».");return true;}
   if(room!=WorldGraph.CosturaDestinations&&room!=WorldGraph.CosturaContinuation)return true;
   if(Combat.Heart.Location==HeartLocation.Frame){result=Combat.Request(CommandKind.Transfer,"Reparto");Emit("costura.message","Latido en camino. Espera a que el receptor lo reciba.");}
   else if(ReferenceEquals(Combat.Heart.Host,Combat.Reparto))result=Combat.Request(CommandKind.Order);
   return true;
  }
  public string CosturaPrompt {
   get {
    if(!Costura||!WorldGraph.CosturaSpace(State.Temporary.Space))return "";
    V p=Combat.Player.Position;string room=State.Temporary.Space;
    string core=CosturaCorePrompt;if(core!="")return core;
    if(CosturaNearCart)return Combat.Cart.Phase==WorkPhase.Blocked?"Carro bloqueado · sal del raíl":Combat.Cart.Busy?"Carro en marcha · R recupera":Combat.Heart.Location==HeartLocation.ToReceiver?"El latido está llegando…":ReferenceEquals(Combat.Heart.Host,Combat.Cart)?"E · mover cobertura / R · recuperar":Combat.Heart.Location==HeartLocation.Frame?"E · prestar al Carro":"R · recuperar el latido";
    if(room==WorldGraph.CosturaDestinations&&V.Distance(p,CosturaCluePosition)<1.1f)return WorldGraph.Has(State.Restorations,WorldGraph.CosturaClue)?"E · elegir Mesa":"E · mirar el remiendo";
    if(room==WorldGraph.CosturaDestinations&&V.Distance(p,CosturaClothPosition)<1.1f)return "E · elegir Tendal";
    if(Combat.CosturaHasScreen&&V.Distance(p,CosturaLever)<1.1f)return "E · girar pantalla";
    if(CosturaHasDesk&&V.Distance(p,CosturaDesk)<1.1f){
     if(room==WorldGraph.CosturaAgreement)return "E · confirmar turno con Nara";
     if(!Combat.Completed)return "Receptor en espera · despeja las amenazas";
     if(Combat.Reparto.Busy)return "Ciclo en marcha · R para cancelar";
     if(Combat.Heart.Location==HeartLocation.ToReceiver)return "El latido está llegando…";
     return Combat.Heart.Location==HeartLocation.Frame?"E · prestar al reparto "+(CosturaPreparedPriority==1?"Mesa":"Tendal"):ReferenceEquals(Combat.Heart.Host,Combat.Reparto)?"E · trabajar / R · recuperar":"R · recuperar el latido";
    }
    return "";
   }
  }
  public string CosturaObjective {
   get {
    string room=State.Temporary.Space;var c=Combat;
    if(!WorldGraph.CosturaSpace(room)){
     if(room==WorldGraph.FoundryStore&&State.HeatRestored&&State.ArchiveRestored&&!WorldGraph.Has(State.DiscoveredSpaces,WorldGraph.CosturaEntrance))return "Al sur quedan los retales de La Costura: Nara y Jun comparten un material. Es un desvío opcional; el desenlace sigue abierto por el Archivo. "+EvolutionObjective;
     if(room==WorldGraph.EchoWorkshop&&WorldGraph.Has(State.Restorations,WorldGraph.CosturaDistribution)&&!WorldGraph.Has(State.Restorations,WorldGraph.CosturaAccord))return "Sira conserva la confirmación. El paso norte vuelve a Nara en La Costura; puedes acordar su turno o continuar por el Archivo.";
     return EvolutionObjective;
    }
    string core=CosturaCoreObjective;if(core!="")return core;
    if(room==WorldGraph.CosturaDestinations){
     if(!WorldGraph.Has(State.Restorations,WorldGraph.CosturaClue))return "Mira la pieza remendada.";
     if(c.Reparto.Busy)return "El material viaja al destino elegido. R cancela.";
     if(c.Heart.Location==HeartLocation.ToReceiver)return "El latido viaja al receptor.";
     if(ReferenceEquals(c.Heart.Host,c.Reparto))return "El receptor está listo. E para trabajar.";
     if(WorldGraph.Has(State.Restorations,WorldGraph.CosturaDistribution))return "Reparto activo: "+(State.CosturaPriority==1?"Mesa":"Tendal")+". Sigue al este o elige otra muestra para cambiarlo.";
     return (CosturaPreparedPriority==1?"Mesa preparada: moldes.":"Tendal preparado: telas.")+" Lleva el latido al receptor. E en la otra muestra cambia el destino.";
    }
    if(room==WorldGraph.CosturaScreens){
     if(c.Completed)return "Paso despejado. Nara espera al este.";
     if(!c.CosturaEncounterAwake){if(c.Cart.Busy)return "La chapa se desplaza al otro tope. R recupera el latido.";if(CosturaNearCart)return CosturaPrompt;if(V.Distance(c.Player.Position,CosturaLever)<2||c.CosturaCartTrips>0&&c.CosturaScreenTurns==0)return "Gira la pantalla con la palanca o tu aguja en el tirador.";return c.CosturaScreenTurns>0?"La pantalla cambia el abrigo. Avanza hacia la lanzadera cuando estés listo.":"Prueba el Carro: su chapa es una cobertura móvil.";}
     if(c.StapledReceiver!="")return "La pinza bloquea órdenes. Golpéala con tu aguja; R recupera.";
     return c.CosturaStaplerAwake?"La pinza busca una máquina. Puedes interrumpir su avance.":"Usa la pantalla como abrigo y alcanza la lanzadera.";
    }
    if(room==WorldGraph.CosturaAgreement){
     if(WorldGraph.Has(State.Restorations,WorldGraph.CosturaAccord))return WorldGraph.Has(State.Restorations,WorldGraph.EchoSent)?"Turno preparado. Guardián al este; Archivo al sur.":"Turno registrado. Envía la confirmación del Archivo para continuar al este.";
     if(!WorldGraph.Has(State.Restorations,WorldGraph.EchoSira))return "Falta el cotejo de Sira en el Archivo.";
     if(!WorldGraph.Has(State.Restorations,WorldGraph.EchoSent))return "Acuerdo posible aquí. El envío del Archivo abre el paso al guardián.";
     return "Entrega el turno preparado a Nara.";
    }
    if(room==WorldGraph.CosturaGuardian&&c.Completed)return "Entregas fijadas. El taller al este recibe el trabajo.";
    if(!c.Completed)return "Dos entregas. Alinea la pantalla y golpea la leva abierta.";
    return WorldGraph.Has(State.Restorations,WorldGraph.CosturaRelay)?"Relevo en servicio. Vuelve al Patio con Tesa.":"Entregas completas. Pon el relevo en servicio con el receptor.";
   }
  }
 }
}
