using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class UnityPhysics:IExpansionPhysics
    {
        BoxCollider2D expansionBarrier;
        public void ExpansionBarrier(bool enabled){
            if(enabled&&!expansionBarrier){var go=new GameObject("TRAMA · compuerta física");go.transform.SetParent(cart.parent,false);go.transform.position=ToUnity(new V(9.5f,0));go.AddComponent<SolidTag>();expansionBarrier=go.AddComponent<BoxCollider2D>();expansionBarrier.size=new Vector2(.6f,14);}
            if(expansionBarrier)expansionBarrier.enabled=enabled;Physics2D.SyncTransforms();
        }
    }
}
