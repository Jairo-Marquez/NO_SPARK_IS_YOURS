using UnityEngine;
namespace NoSpark.Renacimiento.Unity {
 public sealed partial class UnityPhysics:ICosturaPhysics {
  Transform costuraScreen,northNiche,southNiche;
  Transform CosturaSolid(string name){var o=new GameObject(name);if(cart)o.transform.SetParent(cart.parent,false);o.AddComponent<SolidTag>();o.AddComponent<BoxCollider2D>();return o.transform;}
  public void SetCosturaScreen(V center,V size,bool active){if(!costuraScreen&&active)costuraScreen=CosturaSolid("Costura · huella de pantalla");if(!costuraScreen)return;costuraScreen.gameObject.SetActive(active);costuraScreen.position=ToUnity(center);costuraScreen.localScale=new Vector3(size.x,size.y,1);Physics2D.SyncTransforms();}
  public void SetCosturaNiches(int priority,bool active){
   if(!northNiche&&active){northNiche=CosturaSolid("Costura · cierre nicho moldes");southNiche=CosturaSolid("Costura · cierre nicho telas");}
   if(!northNiche)return;northNiche.position=ToUnity(new V(-7,3.6f));southNiche.position=ToUnity(new V(-7,-3.6f));northNiche.localScale=southNiche.localScale=new Vector3(3,.35f,1);
   northNiche.gameObject.SetActive(active&&priority!=1);southNiche.gameObject.SetActive(active&&priority!=2);Physics2D.SyncTransforms();
  }
 }
}
