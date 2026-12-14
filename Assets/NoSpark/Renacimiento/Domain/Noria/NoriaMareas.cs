using System;
using System.Collections.Generic;
namespace NoSpark.Renacimiento
{
    public sealed partial class NoriaRun
    {
        public const int Figures=37;
        public static int ShotStyle(Projectile shot)=>shot.NoriaOwner?.Look??-1;
        public string HostCaption=>Overtime?"Sin límite   ·   Elimina a todos":Featured>=0?"Rival   ·   "+Curse:"";
        public static readonly int[] Debuts={2,3,4,6,8,10,12,14,17,20,23,26,29,33,37,42,47,52};
        public static readonly string[] Species={
            "Jabalí de bronce",
            "Caracol de jade",
            "Avispa de latón",
            "Cangrejo de muelle",
            "Medusa de cristal",
            "Mantis de ónice",
            "Faro errante",
            "Salamandra",
            "Nautilo de cobre",
            "Alacrán real",
            "Búho de péndulo",
            "Carpa celeste",
            "Rosal de espinas",
            "Bailarina de filos",
            "Araña de husos",
            "Hongo de ceniza",
            "Custodio del coro",
            "Máscara del eclipse"};
        public static readonly string[] Tactics={
            "Carga en línea recta. Apártate cuando levante los colmillos.",
            "Deja una burbuja que estalla tras una breve espera.",
            "Lanza tres aguijones seguidos que aceleran de uno en uno.",
            "Las pinzas disparan dos líneas que se cruzan.",
            "Suelta dos descargas retardadas, una a cada lado de tu posición.",
            "Se abalanza y abre dos cortes diagonales al frenar.",
            "Adelanta la puntería y dispara hacia tu recorrido.",
            "Prende una hilera de tres brasas que estallan por turnos.",
            "Su perla frena, gira y vuelve hacia el punto de partida.",
            "Cubre tu trayectoria con tres manchas de veneno.",
            "Expande una onda desde su posición. Crúzala con una esquiva.",
            "Sus dos corrientes describen arcos opuestos.",
            "Una semilla se abre en seis espinas tras un destello.",
            "Despliega dos espirales que giran en direcciones opuestas.",
            "Salta en diagonal y dispara hacia el lugar que dejaste atrás.",
            "Un anillo se cierra hacia el centro. Sal antes de que te alcance.",
            "Tres campanadas marcan posiciones sucesivas de tu recorrido.",
            "Alterna una corona de luz con otra de sombra que gira al revés."};
        public int Debut=>Array.IndexOf(Debuts,Wave);
        public sealed partial class Entry
        {
            internal float RushLeft;
            internal V RushDir,RushOrigin;
            internal bool Raked;
            public bool Dashing=>RushLeft>0;
            public bool Diver=>Look is 19 or 24 or 33;
            public bool Special=>Look>=19;
        }

