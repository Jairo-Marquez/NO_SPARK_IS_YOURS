using UnityEngine;
namespace NoSpark.Renacimiento.Unity {
 public sealed partial class R04Presentation {
  SpriteRenderer liveHand,liveGift;float liveMoment,liveObserve;string liveMomentKind="";
  public string LiveMoment=>liveMoment>0?liveMomentKind:"";
  void BuildLive(){
   liveMoment=liveObserve=0;liveMomentKind="";liveHand=liveGift=null;if(!host.Session.LatidoVivo)return;
   liveHand=Image("LATIDO VIVO · mano que responde",null,V.zero,new V(.24f,.10f),15);liveHand.color=Warm;
   liveGift=Image("LATIDO VIVO · pieza que cambia de manos","NoSpark/Renacimiento/Art/Environment/ceramics_repaired",V.zero,new V(.42f,.35f),14);
   liveHand.enabled=liveGift.enabled=false;
  }
  void LiveFact(Fact f){
   if(!host.Session.LatidoVivo)return;
   if(f.Kind=="pulso.observation"){liveObserve=4;return;}
   if(f.Kind=="tesa.attention"||f.Kind=="final.bowl"||f.Kind=="jun.attention"||f.Kind=="ecos.confirmed"||f.Kind=="costura.confirmed"||f.Kind=="final.confirmed"||f.Kind=="ecos.message"&&f.Space==WorldGraph.EchoWorkshop||f.Kind=="costura.message"&&host.Session.CosturaHasDesk){
    liveMoment=2.8f;liveMomentKind=f.Kind;
   }
  }
  void TickLive(float dt){
   var s=host.Session;if(!s.LatidoVivo||!liveHand)return;var c=s.Combat;
   liveMoment=Mathf.Max(0,liveMoment-dt);liveObserve=Mathf.Max(0,liveObserve-dt);
   // Gestures follow the existing voluntary interaction; walking immediately returns control of Miga's pose.
   liveHand.enabled=liveMoment>0&&c.Completed;liveGift.enabled=false;
   if(liveHand.enabled){
    V from=s.Safe?GameSession.TesaPosition:s.State.Temporary.Space==WorldGraph.Delivery?GameSession.JunPosition:s.State.Temporary.Space==WorldGraph.EchoWorkshop?GameSession.SiraPosition:s.CosturaHasDesk?GameSession.CosturaDesk+new V(1.4f,0):GameSession.FinalConsole+new V(1,0);
    float phase=Mathf.Clamp01((2.8f-liveMoment)/1.5f);V to=from+(c.Player.Position-from).normalized*.62f;
    liveHand.transform.position=UnityPhysics.ToUnity(V.Lerp(from,to,ReviewProfiles.ReducedMotion?1:Mathf.Sin(phase*Mathf.PI)));
    if(!Moving&&V.Distance(c.Player.Position,from)<2){body.sprite=ActorSprite("miga",16,ActorReview.Direction8(from-c.Player.Position));}
    if(s.Safe&&tesa){ActorTesaFrame=(s.State.TesaSupportRestored?6:s.State.AirRestored?3:0)+(liveMoment>1.4f?1:2);tesa.sprite=ActorSprite("tesa",ActorTesaFrame,0,s.State.TesaSupportRestored);}
    if(expansionJun&&s.State.Irrigated){ActorJunFrame=liveMoment>1.5f?4:5;expansionJun.sprite=ActorSprite("jun",ActorJunFrame);Fit(expansionJun,new V(1.25f,1.25f));}
    if(ecosSira&&ecosSiraFrames!=null){ecosSira.sprite=ecosSiraFrames[liveMoment>1.6f?1:2];Fit(ecosSira,new V(1.4f,1.4f));}
    if(costuraNara){costuraNara.transform.localRotation=Quaternion.Euler(0,0,ReviewProfiles.ReducedMotion?0:Mathf.Sin(phase*Mathf.PI)*-7);}
    if(liveMomentKind=="costura.confirmed"||s.Safe&&s.State.TesaSupportRestored){liveGift.enabled=true;liveGift.transform.position=UnityPhysics.ToUnity(from+new V(-.55f,-.1f));}
   }
   if(liveObserve>0&&pulsoInspection){pulsoInspection.transform.localRotation=Quaternion.Euler(0,0,ReviewProfiles.ReducedMotion?0:Mathf.Sin((4-liveObserve)*2)*8);pulsoInspection.color=Warm;}
  }
 }
}
