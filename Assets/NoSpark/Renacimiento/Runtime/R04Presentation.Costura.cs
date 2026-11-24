using System;
using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity {
 public sealed partial class R04Presentation {
  SpriteRenderer costuraCloth,costuraProgress,costuraGoal;readonly List<SpriteRenderer> costuraStitches=new List<SpriteRenderer>();
  SpriteRenderer costuraPanel,costuraTray,costuraRing,costuraNara,costuraNorth,costuraSouth;readonly List<SpriteRenderer> costuraParts=new List<SpriteRenderer>();
  readonly List<Tuple<Combatant,SpriteRenderer>> costuraWarnings=new List<Tuple<Combatant,SpriteRenderer>>();
  readonly List<Tuple<Combatant,SpriteRenderer,int>> costuraMachineParts=new List<Tuple<Combatant,SpriteRenderer,int>>();
  void BuildCostura(){
   costuraCloth=costuraProgress=costuraGoal=null;costuraStitches.Clear();costuraPanel=costuraTray=costuraRing=costuraNara=costuraNorth=costuraSouth=null;costuraParts.Clear();costuraWarnings.Clear();costuraMachineParts.Clear();var s=host.Session;if(!s.Costura)return;
   if(WorldGraph.CosturaSpace(s.State.Temporary.Space)){finalMessage="";finalMessageLeft=0;}
   if(s.Safe&&WorldGraph.Has(s.State.Restorations,WorldGraph.CosturaRelay))Image("COSTURA · pieza elegida por Tesa","NoSpark/Renacimiento/Art/Environment/ceramics_repaired",GameSession.CosturaTesaPiece,new V(.8f,.6f),8);
   if(!WorldGraph.CosturaSpace(s.State.Temporary.Space))return;
   costuraPanel=Image("COSTURA · pantalla de tela",null,s.Combat.ScreenCenter,s.Combat.ScreenSize,9);costuraPanel.color=new Color(.65f,.62f,.43f);costuraPanel.enabled=s.Combat.CosturaHasScreen;
   foreach(var t in CombatWorld.CosturaTensors){var r=Image("COSTURA · tensor cuadrado",null,t,new V(.38f,.38f),10);r.color=Copper;costuraParts.Add(r);r.enabled=s.Combat.CosturaHasScreen;}
   var lever=Image("COSTURA · palanca de suelo",null,GameSession.CosturaLever,new V(.55f,.35f),9);lever.color=Warm;lever.enabled=s.Combat.CosturaHasScreen;
   costuraTray=Image("COSTURA · bandeja de reparto","NoSpark/Renacimiento/Evolution/prop-relay",GameSession.CosturaDesk,new V(1.6f,.8f),9);costuraTray.enabled=s.CosturaHasDesk;
   costuraRing=Image("COSTURA · receptor único","NoSpark/Renacimiento/Art/Menu/spark_glow",GameSession.CosturaDesk,new V(.6f,.6f),10);costuraRing.color=Cyan;costuraRing.enabled=s.Combat.CosturaHasReparto;
   // Abstract working silhouette: species and biography deliberately remain candidates.
   V nara=GameSession.CosturaDesk+new V(1.4f,0);costuraNara=Image("COSTURA · operadora candidata",null,nara,new V(.55f,.72f),11);costuraNara.color=new Color(.55f,.43f,.3f);costuraNara.enabled=s.CosturaHasDesk&&s.State.Temporary.Space!=WorldGraph.CosturaGuardian;
   var head=Image("COSTURA · silueta de oficio candidata",null,nara+new V(0,.52f),new V(.32f,.32f),12);head.color=new Color(.7f,.64f,.5f);head.enabled=costuraNara.enabled;
   var arm=Image("COSTURA · manos en bandeja",null,nara+new V(-.45f,-.05f),new V(.55f,.16f),12);arm.color=Copper;arm.enabled=costuraNara.enabled;
   var clue=Image("COSTURA · pieza con dos costuras","NoSpark/Renacimiento/Art/Environment/ceramics_repaired",GameSession.CosturaCluePosition,new V(1.4f,1),8);clue.enabled=s.State.Temporary.Space==WorldGraph.CosturaDestinations;
   if(s.State.Temporary.Space==WorldGraph.CosturaDestinations){costuraCloth=Image("COSTURA · muestra Tendal",null,GameSession.CosturaClothPosition,new V(1.1f,.7f),8);costuraCloth.color=new Color(.43f,.67f,.63f);}
   costuraProgress=Image("COSTURA · ciclo finito",null,GameSession.CosturaDesk+new V(0,.65f),new V(1.2f,.12f),12);costuraProgress.enabled=false;
   costuraGoal=Image("COSTURA · destino de la tarea","NoSpark/Renacimiento/Art/Menu/spark_glow",GameSession.CosturaCluePosition,new V(1.5f,1.5f),7);
   for(int i=0;i<14;i++){var stitch=Image("COSTURA · huella de trabajo",null,V.zero,new V(.13f,.08f),7);costuraStitches.Add(stitch);}
   costuraNorth=Image("COSTURA · cierre de moldes",null,new V(-7,3.6f),new V(3,.35f),9);costuraSouth=Image("COSTURA · cierre de telas",null,new V(-7,-3.6f),new V(3,.35f),9);costuraNorth.color=costuraSouth.color=Copper;
   foreach(var e in s.Combat.Enemies)if(e.Role==EnemyRole.Stapler||e.Role==EnemyRole.LoadDistributor){
    if(enemies.TryGetValue(e.Id,out var r)){r.sprite=white;Fit(r,e.Role==EnemyRole.Stapler?new V(.9f,.65f):new V(1.7f,1.5f));r.color=e.Role==EnemyRole.Stapler?Copper:new Color(.6f,.55f,.4f);}
    var line=Image("COSTURA · trayectoria anunciada",null,V.zero,new V(1,.1f),12);costuraWarnings.Add(Tuple.Create(e,line));
    for(int part=0;part<2;part++){var piece=Image(e.Role==EnemyRole.Stapler?"COSTURA · mandíbula de pinza":"COSTURA · estación de entrega",null,e.Position,new V(.55f,.16f),12);piece.color=Copper;costuraMachineParts.Add(Tuple.Create(e,piece,part));}
   }
   BuildBrujula();BuildClaridad();BuildCosturaCore();
  }
  void TickCostura(){
   var s=host.Session;if(!s.Costura||!costuraPanel)return;var c=s.Combat;
   costuraPanel.enabled=c.CosturaHasScreen;costuraPanel.transform.position=UnityPhysics.ToUnity(c.ScreenCenter);Fit(costuraPanel,c.ScreenSize);
   costuraNorth.enabled=s.State.Temporary.Space==WorldGraph.CosturaDestinations&&s.State.CosturaPriority!=1;costuraSouth.enabled=s.State.Temporary.Space==WorldGraph.CosturaDestinations&&s.State.CosturaPriority!=2;
   costuraTray.color=c.Reparto.Busy?Warm:s.State.CosturaPriority==1?Cyan:s.State.CosturaPriority==2?new Color(.7f,.8f,.4f):Color.white;
   costuraRing.color=c.StapledReceiver=="Reparto"?new Color(1,.4f,.2f):ReferenceEquals(c.Heart.Host,c.Reparto)?Cyan:new Color(.3f,.8f,.8f,.25f);
   bool workshop=s.State.Temporary.Space==WorldGraph.CosturaDestinations;
   bool clueKnown=WorldGraph.Has(s.State.Restorations,WorldGraph.CosturaClue),distributed=WorldGraph.Has(s.State.Restorations,WorldGraph.CosturaDistribution);
   V goal=CosturaLearning.Focus(s);
   costuraGoal.transform.position=UnityPhysics.ToUnity(goal);costuraGoal.color=new Color(.95f,.83f,.52f,ReviewProfiles.ReducedMotion?.35f:.3f+.08f*Mathf.Sin(clock*3));
   costuraGoal.enabled=workshop||s.State.Temporary.Space==WorldGraph.CosturaAgreement||c.Completed;
   V from=new V(-10.5f,0);
   for(int i=0;i<costuraStitches.Count;i++){var stitch=costuraStitches[i];stitch.enabled=costuraGoal.enabled&&!c.CosturaHasScreen&&(!workshop||!clueKnown||distributed);stitch.transform.position=UnityPhysics.ToUnity(V.Lerp(from,goal,(i+.5f)/costuraStitches.Count));stitch.color=new Color(.85f,.76f,.49f,.35f+(ReviewProfiles.ReducedMotion?0:.25f*Mathf.Max(0,Mathf.Sin(clock*3-i*.6f))));}
   if(costuraCloth)costuraCloth.color=s.CosturaPreparedPriority==2?new Color(.7f,.96f,.86f):new Color(.4f,.6f,.56f);
   costuraProgress.enabled=s.CosturaHasDesk&&ReferenceEquals(c.Heart.Host,c.Reparto);Fit(costuraProgress,new V(Mathf.Max(.06f,1.2f*(1-c.Reparto.Remaining/2)),.12f));costuraProgress.color=c.Reparto.Busy?Warm:Cyan;
   foreach(var tensor in costuraParts)tensor.color=c.ScreenOrientation==0?new Color(.9f,.82f,.5f):new Color(.4f,.87f,.82f);
   foreach(var item in costuraWarnings){var e=item.Item1;if(enemies.TryGetValue(e.Id,out var r)){r.sprite=white;Fit(r,e.Role==EnemyRole.Stapler?new V(.8f,.5f):new V(1.5f,1.2f));r.color=e.Role==EnemyRole.Stapler?(e.AttackState==2?new Color(1,.48f,.28f):new Color(.69f,.4f,.22f)):e.AttackState==3&&c.ScreenOrientation==e.PatternStep?new Color(.55f,1,.73f):new Color(.53f,.53f,.43f);r.enabled=e.Alive;}}
   foreach(var item in costuraMachineParts){var e=item.Item1;var r=item.Item2;r.enabled=e.Alive;V offset=e.Role==EnemyRole.Stapler?e.Aim*.5f+V.Perpendicular(e.Aim)*((item.Item3==0?-1:1)*(e.AttackState==2?.10f:.3f)):new V((item.Item3==0?-1:1)*(e.AttackState==3?.95f:.3f),-.2f);r.transform.position=UnityPhysics.ToUnity(e.Position+offset);r.color=e.Role==EnemyRole.LoadDistributor&&item.Item3==e.PatternStep?(e.AttackState==3&&c.ScreenOrientation==e.PatternStep?Cyan:Warm):Copper;}
   foreach(var item in costuraWarnings){var e=item.Item1;var line=item.Item2;line.enabled=e.Alive&&e.AttackState==1;if(!line.enabled)continue;V to=e.Role==EnemyRole.Stapler?e.AttackPoint:e.Position+e.Aim*18;V delta=to-e.Position;line.transform.position=UnityPhysics.ToUnity((to+e.Position)*.5f);Fit(line,new V(delta.magnitude,.12f));line.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);line.color=Warm;}
   TickBrujula();TickClaridad();TickCosturaCore();
  }
  void CosturaFact(Fact f){if(!host.Session.Costura)return;ClaridadFact(f);if(f.Kind=="costura.message"||f.Kind=="costura.screen"||f.Kind=="costura.cart.arrived"||f.Kind=="costura.encounter"){finalMessage=f.Detail;finalMessageLeft=3.8f;}}
 }
}
