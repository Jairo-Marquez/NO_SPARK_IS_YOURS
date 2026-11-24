using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity {
 public sealed partial class R04Presentation {
  readonly List<SpriteRenderer> claridadWheels=new List<SpriteRenderer>(),claridadArmor=new List<SpriteRenderer>(),claridadRails=new List<SpriteRenderer>(),claridadScreen=new List<SpriteRenderer>(),claridadSeam=new List<SpriteRenderer>();
  SpriteRenderer claridadSocket,claridadStation,claridadHub,claridadGuardianMark;
  float claridadTurn,claridadImpact,claridadArrival;
  SpriteRenderer ClaridadPart(string name,V p,V size,int layer=12){return Image("CLARIDAD · "+name,null,p,size,layer);}
  void BuildClaridad(){
   claridadWheels.Clear();claridadArmor.Clear();claridadRails.Clear();claridadScreen.Clear();claridadSeam.Clear();claridadSocket=claridadStation=claridadHub=claridadGuardianMark=null;claridadTurn=claridadImpact=claridadArrival=0;
   var c=host.Session.Combat;if(!c.CosturaHasScreen)return;
   for(int i=0;i<4;i++)claridadWheels.Add(ClaridadPart("rueda del Carro",V.zero,new V(i%2==0?.22f:.055f,i%2==0?.055f:.22f),13));
   for(int i=0;i<3;i++)claridadArmor.Add(ClaridadPart("chapa de cobertura",V.zero,new V(.48f,.08f),12));
   claridadSocket=ClaridadPart("alojamiento abierto del latido",V.zero,new V(.22f,.22f),13);
   claridadStation=ClaridadPart("tope de destino del raíl",V.zero,new V(.75f,.12f),6);
   for(int i=0;i<2;i++)claridadRails.Add(ClaridadPart("guía física del raíl",(c.RailA+c.RailB)*.5f+new V(i==0?-.22f:.22f,0),new V(.035f,V.Distance(c.RailA,c.RailB)+.7f),5));
   for(int i=0;i<5;i++)claridadScreen.Add(ClaridadPart("lamas solidarias de pantalla",V.zero,new V(.3f,.06f),11));
   claridadHub=ClaridadPart("eje de giro",c.ScreenCenter,new V(.22f,.22f),12);
   if(c.Room.Id==WorldGraph.CosturaScreens)for(int i=0;i<28;i++)claridadSeam.Add(ClaridadPart("costura que inicia el encuentro",new V(4.4f,-5.9f+i*.44f),new V(.12f,.12f),5));
   if(c.Room.Id==WorldGraph.CosturaGuardian)claridadGuardianMark=ClaridadPart("encaje de leva A o B",V.zero,new V(.15f,.55f),14);
  }
  void ClaridadFact(Fact f){
   var c=host.Session.Combat;if(!c.CosturaHasScreen)return;
   if(f.Kind=="costura.screen")claridadTurn=.55f;
   if(f.Kind=="costura.cart.arrived")claridadArrival=.8f;
   if(f.Kind=="projectile.cover"){
    var shot=c.Projectiles.Find(x=>x.Execution==f.Execution);
    if(shot!=null&&V.Distance(shot.Position,c.CartPosition)<1.2f)claridadImpact=.3f;
   }
  }
  void TickClaridad(){
   var c=host.Session.Combat;if(!c.CosturaHasScreen||!claridadHub)return;
   // Durations affect presentation only. Geometry always follows authoritative bodies.
   float dt=host.Session.Paused?0:Time.unscaledDeltaTime;claridadTurn=Mathf.Max(0,claridadTurn-dt);claridadImpact=Mathf.Max(0,claridadImpact-dt);claridadArrival=Mathf.Max(0,claridadArrival-dt);
   bool borrowed=ReferenceEquals(c.Heart.Host,c.Cart);
   for(int i=0;i<claridadWheels.Count;i++){
    var r=claridadWheels[i];r.transform.position=UnityPhysics.ToUnity(c.CartPosition+new V(i<2?-.23f:.23f,-.66f));r.transform.rotation=Quaternion.Euler(0,0,ReviewProfiles.ReducedMotion?0:c.Cart.Position*900);r.color=c.Cart.Phase==WorkPhase.Blocked?new Color(1,.4f,.25f):Copper;
   }
   for(int i=0;i<claridadArmor.Count;i++){var r=claridadArmor[i];r.transform.position=UnityPhysics.ToUnity(c.CartPosition+new V(0,-.2f+i*.28f));r.color=claridadImpact>0?Color.white:new Color(.83f,.74f,.51f);}
   claridadSocket.transform.position=UnityPhysics.ToUnity(c.CartPosition+new V(0,.42f));claridadSocket.transform.rotation=Quaternion.Euler(0,0,45);claridadSocket.color=borrowed?Cyan:new Color(.18f,.25f,.24f);
   claridadStation.transform.position=UnityPhysics.ToUnity(claridadArrival>0?c.CartPosition:c.Cart.Destination>0?c.RailB:c.RailA);claridadStation.color=claridadArrival>0?Cyan:borrowed?Warm:new Color(.7f,.64f,.46f,.65f);
   foreach(var r in claridadRails)r.color=c.Cart.Phase==WorkPhase.Blocked?new Color(1,.4f,.25f,.8f):new Color(.65f,.58f,.43f,.6f);
   V axis=c.ScreenOrientation==0?new V(0,1):V.right,across=V.Perpendicular(axis);
   for(int i=0;i<claridadScreen.Count;i++){var r=claridadScreen[i];r.transform.position=UnityPhysics.ToUnity(c.ScreenCenter+axis*((i-2)*.72f));r.transform.rotation=Quaternion.Euler(0,0,c.ScreenOrientation==0?0:90);r.color=claridadTurn>0?Warm:new Color(.43f,.39f,.28f);}
   claridadHub.transform.rotation=Quaternion.Euler(0,0,c.ScreenOrientation==0?0:90);claridadHub.color=claridadTurn>0?Warm:Copper;
   for(int i=0;i<brujulaTransmission.Count;i++){
    var r=brujulaTransmission[i];r.enabled=claridadTurn>0||CosturaLearning.Preview(host.Session);r.color=claridadTurn>0?Warm:new Color(.68f,.59f,.41f,.35f);
    if(claridadTurn>0&&!ReviewProfiles.ReducedMotion){float t=Mathf.Clamp01(1-claridadTurn/.55f);r.enabled=Mathf.Abs((i%10+.5f)/10-t)<.22f;}
   }
   foreach(var r in claridadSeam){r.enabled=!c.CosturaEncounterAwake&&c.CosturaScreenTurns>0;r.color=new Color(.78f,.63f,.36f,.6f);}
   if(claridadGuardianMark){var g=c.Enemies.Find(e=>e.Role==EnemyRole.LoadDistributor);if(g!=null){claridadGuardianMark.enabled=g.Alive;claridadGuardianMark.transform.position=UnityPhysics.ToUnity(g.Position+new V(0,.55f));claridadGuardianMark.transform.rotation=Quaternion.Euler(0,0,g.PatternStep==0?0:90);claridadGuardianMark.color=c.ScreenOrientation==g.PatternStep?Cyan:Warm;}}
   // No redundant floating host stripe alongside the physical socket in these rooms.
   if(hostMark&&borrowed)hostMark.enabled=false;
   if(actorCartSocket)actorCartSocket.enabled=false;
  }
 }
}
