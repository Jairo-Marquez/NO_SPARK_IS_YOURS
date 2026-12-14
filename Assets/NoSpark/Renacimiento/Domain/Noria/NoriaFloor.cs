using System;
using System.Collections.Generic;

namespace NoSpark.Renacimiento
{
    // All footprints use the approved image's top-left pixel coordinates.
    public sealed class NoriaFloor : IWorldPhysics, IProjectileSurfacePhysics
    {
        public const float Width = 80, Height = 45;
        public const float ViewWidth = 23.5f, ViewHeight = ViewWidth*9/16;
        public static V Map(float x,float y) => new V((x / 1672 - .5f) * Width, (.5f - y / 941) * Height);
        static Box Foot(float l,float t,float r,float b)
        {
            V a=Map(l,b), z=Map(r,t);
            return Box.MinMaxRect(a.x,a.y,z.x,z.y);
        }
        public static readonly Box Bounds = Foot(69,141,1602,805);
        static readonly Box[] solids = {
            Foot(257,239,424,291), Foot(617,251,692,286), Foot(981,248,1059,277), Foot(1258,244,1403,287),
            Foot(235,427,392,489), Foot(1286,430,1438,491),
            Foot(264,654,418,699), Foot(625,679,708,711), Foot(983,675,1067,709), Foot(1269,663,1421,711),
            Foot(581,186,614,205), Foot(1059,186,1091,205), Foot(196,345,229,365), Foot(1445,345,1478,365),
            Foot(196,566,229,586), Foot(1445,566,1478,586), Foot(591,611,625,630), Foot(1031,611,1064,630),
            Foot(-60,-60,69,1001), Foot(1602,-60,1732,1001), Foot(-60,-60,1732,141), Foot(-60,805,1732,1001)
        };
        public static IReadOnlyList<Box> Obstacles { get; } = Array.AsReadOnly(solids);
        public static V Camera(V p) => new V(N.Clamp(p.x,(ViewWidth-Width)/2,(Width-ViewWidth)/2),N.Clamp(p.y,(ViewHeight-Height)/2,(Height-ViewHeight)/2));
        public bool Free(V p,float r)
        {
            if(!Bounds.Contains(p,-r))return false;
            foreach(var box in solids) if(box.Contains(p,r))return false;
            return true;
        }
        public V Move(V origin,float radius,V delta)
        {
            // Swept axes allow sliding down a wall, including during a dash.
            if(delta.x!=0) origin=Slide(origin,new V(delta.x,0),radius);
            if(delta.y!=0) origin=Slide(origin,new V(0,delta.y),radius);
            return origin;
        }
        V Slide(V p,V d,float radius)
        {
            float? hit=SolidEntry(p,p+d,radius);
            return p+d*(hit.HasValue ? N.Max(0,hit.Value-.001f/d.magnitude) : 1);
        }
        public void SetCart(V center,V size) { }
        public bool Visible(V a,V b)=>!SolidEntry(a,b,0).HasValue;
        public bool ReceiverVisible(V a,V b,bool cartTarget)=>Visible(a,b);
        public float? SolidEntry(V a,V b,float r)=>ProjectileSolidEntry(a,b,r)?.Fraction;
        public SolidSurfaceContact? ProjectileSolidEntry(V a,V b,float r,SolidSurfaceContact? departure=null)
        {
            V d=b-a;
            float best=2;
            V normal=default,corner=default;
            foreach(var s in solids)
            {
                if(N.Max(a.x,b.x)<s.xMin-r || N.Min(a.x,b.x)>s.xMax+r ||
                   N.Max(a.y,b.y)<s.yMin-r || N.Min(a.y,b.y)>s.yMax+r)continue;
                float tx=Entry(a.x,d.x,s.xMin-r,s.xMax+r,out float ex);
                float ty=Entry(a.y,d.y,s.yMin-r,s.yMax+r,out float ey);
                float t=N.Max(tx,ty);
                if(t<-.00001f || t>1 || t>best || t>N.Min(ex,ey))continue;
                V nx=new V(-Math.Sign(d.x),0), ny=new V(0,-Math.Sign(d.y));
                V n=tx>ty?nx:ny;
                if(t==best && V.Dot(n,normal)==0){corner=n;continue;}
                best=N.Max(0,t); normal=n;
                corner=N.Abs(tx-ty)<.000001f ? (tx>ty?ny:nx) : V.zero;
            }
            return best<=1 ? new SolidSurfaceContact(best,normal,corner) : (SolidSurfaceContact?)null;
        }
        static float Entry(float x,float dx,float lo,float hi,out float exit)
        {
            if(dx==0){exit=float.PositiveInfinity;return float.NegativeInfinity;}
            exit=((dx>0?hi:lo)-x)/dx;
            return ((dx>0?lo:hi)-x)/dx;
        }

        // Cached visibility graph. The same lanes serve all foes of one size.
        public sealed class Routes
        {
            readonly NoriaFloor floor;
            readonly float radius;
            readonly V[] nodes;
            readonly float[,] lengths;
            readonly float[] costs;
            readonly bool[] done;
            public Routes(NoriaFloor map,float r)
            {
                floor=map; radius=r;
                var corners=new List<V>();
                foreach(var s in solids)
                {
                    float m=r+.12f;
                    Add(s.xMin-m,s.yMin-m); Add(s.xMax+m,s.yMin-m);
                    Add(s.xMin-m,s.yMax+m); Add(s.xMax+m,s.yMax+m);
                }
                void Add(float x,float y){V p=new V(x,y);if(map.Free(p,r))corners.Add(p);}
                nodes=corners.ToArray();
                int count=nodes.Length;
                costs=new float[count];done=new bool[count];lengths=new float[count,count];
                for(int i=0;i<count;i++)for(int j=0;j<i;j++)
                    lengths[i,j]=lengths[j,i]=Cost(nodes[i],nodes[j]);
            }
            float Cost(V a,V b)=>floor.SolidEntry(a,b,radius).HasValue?float.PositiveInfinity:V.Distance(a,b);
            public void Target(V goal)
            {
                // Miga can hug a wall more closely than a large guardian.
                for(int i=0;i<nodes.Length;i++)
                {
                    done[i]=false;
                    var to=goal-nodes[i];
                    costs[i]=Cost(nodes[i],nodes[i]+to.normalized*N.Max(0,to.magnitude-radius*1.5f));
                }
                for(int pass=0;pass<nodes.Length;pass++)
                {
                    int best=-1;
                    for(int i=0;i<nodes.Length;i++)if(!done[i]&&(best<0||costs[i]<costs[best]))best=i;
                    if(best<0||float.IsInfinity(costs[best]))break;
                    done[best]=true;
                    for(int j=0;j<nodes.Length;j++)
                        if(!done[j])costs[j]=N.Min(costs[j],costs[best]+lengths[best,j]);
                }
            }
            public V Next(V p,V goal)
            {
                if(!floor.SolidEntry(p,goal,radius).HasValue)return goal;
                float best=float.PositiveInfinity;
                V next=goal;
                for(int i=0;i<nodes.Length;i++)
                {
                    float cost=costs[i]+Cost(p,nodes[i]);
                    if(cost>=best || (p-nodes[i]).sqrMagnitude<.005f)continue;
                    best=cost;next=nodes[i];
                }
                return next;
            }
        }
    }
}