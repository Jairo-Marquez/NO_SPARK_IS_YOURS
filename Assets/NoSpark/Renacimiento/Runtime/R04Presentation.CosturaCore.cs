using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity {
 public sealed partial class R04Presentation {
  readonly List<SpriteRenderer> coreSeams=new List<SpriteRenderer>();
  readonly List<SpriteRenderer> coreDelivered=new List<SpriteRenderer>();
  SpriteRenderer coreJun,coreSupport,corePiece,coreMatch;
  SpriteRenderer CoreProp(string name,string asset,V p,V size,int layer=7){
   var shadow=Image("COSTURA · apoyo de "+name,"NoSpark/Renacimiento/Pulso/shadow",p+new V(.08f,-.14f),size*1.08f,2);shadow.color=new Color(.06f,.09f,.10f,.55f);
   return Image("COSTURA · "+name,asset==null?null:"NoSpark/Renacimiento/"+asset,p,size,layer);
  }
  void CoreStitch(V a,V b,int count){
   for(int i=0;i<count;i++){var r=Image("COSTURA · unión material",null,V.Lerp(a,b,(i+.5f)/count),new V(.10f,.23f),6);r.color=Copper;coreSeams.Add(r);}
  }
  void BuildCosturaCore(){
   coreSeams.Clear();coreDelivered.Clear();coreJun=coreSupport=corePiece=coreMatch=null;
   var s=host.Session;string room=s.State.Temporary.Space;if(!WorldGraph.CosturaSpace(room))return;
   bool entry=room==WorldGraph.CosturaEntrance,gallery=room==WorldGraph.CosturaGallery,trial=room==WorldGraph.CosturaWorkshop,dest=room==WorldGraph.CosturaDestinations,finish=room==WorldGraph.CosturaContinuation;
   if(!entry&&!gallery&&!trial&&!dest&&!finish)return;
   // Existing C04 materials, authored compositions; no change to camera, URP or music.
   pulsoFloor=Asset("NoSpark/Renacimiento/Pulso/floor-"+(entry?"fundicion":gallery?"lavadero":trial?"fundicion":dest?"archivo":"vivero"));
   if(pulsoInspection)pulsoInspection.enabled=false;
   foreach(var p in pulsoDetails)p.Item1.enabled=false;
   if(entry){
    CoreProp("bandeja de dos usos","Art/Environment/workbench",GameSession.CosturaCluePosition+new V(0,-.15f),new V(2.7f,1.6f));
    corePiece=CoreProp("remiendo sobre apoyo","Art/Environment/ceramics_repaired",GameSession.CosturaCluePosition,new V(1.3f,1.1f),9);
    var cloth=CoreProp("tela de sobres",null,new V(-7,-4.6f),new V(2.6f,.9f));cloth.sprite=PulsoDetail("cloth",0);Fit(cloth,new V(2.6f,.9f));
    for(int i=0;i<4;i++)CoreProp("retal conservado "+i,"Art/Environment/ceramics_repaired",new V(-4+i*3.2f,5),new V(.8f,.65f));
    CoreStitch(new V(-5,3.7f),new V(8,3.7f),20);
    CoreProp("soporte para otro oficio","Art/Environment/press",new V(7,4.7f),new V(2,1.8f));
   }
   if(gallery){
    corePiece=CoreProp("primera huella en cerámica","Art/Environment/ceramics_repaired",GameSession.CosturaCluePosition,new V(1.7f,1.35f),8);
    var cloth=CoreProp("segunda huella en tela",null,GameSession.CosturaClothPosition,new V(2.3f,.85f));cloth.sprite=PulsoDetail("cloth",0);Fit(cloth,new V(2.3f,.85f));
    // Matching asymmetry is visible without relying on colour or text.
    foreach(V p in new[]{GameSession.CosturaCluePosition,GameSession.CosturaClothPosition}){
     CoreStitch(p+new V(-.7f,.15f),p+new V(.1f,.15f),2);
     var longMark=Image("COSTURA · puntada larga",null,p+new V(.45f,.15f),new V(.45f,.12f),11);longMark.color=Copper;
    }
    for(int i=0;i<5;i++){var r=CoreProp("paño numerado por uso "+i,null,new V(-2+i*2,4.7f),new V(1.2f,1.3f));r.sprite=PulsoDetail("cloth",0);Fit(r,new V(1.2f,1.3f));r.color=new Color(.7f,.78f,.72f);}
    CoreStitch(new V(-5,-3),new V(-5,2.8f),10);
   }
   if(trial){
    corePiece=CoreProp("molde con apoyo asimétrico","Art/Environment/ceramics_repaired",GameSession.CosturaCluePosition,new V(1.8f,1.4f));
    coreSupport=Image("COSTURA · apoyo del molde",null,s.Combat.ScreenCenter,new V(3.4f,.14f),12);coreSupport.color=Copper;
    coreMatch=Image("COSTURA · encaje de la costura larga",null,s.Combat.ScreenCenter+new V(0,.45f),new V(1.5f,.09f),12);coreMatch.color=Warm;
    CoreStitch(new V(-5,3.5f),new V(2,3.5f),12);
    CoreProp("moldes apartados","Art/Environment/press",new V(7,4.8f),new V(2.8f,1.8f));
   }
   if(dest){
    CoreProp("mesa reparadora","Art/Environment/workbench",GameSession.CosturaCluePosition+new V(.4f,-.3f),new V(3,1.8f),5);
    CoreProp("guía de reparto","Art/Environment/relay",new V(4,4.5f),new V(2.4f,1.6f));
    CoreStitch(new V(-3,4.8f),new V(8,4.8f),18);
   }
   if(finish){
    coreJun=CoreProp("Jun recibe el trabajo",null,new V(4,-2),new V(1.3f,1.3f),11);coreJun.sprite=ActorSprite("jun",0);Fit(coreJun,new V(1.3f,1.3f));
    CoreProp("banco de remiendos recibidos","Art/Environment/workbench",new V(-4,3.7f),new V(3.3f,1.9f));
    var cloth=CoreProp("tendal que continúa",null,new V(5,3.7f),new V(3,1.2f));cloth.sprite=PulsoDetail("cloth",0);Fit(cloth,new V(3,1.2f));
    for(int i=0;i<5;i++){var item=CoreProp("pieza entregada "+i,"Art/Environment/ceramics_repaired",new V(-5+i*2.3f,3.9f),new V(.7f,.6f),9);coreDelivered.Add(item);}
    CoreStitch(new V(-4,-1),new V(4,-1),16);
   }
  }
  void TickCosturaCore(){
   var s=host.Session;var c=s.Combat;string room=s.State.Temporary.Space;
   if(!WorldGraph.CosturaSpace(room))return;
   if(!c.HasCart){foreach(var r in claridadWheels)r.enabled=false;foreach(var r in claridadArmor)r.enabled=false;foreach(var r in claridadRails)r.enabled=false;if(claridadSocket)claridadSocket.enabled=false;if(claridadStation)claridadStation.enabled=false;}
   if(room==WorldGraph.CosturaWorkshop){
    costuraGoal.enabled=false;foreach(var r in costuraStitches)r.enabled=false;
    if(coreSupport){coreSupport.transform.rotation=Quaternion.Euler(0,0,c.ScreenOrientation==0?90:0);coreSupport.color=s.CosturaMoldAligned?Cyan:Copper;}
    if(coreMatch)coreMatch.color=s.CosturaMoldAligned?Cyan:Warm;
   }
   if(room==WorldGraph.CosturaEntrance||room==WorldGraph.CosturaGallery){costuraGoal.enabled=false;foreach(var r in costuraStitches)r.enabled=false;}
   if(room==WorldGraph.CosturaContinuation){
    bool running=WorldGraph.Has(s.State.Restorations,WorldGraph.CosturaRelay);
    foreach(var r in coreDelivered){r.enabled=running;r.color=Color.white;}
    if(coreJun){coreJun.sprite=ActorSprite("jun",running?3+(ReviewProfiles.ReducedMotion?0:(int)(clock/.45f)%3):0);Fit(coreJun,new V(1.3f,1.3f));}
    if(costuraNara)costuraNara.transform.localRotation=Quaternion.Euler(0,0,running&&!ReviewProfiles.ReducedMotion?Mathf.Sin(clock*2)*3:0);
   }
   if(pulsoInspection)pulsoInspection.enabled=false;
   if(room==WorldGraph.CosturaEntrance||room==WorldGraph.CosturaGallery||room==WorldGraph.CosturaWorkshop||room==WorldGraph.CosturaDestinations||room==WorldGraph.CosturaContinuation)foreach(var p in pulsoDetails)p.Item1.enabled=false;
  }
  bool DrawCosturaCoreHint(float width,float height,float scale){
   var s=host.Session;string room=s.State.Temporary.Space;V p=s.Combat.Player.Position,at=GameSession.CosturaCluePosition;string label;
   if(room==WorldGraph.CosturaEntrance)label=V.Distance(p,GameSession.CosturaClothPosition)<2?"Tela · un segundo uso":"Remiendo · dos apoyos";
   else if(room==WorldGraph.CosturaGallery){bool second=V.Distance(p,GameSession.CosturaClothPosition)<V.Distance(p,GameSession.CosturaCluePosition);at=second?GameSession.CosturaClothPosition:GameSession.CosturaCluePosition;label=second?(s.CosturaComparedSecond?"Marca de tela cotejada":"Tela · otra mitad de la marca"):(s.CosturaComparedFirst?"Marca de pieza cotejada":"Pieza · dos puntadas cortas");}
   else if(room==WorldGraph.CosturaWorkshop){at=V.Distance(p,GameSession.CosturaCluePosition)<2?GameSession.CosturaCluePosition:GameSession.CosturaLever;label=s.CosturaMoldAligned?"El apoyo encaja · comprueba la pieza":"Gira y compara el apoyo";}
   else if(room==WorldGraph.CosturaContinuation){at=GameSession.CosturaDesk;label=CosturaLearning.Relay(s)?"El trabajo continúa · Vivero al este":CosturaLearning.Receiver(s);}
   else return false;
   if(s.CosturaPrompt!="")label=s.CosturaPrompt;
   CosturaWorldLabel(at+new V(0,.55f),label,scale,width,height);return true;
  }
 }
}
