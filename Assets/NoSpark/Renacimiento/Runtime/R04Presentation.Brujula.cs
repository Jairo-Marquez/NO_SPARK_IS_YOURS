using System;
using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity {
 public sealed partial class R04Presentation {
  readonly List<SpriteRenderer> brujulaRoute=new List<SpriteRenderer>(),brujulaMolds=new List<SpriteRenderer>(),brujulaCloths=new List<SpriteRenderer>(),brujulaPreview=new List<SpriteRenderer>(),brujulaSweep=new List<SpriteRenderer>(),brujulaTransmission=new List<SpriteRenderer>();
  readonly List<Tuple<Combatant,SpriteRenderer,int>> brujulaThreat=new List<Tuple<Combatant,SpriteRenderer,int>>();
  SpriteRenderer brujulaCargo,brujulaBlocker,brujulaReceiver,brujulaDoor,brujulaLever;
  SpriteRenderer BrujulaPiece(string name,V position,V size,int layer=11){return Image("BRUJULA · "+name,null,position,size,layer);}
  void BrujulaLine(SpriteRenderer r,V a,V b,float thickness,Color color){V d=b-a;r.transform.position=UnityPhysics.ToUnity((a+b)*.5f);Fit(r,new V(Mathf.Max(.01f,d.magnitude),thickness));r.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);r.color=color;}
  void BrujulaBox(List<SpriteRenderer> list,V center,V size,Color color,bool visible){
   for(int i=0;i<4;i++){list[i].enabled=visible;if(!visible)continue;V a,b;if(i<2){a=center+new V(-size.x/2,(i==0?-1:1)*size.y/2);b=a+new V(size.x,0);}else{a=center+new V((i==2?-1:1)*size.x/2,-size.y/2);b=a+new V(0,size.y);}BrujulaLine(list[i],a,b,.055f,color);}
  }
  void BuildBrujula(){
   brujulaRoute.Clear();brujulaMolds.Clear();brujulaCloths.Clear();brujulaPreview.Clear();brujulaSweep.Clear();brujulaTransmission.Clear();brujulaThreat.Clear();
   brujulaCargo=brujulaBlocker=brujulaReceiver=brujulaDoor=brujulaLever=null;
   var s=host.Session;var c=s.Combat;bool workshop=s.State.Temporary.Space==WorldGraph.CosturaDestinations;
   if(workshop){
    // The two destinations use different physical silhouettes, even without colour.
    for(int i=0;i<4;i++){
     var mold=BrujulaPiece("molde hueco Mesa",GameSession.CosturaCluePosition+new V(.9f+i*.27f,-.5f+i*.05f),new V(.23f,.42f));mold.color=Copper;brujulaMolds.Add(mold);
     var cloth=BrujulaPiece("paño Tendal",GameSession.CosturaClothPosition+new V(.65f+i*.32f,.25f),new V(.24f,.65f-i*.05f));cloth.color=Cyan;brujulaCloths.Add(cloth);
    }
    var rail=BrujulaPiece("barra del tendal",GameSession.CosturaClothPosition+new V(1.12f,.62f),new V(1.4f,.08f));rail.color=Copper;
    for(int i=0;i<20;i++)brujulaRoute.Add(BrujulaPiece("trayecto de material",V.zero,new V(.12f,.07f),8));
    brujulaCargo=BrujulaPiece("material durante ciclo",V.zero,new V(.3f,.25f),13);
   }
   if(c.CosturaHasReparto){brujulaReceiver=BrujulaPiece("boca del receptor",GameSession.CosturaDesk,new V(.28f,.28f),14);}
   brujulaDoor=BrujulaPiece("umbral de siguiente tarea",new V(11.3f,0),new V(.12f,1.35f),8);
   if(c.CosturaHasScreen){
    for(int i=0;i<4;i++){brujulaPreview.Add(BrujulaPiece("contorno de giro previsto",V.zero,V.right,10));brujulaSweep.Add(BrujulaPiece("barrido de giro",V.zero,V.right,7));}
    brujulaBlocker=BrujulaPiece("cuerpo que impide girar",V.zero,new V(.9f,.08f),15);
    brujulaLever=BrujulaPiece("palanca vinculada",GameSession.CosturaLever,new V(.1f,.6f),12);
    foreach(var tensor in CombatWorld.CosturaTensors){
     for(int i=0;i<2;i++){var mark=BrujulaPiece("tirador con cruz de impacto",tensor,new V(i==0?.42f:.08f,i==0?.08f:.42f),13);mark.color=new Color(.98f,.93f,.76f);}
     for(int i=0;i<10;i++)brujulaTransmission.Add(BrujulaPiece("transmisión del tirador",V.zero,new V(.08f,.08f),8));
    }
   }
   foreach(var e in c.Enemies){
    if(e.Role==EnemyRole.LoadDistributor){
     for(int i=0;i<54;i++)brujulaThreat.Add(Tuple.Create(e,BrujulaPiece("franja de entrega",V.zero,new V(.28f,.82f),6),i));
     for(int i=0;i<2;i++)brujulaThreat.Add(Tuple.Create(e,BrujulaPiece("entrega confirmada",V.zero,new V(.3f,.18f),14),100+i));
     brujulaThreat.Add(Tuple.Create(e,BrujulaPiece("ventana real de leva",V.zero,new V(1.2f,.1f),14),102));
    }else if(e.Role==EnemyRole.Stapler){
     for(int i=0;i<16;i++)brujulaThreat.Add(Tuple.Create(e,BrujulaPiece("grapa hacia receptor",V.zero,new V(.12f,.08f),10),i));
     for(int i=0;i<2;i++)brujulaThreat.Add(Tuple.Create(e,BrujulaPiece("orden cerrada",V.zero,new V(.6f,.08f),15),100+i));
    }
   }
  }
  void TickBrujula(){
   var s=host.Session;var c=s.Combat;bool workshop=s.State.Temporary.Space==WorldGraph.CosturaDestinations,known=CosturaLearning.Clue(s);
   Color quiet=new Color(.44f,.42f,.36f,.55f),preview=new Color(.94f,.85f,.6f,.65f),blocked=new Color(.98f,.49f,.32f,.9f);
   if(workshop){
    V target=s.CosturaPreparedPriority==1?GameSession.CosturaCluePosition:GameSession.CosturaClothPosition;
    bool choosing=known&&(!CosturaLearning.Distributed(s)||s.CosturaPreparedPriority!=s.State.CosturaPriority||V.Distance(c.Player.Position,GameSession.CosturaCluePosition)<2||V.Distance(c.Player.Position,GameSession.CosturaClothPosition)<2||c.Heart.Location!=HeartLocation.Frame);
    for(int i=0;i<brujulaRoute.Count;i++){var r=brujulaRoute[i];r.enabled=choosing;if(!choosing)continue;float t=(i+.5f)/brujulaRoute.Count;V point=V.Lerp(GameSession.CosturaDesk,target,t);r.transform.position=UnityPhysics.ToUnity(point);r.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(target.y-GameSession.CosturaDesk.y,target.x-GameSession.CosturaDesk.x)*Mathf.Rad2Deg);r.color=c.Reparto.Busy?Warm:preview;}
    for(int i=0;i<brujulaMolds.Count;i++){brujulaMolds[i].color=s.State.CosturaPriority==1?Warm:known?preview:quiet;brujulaCloths[i].color=s.State.CosturaPriority==2?Cyan:known?preview:quiet;}
    brujulaCargo.enabled=c.Reparto.Busy;
    if(c.Reparto.Busy){float t=1-c.Reparto.Remaining/2;brujulaCargo.transform.position=UnityPhysics.ToUnity(V.Lerp(GameSession.CosturaDesk,target,ReviewProfiles.ReducedMotion?1:t));brujulaCargo.color=Warm;}
    costuraTray.color=known?Color.white:quiet;costuraRing.enabled=known;costuraNara.color=known?new Color(.64f,.52f,.35f):quiet;
   }
   if(brujulaReceiver){brujulaReceiver.enabled=!workshop||known;brujulaReceiver.color=ReferenceEquals(c.Heart.Host,c.Reparto)?Warm:c.Heart.Location==HeartLocation.ToReceiver?preview:quiet;Fit(brujulaReceiver,ReferenceEquals(c.Heart.Host,c.Reparto)?new V(.42f,.42f):new V(.16f,.16f));}
   bool exit=workshop?CosturaLearning.Distributed(s):s.State.Temporary.Space==WorldGraph.CosturaAgreement?WorldGraph.Has(s.State.Restorations,WorldGraph.CosturaAccord):s.State.Temporary.Space==WorldGraph.CosturaGuardian?c.Completed:c.Completed;
   brujulaDoor.enabled=exit;brujulaDoor.color=Warm;brujulaDoor.transform.position=UnityPhysics.ToUnity(new V(11.3f,0));
   if(c.CosturaHasScreen){
    bool show=CosturaLearning.Preview(s);var body=c.CosturaScreenBlocker;
    BrujulaBox(brujulaPreview,c.ScreenCenter,c.CosturaScreenPreviewSize,body!=null?blocked:preview,show);
    BrujulaBox(brujulaSweep,c.ScreenCenter,new V(4.4f,4.4f),body!=null?blocked:new Color(.85f,.75f,.5f,.23f),show);
    brujulaBlocker.enabled=show&&body!=null;
    if(brujulaBlocker.enabled){brujulaBlocker.transform.position=UnityPhysics.ToUnity(body.Position);brujulaBlocker.transform.rotation=Quaternion.Euler(0,0,45);brujulaBlocker.color=blocked;Fit(brujulaBlocker,new V(body.Radius*2+.3f,.10f));}
    brujulaLever.transform.rotation=Quaternion.Euler(0,0,c.ScreenOrientation==0?-35:35);brujulaLever.color=preview;
    for(int i=0;i<brujulaTransmission.Count;i++){V a=CombatWorld.CosturaTensors[i/10],b=c.ScreenCenter;var r=brujulaTransmission[i];r.transform.position=UnityPhysics.ToUnity(V.Lerp(a,b,(i%10+.5f)/10));r.color=new Color(.94f,.82f,.51f,show?(ReviewProfiles.ReducedMotion?.8f:.45f+.35f*Mathf.Max(0,Mathf.Sin(clock*4-i*.7f))):.25f);}
   }
   foreach(var line in costuraWarnings)if(line.Item1.Role==EnemyRole.LoadDistributor)line.Item2.enabled=false;
   foreach(var item in brujulaThreat){var e=item.Item1;var r=item.Item2;int i=item.Item3;r.enabled=false;
    if(e.Role==EnemyRole.LoadDistributor){
     if(i<54){
      r.enabled=e.Alive&&e.AttackState==1;if(!r.enabled)continue;
      V point=e.Position+e.Aim*((i+.5f)/3);r.transform.position=UnityPhysics.ToUnity(point);r.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(e.Aim.y,e.Aim.x)*Mathf.Rad2Deg);
      r.color=new Color(.94f,.42f,.25f,ReviewProfiles.ReducedMotion?.48f:.22f+.28f*(1-e.AttackRemaining/1.6f));
      // Occlusion uses the very same visibility rule as the actual delivery.
      r.enabled=c.CosturaGuardianReaches(e,point);
     }else if(i<102){r.enabled=true;r.transform.position=UnityPhysics.ToUnity(e.Position+new V((i==100?-.24f:.24f),1));bool received=e.PatternStep>i-100;Fit(r,received?new V(.38f,.12f):new V(.24f,.24f));r.transform.rotation=Quaternion.Euler(0,0,received?35:0);r.color=received?Warm:quiet;}
     else{r.enabled=e.Alive&&e.AttackState==3;r.transform.position=UnityPhysics.ToUnity(e.Position+new V(0,-.9f));Fit(r,new V(Mathf.Max(.03f,1.4f*e.Recovery/4),.12f));r.color=c.ScreenOrientation==e.PatternStep?Cyan:blocked;}
    }else{
     bool active=e.Alive&&(e.AttackState==1||e.AttackState==4||e.AttackState==2);
     V target=e.AttackPoint;if(e.AttackState==2&&c.Receiver(c.StapledReceiver)!=null)target=c.ReceiverPosition(c.Receiver(c.StapledReceiver));
     r.enabled=active;
     if(i<16){r.transform.position=UnityPhysics.ToUnity(V.Lerp(e.Position,target,(i+.5f)/16));r.color=e.AttackState==2?blocked:preview;}
     else{r.enabled=active&&e.AttackState==2;r.transform.position=UnityPhysics.ToUnity(target+new V(0,.65f));r.transform.rotation=Quaternion.Euler(0,0,i==100?45:-45);r.color=blocked;}
    }
   }
  }
 }
}
