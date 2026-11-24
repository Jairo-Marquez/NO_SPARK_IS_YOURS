using UnityEngine;
namespace NoSpark.Renacimiento.Unity {
 public sealed partial class R04Presentation {
  void BuildContactEdges(){
   if(!host.Session.Costura)return;
   // Full opaque contact faces have no transparent atlas inset. Historical architectural art stays behind them.
   // They project the actual four BoxCollider2D footprints; no player clamp, teleport or invisible outer fence.
   foreach(var name in new[]{"Oeste","Este","Norte","Sur"})foreach(var solid in host.GetComponentsInChildren<SolidTag>())if(solid.name==name){
    var collider=solid.GetComponent<BoxCollider2D>();var b=collider.bounds;
    var face=Image("TRAMA3 · contacto visible · "+name,null,UnityPhysics.ToDomain(b.center),new V(b.size.x,b.size.y),16);face.color=new Color(.43f,.36f,.28f);
    bool horizontal=b.size.x>b.size.y;var seam=Image("TRAMA3 · unión del borde · "+name,null,UnityPhysics.ToDomain(b.center),horizontal?new V(b.size.x,.07f):new V(.07f,b.size.y),17);seam.color=new Color(.74f,.62f,.43f);
   }
  }
 }
}
