using System;
namespace NoSpark.Renacimiento
{
    public enum PulseForm { Original, Fan, Wedge }
    // Immutable analytic sector. Collision radius is the Minkowski expansion of this volume.
    // No actors, clock, casts, projectile or authority are implemented here.
    public sealed class PulseSector
    {
        public readonly V Origin,Direction;
        public readonly float Range,HalfAngle;
        readonly V a,b;
        public PulseSector(V origin,V direction,float range,float degrees)
        {
            if(direction.sqrMagnitude<.000001f || range<=0 || degrees<=0 || degrees>180)throw new ArgumentOutOfRangeException();
            Origin=origin;Direction=direction.normalized;Range=range;HalfAngle=degrees*.5f;
            float radians=HalfAngle*N.Deg2Rad;
            a=new V(N.Cos(radians),N.Sin(radians))*Range;b=new V(a.x,-a.y);
        }
        V Local(V p){V d=p-Origin;return new V(V.Dot(d,Direction),V.Dot(d,V.Perpendicular(Direction)));}
        static float SegmentDistance(V p,V edge)
        {return V.Distance(p,edge*N.Clamp01(V.Dot(p,edge)/edge.sqrMagnitude));}
        public bool Contains(V point,float radius)
        {
            var p=Local(point);float length=p.magnitude;
            if(length<.000001f)return true;
            bool angular=p.x/length>=N.Cos(HalfAngle*N.Deg2Rad)-.000001f;
            float distance=angular?N.Max(0,length-Range):N.Min(SegmentDistance(p,a),SegmentDistance(p,b));
            return distance<=radius+.000001f;
        }
        public float? Entry(V from,V to,float radius)
        {
            if(Contains(from,radius))return 0;
            V start=Local(from),delta=Local(to)-start;if(delta.sqrMagnitude<.00000001f)return null;
            float best=float.PositiveInfinity;
            Action<float> candidate=t=>{if(t>=-.000001f && t<=1.000001f && t<best && Contains(V.Lerp(from,to,N.Clamp01(t)),radius+.00001f))best=N.Clamp01(t);};
            Circle(start,delta,V.zero,Range+radius,candidate);
            Circle(start,delta,V.zero,radius,candidate);
            foreach(var edge in new[]{a,b})
            {
                Circle(start,delta,edge,radius,candidate);
                V normal=V.Perpendicular(edge.normalized);float rate=V.Dot(delta,normal);
                if(N.Abs(rate)<.0000001f)continue;
                foreach(float sign in new[]{-1f,1f})
                {
                    float t=(sign*radius-V.Dot(start,normal))/rate;
                    float along=V.Dot(start+delta*t,edge.normalized);
                    if(along>=-.000001f && along<=Range+.000001f)candidate(t);
                }
            }
            return float.IsPositiveInfinity(best)?(float?)null:best;
        }
        static void Circle(V start,V delta,V center,float radius,Action<float> candidate)
        {
            V q=start-center;float aa=delta.sqrMagnitude,bb=2*V.Dot(q,delta),cc=q.sqrMagnitude-radius*radius;
            float discriminant=bb*bb-4*aa*cc;if(discriminant<-.000001f)return;
            float d=N.Sqrt(N.Max(0,discriminant));candidate((-bb-d)/(2*aa));candidate((-bb+d)/(2*aa));
        }
        public float Exit(V from,V to,float radius)
        {
            if(Contains(to,radius))return 1;
            if(!Contains(from,radius))return 0;
            // Convex volume: an inside-to-outside segment has exactly one exit.
            float lo=0,hi=1;for(int i=0;i<32;i++){float m=(lo+hi)*.5f;if(Contains(V.Lerp(from,to,m),radius))lo=m;else hi=m;}return hi;
        }
    }
}