        // A fresh formation every batch. Reserve a front line, two featured species and the rest of the roster.
        readonly Random formations;
        int opened,leadType,secondary;
        void CastFormation(){
            opened=0;
            while(opened<Debuts.Length&&Debuts[opened]<=Wave)opened++;
            leadType=Debut>=0?Debut:opened==0?0:formations.Next(opened);
            secondary=opened<=1?0:(leadType+1+formations.Next(opened-1))%opened;
        }
        int Crew(int rank){
            if(opened==0)return -1;
            int j=(rank-Wave)%12;
            if(j==0||j==5&&Wave>=12)return 19+(leadType+Batch-1)%opened;
            if((j==3&&Wave>=4||j==9&&Wave>=16)&&opened>=2)return 19+(secondary+2*(Batch-1))%opened;
            if((j==7&&Wave>=9)||(j==11&&Wave>=22)||(j==2&&Wave>=38))return 19+formations.Next(opened);
            return -1;
        }
        public enum Pattern { Pool, Ring, Collapse, Seed, Bell, Ember }
        public sealed class Sign
        {
            public V Center{get;internal set;}
            public float Radius{get;internal set;}
            public Pattern Shape{get;internal set;}
            public float Progress{get;internal set;}
            public bool Live=>Progress>=1;
            internal Entry Source;
            internal float Age,Wait,Max,Duration,Damage;
            internal bool Struck;
        }
        readonly List<Sign> signs=new List<Sign>(18);
        public IReadOnlyList<Sign> Warnings=>signs;
        struct Arc{
            public float Turn,Until;
            public bool Return;
        }
        readonly Dictionary<Projectile,Arc> curves=new Dictionary<Projectile,Arc>();
        readonly List<Projectile> expired=new List<Projectile>();
        V lastMiga,drift;
        float sweepIn;
        void ClearAttacks(){
            signs.Clear();curves.Clear();expired.Clear();drift=default;lastMiga=World.Player.Position;sweepIn=0;
        }
        void StampFloor(Entry e,V center,float radius,float wait,float damage,Pattern shape=Pattern.Pool){
            if(signs.Count>=16||!Floor.Free(center,.10f)||!Floor.Visible(e.Actor.Position,center))return;
            bool ring=shape==Pattern.Ring||shape==Pattern.Collapse;
            int n=0;
            foreach(var other in signs){
                if(ring&&(other.Shape==Pattern.Ring||other.Shape==Pattern.Collapse)&&++n>=2)return;
                if(!ring&&(center-other.Center).sqrMagnitude<.36f&&Math.Abs(wait-other.Wait+other.Age)<.24f)return;
            }
            signs.Add(new Sign{Source=e,Center=center,Max=radius,Radius=radius,Wait=wait,Duration=ring?1.22f:.21f,Damage=StrikePower(e,damage),Shape=shape});
        }
        void TraceShots(Projectile s,float dt){
            if(!curves.TryGetValue(s,out var path))return;
            if(path.Return){
                if(PlayTime>=path.Until){
                    s.Direction=(s.LaunchPosition-s.Position).normalized;
                    if(s.Direction.sqrMagnitude<.01f)s.Stop();
                    curves.Remove(s);
                }
            }else s.Direction=V.Rotate(s.Direction,path.Turn*dt);
        }
        void VolleyAt(Entry e,V origin,V direction,float speed,float range,float damage,float turn=0,bool back=false){
            if(World.Projectiles.Count>=300||direction.sqrMagnitude<.001f)return;
            if(e.Has(Omen.Fletcher))speed*=1.22f;
            if(e.Has(Omen.Hunter)&&Shields>0)speed*=1.18f;
            if(e.Has(Omen.LongArm))range+=5;
            var s=World.Spawn(origin,direction.normalized,speed,range,StrikePower(e,damage),Team.Enemy,false);
            s.NoriaOwner=e;
            if(turn!=0||back)curves[s]=new Arc{Turn=turn,Return=back,Until=PlayTime+.86f};
        }
        void Tides(float dt,V target){
            drift=V.Lerp(drift,(target-lastMiga)*(1/Math.Max(dt,.001f)),Math.Min(1,dt*7));
            if(drift.magnitude>5)drift=drift.normalized*5;
            lastMiga=target;
            sweepIn-=dt;
            if(sweepIn<=0){
                sweepIn=.35f;expired.Clear();
                foreach(var shot in curves.Keys)if(!shot.Active)expired.Add(shot);
                foreach(var shot in expired)curves.Remove(shot);
            }
            for(int i=signs.Count-1;i>=0;i--){
                var mark=signs[i];float last=mark.Age;
                mark.Age+=dt;mark.Progress=Math.Min(1,mark.Age/mark.Wait);
                if(!mark.Live)continue;
                var e=mark.Source;
                float u=(mark.Age-mark.Wait)/mark.Duration;
                bool ring=mark.Shape is Pattern.Ring or Pattern.Collapse;
                if(ring)mark.Radius=mark.Max*(mark.Shape==Pattern.Ring?Math.Min(1,u):Math.Max(0,1-u));
                if(last<mark.Wait&&mark.Shape==Pattern.Seed){
                    for(int k=0;k<6;k++)VolleyAt(e,mark.Center,V.Rotate(V.right,k*60+18),5.1f,7,11);
                }
                float dist=V.Distance(mark.Center,target);
                bool touches=ring?Math.Abs(dist-mark.Radius)<.23f+World.Player.Radius:dist<mark.Max+World.Player.Radius*.6f;
                if(touches&&!mark.Struck&&Floor.Visible(mark.Center,target)){
                    mark.Struck=true;Land(e,mark.Damage);
                }
                if(u>=1)signs.RemoveAt(i);
            }
        }
        void Dive(Entry e,V aim){
            e.RushDir=aim;e.RushOrigin=e.Actor.Position;e.RushLeft=e.Look==24?.36f:.47f;e.Raked=false;
        }
        void RushStep(Entry e,float dt){
            var a=e.Actor;
            var p=a.Position;
            a.Position=Floor.Move(p,a.Radius,e.RushDir*(Math.Min(dt,e.RushLeft)*(e.Look==19?18:20)*Slow(e)));
            var d=a.Position-p;
            var target=World.Player.Position;
            float f=d.sqrMagnitude<.00001f?0:N.Clamp01(V.Dot(target-p,d)/d.sqrMagnitude);
            if(!e.Raked&&(target-(p+d*f)).magnitude<World.Player.Radius+a.Radius+.12f&&Floor.Visible(a.Position,target)){
                e.Raked=true;Land(e,StrikePower(e,e.Look==19?13:12));
            }
            e.RushLeft=Math.Max(0,e.RushLeft-dt);
            if(d.sqrMagnitude<.00001f)e.RushLeft=0;
            if(e.Dashing)return;
            if(e.Look==24)for(int j=-1;j<=1;j+=2)Throw(e,V.Rotate(e.RushDir,j*40),6.2f,6,11);
            if(e.Look==33)for(int j=-1;j<=1;j++)Throw(e,V.Rotate((e.RushOrigin-a.Position).normalized,16*j),7.4f,11,12);
        }
        void SpecialAttack(Entry e){
            var a=e.Actor;var p=a.Position;var t=World.Player.Position;
            var aim=a.Aim;var side=V.Perpendicular(aim);
            var lead=t+drift*.45f;
            int sign=e.Volley++%2==0?1:-1;
            switch(e.Look){
                case 19:case 24: Dive(e,aim);break;
                case 20:StampFloor(e,t,1.14f,1.04f,11);break;
                case 21:
                    for(int j=0;j<3;j++)Throw(e,V.Rotate(aim,(j-1)*4),5.5f+2.6f*j,14,10);
                    break;
                case 22:
                    for(int j=-1;j<=1;j+=2){
                        var start=Floor.Move(p,.15f,side*(j*1.12f));
                        VolleyAt(e,start,p+aim*Math.Max(3,V.Distance(p,t))-start,6.3f,14,13);
                    }
                    break;
                case 23:
                    for(int j=-1;j<=1;j+=2)StampFloor(e,t+side*(j*1.22f),1.28f,.81f,12);
                    break;
                case 25:Throw(e,(lead-p).normalized,10,18,15);break;
                case 26:
                    for(int j=-1;j<=1;j++)StampFloor(e,t+aim*(j*1.5f),1.04f,.8f+j*.16f,12,Pattern.Ember);
                    break;
                case 27:VolleyAt(e,p,aim,8.7f,16,14,0,true);break;
                case 28:
                    for(int j=-1;j<=1;j++)StampFloor(e,lead+V.Rotate(aim,j*120)*1.4f,1.11f,.99f,14);
                    break;
                case 29:StampFloor(e,p,8,.84f,16,Pattern.Ring);break;
                case 30:
                    for(int j=-1;j<=1;j+=2)VolleyAt(e,p,V.Rotate(aim,j*31),5.8f,14,12,-j*60);
                    break;
                case 31:StampFloor(e,t,1.05f,1.06f,14,Pattern.Seed);break;
                case 32:
                    for(int j=0;j<6;j++)VolleyAt(e,p,V.Rotate(aim,j*60),5,12,13,j%2==0?63:-63);
                    break;
                case 33:Dive(e,V.Rotate(aim,sign*17));break;
                case 34:StampFloor(e,t,5.3f,.89f,15,Pattern.Collapse);break;
                case 35:
                    for(int j=0;j<3;j++)StampFloor(e,t+drift*(.35f*j),1.29f,.8f+j*.36f,14,Pattern.Bell);
                    break;
                case 36:
                    for(int j=0;j<9;j++)VolleyAt(e,p,V.Rotate(aim,j*40+sign*12),5.7f,15,14,sign*39);
                    break;
            }
            if(e.Has(Omen.Double))for(int i=-1;i<=1;i+=2)Throw(e,V.Rotate(aim,i*23),5.6f,12,11);
        }
        void Dominion(Entry e,V t,int wave,int burst){
            var p=e.Actor.Position;var aim=(t-p).normalized;var side=V.Perpendicular(aim);
            if(Leader!=e||ShiftTime>0)return;
            switch(wave){
                case 7:StampFloor(e,t,1.48f,1.02f,14,Pattern.Ember);break;
                case 14:case 42:
                    for(int j=-1;j<=1;j+=2)StampFloor(e,t+side*j*1.7f,1.48f,.92f,14,wave==42?Pattern.Seed:Pattern.Pool);
                    break;
                case 21:case 55:
                    StampFloor(e,wave==21?p:t,wave==21?9:5.7f,1,17,wave==21?Pattern.Ring:Pattern.Collapse);break;
                case 28:case 61:
                    for(int j=0;j<6;j++)VolleyAt(e,p,V.Rotate(aim,j*60),6.2f,15,14,wave==28?0:52,wave==28);
                    break;
                case 35:case 49:
                    for(int j=-2;j<=2;j++)StampFloor(e,t+(wave==35?aim:side)*j*1.52f,1.1f,1.1f+j*.15f,14,Pattern.Bell);
                    break;
                case Limit:
                    if(Phase==1)StampFloor(e,t+drift*.4f,1.75f,.94f,17,Pattern.Seed);
                    else if(Phase==2)StampFloor(e,t,5,.86f,17,Pattern.Collapse);
                    else StampFloor(e,p,10,.81f,18,Pattern.Ring);
                    break;
            }
        }
    }
}