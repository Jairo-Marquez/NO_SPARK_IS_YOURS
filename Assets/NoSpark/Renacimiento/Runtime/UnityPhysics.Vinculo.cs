using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class UnityPhysics
    {
        Transform vinculoRoot;BoxCollider2D panelCollider,returnCollider;
        public bool PanelSolid=>panelCollider&&panelCollider.enabled&&panelCollider.gameObject.activeInHierarchy;
        public bool ReturnSolid=>returnCollider&&returnCollider.enabled&&returnCollider.gameObject.activeInHierarchy;
        public void ConfigureVinculo(bool active)
        {
            if(!active){if(vinculoRoot)vinculoRoot.gameObject.SetActive(false);return;}
            if(!vinculoRoot){
                vinculoRoot=new GameObject("V01 · cámara de regulación").transform;
                vinculoRoot.SetParent(cart.parent,false);
                AddSolid("V01 · límite superior",new V(.4f,3.55f),new V(3,.16f));
                AddSolid("V01 · límite inferior",new V(.4f,.35f),new V(3,.16f));
                AddSolid("V01 · límite interior",new V(1.85f,1.95f),new V(.16f,3.35f));
                AddSolid("V01 · unión",new V(-1,2.125f),new V(.18f,.15f));
                panelCollider=AddSolid("V01 · panel físico",VinculoMechanism.PanelPosition,VinculoMechanism.PanelSize);
                returnCollider=AddSolid("V01 · retorno físico",VinculoMechanism.ReturnPosition,VinculoMechanism.ReturnSize);
            }
            vinculoRoot.gameObject.SetActive(true);Physics2D.SyncTransforms();
        }
        BoxCollider2D AddSolid(string name,V p,V size)
        {
            var go=new GameObject(name);go.transform.SetParent(vinculoRoot,false);go.transform.position=ToUnity(p);
            go.AddComponent<SolidTag>();var box=go.AddComponent<BoxCollider2D>();box.size=ToUnity(size);return box;
        }
        public void SyncVinculo(VinculoMechanism mechanism)
        {
            if(!panelCollider)return;
            panelCollider.enabled=mechanism.Solid;returnCollider.enabled=!mechanism.ReturnOpen;Physics2D.SyncTransforms();
        }
    }
}
