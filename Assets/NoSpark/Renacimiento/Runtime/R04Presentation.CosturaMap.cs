using System;
using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity {
 public sealed partial class R04Presentation {
  string costuraMapFocus="";float costuraMapZoom=1;Vector2 costuraMapPan,costuraDetailScroll;bool costuraMapDragging,costuraCenterFocus;Vector2 costuraLastMouse;
  List<string> CosturaKnown(){var a=new List<string>();foreach(var n in host.Session.Spaces)if(ExplorationMapView.Known(host.Session,n.Id))a.Add(n.Id);return a;}
  void HandleCosturaMap(){
   var a=CosturaKnown();if(a.Count==0)return;if(!a.Contains(costuraMapFocus))costuraMapFocus=host.Session.State.Temporary.Space;int i=a.IndexOf(costuraMapFocus);
   if(host.Input.UINext)i=(i+1)%a.Count;if(host.Input.UIPrevious)i=(i+a.Count-1)%a.Count;
   if(costuraMapFocus!=a[i]){costuraMapFocus=a[i];costuraCenterFocus=true;}
   if(host.Input.UIAdjust!=0)costuraMapZoom=Mathf.Clamp(costuraMapZoom+host.Input.UIAdjust*.25f,1,3);
   if(host.Input.MapToggle||host.Input.UIBack)SetMap(false);
  }
  static void MapFill(Rect r,Color color){Color old=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
  static void MapFrame(Rect r,Color color,float size=2){MapFill(new Rect(r.x,r.y,r.width,size),color);MapFill(new Rect(r.x,r.yMax-size,r.width,size),color);MapFill(new Rect(r.x,r.y,size,r.height),color);MapFill(new Rect(r.xMax-size,r.y,size,r.height),color);}
  void DrawCosturaMap(float width,float height){
   var s=host.Session;Panel(new Rect(12,96,width-24,height-108));FinalLabel(new Rect(30,105,width-210,38),"La ciudad · habitaciones y pasos",true);
   var b=new GUIStyle(button){fontSize=Mathf.RoundToInt(16*ReviewProfiles.TextScale),wordWrap=false,alignment=TextAnchor.MiddleCenter,padding=new RectOffset(3,3,2,2)};
   if(GUI.Button(new Rect(width-165,106,135,38),"Cerrar · M",b))SetMap(false);
   FinalLabel(new Rect(30,149,width-60,30),"M actual   ·   claro: visitada   ·   oscuro: conocida   ·   × puerta cerrada   ·   B banco / T taller / G guardián / S servicio");
   var known=CosturaKnown();if(!known.Contains(costuraMapFocus))costuraMapFocus=s.State.Temporary.Space;
   float sidebar=Mathf.Min(360,width*.29f);Rect area=new Rect(30,190,width-sidebar-72,height-288),card=new Rect(width-sidebar-24,190,sidebar-6,height-211);
   MapFill(area,new Color(.025f,.035f,.039f));MapFrame(area,new Color(.16f,.21f,.21f),1);
   Vector2 min=new Vector2(float.MaxValue,float.MaxValue),max=-min;
   foreach(string id in known){var p=CosturaRoomMap.Slot(id);min=Vector2.Min(min,p);max=Vector2.Max(max,p);}
   Vector2 span=max-min+new Vector2(2,2);float cell=Mathf.Min(98,Mathf.Min(area.width/span.x,area.height/span.y))*costuraMapZoom,roomSize=cell*.72f;
   var positions=new Dictionary<string,Vector2>();Vector2 middle=(min+max)*.5f;
   if(costuraCenterFocus){costuraMapPan=-(CosturaRoomMap.Slot(costuraMapFocus)-middle)*cell;costuraCenterFocus=false;}
   foreach(var id in known)positions[id]=area.size*.5f+(CosturaRoomMap.Slot(id)-middle)*cell+costuraMapPan;
   GUI.BeginGroup(area);
   foreach(string id in known){
    Vector2 p=positions[id];bool current=id==s.State.Temporary.Space,visited=ExplorationMapView.Visited(s,id),focus=id==costuraMapFocus;
    var rect=new Rect(p.x-roomSize/2,p.y-roomSize/2,roomSize,roomSize);
    MapFill(rect,current?new Color(.27f,.83f,.75f):visited?new Color(.68f,.66f,.54f):new Color(.11f,.14f,.15f));
    MapFrame(rect,focus?Color.white:current?Cyan:visited?new Color(.8f,.77f,.62f):new Color(.23f,.27f,.27f),focus?3:1);
    var label=new GUIStyle(b){fontSize=Mathf.RoundToInt(Mathf.Clamp(roomSize*.4f,15,30))};label.normal.textColor=current||visited?new Color(.03f,.05f,.05f):Color.gray;
    GUI.Label(rect,CosturaRoomMap.Symbol(s,id),label);
    if(GUI.Button(rect,new GUIContent("",ExplorationMapView.Label(s,id)),GUIStyle.none))costuraMapFocus=id;
   }
   foreach(var e in s.Connections){
    if(!positions.ContainsKey(e.From)||!positions.ContainsKey(e.To)||ExplorationMapView.Hidden(e,s)||!ExplorationMapView.Visited(s,e.From))continue;
    Vector2 direction=CosturaRoomMap.DoorDirection(e),p=positions[e.From];bool open=s.RouteOpen(e);float lane=e.Door.y!=0?e.Door.x/13:e.Door.y/7;
    Vector2 side=new Vector2(-direction.y,direction.x)*lane*roomSize*.32f;
    bool joined=CosturaRoomMap.Adjacent(e);float length=joined?(cell-roomSize)*.5f+1:Mathf.Min(12,cell*.18f);
    Vector2 center=p+direction*(roomSize*.5f+length*.5f)+side;Rect door=direction.x!=0?new Rect(center.x-length*.5f,center.y-4,length,8):new Rect(center.x-4,center.y-length*.5f,8,length);
    MapFill(door,open?new Color(.63f,.67f,.59f):new Color(.29f,.28f,.25f));
    if(!open){var marker=new GUIStyle(b){fontSize=13};GUI.Label(new Rect(center.x-9,center.y-9,18,18),"×",marker);}
    else if(!joined)MapFrame(door,new Color(.78f,.77f,.65f),1);
    var target=new Rect(center.x-10,center.y-10,20,20);if(GUI.Button(target,new GUIContent("",WorldGraph.Direction(e)+" · "+ExplorationMapView.Label(s,e.To)),GUIStyle.none)){costuraMapFocus=e.To;costuraCenterFocus=true;}
   }
   GUI.EndGroup();
   var ev=Event.current;if(ev.type==EventType.ScrollWheel&&area.Contains(ev.mousePosition)){costuraMapZoom=Mathf.Clamp(costuraMapZoom-ev.delta.y*.08f,1,3);ev.Use();}
   if(ev.type==EventType.MouseDown&&ev.button==0&&area.Contains(ev.mousePosition)){costuraMapDragging=true;costuraLastMouse=ev.mousePosition;}
   if(ev.type==EventType.MouseDrag&&costuraMapDragging){costuraMapPan+=ev.mousePosition-costuraLastMouse;costuraLastMouse=ev.mousePosition;ev.Use();}if(ev.type==EventType.MouseUp)costuraMapDragging=false;
   Panel(card);float cx=card.x+12,cw=card.width-24;var roomTitle=new GUIStyle(title){fontSize=Mathf.RoundToInt(20*ReviewProfiles.TextScale)};GUI.Label(new Rect(cx,card.y+8,cw,70),ExplorationMapView.Label(s,costuraMapFocus).Replace("\n"," · "),roomTitle);
   FinalLabel(new Rect(cx,card.y+83,cw,52),costuraMapFocus==s.State.Temporary.Space?"Miga está aquí":ExplorationMapView.Visited(s,costuraMapFocus)?"Habitación visitada":"Conocida · todavía sin visitar");
   Rect detail=new Rect(cx,card.y+143,cw,card.height-151);int count=0;foreach(var e in s.Connections)if(e.From==costuraMapFocus&&!ExplorationMapView.Hidden(e,s)&&positions.ContainsKey(e.To)&&ExplorationMapView.Visited(s,e.From))count++;
   costuraDetailScroll=GUI.BeginScrollView(detail,costuraDetailScroll,new Rect(0,0,cw-20,Mathf.Max(detail.height-4,count*88)));int row=0;
   foreach(var e in s.Connections)if(e.From==costuraMapFocus&&!ExplorationMapView.Hidden(e,s)&&positions.ContainsKey(e.To)&&ExplorationMapView.Visited(s,e.From)){
    string name=ExplorationMapView.Visited(s,e.To)?WorldGraph.Label(e.To):"Sala sin visitar";var style=new GUIStyle(b){wordWrap=true,fontSize=Mathf.RoundToInt(15*ReviewProfiles.TextScale)};
    if(GUI.Button(new Rect(0,row*88,cw-24,53),WorldGraph.Direction(e)+" · "+name,style)){costuraMapFocus=e.To;costuraCenterFocus=true;}
    GUI.Label(new Rect(3,row*88+55,cw-30,30),s.RouteOpen(e)?"Puerta abierta":ExplorationMapView.Requirement(e),small);row++;
   }GUI.EndScrollView();
   float y=height-82;if(GUI.Button(new Rect(30,y,114,38),"Ajustar",b)){costuraMapZoom=1;costuraMapPan=Vector2.zero;}
   if(GUI.Button(new Rect(152,y,114,38),"Miga",b)){costuraMapFocus=s.State.Temporary.Space;costuraCenterFocus=true;}
   if(GUI.Button(new Rect(274,y,45,38),"−",b))costuraMapZoom=Mathf.Max(1,costuraMapZoom-.25f);if(GUI.Button(new Rect(325,y,45,38),"+",b))costuraMapZoom=Mathf.Min(3,costuraMapZoom+.25f);
   FinalLabel(new Rect(388,y,width-sidebar-445,44),"Rueda: zoom · arrastra: desplazar\n↑↓: habitación · ←→: zoom");
   FinalLabel(new Rect(30,height-38,width-60,25),"Las puertas de borde enlazan sectores: selecciónalas para ver su destino. No hay viaje rápido.");
  }
 }
}
