using System;
namespace NoSpark.Renacimiento {
 public interface ICosturaPhysics {void SetCosturaScreen(V center,V size,bool active);void SetCosturaNiches(int priority,bool active);}
 public sealed class RepartoWork:IHeartReceiver {
  public string Id=>"Reparto";public bool Available=>true;public bool Busy=>Remaining>0;public float Remaining {get;private set;}
  public bool Begin(){if(Busy)return false;Remaining=2;return true;}public void Cancel(){Remaining=0;}public void Step(float dt){Remaining=N.Max(0,Remaining-dt);}
 }
 public sealed partial class CombatWorld {
  public RepartoWork Reparto {get;}=new RepartoWork();
  public bool CosturaRoom {get;private set;}public int ScreenOrientation {get;private set;}
  public bool CosturaHasScreen=>CosturaRoom&&(Room.Id==WorldGraph.CosturaWorkshop||Room.Id==WorldGraph.CosturaScreens||Room.Id==WorldGraph.CosturaGuardian);
  public int CosturaScreenTurns {get;private set;}
  public bool CosturaEncounterAwake {get;private set;}
  public int CosturaCartTrips {get;private set;}
  public bool HasCart=>!Expedition&&(!CosturaRoom||Room.Id==WorldGraph.CosturaScreens||Room.Id==WorldGraph.CosturaGuardian||Room.Id==WorldGraph.CosturaKiln||Room.Id==WorldGraph.CosturaLookout);public bool HasBellows=>!Expedition&&!CosturaRoom;
  public bool CosturaStaplerAwake=>Room.Id!=WorldGraph.CosturaScreens||!Enemies.Exists(e=>e.Alive&&e.Role==EnemyRole.Shuttle)||Enemies.Exists(e=>e.Role==EnemyRole.Stapler&&e.Health<48);
  public bool CosturaHasReparto=>CosturaRoom&&(Room.Id==WorldGraph.CosturaDestinations||Room.Id==WorldGraph.CosturaContinuation);
  static readonly string[] standardReceivers={"Fuelle","Carro"},cartReceivers={"Carro"},deskReceivers={"Reparto"},combinedReceivers={"Carro","Reparto"},noReceivers={};
  public System.Collections.Generic.IEnumerable<string> ReceiverIds=>Expedition?noReceivers:!CosturaRoom?standardReceivers:HasCart?(CosturaHasReparto?combinedReceivers:cartReceivers):CosturaHasReparto?deskReceivers:noReceivers;
  public V ScreenCenter=>new V(2,0);public V ScreenSize=>ScreenOrientation==0?new V(.4f,4):new V(4,.4f);
  public V CosturaScreenPreviewSize=>ScreenOrientation==0?new V(4,.4f):new V(.4f,4);
  public Box CosturaScreenSweep=>new Box(ScreenCenter,new V(4.4f,4.4f));
  public bool CosturaGuardianReaches(Combatant e,V point,float radius=0){if(e==null||e.Role!=EnemyRole.LoadDistributor)return false;V d=point-e.Position;float along=V.Dot(d,e.Aim),across=V.Dot(d,V.Perpendicular(e.Aim));return along>=-radius&&along<=18+radius&&N.Abs(across)<=.5f+radius&&physics.Visible(e.Position,point);}
  // One read-only query drives the preview and the actual motion guard.
  public Combatant CosturaScreenBlocker {get{
   if(CartWork.Overlaps(CosturaScreenSweep,Player.Position,Player.Radius))return Player;
   return Enemies.Find(e=>e.Alive&&CartWork.Overlaps(CosturaScreenSweep,e.Position,e.Radius));
  }}
  public static readonly V[] CosturaTensors={new V(0,-2.6f),new V(4,2.6f)};
  public string StapledReceiver {get;private set;}="";long tensorExecution=-1,costuraNeedleExecution;string stapleTarget="Fuelle";
  public void ConfigureCostura(int priority){
   if(!CosturaRoom)return;var p=physics as ICosturaPhysics;p?.SetCosturaScreen(ScreenCenter,ScreenSize,CosturaHasScreen);p?.SetCosturaNiches(priority,Room.Id==WorldGraph.CosturaDestinations);
  }
  void ComposeCostura(string space){
   CosturaRoom=true;ScreenOrientation=0;CosturaScreenTurns=0;CosturaEncounterAwake=space!=WorldGraph.CosturaScreens;
   if(space==WorldGraph.CosturaScreens){Enemies.Add(new Combatant("costura.grapador",new V(5,2.8f),role:EnemyRole.Stapler){Health=48,Recovery=2});Enemies.Add(new Combatant("costura.lanzadera",new V(8,-1),true,role:EnemyRole.Shuttle));}
   if(space==WorldGraph.CosturaGuardian){Enemies.Add(new Combatant("costura.repartidor",new V(7,0),role:EnemyRole.LoadDistributor){Health=2,Radius=.8f,Recovery=2});Enemies.Add(new Combatant("costura.auxiliar",new V(7,-3),role:EnemyRole.Stapler){Health=0,Recovery=2});}
  }
  public bool TryRotateCostura(){
   if(!CosturaHasScreen||Defeated)return false;
   var blocker=CosturaScreenBlocker;
   if(blocker!=null){Emit("costura.blocked");Emit("costura.message",blocker.IsPlayer?"Estás en el barrido. Sal del marco rayado.":"Una amenaza ocupa el barrido de la pantalla.");return false;}
   ScreenOrientation=1-ScreenOrientation;CosturaScreenTurns++;(physics as ICosturaPhysics)?.SetCosturaScreen(ScreenCenter,ScreenSize,true);Emit("costura.screen",ScreenOrientation==0?"A · pantalla vertical. Detiene disparos laterales.":"B · pantalla horizontal. Detiene disparos verticales.");return true;
  }
  void HitCosturaTensor(long id){if(tensorExecution==id)return;tensorExecution=id;TryRotateCostura();}
  void CloseCostura(){Reparto.Cancel();StapledReceiver="";(physics as ICosturaPhysics)?.SetCosturaScreen(V.zero,V.zero,false);(physics as ICosturaPhysics)?.SetCosturaNiches(0,false);}
  bool CosturaOrderBlocked(){return CosturaRoom&&StapledReceiver!=""&&Heart.Host!=null&&Heart.Host.Id==StapledReceiver;}
  void RefreshCosturaStaple(){if(StapledReceiver!=""&&!Enemies.Exists(e=>e.Alive&&e.Role==EnemyRole.Stapler&&e.AttackState==2)){StapledReceiver="";Emit("costura.message","Pinza liberada. Las órdenes vuelven a estar disponibles; el progreso cancelado no se concede.");}}
  bool CosturaEnemyStep(Combatant e,float dt){
   if(CosturaRoom&&Room.Id==WorldGraph.CosturaScreens&&!CosturaEncounterAwake){
    if(Player.Position.x>4.4f||Enemies.Exists(a=>a.Health<48)){CosturaEncounterAwake=true;Emit("costura.encounter","La lanzadera despierta. La pantalla y el Carro detienen sus disparos.");}
    else return true;
   }
   if(CosturaRoom&&e.Role==EnemyRole.Stapler&&!CosturaStaplerAwake)return true;
   if(e.Role==EnemyRole.Stapler){
    if(e.AttackState==2){if(StapledReceiver==""){e.AttackState=0;e.Recovery=2;}return true;}
    if(e.AttackState==1){e.AttackRemaining=N.Max(0,e.AttackRemaining-dt);if(e.AttackRemaining>0)return true;e.AttackState=4;}
    if(e.AttackState==4){
     var receiver=Receiver(stapleTarget);if(receiver==null){e.AttackState=0;e.Recovery=2;return true;}
     e.AttackPoint=ReceiverPosition(receiver);var delta=e.AttackPoint-e.Position;
     bool contact=stapleTarget=="Carro"?CartWork.Overlaps(new Box(e.AttackPoint,CartSize),e.Position,e.Radius+.1f):delta.magnitude<=.6f;
     if(!contact){FoundryMove(e,e.AttackPoint,dt,1.8f);return true;}
     if(StapledReceiver!=""){e.AttackState=0;e.Recovery=2;return true;}
     StapledReceiver=stapleTarget;if(Heart.Host?.Id==StapledReceiver)Heart.Host.Cancel();e.AttackState=2;Emit("costura.stapled",StapledReceiver);Emit("costura.message","Pinza cerrada: aguja para liberar. R recupera el latido.");return true;
    }
    e.Recovery=N.Max(0,e.Recovery-dt);V target=Heart.Host!=null?ReceiverPosition(Heart.Host):CartPosition;
    if(e.Recovery<=0&&StapledReceiver==""&&physics.ReceiverVisible(e.Position,target,Heart.Host==null||Heart.Host.Id=="Carro")){stapleTarget=Heart.Host?.Id??"Carro";e.AttackState=1;e.AttackPoint=target;e.Aim=(target-e.Position).normalized;e.AttackRemaining=1.2f;Emit("enemy.warning",e.Id);}return true;
   }
   if(e.Role!=EnemyRole.LoadDistributor)return false;
   if(e.AttackState==3){e.Recovery=N.Max(0,e.Recovery-dt);if(e.Recovery<=0){e.AttackState=0;e.Recovery=1;}return true;}
   if(e.AttackState==1){
    e.AttackRemaining=N.Max(0,e.AttackRemaining-dt);if(e.AttackRemaining>0)return true;
    if(CosturaGuardianReaches(e,Player.Position,Player.Radius))DamagePlayer(10);
    e.AttackState=3;e.Recovery=4;return true;
   }
   e.Recovery=N.Max(0,e.Recovery-dt);if(e.Recovery<=0){e.AttackState=1;e.Aim=e.PatternStep==0?new V(-1,0):new V(0,-1);e.AttackRemaining=1.6f;Emit("enemy.warning",e.Id);}return true;
  }
  bool CosturaDamageAllowed(Combatant e,V source,long id){
   if(e.Role!=EnemyRole.LoadDistributor)return true;
   if(e.AttackState!=3){Emit("costura.guarded");Emit("costura.message","Blindaje cerrado. Espera a que abra la leva.");return false;}
   if(ScreenOrientation!=e.PatternStep){Emit("costura.guarded");Emit("costura.message","Alinea la pantalla con la marca "+(e.PatternStep==0?"A":"B")+" de la leva.");return false;}
   if(V.Distance(source,e.Position)>4.7f||id!=0&&e.LastDamageExecution==id)return false;
   e.LastDamageExecution=id;return true;
  }
  void CosturaDeliveryHit(Combatant e){
   if(e.Role!=EnemyRole.LoadDistributor)return;e.PatternStep++;foreach(var shot in Projectiles)shot.Stop();
   if(e.Alive){e.Position=new V(2,5);e.AttackState=0;e.Recovery=2;var aux=Enemies.Find(a=>a.Id=="costura.auxiliar");if(aux!=null){aux.Health=48;aux.AttackState=0;aux.Recovery=2;}Emit("costura.message","Primera entrega fijada. Ahora la marca B.");}
   else {foreach(var a in Enemies)if(a.Role==EnemyRole.Stapler)a.Health=0;StapledReceiver="";Emit("costura.message","Dos entregas listas. Falta poner el relevo en servicio.");}
  }
 }
}
