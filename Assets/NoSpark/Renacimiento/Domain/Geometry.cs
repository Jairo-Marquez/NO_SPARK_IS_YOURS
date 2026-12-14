using System;
namespace NoSpark.Renacimiento
{
    [Serializable] public struct V
    {
        public float x,y;
        public V(float x,float y){this.x=x;this.y=y;}
        public float this[int i]=>i==0?x:y;
        public float sqrMagnitude=>x*x+y*y;
        public float magnitude=>(float)Math.Sqrt(sqrMagnitude);
        public V normalized=>magnitude>1e-8f?this/magnitude:zero;
        public static V zero=>new V(0,0);public static V right=>new V(1,0);
        public static V operator +(V a,V b)=>new V(a.x+b.x,a.y+b.y);
        public static V operator -(V a,V b)=>new V(a.x-b.x,a.y-b.y);
        public static V operator -(V a)=>new V(-a.x,-a.y);
        public static V operator *(V a,float b)=>new V(a.x*b,a.y*b);
        public static V operator /(V a,float b)=>new V(a.x/b,a.y/b);
        public static float Dot(V a,V b)=>a.x*b.x+a.y*b.y;
        public static V Perpendicular(V a)=>new V(-a.y,a.x);
        public static float Distance(V a,V b)=>(a-b).magnitude;
        public static V Lerp(V a,V b,float t)=>a+(b-a)*N.Clamp01(t);
        public static V Min(V a,V b)=>new V(N.Min(a.x,b.x),N.Min(a.y,b.y));
        public static V Max(V a,V b)=>new V(N.Max(a.x,b.x),N.Max(a.y,b.y));
        public static V Rotate(V a,float degrees){float c=N.Cos(degrees*N.Deg2Rad),s=N.Sin(degrees*N.Deg2Rad);return new V(a.x*c-a.y*s,a.x*s+a.y*c);}
    }
    public static class N
    {
        public const float Deg2Rad=(float)Math.PI/180;
        public static float Min(float a,float b)=>Math.Min(a,b);public static float Max(float a,float b)=>Math.Max(a,b);
        public static float Abs(float a)=>Math.Abs(a);public static float Sqrt(float a)=>(float)Math.Sqrt(a);
        public static float Sin(float a)=>(float)Math.Sin(a);public static float Cos(float a)=>(float)Math.Cos(a);
        public static float Clamp(float a,float lo,float hi)=>Max(lo,Min(a,hi));public static float Clamp01(float a)=>Clamp(a,0,1);
        public static float MoveTowards(float a,float b,float d)=>Abs(b-a)<=d?b:a+Math.Sign(b-a)*d;
        public static void Time(float dt){if(dt<0||float.IsNaN(dt)||float.IsInfinity(dt))throw new ArgumentOutOfRangeException(nameof(dt));}
    }
    public readonly struct Box
    {
        public readonly float xMin,yMin,xMax,yMax;
        public Box(V center,V size){xMin=center.x-size.x*.5f;yMin=center.y-size.y*.5f;xMax=center.x+size.x*.5f;yMax=center.y+size.y*.5f;}
        Box(float x0,float y0,float x1,float y1){xMin=x0;yMin=y0;xMax=x1;yMax=y1;}
        public static Box MinMaxRect(float x0,float y0,float x1,float y1)=>new Box(x0,y0,x1,y1);
        public bool Contains(V p,float r=0)=>p.x>=xMin-r && p.x<=xMax+r && p.y>=yMin-r && p.y<=yMax+r;
    }
    public interface IWorldPhysics
    {
        V Move(V origin,float radius,V delta);
        bool Visible(V from,V to);
        bool ReceiverVisible(V from,V to,bool cartTarget);
        float? SolidEntry(V from,V to,float radius);
        void SetCart(V center,V size);
    }
    public readonly struct SolidSurfaceContact
    {
        public readonly float Fraction;
        public readonly V Normal;
        public readonly V CornerNormal;
        public readonly object Surface;
        public readonly object CornerSurface;

        public SolidSurfaceContact(float fraction,V normal,V cornerNormal=default,object surface=null,object cornerSurface=null)
        {
            Fraction=fraction;
            Normal=normal;
            CornerNormal=cornerNormal;
            Surface=surface;
            CornerSurface=cornerSurface;
        }
    }

    public interface IProjectileSurfacePhysics
    {
        SolidSurfaceContact? ProjectileSolidEntry(V from,V to,float radius,SolidSurfaceContact? departure=null);
    }
    // Immutable influence volumes. A deflection retains this exact object until exit.
    public sealed class Influence
    {
        public readonly V Origin,Direction;public readonly float Length,Width;public readonly PulseSector Sector;
        public Influence(V origin,V direction,float length,float width){Origin=origin;Direction=direction.normalized;Length=length;Width=width;}
        public Influence(PulseSector sector){Sector=sector;Origin=sector.Origin;Direction=sector.Direction;Length=sector.Range;}
        V Local(V p){var d=p-Origin;return new V(V.Dot(d,Direction),V.Dot(d,V.Perpendicular(Direction)));}
        public bool Contains(V p,float radius=0){if(Sector!=null)return Sector.Contains(p,radius);var a=Local(p);return a.x>=-radius && a.x<=Length+radius && N.Abs(a.y)<=Width*.5f+radius;}
        public float? Entry(V from,V to,float radius)
        {
            if(Sector!=null)return Sector.Entry(from,to,radius);
            var a=Local(from);var d=Local(to)-a;float lo=0,hi=1;
            for(int i=0;i<2;i++){
                float min=i==0?-radius:-Width*.5f-radius,max=i==0?Length+radius:Width*.5f+radius;
                if(N.Abs(d[i])<1e-6f){if(a[i]<min||a[i]>max)return null;continue;}
                float t1=(min-a[i])/d[i],t2=(max-a[i])/d[i];if(t1>t2){float t=t1;t1=t2;t2=t;}
                lo=N.Max(lo,t1);hi=N.Min(hi,t2);if(lo>hi)return null;
            }return lo;
        }
        public float Exit(V from,V to,float r){if(Contains(to,r))return 1;if(!Contains(from,r))return 0;float lo=0,hi=1;for(int i=0;i<32;i++){float m=(lo+hi)*.5f;if(Contains(V.Lerp(from,to,m),r))lo=m;else hi=m;}return hi;}
        public static Influence Pulse(PulseForm form,V origin,V aim)=>form==PulseForm.Original?new Influence(origin-aim.normalized*.3f,aim,2.05f,1.7f):new Influence(new PulseSector(origin,aim,form==PulseForm.Fan?1.5f:3,form==PulseForm.Fan?100:30));
        public static float? CircleEntry(V from,V to,V center,float radius)
        {
            var q=from-center;if(q.sqrMagnitude<=radius*radius)return 0;var d=to-from;float a=d.sqrMagnitude;if(a<1e-10f)return null;
            float b=2*V.Dot(q,d),c=q.sqrMagnitude-radius*radius,disc=b*b-4*a*c;if(disc<0)return null;
            float t=(-b-N.Sqrt(disc))/(2*a);return t>=0 && t<=1?t:(float?)null;
        }
    }
}
