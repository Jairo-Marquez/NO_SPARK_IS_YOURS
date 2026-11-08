using UnityEngine;
using NoSpark.StageA;
namespace NoSpark.H20Presentation
{
    public sealed class H20ActorAccent : MonoBehaviour
    {
        EnemyActor actor;
        SpriteRenderer dust;
        float health,until;
        public void Bind(EnemyActor source)
        {
            if(actor)return;actor=source;health=source.Health;
            var sprite=H20LayerSet.Load("impact_dust");if(!sprite)return;
            var go=new GameObject("H20 · polvo cosmético");go.transform.SetParent(transform,false);
            dust=go.AddComponent<SpriteRenderer>();dust.sprite=sprite;dust.sortingOrder=9;
            var inherited=source.GetComponentInChildren<SpriteRenderer>();if(inherited)dust.sharedMaterial=inherited.sharedMaterial;
            go.transform.localScale=Vector3.one*(1.2f/sprite.bounds.size.x);dust.enabled=false;
        }
        void LateUpdate()
        {
            if(!actor || !dust)return;
            if(actor.Health<health)until=Time.unscaledTime+.2f;
            health=actor.Health;
            dust.enabled=actor.Alive && Time.unscaledTime<until;
            if(dust.enabled)
            {
                float t=Mathf.Clamp01((until-Time.unscaledTime)/.2f);
                var c=Color.white;c.a=ReadableUI.ReduceFlashes ? .5f : t*.65f;dust.color=c;
            }
        }
        void OnDisable(){if(dust)dust.enabled=false;}
        void OnDestroy(){if(dust)Destroy(dust.gameObject);}
    }
}
