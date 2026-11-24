using System;
using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity {
 // Native geometry, assembled from existing white sprite/material. No colliders, clocks or writes to gameplay.
 public sealed partial class R04Presentation {
  readonly List<SpriteRenderer> convergenceHidden=new List<SpriteRenderer>(),convergenceService=new List<SpriteRenderer>(),convergenceMotion=new List<SpriteRenderer>();
  readonly List<V> convergenceOrigins=new List<V>();
  readonly List<Tuple<Combatant,SpriteRenderer,SpriteRenderer>> convergenceEnemyCues=new List<Tuple<Combatant,SpriteRenderer,SpriteRenderer>>();
  readonly List<SpriteRenderer> convergenceFacades=new List<SpriteRenderer>(),convergenceAtlasWork=new List<SpriteRenderer>();
  readonly SpriteRenderer[] convergenceArc=new SpriteRenderer[9];SpriteRenderer convergenceShaft,convergenceTip;string convergenceRegion;int convergenceCount;
  public bool ConvergenceActive=>host.Session.Costura;
  public int ConvergenceGeometryCount=>convergenceCount;
  public string ConvergenceRegion=>convergenceRegion;
  static readonly Color CInk=new Color(.08f,.12f,.14f),CStone=new Color(.36f,.39f,.38f),CEdge=new Color(.67f,.59f,.43f),CClay=new Color(.48f,.30f,.21f),CLeaf=new Color(.27f,.43f,.30f),CWater=new Color(.32f,.51f,.55f);
  SpriteRenderer CRect(string label,V p,V size,Color color,int order=5,float angle=0){var r=Image("CONVERGENCIA · "+label,null,p,size,order);r.color=color;r.transform.localRotation=Quaternion.Euler(0,0,angle);convergenceCount++;return r;}
  void CLine(string label,V a,V b,float width,Color color,int order=5){V d=b-a;CRect(label,(a+b)*.5f,new V(d.magnitude,width),color,order,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);}
  void CFrame(V p,V size,Color color,int order=5){CRect("fondo de oficio",p,size,CInk,order);CRect("borde superior",p+new V(0,size.y*.5f),new V(size.x,.10f),color,order+1);CRect("borde inferior",p-new V(0,size.y*.5f),new V(size.x,.13f),color,order+1);for(int side=-1;side<=1;side+=2)CRect("jamba",p+new V(side*size.x*.5f,0),new V(.13f,size.y),color,order+1);}
  void CAnimate(SpriteRenderer r,V origin){convergenceMotion.Add(r);convergenceOrigins.Add(origin);}
  bool CDoorNear(V p,float radius=1.65f)=>Array.Exists(host.Session.Connections,e=>e.From==host.Session.State.Temporary.Space&&V.Distance(e.Door,p)<radius);
  Sprite CArchitecture(int index){string key="convergence-architecture-"+index;if(assets.TryGetValue(key,out var sprite))return sprite;var atlas=TravesiaProfile.Load<Texture2D>("NoSpark/Renacimiento/Convergencia/architecture-atlas");if(!atlas)throw new InvalidOperationException("Missing CONVERGENCIA architecture atlas");int col=index%4,row=index/4;float x0=Mathf.Round(col*atlas.width/4f),x1=Mathf.Round((col+1)*atlas.width/4f),y0=Mathf.Round((1-row)*atlas.height/2f),y1=Mathf.Round((2-row)*atlas.height/2f);sprite=Sprite.Create(atlas,new Rect(x0,y0,x1-x0,y1-y0),new Vector2(.5f,.5f),64);transient.Add(sprite);assets[key]=sprite;return sprite;}
  void CFacade(V area,int room){
   int index=convergenceRegion=="Patio"?0:convergenceRegion=="Lavadero"?1:convergenceRegion=="Fundicion"?2:convergenceRegion=="Embalse"?3:convergenceRegion=="Vivero"?4:convergenceRegion=="Archivo"?5:convergenceRegion=="La Costura"?7:6;
   float side=area.x*.28f;V p=new V(-side,area.y*.5f-2.65f);if(CDoorNear(p,2.6f))p.x=side;if(CDoorNear(p,2.6f))p.x=0;
   // A wall tapestry/mural behind existing solids and every threat line. It cannot read as new usable cover.
   float size=area.x>20?4.4f:3.2f;var r=Image("CONVERGENCIA · oficio en la arquitectura",null,p,new V(size,size),0);r.sprite=CArchitecture(index);Fit(r,new V(size,size));convergenceFacades.Add(r);
   if(index==2){var fire=Image("CONVERGENCIA · tiro confirmado","NoSpark/Renacimiento/Art/Menu/spark_glow",p+new V(-.5f,-.78f),new V(1.2f,.5f),1);fire.color=new Color(.8f,.42f,.16f,.38f);convergenceAtlasWork.Add(fire);}
   if(index==3)for(int i=0;i<3;i++){var flow=CRect("caída de agua confirmada",p+new V(.85f,-.4f+i*.38f),new V(.055f,.24f),CWater,1);convergenceAtlasWork.Add(flow);}
  }
  void CTextile(V p,int variant){
   CLine("travesaño de secado",p+new V(-1.35f,.8f),p+new V(1.35f,.8f),.12f,CEdge);
   for(int i=0;i<3;i++){V at=p+new V((i-1)*.78f,0);Color c=i==variant%3?new Color(.57f,.47f,.37f):new Color(.39f,.48f,.47f);var r=CRect("lienzo colgado",at,new V(.67f,1.32f),c);CAnimate(r,at);for(int k=0;k<3;k++)CRect("pliegue de lienzo",at+new V((k-1)*.17f,0),new V(.025f,1.16f),new Color(.15f,.22f,.24f,.25f),6);CRect("remiendo",at+new V(.08f,-.3f),new V(.27f,.27f),CEdge,6);}
  }
  void CKiln(V p,int variant){
   CFrame(p,new V(2.3f,1.7f),CClay);for(int i=0;i<5;i++){float a=18+i*36;V q=p+new V(Mathf.Cos(a*Mathf.Deg2Rad),Mathf.Sin(a*Mathf.Deg2Rad))*.93f;CRect("dovela de horno",q,new V(.58f,.27f),i%2==0?CEdge:CClay,7,a+90);}
   for(int k=0;k<5;k++)CRect("reja de cámara",p+new V((k-2)*.25f,-.1f),new V(.055f,.95f),CStone,6);
   var ember=CRect("brasa al servicio",p+new V(0,-.52f),new V(1.45f,.13f),new Color(.9f,.42f,.16f),6);convergenceService.Add(ember);
   CRect("conducto de tiro",p+new V(variant%2==0?-.7f:.7f,1.25f),new V(.48f,.85f),CStone,4);CRect("boca de tiro",p+new V(variant%2==0?-.7f:.7f,1.68f),new V(.68f,.13f),CEdge,5);
  }
  void CGarden(V p,int variant){
   CFrame(p,new V(2.6f,1.7f),CEdge);for(int i=0;i<5;i++)CLine("costilla de invernadero",p+new V((i-2)*.52f,-.8f),p+new V((i-2)*.38f,.8f),.055f,CStone,6);
   for(int i=0;i<3;i++){V baseP=p+new V((i-1)*.7f,-.63f);CLine("raíz guiada",baseP,baseP+new V(.12f,.85f),.055f,CLeaf,6);for(int k=0;k<3;k++){float side=k%2==0?1:-1;var leaf=CRect("brote al riego",baseP+new V(.16f*side,.2f+k*.22f),new V(.38f,.13f),k==variant%3?CEdge:CLeaf,7,side*35);convergenceService.Add(leaf);}}
   CRect("bancal superior",p+new V(0,-.78f),new V(2.8f,.24f),CClay,7);
  }
  void CWheel(V p,int variant){
   CFrame(p,new V(2.7f,1.85f),CStone);var spokes=new GameObject("CONVERGENCIA · rueda del agua").transform;spokes.SetParent(root,false);spokes.position=UnityPhysics.ToUnity(p); // presentation transform only
   for(int i=0;i<8;i++){float a=i*45;V q=p+V.Rotate(V.right,a)*.7f;var r=CRect("álabe de rueda",q,new V(.54f,.14f),CEdge,7,a+90);r.transform.SetParent(spokes,true);}
   var axis=CRect("eje del agua",p,new V(.26f,.26f),CClay,8);axis.transform.SetParent(spokes,true);CAnimate(axis,p);
   for(int i=0;i<3;i++){V q=p+new V(-1.0f+i*.85f,-1.08f);var flow=CRect("agua en canal existente",q,new V(.53f,.055f),CWater,4);convergenceService.Add(flow);}
  }
  void CArchive(V p,int variant){
   CFrame(p,new V(2.55f,1.8f),CClay);for(int row=0;row<3;row++){CRect("balda de archivo",p+new V(0,-.65f+row*.53f),new V(2.5f,.10f),CEdge,6);for(int col=0;col<5;col++){V q=p+new V(-.98f+col*.48f,-.45f+row*.53f);CRect("legajo",q,new V(.36f,.36f),col==(variant+row)%5?new Color(.59f,.56f,.45f):CStone,6);CRect("marca del legajo",q+new V(0,.04f),new V(.18f,.035f),CInk,7);}}
   var slip=CRect("ficha en circulación",p+new V(-.8f,-1.02f),new V(.23f,.12f),CEdge,6);convergenceService.Add(slip);CAnimate(slip,p+new V(-.8f,-1.02f));
  }
  void CRelay(V p,int variant){
   CFrame(p,new V(2.7f,1.8f),CStone);for(int i=0;i<4;i++){V q=p+new V(-.95f+i*.63f,0);CRect("cámara de regulación",q,new V(.34f,1.15f),CEdge,6);CRect("ventana de regulación",q,new V(.16f,.88f),CInk,7);var contact=CRect("contacto local",q+new V(0,-.2f+(i%2)*.45f),new V(.24f,.1f),new Color(.55f,.69f,.64f),8);convergenceService.Add(contact);}
   for(int i=0;i<3;i++)CLine("bucle de distribución",p+new V(-1.1f+i*.8f,-1.0f),p+new V(-1.1f+i*.8f,-.85f),.08f,CEdge,4);
  }
  void CCostura(V p,int variant){
   CFrame(p,new V(2.75f,1.75f),CEdge);for(int i=0;i<8;i++)CLine("urdimbre",p+new V(-1.18f+i*.34f,-.78f),p+new V(-1.18f+i*.34f,.78f),.045f,i%2==0?CClay:CStone,6);
   for(int i=0;i<4;i++){V q=p+new V(0,-.55f+i*.36f);CRect("trama de paño",q,new V(2.5f,.11f),i==variant%4?CEdge:new Color(.38f,.43f,.42f),7);}
   CRect("lanzadera de oficio",p+new V(.2f,-.2f),new V(.74f,.16f),CEdge,8,20);
  }
  void CInlaidFloor(V area,int room){
   // Broad, low contrast materials below actor/shadow/hazard layers; no new collision silhouette.
   Color stone=new Color(.36f,.36f,.30f,.12f),joint=new Color(.04f,.07f,.08f,.16f);
   bool water=convergenceRegion=="Embalse",garden=convergenceRegion=="Vivero",cloth=convergenceRegion=="La Costura",archive=convergenceRegion=="Archivo";
   for(int row=-2;row<=2;row++)for(int col=-3;col<=3;col++){
    V p=new V(col*area.x/7f+(row%2)*.17f,row*area.y/6.3f);float length=area.x/7f-.16f;
    if(water){CRect("losa de cuenca",p,new V(length,area.y/6.3f-.13f),stone,-16);if(row%2==0)CRect("depósito mineral",p+new V(.2f,-.33f),new V(length*.7f,.06f),new Color(.61f,.64f,.55f,.12f),-15);}
    else if(garden){CRect("baldosa de invernadero",p,new V(length,area.y/6.3f-.16f),stone,-16);if((col+row+room)%3==0)CLine("raíz en junta",p+new V(-.6f,-.3f),p+new V(.45f,.25f),.035f,new Color(.14f,.26f,.18f,.21f),-15);}
    else if(cloth){CRect("mosaico de espiga",p,new V(length*.72f,.33f),stone,-16,(row+col)%2==0?25:-25);}
    else if(archive){CRect("baldosa de registro",p,new V(length,area.y/6.3f-.10f),stone,-16);CRect("incisión de balda",p+new V(0,.48f),new V(length*.7f,.035f),joint,-15);}
    else{CRect("cerámica de oficio",p,new V(length,area.y/6.3f-.12f),stone,-16);if((row+col+room)%4==0)CLine("reparación de junta",p+new V(-.5f,.22f),p+new V(.3f,-.28f),.04f,joint,-15);}
   }
  }
  void CSolidCraft(Box b,int variant){
   V size=new V(b.xMax-b.xMin,b.yMax-b.yMin),p=new V((b.xMin+b.xMax)*.5f,(b.yMin+b.yMax)*.5f);
   CRect("profundidad de sólido",p+new V(.09f,-.14f),size+new V(.06f,.10f),new Color(.02f,.04f,.05f,.5f),1);CRect("canto de sólido real",p+new V(0,size.y*.5f-.055f),new V(size.x,.11f),CEdge,7);
   int count=Mathf.Clamp(Mathf.FloorToInt(size.x/.65f),1,9);
   for(int i=0;i<count;i++){V at=p+new V((i-(count-1)*.5f)*Mathf.Min(.6f,size.x/count),0);float h=Mathf.Min(.36f,size.y*.45f);
    if(convergenceRegion=="Vivero"){CRect("tierra de bancal",at,new V(.48f,h),new Color(.20f,.25f,.18f),7);var leaf=CRect("hoja dentro del bancal",at,new V(.38f,.12f),CLeaf,8,(i%2==0?1:-1)*35);convergenceService.Add(leaf);}
    else if(convergenceRegion=="Archivo"){CRect("caja de fichas",at,new V(.42f,h),CStone,7);CRect("etiqueta de caja",at,new V(.19f,.045f),CEdge,8);}
    else if(convergenceRegion=="Fundicion"){CRect("pieza en enfriamiento",at,new V(.34f,h),i%3==variant%3?CClay:CEdge,7);}
    else if(convergenceRegion=="Embalse"){CRect("muesca de altura de agua",at,new V(.045f,h),CWater,7);}
    else if(convergenceRegion=="La Costura"||convergenceRegion=="Lavadero"||convergenceRegion=="Patio"){CRect("paño doblado sobre soporte",at,new V(.43f,h),i%2==0?CStone:CEdge,7);CRect("doblez",at,new V(.3f,.035f),CClay,8);}
   }
  }
  void BuildConvergence(){
   convergenceHidden.Clear();convergenceService.Clear();convergenceMotion.Clear();convergenceOrigins.Clear();convergenceEnemyCues.Clear();convergenceFacades.Clear();convergenceAtlasWork.Clear();convergenceCount=0;if(!ConvergenceActive)return;
   var s=host.Session;convergenceRegion=ExplorationMapView.District(s.State.Temporary.Space);V area=s.Combat.Room==null?new V(19,9):new V(26,14);int room=Array.FindIndex(s.Spaces,n=>n.Id==s.State.Temporary.Space);
   foreach(var r in root.GetComponentsInChildren<SpriteRenderer>())if(r.name.StartsWith("EVOLUCIÓN · prop-",StringComparison.Ordinal)||r.name.StartsWith("PULSO · trabajo ",StringComparison.Ordinal)||r.name=="EVOLUCIÓN · foco local")convergenceHidden.Add(r);
   CInlaidFloor(area,room);
   CFacade(area,room);
   // Architecture lives on north wall and exact existing solid faces. Door neighborhoods stay clear.
   for(int i=0;i<3;i++){V p=new V((-1+i)*area.x*.29f+(room%2==0?.25f:-.25f),area.y*.5f-1.05f);if(CDoorNear(p,2.0f))continue;int variant=room+i;
    if(convergenceRegion=="Patio"||convergenceRegion=="Lavadero")CTextile(p,variant);
    else if(convergenceRegion=="Fundicion")CKiln(p,variant);
    else if(convergenceRegion=="Vivero")CGarden(p,variant);
    else if(convergenceRegion=="Embalse")CWheel(p,variant);
    else if(convergenceRegion=="Archivo")CArchive(p,variant);
    else if(convergenceRegion=="La Costura")CCostura(p,variant);else CRelay(p,variant);
   }
   if(s.Combat.Room!=null)foreach(var b in s.Combat.Room.Solids)CSolidCraft(b,room);
   // Inlaid floor seams lead the eye, never look like new barriers or danger lanes.
   for(int side=-1;side<=1;side+=2)for(int i=0;i<5;i++){V p=new V(side*(area.x*.5f-.7f),(-2+i)*area.y*.15f);if(CDoorNear(p))continue;CRect("junta de borde",p,new V(.18f,.65f),new Color(.60f,.56f,.45f,.17f),-9);}
   for(int i=0;i<convergenceArc.Length;i++)convergenceArc[i]=CRect("arco de aguja cercana",V.zero,new V(.25f,.045f),CEdge,16);
   convergenceShaft=CRect("tensión de aguja",V.zero,new V(.6f,.05f),CEdge,16);convergenceTip=CRect("punta preparada",V.zero,new V(.13f,.13f),Warm,17,45);
   foreach(var e in s.Combat.Enemies){var bracket=CRect("recuperación del enemigo",e.Position,new V(.65f,.055f),CEdge,12);var tell=CRect("aviso por postura",e.Position,new V(.13f,.13f),Warm,14,45);convergenceEnemyCues.Add(Tuple.Create(e,bracket,tell));}
   TickConvergence();
  }
  bool CRestored(){var s=host.Session;return convergenceRegion=="Patio"||convergenceRegion=="Lavadero"?s.State.AirRestored:convergenceRegion=="Fundicion"?s.State.HeatRestored:convergenceRegion=="Embalse"?s.State.WaterRestored:convergenceRegion=="Vivero"?s.State.Irrigated:convergenceRegion=="Archivo"?s.State.ArchiveRestored:convergenceRegion=="La Costura"?WorldGraph.Has(s.State.Restorations,WorldGraph.CosturaRelay):s.State.FinalRestored;}
  void TickConvergence(){
   if(!ConvergenceActive)return;var s=host.Session;var c=s.Combat;bool restored=CRestored();foreach(var r in convergenceHidden)if(r)r.enabled=false;
   foreach(var r in convergenceFacades){Vector3 p=UnityPhysics.ToUnity(c.Player.Position);bool behind=r.bounds.Contains(new Vector3(p.x,p.y,r.bounds.center.z));r.color=new Color(restored?1:.76f,restored?1:.81f,restored?1:.80f,behind?.32f:1);}
   foreach(var r in convergenceAtlasWork)if(r)r.enabled=restored;
   foreach(var r in convergenceService)if(r)r.color=restored?(convergenceRegion=="Vivero"?new Color(.41f,.59f,.34f):convergenceRegion=="Embalse"?new Color(.4f,.65f,.65f):new Color(.86f,.61f,.32f)):new Color(.26f,.29f,.28f);
   for(int i=0;i<convergenceMotion.Count;i++){var r=convergenceMotion[i];V p=convergenceOrigins[i];float wave=restored&&!ReviewProfiles.ReducedMotion?Mathf.Round(Mathf.Sin(clock*1.5f+i)*2)/32f:0;if(convergenceRegion=="Embalse")r.transform.parent.localRotation=Quaternion.Euler(0,0,restored&&!ReviewProfiles.ReducedMotion?Mathf.Floor(clock*8)*3:0);else r.transform.position=UnityPhysics.ToUnity(p+new V(convergenceRegion=="Archivo"?wave*2:0,wave*.45f));}
   V aim=c.Player.Aim;float degrees=Mathf.Atan2(aim.y,aim.x)*Mathf.Rad2Deg;bool close=c.Needle.Kind==NeedleKind.Close,preparing=c.Needle.Phase==NeedlePhase.Preparation,impact=c.Needle.Phase==NeedlePhase.Impact;
   for(int i=0;i<convergenceArc.Length;i++){var r=convergenceArc[i];r.enabled=close&&(preparing||impact)&&!s.Defeated;if(!r.enabled)continue;float a=degrees-NeedleTuning.CloseHalfAngle+i*NeedleTuning.CloseHalfAngle*2/(convergenceArc.Length-1);V at=c.Player.Position+V.Rotate(V.right,a)*NeedleTuning.Range(NeedleKind.Close);r.transform.position=UnityPhysics.ToUnity(at);r.transform.rotation=Quaternion.Euler(0,0,a+90);r.color=impact?new Color(1,.88f,.57f,.85f):new Color(.85f,.73f,.49f,.35f);}
   float pull=preparing?1-c.Needle.Remaining/NeedleTuning.Preparation(c.Needle.Kind):0;convergenceShaft.enabled=convergenceTip.enabled=!s.Defeated;convergenceShaft.transform.position=UnityPhysics.ToUnity(c.Player.Position+aim*(.48f-pull*.16f));convergenceShaft.transform.rotation=Quaternion.Euler(0,0,degrees);Fit(convergenceShaft,new V(close?.62f:preparing?.76f:.45f,close?.065f:.035f));convergenceTip.transform.position=UnityPhysics.ToUnity(c.Player.Position+aim*(close?.8f:preparing?.89f:.7f));convergenceTip.color=preparing?Warm:new Color(.66f,.58f,.39f,.7f);
   foreach(var tuple in convergenceEnemyCues){var e=tuple.Item1;var bracket=tuple.Item2;var tell=tuple.Item3;bool opening=e.Role==EnemyRole.Quietud?e.AttackState==3:e.Role==EnemyRole.FurnaceBell||e.Role==EnemyRole.WaterPump||e.Role==EnemyRole.LoadDistributor?e.AttackState==3:e.AttackState==3&&e.Recovery>0;float width=e.Role==EnemyRole.Quietud?2.8f:Mathf.Max(.65f,e.Radius*2);bracket.enabled=e.Alive&&opening;bracket.transform.position=UnityPhysics.ToUnity(e.Position+new V(0,-e.Radius-.19f));Fit(bracket,new V(width,.08f));tell.enabled=e.Alive&&e.AttackState==1;tell.transform.position=UnityPhysics.ToUnity(e.Position+new V(0,e.Radius+.22f));tell.transform.localRotation=Quaternion.Euler(0,0,e.Role==EnemyRole.Marker?0:45);}
  }
 }
}
