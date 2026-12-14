using UnityEngine;
using Unity.Profiling;
namespace NoSpark.Renacimiento.Unity
{
    public sealed class SolidTag:MonoBehaviour {}
    // Port of StagePhysics sweeps/sliding only. No old type or assembly dependency.
    public sealed partial class UnityPhysics:IWorldPhysics,IVinculoPhysics,IProjectileSurfacePhysics,IVigiliaMirrorPhysics,IAtrioDynamicPhysics,ISecondFoundryEncounter,IAdvancedEcho,IAdvancedRicochet,ICasaTurnos,IRegulationEncounter
    {
        readonly RaycastHit2D[] hits=new RaycastHit2D[64];readonly Transform cart;
        readonly Transform solidRoot;
        public bool CompasEnabled => FoundryExpeditionReview.RenacerCompasSelected;
        public bool DoubleEchoEnabled => FoundryExpeditionReview.RenacerR13Selected || RicochetSweepEnabled;
        public bool RicochetSweepEnabled => FoundryExpeditionReview.RenacerSweepSelected;
        public bool CasaTurnosEnabled => FoundryExpeditionReview.RenacerTurnosSelected;
        public bool RegulationEncounterEnabled => FoundryExpeditionReview.RenacerR16Selected;
        public UnityPhysics(Transform cart, Transform solidRoot=null)
        {
            this.cart=cart;
            this.solidRoot=solidRoot ? solidRoot : cart ? cart.parent : null;
        }
        public static V ToDomain(Vector2 p)=>new V(p.x,p.y);
        public static Vector2 ToUnity(V p)=>new Vector2(p.x,p.y);
        internal const string SpatialCastMarkerName = "NoSpark.Physics.CircleCast";
        static readonly ProfilerMarker SpatialCastMarker = new ProfilerMarker(SpatialCastMarkerName);
        int Cast(V p,float r,V dir,float distance)
        {
            using var sample = SpatialCastMarker.Auto();
            return Physics2D.CircleCast(ToUnity(p),r,ToUnity(dir),new ContactFilter2D{useTriggers=false,useLayerMask=false,useDepth=false},hits,distance);
        }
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

        public SolidSurfaceContact? ProjectileSolidEntry(V from,V to,float radius,SolidSurfaceContact? departure=null)
        {
            const float contactTolerance = .00001f;
            V delta = to - from;
            float length = delta.magnitude;
            if (length < 1e-7f) return null;
            float contactSkin = Physics2D.defaultContactOffset + contactTolerance;
            V direction = delta / length;
            V normal = V.zero, corner = V.zero;
            Collider2D surface = null, cornerSurface = null;
            float best = float.PositiveInfinity;
            int count = Cast(from, radius, direction, length);
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                Collider2D collider = hit.collider;
                if (hit.distance > best + contactTolerance || !collider.GetComponent<SolidTag>()) continue;
                if (hit.distance <= contactSkin && departure.HasValue)
                {
                    var previous = departure.Value;
                    if ((Equals(collider,previous.Surface) && V.Dot(direction,previous.Normal) >= -contactTolerance) ||
                        (Equals(collider,previous.CornerSurface) && V.Dot(direction,previous.CornerNormal) >= -contactTolerance))
                        continue;
                }
                V face = ToDomain(hit.normal).normalized;
                if (hit.distance <= contactTolerance)
                {
                    // The shape cast can finish within its contact skin. ClosestPoint
                    // distinguishes that boundary from an initial overlap in the solid.
                    V outward = from - ToDomain(collider.ClosestPoint(ToUnity(from)));
                    if (outward.sqrMagnitude < 1e-10f || outward.magnitude < radius - 2*contactSkin)
                        return new SolidSurfaceContact(0, V.zero);
                    face = outward.normalized;
                }
                if (V.Dot(direction, face) >= -contactTolerance) continue;
                if (hit.distance < best - contactTolerance)
                {
                    normal = face;
                    surface = collider;
                    corner = V.zero;
                    cornerSurface = null;
                }
                else if (V.Dot(normal, face) < .9999f)
                {
                    if (PrecedesSurface(face, normal, direction))
                    {
                        corner = normal;
                        cornerSurface = surface;
                        normal = face;
                        surface = collider;
                    }
                    else if (corner.sqrMagnitude == 0 || PrecedesSurface(face, corner, direction))
                    {
                        corner = face;
                        cornerSurface = collider;
                    }
                }
                best = N.Min(best, hit.distance);
            }
            return float.IsPositiveInfinity(best) ? null :
                new SolidSurfaceContact(N.Min(1,best/length),normal,corner,surface,cornerSurface);
        }

        static bool PrecedesSurface(V a, V b, V direction)
        {
            float incidence = V.Dot(a - b, direction);
            if (N.Abs(incidence) > .00001f) return incidence < 0;
            return a.x < b.x || a.x == b.x && a.y < b.y;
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
