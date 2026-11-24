using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity {
 public sealed partial class R04Presentation {
  readonly List<SpriteRenderer> tesituraMarks=new List<SpriteRenderer>();SpriteRenderer tesituraPiece,tesituraAlternate,tesituraActor,tesituraHands,tesituraSheet;V tesituraGestureAt;float tesituraGesture;Sprite[] tesituraSira;
  Sprite TesituraSira(int frame){if(tesituraSira==null){var texture=Resources.Load<Texture2D>("NoSpark/Renacimiento/Ecos/sira");tesituraSira=new Sprite[3];for(int i=0;i<3;i++){tesituraSira[i]=Sprite.Create(texture,new Rect(i*724,0,724,724),new Vector2(.5f,.5f),32);transient.Add(tesituraSira[i]);}}return tesituraSira[frame];}
  void BuildTesitura(){
   tesituraMarks.Clear();tesituraPiece=tesituraAlternate=tesituraActor=tesituraHands=tesituraSheet=null;tesituraGesture=0;
   var s=host.Session;if(!s.Tesitura)return;string room=s.State.Temporary.Space;bool optional=WorldGraph.TesituraSpace(room);
   if(optional){
    // BuildCostura only rebuilds this projection in its original eight rooms.
    // Drop the previous screen's renderers before Unity destroys their old root.
    BuildClaridad();
    finalMessage="";finalMessageLeft=0;if(pulsoInspection)pulsoInspection.enabled=false;foreach(var detail in pulsoDetails)detail.Item1.enabled=false;
    foreach(var facade in convergenceFacades)facade.sprite=CArchitecture(room==WorldGraph.CosturaAttic?1:room==WorldGraph.CosturaKiln?2:room==WorldGraph.CosturaLookout?3:5);
    pulsoFloor=Asset("NoSpark/Renacimiento/Pulso/floor-"+(room==WorldGraph.CosturaAttic?"lavadero":room==WorldGraph.CosturaKiln?"fundicion":room==WorldGraph.CosturaLookout?"embalse":"archivo"));
    if(room==WorldGraph.CosturaAttic){
     CoreProp("viga baja de remiendos","Art/Environment/workbench",new V(-3,4.3f),new V(5,1.4f),4);
     foreach(V p in new[]{GameSession.TesituraFirst,GameSession.TesituraSecond}){var cloth=CoreProp("tela con uso conservado",null,p,new V(2.2f,1.4f),8);cloth.sprite=PulsoDetail("cloth",0);Fit(cloth,new V(2.2f,1.4f));}
     CoreProp("puño original",null,GameSession.TesituraFirst+new V(-.6f,0),new V(.35f,1),9).color=Copper;
     tesituraPiece=CoreProp("soporte de sobres","Art/Environment/ceramics_repaired",GameSession.TesituraSecond,new V(1.2f,.8f),10);
     for(int i=0;i<18;i++){var r=Image("TESITURA · costura que cambia de uso",null,V.Lerp(GameSession.TesituraFirst,GameSession.TesituraSecond,(i+.5f)/18),new V(.2f,.09f),6);r.color=Copper;tesituraMarks.Add(r);}
    }else if(room==WorldGraph.CosturaKiln){
     CoreProp("horno de pruebas, sin otro servicio","Art/Environment/press",new V(7,4.5f),new V(3,2),4);
     CoreProp("banco de contraste","Art/Environment/workbench",GameSession.TesituraFirst,new V(3.1f,1.6f),5);
     tesituraPiece=CoreProp("molde que conserva la grieta","Art/Environment/ceramics_repaired",GameSession.TesituraFirst,new V(1.3f,1),9);
     tesituraAlternate=CoreProp("molde nuevo apartado","Art/Environment/ceramics_repaired",GameSession.TesituraFirst+new V(1.8f,0),new V(1.1f,.8f),9);tesituraAlternate.color=new Color(.52f,.57f,.56f);
     CoreStitch(new V(1.5f,2.4f),new V(4.5f,2.4f),6);CoreStitch(new V(1.5f,-2.4f),new V(4.5f,-2.4f),6);
    }else if(room==WorldGraph.CosturaLookout){
     CoreProp("borde del mirador","Art/Environment/workbench",new V(6,4.8f),new V(5,1.2f),3);
     for(int i=0;i<5;i++){var r=Image("TESITURA · apoyo de dos manos",null,new V(-.35f+i*.18f,-3),new V(.11f,.35f),6);r.color=Warm;tesituraMarks.Add(r);}
     tesituraPiece=CoreProp("apoyo manual conservado","Art/Environment/ceramics_repaired",new V(0,-3),new V(1.1f,.8f),7);
     CoreStitch(new V(.6f,-3),new V(6,-3),12);CoreProp("caja de guías usada","Art/Environment/relay",new V(7,-3),new V(1.8f,1.5f),5);
    }else {
     CoreProp("mesa del turno presente","Art/Environment/workbench",GameSession.TesituraFirst,new V(3.8f,1.8f),5);
     tesituraSheet=CoreProp("hoja con origen vacío",null,GameSession.TesituraFirst,new V(1.4f,1),9);tesituraSheet.color=new Color(.81f,.79f,.64f);
     for(int i=0;i<3;i++){var r=Image("TESITURA · línea de la nota",null,GameSession.TesituraFirst+new V(0,.25f-i*.25f),new V(i==0?.7f:1,.055f),10);r.color=i==0?Copper:new Color(.21f,.29f,.29f);tesituraMarks.Add(r);}
     tesituraActor=CoreProp("Sira registra el turno",null,GameSession.TesituraFirst+new V(1.8f,0),new V(1.3f,1.3f),11);tesituraActor.sprite=TesituraSira(0);Fit(tesituraActor,new V(1.3f,1.3f));
     CoreProp("archivo de usos sin autor inventado","Art/Environment/relay",new V(7,4),new V(2.7f,1.8f),4);
    }
   }else if(s.TesituraRegionRoom){
    V p=s.TesituraRegionPoint;bool cloth=room==StableIds.Beyond||room==WorldGraph.Delivery;
    CoreProp("puesto para compartir la tarea","Art/Environment/workbench",p,new V(2.5f,1.2f),5);
    tesituraPiece=CoreProp("objeto en uso",cloth?null:"Art/Environment/ceramics_repaired",p,new V(1.4f,.8f),9);
    if(cloth){tesituraPiece.sprite=PulsoDetail("cloth",0);Fit(tesituraPiece,new V(1.4f,.8f));}
    if(room==WorldGraph.EchoWorkshop||room==WorldGraph.Relay){tesituraSheet=CoreProp("espacio para la siguiente mano",null,p+new V(.7f,0),new V(.5f,.65f),10);tesituraSheet.color=new Color(.8f,.79f,.65f);}
   }
   tesituraHands=Image("TESITURA · sostener y apartarse",null,V.zero,new V(.3f,.12f),16);tesituraHands.color=Warm;tesituraHands.enabled=false;
  }
  void TesituraFact(Fact f){if(!host.Session.Tesitura)return;if(f.Kind=="tesitura.response"){finalMessage=f.Detail;finalMessageLeft=12;tesituraGesture=2.6f;tesituraGestureAt=host.Session.Combat.Player.Position;if(host.Session.TesituraRegionRoom){liveMoment=2.8f;liveMomentKind=f.Kind;}}if(f.Kind=="tesitura.confirmed"){liveMoment=2.8f;liveMomentKind=f.Kind;}}
  void TickTesitura(float dt){var s=host.Session;if(!s.Tesitura)return;var c=s.Combat;string room=s.State.Temporary.Space;tesituraGesture=Mathf.Max(0,tesituraGesture-dt);
   if(WorldGraph.TesituraSpace(room)){
    // These rooms own their material gesture; do not also project the inherited final-console hand here.
    if(liveHand)liveHand.enabled=false;if(liveGift)liveGift.enabled=false;
    foreach(var kiln in foundryKilns)kiln.enabled=room==WorldGraph.CosturaKiln;if(foundryDuct)foundryDuct.enabled=room==WorldGraph.CosturaKiln;
    if(costuraGoal)costuraGoal.enabled=false;foreach(var r in costuraStitches)r.enabled=false;if(pulsoInspection)pulsoInspection.enabled=false;foreach(var detail in pulsoDetails)detail.Item1.enabled=false;
    if(!c.HasCart){foreach(var r in claridadWheels)r.enabled=false;foreach(var r in claridadArmor)r.enabled=false;foreach(var r in claridadRails)r.enabled=false;if(claridadSocket)claridadSocket.enabled=false;if(claridadStation)claridadStation.enabled=false;}
    if(room==WorldGraph.CosturaAttic&&tesituraPiece)tesituraPiece.transform.localRotation=Quaternion.Euler(0,0,WorldGraph.Has(s.State.Restorations,WorldGraph.CosturaH1)?-15:0);
    if(room==WorldGraph.CosturaKiln&&tesituraAlternate)tesituraAlternate.transform.position=UnityPhysics.ToUnity(GameSession.TesituraFirst+new V(WorldGraph.Has(s.State.Restorations,WorldGraph.CosturaH2)?2.4f:1.8f,0));
    if(room==WorldGraph.CosturaLookout){bool visible=s.TesituraRevealed||WorldGraph.Has(s.State.Restorations,WorldGraph.CosturaH3);foreach(var r in tesituraMarks)r.enabled=visible;if(tesituraPiece)tesituraPiece.enabled=visible;}
    if(room==WorldGraph.CosturaNote&&tesituraMarks.Count>2){tesituraMarks[2].enabled=WorldGraph.Has(s.State.Restorations,WorldGraph.CosturaH4);if(tesituraActor){tesituraActor.sprite=TesituraSira(tesituraGesture>0?2:0);Fit(tesituraActor,new V(1.3f,1.3f));}}
   }
   if(tesituraHands){tesituraHands.enabled=tesituraGesture>0&&!Moving&&c.Completed;if(tesituraHands.enabled){body.sprite=ActorSprite("miga",16,ActorReview.Direction8(new V(1,0)));float phase=ReviewProfiles.ReducedMotion?0:Mathf.Sin((2.6f-tesituraGesture)*2);tesituraHands.transform.position=UnityPhysics.ToUnity(tesituraGestureAt+new V(.45f+phase*.12f,.12f));}}
   if(!WorldGraph.TesituraSpace(room)&&tesituraPiece){bool active=room==StableIds.Beyond?s.State.AirRestored:room==WorldGraph.FoundryEntry?s.State.HeatRestored:room==WorldGraph.Delivery?s.State.Irrigated:room==WorldGraph.Rim?s.State.WaterRestored:s.State.ArchiveRestored;tesituraPiece.transform.localRotation=Quaternion.Euler(0,0,active&&!ReviewProfiles.ReducedMotion?Mathf.Sin(clock*1.4f)*3:0);tesituraPiece.color=active?Color.white:new Color(.6f,.65f,.67f);}
  }
  void DrawTesituraHints(float width,float height,float scale){var s=host.Session;if(!s.Tesitura)return;
   if(s.TesituraRegionRoom)CosturaWorldLabel(s.TesituraRegionPoint+new V(0,.8f),"E · compartir la tarea",scale,width,height);
   if(WorldGraph.TesituraSpace(s.State.Temporary.Space)){V at=s.State.Temporary.Space==WorldGraph.CosturaLookout?new V(0,-3):GameSession.TesituraFirst;CosturaWorldLabel(at+new V(0,.7f),s.TesituraPrompt!=""?s.TesituraPrompt:s.State.Temporary.Space==WorldGraph.CosturaLookout?"Huellas bajo el Carro":"Muestra en uso",scale,width,height);if(s.State.Temporary.Space==WorldGraph.CosturaAttic)CosturaWorldLabel(GameSession.TesituraSecond+new V(0,.7f),"El segundo uso de la tela",scale,width,height);}
  }
 }
}
