using System;
namespace NoSpark.Renacimiento
{
    public sealed partial class NoriaRun
    {
        int totalFallen,dodges,drank,stormHits;
        bool hurtThisWave,nestUsed,halfShield,firstBeat;
        float still,lastDash,lastHurt,age;
        readonly float[] timers=new float[120];
        public bool NestUsed=>nestUsed;
        public float Tempo=>(1+levels[119]*.5f);
        public float EnemyTempo=>1-.12f*levels[97];
        float Health=>World.Integrity.Value;
        float BurnPower=>levels[36]+levels[60]==0?6:8*levels[36]+5*levels[60]+(Link(40)?10:0);
        float PoisonPower=>levels[13]+levels[70]==0?5:5*levels[13]+4*levels[70]+(Link(45)?12:0);
        void BeginBeat()
        {
            dodges=drank=stormHits=0;
            age=still=0;lastDash=lastHurt=-100;
            firstBeat=true;hurtThisWave=halfShield=false;
            for(int i=0;i<timers.Length;i++)timers[i]=0;
            Shields+=(HasGuardian?levels[88]*2:0)+levels[89]*2+(Link(53)?1:0);
        }
        void AfterWave()
        {
            if(BossReward)Rerolls+=guardianDrops*(1+levels[112]);
            if(!hurtThisWave)Heal(8*levels[98]);
        }
        void Aegis(){
            ShieldFlash=PlayTime;ShieldHits++;ShieldsBroken++;
            sound?.Invoke("defense.warning","",0,0);
            Shields--;World.Integrity.NoriaGrace(.65f);
            Fx(World.Player.Position,default,1,1.35f);
            events.Enqueue((null,4,World.Player.Position));
        }
        internal void ExtendGrace(){
            World.Integrity.NoriaGrace(.65f+.2f*levels[91]);
        }
        bool Rise(V p){
            if(levels[19]>0&&!Revived){Revived=true;World.Integrity.Restore(MaxHP);World.Integrity.NoriaHeal(MaxHP,MaxHP);}
            else if(levels[94]>0&&!nestUsed){nestUsed=true;World.Integrity.Restore(MaxHP*.6f);Shields+=3;}
            else return false;
            World.Player.Health=Health;
            World.Integrity.NoriaGrace(2);Fx(p,default,4,3);
            if(Link(16))RingDamage(p,9,200,0);
            sound?.Invoke("defense.victory","",0,0);return true;
        }
        bool Bright=>age%8<4||Link(36);
        bool Dark=>age%8>=4||Link(36);
        void OnLoss(V at,bool blocked){
            if(levels[78]>0)Rain(at,45*(Link(49)?2:1));
            if(blocked){
                if(levels[99]>0)RingDamage(at,4,55,4);
                return;
            }
            hurtThisWave=true;lastHurt=PlayTime;
            if(Link(37))Crown(8,.75f,22);
            if(levels[72]>0)Area(at,6,levels[72]*(Link(20)?72:36),2);
            if(!halfShield&&Health<=MaxHP*.5f&&Link(19)){Shields++;halfShield=true;}
            if(levels[92]>0&&Health<MaxHP*.4f&&drank<(Link(29)?2:1)){
                Heal(12*levels[92]);drank++;
            }
        }
        void DashBeat(V at){
            lastDash=PlayTime;dodges++;
            if(levels[83]>0){
                float end=.26f*levels[83]+(Link(51)?.25f:0);
                World.Integrity.NoriaGrace(Math.Max(World.Integrity.Protection,end));
            }
            if(levels[10]>0&&levels[9]+levels[28]+levels[80]+levels[83]>0)RingDamage(at,2.7f,9*levels[10],0);
            if(levels[59]>0)Crown(6,.45f*levels[59],dodges*23);
            if(levels[67]>0)Area(at,Link(44)?100:4,22*levels[67],5);
            if(levels[82]>0&&Shields<4&&dodges%(Link(50)?2:3)==0)Shields++;
        }
        void OnFall(Entry e,V at){
            int fallen=++totalFallen;
            if(levels[81]>0)World.NoriaDodge(.25f*levels[81]);
            if(levels[90]>0&&fallen%(Link(54)?3:5)==0)Heal(4*levels[90]);
            if(levels[96]>0)Heal(3);
            if(levels[74]>0&&e.Poison>PlayTime)Heal(3);
            if(levels[54]>0&&fallen%4==0)Crown(8,.75f,fallen*17);
            if(levels[118]>0&&fallen%(Link(38)?3:6)==0)Crown(16,.8f,fallen*13);
            if(levels[115]>0&&fallen%3==0)RingDamage(at,Link(39)?7:4,26*levels[115],3);
            if(levels[61]>0)Area(at,3,16*levels[61],0);
            if(levels[77]>0)Bolt(Nearest(at,14),at,9);
        }
        void Apply(ElementType type,Entry e){
            if(type==ElementType.Fire)e.Burn=PlayTime+2.01f;
            if(type==ElementType.Poison)e.Poison=PlayTime+3.01f;
            if(type==ElementType.Ice)e.Chill=PlayTime+2;
        }
        enum ElementType {Fire=0,Poison=2,Ice=5}
        void Area(V pos,float radius,float damage,int style){
            foreach(var e in entries){
                if(!e.Actor.Alive||V.Distance(pos,e.Actor.Position)>radius||!Floor.Visible(pos,e.Actor.Position))continue;
                Apply((ElementType)style,e);
            }
            RingDamage(pos,radius,damage,style);
        }
        void OnNeedle(Entry e,V at){
            Infuse(e);
            if(levels[69]>0&&++e.FrostCount%3==0)Area(at,3,50,5);
            if(levels[79]>0&&++stormHits%6==0)Rain(at,100);
        }
        void Rain(V p,float damage){
            foreach(var e in entries)if(e.Actor.Alive&&Floor.Visible(p,e.Actor.Position))Bolt(e,p,damage);
        }
        void Clean(V p,float radius){
            foreach(var shot in World.Projectiles)if(shot.Active&&shot.Team==Team.Enemy&&V.Distance(p,shot.Position)<radius&&Floor.Visible(p,shot.Position))shot.Stop();
        }
        Entry PickTarget(int mode){
            Entry target=null;float best=float.NegativeInfinity;
            var p=World.Player.Position;
            foreach(var e in entries){
                var a=e.Actor;
                if(!a.Alive||!Floor.Visible(p,a.Position))continue;
                float rank=mode==0?a.Health:mode==1?-a.Health:V.Distance(p,a.Position);
                if(rank>best){target=e;best=rank;}
            }
            return target;
        }
        void Auxiliary(float angle,float power){
            if(World.Projectiles.Count>=220)return;
            World.CastNoria(V.Rotate(V.right,angle),BaseHit*power,1+levels[4]*.2f,levels[3]);
        }
        void Crown(int count,float power,float phase){
            for(int i=0;i<count;i++)Auxiliary(phase+360f*i/count,power);
        }
        void Multi(float damage){
            float heading=(float)(Math.Atan2(World.NeedleDirection.y,World.NeedleDirection.x)*180/Math.PI);
            float power=damage/BaseHit;
            if(levels[40]>0&&(Link(12)||shots%2==0)){
                Auxiliary(heading+34,.70f*power);Auxiliary(heading-34,.70f*power);
            }
            if(levels[41]>0)Auxiliary(heading+180,(Link(32)?1.25f:.85f)*power);
            if(levels[42]>0)for(int i=-1;i<=1;i+=2)Auxiliary(heading+i*90,.6f*power);
            if(levels[43]>0&&shots%(Link(33)?2:4)==0)Crown(12,.85f,shots*19);
            if(levels[44]>0&&shots%(Link(21)?2:3)==0)Bolt(PickTarget(2),World.Player.Position,32*levels[44]);
            if(levels[75]>0&&shots%(Link(47)?2:4)==0)Bolt(Nearest(World.Player.Position,90),World.Player.Position,24*levels[75]);
            if(levels[58]>0&&shots%5==0)RingDamage(World.Player.Position,6,32*levels[58],3);
            if(levels[117]>0&&shots%4==0)World.NoriaDodge(.4f*levels[117]);
        }
        float Extra(Projectile s,Combatant a){
            float x=0;
            if(s.HitTargets.Count>0)x+=s.HitTargets.Count*.45f*levels[46];
            if(still<=0)x+=levels[47]*.12f;
            if(still>=.4f)x+=levels[57]*.18f;
            if(Link(34))x+=.15f;
            if(V.Distance(a.Position,World.Player.Position)<3)x+=.22f*levels[50];
            if(Remaining==1)x+=levels[51]*.25f+(Link(10)?.60f:0);
            if(PlayTime-lastDash<(Link(22)?3:1.5f))x+=.24f*levels[53];
            if(!hurtThisWave)x+=levels[95]*.15f;
            if(levels[105]>0&&Bright)x+=.50f;
            foreach(var e in entries)if(e.Actor==a){
                if(e.Burn>PlayTime)x+=levels[63]*.16f;
                if(e.Chill>PlayTime)x+=levels[68]*.18f;
                if(e.Poison>PlayTime)x+=levels[73]*.20f;
                break;
            }
            return x;
        }
        float FinishHit(Projectile s,Combatant a,float factor){
            float hit=(s.Damage+(IsGuardian(a)?5*levels[112]+(Link(24)?10:0):0))*factor;
            if(levels[20]>0)hit*=2;
            if(levels[84]>0&&PlayTime-lastHurt<3)hit*=2;
            if(Link(13)&&s.BouncesRemaining<CombatWorld.SurfaceRicochetLimit+levels[45])hit*=2;
            if(levels[48]>0&&roll.Next(6)==0)hit*=3;
            if(levels[52]>0&&!IsGuardian(a))foreach(var e in entries)
                if(e.Actor==a&&a.Health<=e.Maximum*(Link(35)?.4f:.25f))hit=Math.Max(hit,a.Health);
            return hit;
        }
        void Beats(float dt)
        {
            age+=dt;
            var p=World.Player.Position;
            bool Due(int id,float seconds){
                if(levels[id]==0)return false;
                if(firstBeat)timers[id]=seconds*.55f;
                timers[id]-=dt*Tempo;
                if(timers[id]>0)return false;
                timers[id]+=seconds;return true;
            }
            if(firstBeat&&levels[116]>0)Rain(p,18*levels[116]*(Link(27)?2:1));
            if(Due(62,2))Area(p,Link(41)?6:4,12*levels[62],0);
            if(Due(64,3)&&PickTarget(0) is Entry hot){
                var pos=hot.Actor.Position;Fx(p,pos,0);
                if(Link(42))Area(pos,3,0,5);
                Area(pos,3,80,0);
            }
            if(Due(66,5)){
                foreach(var e in entries)if(e.Actor.Alive&&Floor.Visible(p,e.Actor.Position)){
                    Apply(ElementType.Ice,e);Fx(e.Actor.Position,default,5,1);
                }
            }
            if(Due(71,3)&&Nearest(p,80) is Entry vat)Area(vat.Actor.Position,Link(46)?6:3,25*levels[71],2);
            if(Due(76,Link(48)?1.5f:2.5f))Rain(p,25*levels[76]);
            if(Due(86,4))Heal(levels[86]*(Link(52)?4:2));
            if(Due(89,8))Shields++;
            if(Due(100,1.5f)){
                Bolt(Nearest(p,90),p+new V(.43f,.5f),13*levels[100]);
                if(Link(55))Bolt(PickTarget(1),p,13*levels[100]);
            }
            if(Due(101,2))Bolt(PickTarget(1),p-new V(.43f,-.5f),16*levels[101]);
            if(Due(102,3))Crown(Link(56)?8:4,.65f*levels[102],age*23);
            if(Due(103,2)){
                Bolt(PickTarget(0),p,38*levels[103]);
                if(Link(23))Bolt(PickTarget(0),p,38*levels[103]);
            }
            if(Due(104,2.5f)&&PickTarget(0) is Entry prey){
                Clean(prey.Actor.Position,3);Fx(prey.Actor.Position,default,4,3);Bolt(prey,p,110);
            }
            if(Due(106,2)&&(still<=0||Link(26)))Bolt(PickTarget(2),p,21*levels[106]);
            if(Due(107,3)){
                float radius=Link(28)?6:3;
                Clean(p,radius);RingDamage(p,radius,20*levels[107],5);
            }
            if(Due(108,3)&&PickTarget(2) is Entry far){
                RingDamage(far.Actor.Position,2.5f,45*levels[108],4);
                if(Link(31)&&Nearest(p,90) is Entry near)RingDamage(near.Actor.Position,2.5f,45*levels[108],4);
            }
            if(Due(109,4)&&PickTarget(0) is Entry well){
                V core=well.Actor.Position;
                foreach(var e in entries){
                    var a=e.Actor;
                    if(e.Guardian||!a.Alive||e==well||V.Distance(a.Position,core)>6||!Floor.Visible(core,a.Position))continue;
                    var v=core-a.Position;
                    a.Position=Floor.Move(a.Position,a.Radius,v.normalized*Math.Max(0,v.magnitude-1.25f));
                }
                RingDamage(core,Link(57)?6:3,75,3);
            }
            firstBeat=false;
        }
    }
    public sealed partial class CombatWorld
    {
        internal void NoriaDodge(float seconds){DodgeCooldown=Math.Max(0,DodgeCooldown-seconds);}
    }
}