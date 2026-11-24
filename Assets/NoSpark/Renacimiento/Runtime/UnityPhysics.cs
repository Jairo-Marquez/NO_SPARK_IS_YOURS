using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed class SolidTag:MonoBehaviour {}
    // Port of StagePhysics sweeps/sliding only. No old type or assembly dependency.
    public sealed partial class UnityPhysics:IWorldPhysics,IVinculoPhysics
    {
        readonly RaycastHit2D[] hits=new RaycastHit2D[64];readonly Transform cart;
        public UnityPhysics(Transform cart){this.cart=cart;}
        public static V ToDomain(Vector2 p)=>new V(p.x,p.y);
        public static Vector2 ToUnity(V p)=>new Vector2(p.x,p.y);
        int Cast(V p,float r,V dir,float distance)=>Physics2D.CircleCast(ToUnity(p),r,ToUnity(dir),new ContactFilter2D{useTriggers=false,useLayerMask=false,useDepth=false},hits,distance);
        public V Move(V origin,float radius,V delta)
        {
            V position=origin;
            for(int step=0;step<3&&delta.sqrMagnitude>1e-7f;step++){
                float length=delta.magnitude,allowed=length;V normal=V.zero;int count=Cast(position,radius,delta/length,length+.01f);
                for(int i=0;i<count;i++){
                    var c=hits[i].collider;if(!c.GetComponent<SolidTag>()||hits[i].distance>allowed+.01f)continue;
                    if(hits[i].distance==0&&c is BoxCollider2D){V outward=position-ToDomain(c.ClosestPoint(ToUnity(position)));if(outward.sqrMagnitude>0&&V.Dot(delta,outward)>=0)continue;}
                    allowed=N.Max(0,hits[i].distance-.01f);normal=ToDomain(hits[i].normal);
                }
                position+=delta.normalized*N.Min(length,allowed);if(normal.sqrMagnitude==0)break;
                V rest=delta.normalized*(length-N.Min(length,allowed));delta=rest-normal*N.Min(0,V.Dot(rest,normal));
            }return position;
        }
        public float? SolidEntry(V from,V to,float radius)
        {
            var d=to-from;if(d.magnitude<1e-7f)return null;float best=float.PositiveInfinity;
            int count=Cast(from,radius,d.normalized,d.magnitude);for(int i=0;i<count;i++)if(hits[i].collider.GetComponent<SolidTag>())best=N.Min(best,hits[i].distance/d.magnitude);
            return float.IsPositiveInfinity(best)?(float?)null:best;
        }
        public bool Visible(V from,V to)=>!SolidEntry(from,to,.01f).HasValue;
        public bool ReceiverVisible(V from,V to,bool cartTarget)
        {
            V d=to-from;int count=Cast(from,.01f,d.normalized,d.magnitude);Collider2D first=null;float nearest=float.PositiveInfinity;
            for(int i=0;i<count;i++)if(hits[i].collider.GetComponent<SolidTag>()&&hits[i].distance<nearest){first=hits[i].collider;nearest=hits[i].distance;}
            // The receiver's own body is a valid endpoint, never an exception for intervening cover.
            return !first||(cartTarget&&first.transform==cart);
        }
        public void SetCart(V p,V size){if(!cart)return;cart.gameObject.SetActive(size.x>0&&size.y>0);if(!cart.gameObject.activeSelf)return;cart.position=ToUnity(p);cart.localScale=new Vector3(size.x,size.y,1);Physics2D.SyncTransforms();}
    }
}
