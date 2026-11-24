using System;
using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity {
 public sealed partial class R04Presentation {
  readonly List<SpriteRenderer> convergenceSurfaces=new List<SpriteRenderer>();
  Sprite CSurface(int index){string key="convergence-surface-"+index;if(assets.TryGetValue(key,out var sprite))return sprite;var atlas=TravesiaProfile.Load<Texture2D>("NoSpark/Renacimiento/Convergencia/surface-atlas");if(!atlas)throw new InvalidOperationException("Missing regional surface atlas");int col=index%4,row=index/4;float x0=Mathf.Round(col*atlas.width/4f),x1=Mathf.Round((col+1)*atlas.width/4f),y0=Mathf.Round((1-row)*atlas.height/2f),y1=Mathf.Round((2-row)*atlas.height/2f);sprite=Sprite.Create(atlas,new Rect(x0+1,y0+1,x1-x0-2,y1-y0-2),new Vector2(.5f,.5f),220,0,SpriteMeshType.FullRect);assets[key]=sprite;transient.Add(sprite);return sprite;}
  void CSurfaceFace(V p,V size,int index){var r=Image("CONVERGENCIA · superficie de cobertura real",null,p,size,6);r.sprite=CSurface(index);r.drawMode=SpriteDrawMode.Tiled;r.size=new Vector2(size.x,size.y);r.transform.localScale=Vector3.one;convergenceSurfaces.Add(r);}
  void BuildConvergenceSurfaces(){
   convergenceSurfaces.Clear();if(!ConvergenceActive)return;var s=host.Session;int index=convergenceRegion=="Patio"?0:convergenceRegion=="Lavadero"?1:convergenceRegion=="Fundicion"?2:convergenceRegion=="Embalse"?3:convergenceRegion=="Vivero"?4:convergenceRegion=="Archivo"?5:convergenceRegion=="La Costura"?7:6;
   // Replace generic cover tops, preserving already authored archive furniture and every exact collider footprint.
   if(index!=5){
    foreach(var r in root.GetComponentsInChildren<SpriteRenderer>())if(r.name=="EVOLUCIÓN · solid"||r.name=="CONVERGENCIA · tierra de bancal"||r.name=="CONVERGENCIA · hoja dentro del bancal"||r.name=="CONVERGENCIA · pieza en enfriamiento"||r.name=="CONVERGENCIA · paño doblado sobre soporte"||r.name=="CONVERGENCIA · doblez"||r.name=="CONVERGENCIA · muesca de altura de agua")convergenceHidden.Add(r);
    if(s.Combat.Room!=null)foreach(var b in s.Combat.Room.Solids)CSurfaceFace(new V((b.xMin+b.xMax)*.5f,(b.yMin+b.yMax)*.5f),new V(b.xMax-b.xMin,b.yMax-b.yMin),index);
    else foreach(var tag in host.GetComponentsInChildren<SolidTag>())if(tag.name=="Cobertura norte"||tag.name=="Cobertura sur"){var box=tag.GetComponent<Collider2D>().bounds;CSurfaceFace(new V(box.center.x,box.center.y),new V(box.size.x,box.size.y),index);}
   }
   TickConvergenceSurfaces();
  }
  void TickConvergenceSurfaces(){if(!ConvergenceActive)return;foreach(var r in convergenceSurfaces)r.color=convergenceRegion=="Vivero"&&!host.Session.State.Irrigated?new Color(.82f,.58f,.43f):Color.white;}
 }
}
