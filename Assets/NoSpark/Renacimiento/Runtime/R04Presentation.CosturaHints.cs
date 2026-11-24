using UnityEngine;
namespace NoSpark.Renacimiento.Unity {
 public sealed partial class R04Presentation {
  void CosturaWorldLabel(V p,string label,float scale,float width,float height){
   Vector3 a=host.View.WorldToScreenPoint(UnityPhysics.ToUnity(p));float x=a.x/scale,y=height-a.y/scale;
   var style=new GUIStyle(small){alignment=TextAnchor.MiddleCenter,fontSize=Mathf.RoundToInt(16*ReviewProfiles.TextScale),wordWrap=false};float size=Mathf.Min(430,Mathf.Max(150,style.CalcSize(new GUIContent(label)).x+20));
   var r=new Rect(Mathf.Clamp(x-size/2,18,width-size-18),Mathf.Clamp(y-44,130,height-150),size,32);Panel(r);GUI.Label(r,label,style);
  }
  void DrawCosturaHints(float width,float height,float scale){
   var s=host.Session;if(!s.Costura||!WorldGraph.CosturaSpace(s.State.Temporary.Space))return;var c=s.Combat;string room=s.State.Temporary.Space;V p=c.Player.Position;
   if(DrawCosturaCoreHint(width,height,scale))return;
   string text="";V at=CosturaLearning.Focus(s);
   if(room==WorldGraph.CosturaDestinations){
    if(!CosturaLearning.Clue(s)){text=V.Distance(p,GameSession.CosturaCluePosition)<1.1f?"E · mirar el remiendo":"Pieza remendada";}
    else if(c.Heart.Location!=HeartLocation.Frame||V.Distance(p,GameSession.CosturaDesk)<1.6f){at=GameSession.CosturaDesk;text=CosturaLearning.Receiver(s);}
    else {
     bool choice=!CosturaLearning.Distributed(s)||V.Distance(p,GameSession.CosturaCluePosition)<2||V.Distance(p,GameSession.CosturaClothPosition)<2;
     if(choice){
      bool south=V.Distance(p,GameSession.CosturaClothPosition)<V.Distance(p,GameSession.CosturaCluePosition);
      at=south?GameSession.CosturaClothPosition:GameSession.CosturaCluePosition;
      text=(south?"Tendal · telas":"Mesa · moldes")+(V.Distance(p,at)<1.1f?" · E elegir":"");
      CosturaWorldLabel(at+new V(0,.55f),text,scale,width,height);return;
     }
     text=s.CosturaPreparedPriority!=s.State.CosturaPriority?"Receptor · confirmar cambio":"Paso abierto";
    }
   }else if(room==WorldGraph.CosturaAgreement){
    text=WorldGraph.Has(s.State.Restorations,WorldGraph.CosturaAccord)?"Dos entregas · al este":V.Distance(p,GameSession.CosturaDesk)<1.1f?"E · confirmar turno":"Nara · turno preparado";
   }else if(c.Completed){text=room==WorldGraph.CosturaContinuation&&!CosturaLearning.Relay(s)?CosturaLearning.Receiver(s):"Paso abierto";}
   else{
    var g=c.Enemies.Find(e=>e.Alive&&e.Role==EnemyRole.LoadDistributor);
    var pin=c.Enemies.Find(e=>e.Alive&&e.Role==EnemyRole.Stapler&&(e.AttackState==1||e.AttackState==4||e.AttackState==2));
    if(!c.CosturaEncounterAwake){
     at=CosturaLearning.Focus(s);
     text=V.Distance(at,c.CartPosition)<.01f?(s.CosturaNearCart?s.CosturaPrompt:c.Cart.Busy?"Cobertura en marcha · R recupera":"Carro · cobertura móvil"):V.Distance(at,GameSession.CosturaLever)<.01f?(c.CosturaScreenBlocker!=null?"Sal del marco para girar":V.Distance(p,GameSession.CosturaLever)<1.1f?"E · girar pantalla":"Palanca / tirador · cambia el abrigo"):"Cruza la costura para comenzar";
    }else if(s.CosturaNearCart){at=c.CartPosition;text=s.CosturaPrompt;}
    else if(CosturaLearning.Preview(s)){
     at=!c.CosturaEncounterAwake?CombatWorld.CosturaTensors[0]:GameSession.CosturaLever;var body=c.CosturaScreenBlocker;
     text=body!=null?body.IsPlayer?"Sal del marco para girar":"Barrido ocupado":V.Distance(p,GameSession.CosturaLever)<1.1f?"E · girar al contorno":c.Needle.Kind==NeedleKind.Close?"Golpea el tirador · aguja cercana":"Apunta al tirador · aguja lanzada";
    }else if(g!=null){
     at=g.Position+new V(0,1.25f);
     text=c.ScreenOrientation!=g.PatternStep?"Pantalla "+(g.PatternStep==0?"A |":"B —")+" · alinea la marca":g.AttackState==3?"Leva abierta · aguja":g.AttackState==1?"Entrega "+(g.PatternStep+1)+" · sal de la franja":"Entrega "+(g.PatternStep+1)+" / 2";
    }else if(pin!=null){at=pin.Position+new V(0,.6f);text=pin.AttackState==2?"Pinza cerrada · aguja libera":"Va a pinzar · interrumpe el avance";}
    else if(!c.CosturaEncounterAwake){at=CombatWorld.CosturaTensors[0];text="Tirador · golpea con tu aguja";}
   }
   if(text!="")CosturaWorldLabel(at+new V(0,.55f),text,scale,width,height);
  }
 }
}
