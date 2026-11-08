using UnityEngine;
using NoSpark.StageA;
using NoSpark.H18Gameplay;
namespace NoSpark.H20Presentation
{
    // One owned layer root at a time. All renderers live on children without physics.
    public sealed class H20LayerSet : MonoBehaviour
    {
        GameObject root;
        string current;
        Transform currentParent;
        bool wasRestored,wasDepotVisible,wasDepotOpen;
        SpriteRenderer edge, service, depot, leaf;
        Color edgeColor;
        Vector3 depotOrigin;
        float depotOpenedAt=-1;
        public GameObject VisualRoot=>root;
        public bool SetContext(Transform parent,string id,Material material,bool restored,bool depotVisible,bool depotOpen)
        {
            if(!parent){Clear();return false;}
            if(currentParent==parent && current==id && wasRestored==restored && wasDepotVisible==depotVisible && wasDepotOpen==depotOpen)return root!=null;
            Clear();current=id;currentParent=parent;wasRestored=restored;wasDepotVisible=depotVisible;wasDepotOpen=depotOpen;
            var sprite=Load("atmosphere_"+id);if(!sprite)return false;
            root=new GameObject("H20 · capas propias");root.transform.SetParent(parent,false);
            edge=Make(sprite,"Borde ambiental",Vector2.zero,new Vector2(19,7.6f),-70,material);edgeColor=edge.color;
            if(id=="vivero")leaf=Optional("leaf_drift","Follaje marginal",new Vector2(-7.5f,3),new Vector2(1,.5f),-65,material);
            if(restored && id=="refuge")service=Optional("service_shimmer","Servicio confirmado",new Vector2(-7,2.8f),Vector2.one*.6f,4,material);
            if(depotVisible)
            {
                depot=Optional("depot_brackets","Marco depósito",GardenOperation.Depot,Vector2.one*1.3f,7,material);
                if(depot) { depotOrigin=depot.transform.localPosition;depotOpenedAt=depotOpen?Time.unscaledTime:-1; }
            }
            return true;
        }
        public static Sprite Load(string id)
        {try{return Resources.Load<Sprite>("NoSpark/H20Presentation/"+id);}catch(UnityException){return null;}}
        SpriteRenderer Optional(string id,string name,Vector2 position,Vector2 size,int order,Material material)
        {var sprite=Load(id);return sprite?Make(sprite,name,position,size,order,material):null;}
        SpriteRenderer Make(Sprite sprite,string name,Vector2 position,Vector2 size,int order,Material material)
        {
            var go=new GameObject("H20 · "+name);go.transform.SetParent(root.transform,false);go.transform.localPosition=position;
            go.transform.localScale=new Vector3(size.x/sprite.bounds.size.x,size.y/sprite.bounds.size.y,1);
            var renderer=go.AddComponent<SpriteRenderer>();renderer.sprite=sprite;renderer.sortingOrder=order;
            if(material)renderer.sharedMaterial=material;return renderer;
        }
        void Update()
        {
            if(!root)return;
            bool reduced=ReadableUI.ReduceFlashes;
            if(edge) { var c=edgeColor;c.a*=reduced?1:.96f+.04f*Mathf.Sin(Time.unscaledTime*.45f);edge.color=c; }
            if(service) { var c=Color.white;c.a=reduced ? .7f : .7f+.06f*Mathf.Sin(Time.unscaledTime*.65f);service.color=c; }
            if(leaf)leaf.transform.localPosition=new Vector3(-7.5f+(reduced?0:.04f*Mathf.Sin(Time.unscaledTime*.4f)),3,0);
            if(depot)depot.transform.localPosition=depotOrigin+Vector3.up*(reduced || depotOpenedAt<0?0:.035f*Mathf.Sin(Mathf.Clamp01((Time.unscaledTime-depotOpenedAt)/.3f)*Mathf.PI));
        }
        public void Clear()
        {if(root) {root.SetActive(false);Destroy(root);}root=null;current=null;currentParent=null;edge=service=depot=leaf=null;}
        void OnDisable(){Clear();}
    }
}
