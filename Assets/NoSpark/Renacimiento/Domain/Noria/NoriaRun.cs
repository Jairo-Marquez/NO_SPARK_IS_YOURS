using System;
using System.Collections.Generic;

namespace NoSpark.Renacimiento
{
    public enum NoriaState { Warning, Combat, Rest, Defeat, Victory, Challenge, Announcement }
    public sealed partial class NoriaRun : IDisposable
    {
        public const int Limit=67;
        public const string Id="noria.67";
        public sealed partial class Entry
        {
            internal Combatant Saved;
            internal int Volley;
            public float NextBurst {get;internal set;}
            public int Look {get;internal set;}
            public bool Elite {get;internal set;}
            internal float Plating,Endurance,RouteAt;
            internal V Waypoint,Focus;
            public bool Charging=>Actor!=null&&(Actor.AttackState==1||NextBurst<.68f&&(Guardian||Look is 4 or 6 or 7 or 8));
            public int Pose(float t)=>t-HitAt>=0&&t-HitAt<.085f?5:Charging?4:(int)(t*(Runner?11:7)+Look)%4;
            public float Span=>Guardian?121:Special?(Diver?79:Look is 29 or 32 or 35 or 36?82:71):Heavy?87:Runner?60:Conductor||Look==7?78:69;
            public int FromWave {get;internal set;}
            public bool Veteran=>Saved!=null;
            public bool Runner {get;internal set;}
            public bool Conductor {get;internal set;}
            public bool Heavy {get;internal set;}
            public int Crested=>CrestFor(FromWave);
            public string Name=>NameFor(FromWave);
            internal float ReactAt;
            internal int FrostCount;public float Burn,Poison,Chill;internal float Tick=.48f;
            public V Point {get; internal set;}
            public bool Shooter {get; internal set;}
            public bool Guardian {get; internal set;}
            public float Maximum {get; internal set;}
            public float HitAt {get; internal set;}=-1;
            public Combatant Actor {get; internal set;}
        }
        public CombatWorld World {get;}
        public NoriaFloor Floor {get;}=new NoriaFloor();
        public NoriaState State {get;private set;}
        public int Wave {get;private set;}
        public int Cleared {get;private set;}
        public int Score {get;private set;}
        public int Kills {get;private set;}
        public int PerfectWaves { get; private set; }
        int guardianDrops;
        public int GuardiansDown { get; private set; }
        public int HitsTaken { get; private set; }
        public int PeakChain { get; private set; }
        public int Phase { get; private set; }=1;
        public float ShiftTime { get; private set; }
        public string PhaseName=>Phase==1?"El despertar":Phase==2?"La corriente":"El último latido";
        public const int Seconds=60;
        public int CrowdLimit=>60+Wave;
        double remainingTime=Seconds;
        public int ClockSeconds=>(int)Math.Ceiling(Math.Max(0,remainingTime-0.00001));
        public string Clock=>ClockSeconds==60?"01:00":"00:"+ClockSeconds.ToString("00");
        public int EscapedWaves {get;private set;}
        public int Carried=>carry.Count;
        public bool TimedOut {get;private set;}
        public int TotalBursts {get;private set;}
        readonly List<Entry> carry=new List<Entry>(64);
        static int CrestFor(int wave)=>wave switch{7=>61,14=>7,21=>67,28=>119,35=>10,42=>40,49=>76,55=>69,61=>109,_=>85};
        static string NameFor(int wave)=>wave switch{7=>"El Calderero",14=>"La Hilandera",21=>"El Guardacauce",28=>"La Relojera",35=>"El Fundidor",42=>"La Tejedora",49=>"El Heraldo del trueno",55=>"La Reina de escarcha",61=>"El Pozo del ocaso",67=>"El corazón de la Noria",_=>""};
        public int Crest=>Wave==Limit?(Phase==1?85:Phase==2?78:94):CrestFor(Wave);
        public string Duration=>((int)PlayTime/60).ToString("00")+":"+((int)PlayTime%60).ToString("00");
        // Every third of the final guardian's life ends in a short, visible transition.
        internal float LimitHit(Combatant actor,float damage)
        {
            if(!owner.TryGetValue(actor,out var boss))return damage;
            if(!boss.Guardian)return LastStand(boss,Resist(boss,damage));
            if(boss.FromWave==Limit&&ShiftTime>0)return 0;
            // Each guardian has its own armor. It can absorb a burst, but cannot erase prior damage.
            if(boss.Plating<=0)return 0;
            damage=Math.Min(Resist(boss,damage),boss.Plating);
            boss.Plating-=damage;
            if(boss.FromWave!=Limit)return LastStand(boss,damage);
            if(ShiftTime>0)return 0;
            if(Phase>=3)return LastStand(boss,damage);
            float floor=Guardian.Maximum*(3-Phase)/3f;
            if(actor.Health-damage>floor)return damage;
            Phase++;
            ShiftTime=1.15f;
            Guardian.NextBurst=ShiftTime;
            Guardian.Volley=0;
            foreach(var s in World.Projectiles)if(s.Team==Team.Enemy)s.Stop();
            sound?.Invoke("defense.warning",actor.Id,0,0);
            return Math.Max(0,actor.Health-floor);
        }
        public int Remaining {get;private set;}
        public float Delay {get;private set;}
        public float PlayTime {get;private set;}
        public float BurstIn=>Leader?.NextBurst??0;
        public bool TitleVisible=>State==NoriaState.Challenge||State==NoriaState.Announcement;
        public const float QuestionSeconds=2.45f, TitleSeconds=1.5f;
        public string Title=>State==NoriaState.Challenge?"¿Podrás sobrevivir 67 oleadas?":State==NoriaState.Announcement?"Oleada "+Wave:"";
        public float TitleAlpha=>!TitleVisible?0:N.Clamp01(N.Min(Delay,(State==NoriaState.Challenge?QuestionSeconds:TitleSeconds)-Delay)/.2f);
        public bool HasGuardian=>Wave is 7 or 14 or 21 or 28 or 35 or 42 or 49 or 55 or 61 or 67;
        public Entry Leader{
            get{foreach(var e in entries)if(e.Guardian&&e.Actor!=null&&e.Actor.Alive)return e;return null;}
        }
        bool IsGuardian(Combatant actor){
            foreach(var e in entries)if(e.Guardian&&e.Actor==actor)return true;
            return false;
        }
        public bool Finished=>State==NoriaState.Victory||State==NoriaState.Defeat;
        public IReadOnlyList<Entry> Entries=>entries;
        public Entry Guardian=>HasGuardian&&entries.Count>0?entries[0]:null;
        readonly List<Entry> entries=new List<Entry>(64);
        readonly NoriaFloor.Routes small,big;
        readonly Action<string,string,long,float> sound;
        readonly Random random;
        float routeIn,chainUntil,hitCueAt,deathCueAt,alertCueAt;
        int chain;
        bool disposed;
        const float BossSize=.79f, FoeSize=11f/32;

        public NoriaRun(int seed,Action<string,string,long,float> cue=null)
        {
            formations=new Random(seed^741130);curses=new Random(seed^531941);loot=new Random(seed^335908);roll=new Random(seed^7247);random=new Random(seed); sound=cue;
            small=new NoriaFloor.Routes(Floor,FoeSize);
            big=new NoriaFloor.Routes(Floor,BossSize);
            World=new CombatWorld(Floor,OnEvent,true,NeedleKind.Thrown,PulseForm.Original,NoriaFloor.Map(836,458),
                space:Id,tramaFoundry:true,expedition:true,surfaceRicochet:true,bounceNeedle:true);
            World.Noria=this;
            Reactions();
            Prepare();
        }
        void OnEvent(string kind,string detail,long execution,float amount)
        {
            if(kind=="dodge.accepted"&&State==NoriaState.Combat)events.Enqueue((null,3,World.Player.Position));
            if(kind=="enemy.damage"||kind=="enemy.defeated")
                foreach(var e in entries) if(e.Actor?.Id==detail)
                {
                    if(kind=="enemy.damage")e.HitAt=PlayTime;
                    else
                    {
                        if(e.Guardian){BossesAlive--;GuardiansDown++;guardianDrops++;}
                        Kills++; Remaining--;events.Enqueue((e,1,e.Actor.Position));
                        chain=PlayTime<chainUntil?Math.Min(5,chain+1):1;
                        PeakChain=Math.Max(PeakChain,chain);chainUntil=PlayTime+2.6f;
                        Score+=(e.Guardian?1000:100)+25*(chain-1);
                    }
                    break;
                }
            if(kind=="player.damage"){HurtFlash=PlayTime;HitsTaken++;ExtendGrace();chainUntil=0;events.Enqueue((null,2,World.Player.Position));}
            if(kind=="enemy.damage"){if(PlayTime<hitCueAt)return;hitCueAt=PlayTime+.075f;}
            if(kind=="enemy.defeated"){if(PlayTime<deathCueAt)return;deathCueAt=PlayTime+.1f;}
            if(kind=="enemy.warning"){if(PlayTime<alertCueAt)return;alertCueAt=PlayTime+.24f;}
            sound?.Invoke(kind,detail,execution,amount);
        }
        void Prepare()
        {
            Wave++;BossesAlive=0;Batch=0;remainingTime=Seconds;TimedOut=false;guardianDrops=0;
            entries.Clear(); World.Enemies.Clear(); World.Projectiles.Clear();
            Army();CastFormation();ClearAttacks();ReadyRelics();
            foreach(var e in carry)e.Actor=null;
            Remaining=carry.Count;
            State=Wave==1?NoriaState.Challenge:NoriaState.Announcement;
            Delay=Wave==1?QuestionSeconds:TitleSeconds;
        }
        // Border positions are defined by the painted arena, independent of camera or aim.
        static readonly int[] circuits={7,14,21,28,35,42,49,55,61,67};
        static readonly int[] councils={1,1,2,2,3,3,4,5,6,8};
        public int CouncilSize=>HasGuardian?councils[Array.IndexOf(circuits,Wave)]:0;
        public int BossesAlive{get;private set;}
        public int Batch{get;private set;}
        public int Batches=>Wave<3?1:Wave<14?2:Wave<28?3:Wave<44?4:5;
        public string Assault=>Wave%5!=0?"":(Wave/5%3) switch{1=>"Estampida",2=>"Nube de polillas",_=>"Columna de hierro"};
        public string Banner=>CouncilSize>1?BossName+"  +  "+(CouncilSize-1):HasGuardian?BossName:Assault;
        public string Progress=>Batches>1?"Tanda "+Batch+" / "+Batches:"";
        int ordinal, summons;
        float reinforcement;
        const float SafeEntry=6;
        void Warn()
        {
            State=NoriaState.Warning;
            Delay=HasGuardian?1.85f:1.2f;
            ordinal=0;Batch=1;BossesAlive=0;summons=0;
            int which=Array.IndexOf(circuits,Wave);
            float arc=(float)random.NextDouble();
            for(int i=0;i<CouncilSize;i++){
                int mark=circuits[which-i];
                bool chief=i==0;
                float hp=(255+Wave*17+Wave*Wave*(1.65f+.022f*Wave))*(chief?1:.47f);
                if(mark==67)hp=48000;
                hp*=1.12f+Wave*.016f;
                entries.Add(new Entry{
                    Point=Gate(arc+(float)i/CouncilSize),Guardian=true,Shooter=true,FromWave=mark,
                    Look=9+which-i,Maximum=hp,Plating=hp*.14f,
                    Endurance=mark==67?39:chief?14+Wave*.23f:10+Wave*.18f,
                    NextBurst=2.8f+i*.32f
                });
                Equip(entries[entries.Count-1],i);BossesAlive++;
            }
            foreach(var e in carry){
                e.Point=Gate(arc+entries.Count*.381966f);
                entries.Add(e);
                if(e.Guardian)BossesAlive++;
            }
            Order(12+Wave*3/4+(Wave%5==0?8:0)+(Wave>=9?2+Wave/5:0));
            Remaining=entries.Count;routeIn=0;
            reinforcement=Interval;
            sound?.Invoke("defense.warning","",0,0);
        }
        float Interval=>Wave<9?4.5f:Wave<13?3.8f:Wave<29?3.7f:3.5f;
        int Role(int rank){
            // A packed perimeter may admit only one newcomer. Keep specialists in the rotation.
            if(rank==Wave&&Returning>=60&&Debut<0){
                if(Wave==9)return 4;
                if(Wave==13)return 6;
                if(Wave==15)return 8;
                if(Wave==16)return 7;
                if(Wave>16&&Wave%2==0)return (Wave/2+Wave/9)%9;
            }
            int crew=Crew(rank);if(crew>=0)return crew;
            if(rank%2==0&&Wave%5==0)return (Wave/5%3) switch{1=>1,2=>5,_=>3};
            if(Wave>=16&&rank%20==13)return 7;
            if(Wave>=13&&rank%15==8)return 6;
            if(Wave>=15&&rank%13==3)return 8;
            if(Wave>=8&&rank%11==4)return 4;
            if(Wave>=5&&rank%7==0)return 3;
            if(Wave>=3&&rank%6==3)return 5;
            if(Wave>=2&&rank%5==2)return 2;
            return rank%3==1?1:0;
        }
        void AddTroops(int count,bool summoned,bool child=false,bool fuse=false)
        {
            int occupied=0;
            foreach(var e in entries)if(!e.Guardian&&(e.Actor==null||e.Actor.Alive))occupied++;
            count=Math.Min(count,CrowdLimit-occupied);
            float arc=(float)random.NextDouble();
            for(int i=0;i<count;i++){
                int rank=ordinal++ + Wave;
                int role=summoned?5:Role(rank);
                bool elite=Wave>=9&&rank%Math.Max(5,10-Wave/8)==0;
                float hp=(22+Wave*.95f+Math.Max(0,Wave-7)*Wave*.042f)*(1+Math.Max(0,Wave-12)*.041f);
                hp*=Wave<20?.76f+Wave*.012f:1;
                hp*=1+Math.Min(Math.Max(Wave-8,0),20)*.031f+Math.Max(0,Wave-28)*.027f;
                hp*=role switch{1=>.73f,2=>.88f,3=>2.8f,4=>2.1f,5=>.64f,6=>1.25f,7=>2.7f,8=>1.12f,19 or 29 or 34=>1.54f,21 or 30 or 26=>.84f,>=19=>1.12f,_=>1};
                var e=new Entry{
                    Point=Gate(arc+i*.381966f),FromWave=Wave,Look=role,Elite=elite,
                    Shooter=role>=19||role is 2 or 4 or 6 or 7,Heavy=role is 3 or 19 or 34,Runner=role is 1 or 5 or 21 or 24 or 33,
                    Conductor=role==4,NextBurst=role==7?5:2.35f+i*.09f,
                    Maximum=hp*(elite?2.15f:1)
                };
                if(child){
                    e.Child=true;e.Elite=false;e.Maximum=hp*.40f;
                    if(fuse)Stamp(e,(int)Omen.Fuse);
                }else Equip(e,rank);
                entries.Add(e);
                if(State==NoriaState.Combat){Deploy(e,entries.Count-1);Remaining++;}
            }
        }
        // Empty slots are filled from this batch first. Veterans are never replaced or rerolled.
        void Order(int count){
            int before=entries.Count;
            AddTroops(count,false);
            delayed=count-(entries.Count-before);
        }
        void Reinforce(float dt)
        {
            int room=CrowdLimit-(Remaining-BossesAlive);
            while(room>0&&brood.Count>0){
                int i=brood.Count-1;
                AddTroops(1,true,true,brood[i]);brood.RemoveAt(i);room--;
            }
            if(delayed>0&&room>0)Order(delayed);
            if(delayed>0||Batch>=Batches)return;
            reinforcement-=dt;
            if(reinforcement>0&&Remaining>0)return;
            Batch++;reinforcement=Interval;
            Order((Wave<9?9+Wave*3/8:10+Wave/2)+(Wave%5==0?6:0));
            sound?.Invoke("defense.warning","",0,0);
        }
        V Gate(float arc,Entry skip=null)
        {
            var b=NoriaFloor.Bounds;
            float x=b.xMin+1.04f,y=b.yMin+1.04f,w=b.xMax-x-1.04f,h=b.yMax-y-1.04f;
            // Prefer the rim. Additional lanes are only used in an exceptionally crowded entry.
            for(int i=0;i<1200;i++){
                float u=arc+i*.381966f;
                float t=(u-(float)Math.Floor(u))*2*(w+h);
                float inset=(i/240)*1.85f;
                V q=t<w?new V(x+t,y+inset):t<w+h?new V(x+w-inset,y+t-w):
                    t<2*w+h?new V(x+2*w+h-t,y+h-inset):new V(x+inset,y+2*w+2*h-t);
                if((q-World.Player.Position).sqrMagnitude<SafeEntry*SafeEntry||!Floor.Free(q,1))continue;
                bool clear=true;
                foreach(var e in entries){
                    if(e==skip||e.Actor!=null&&!e.Actor.Alive)continue;
                    V other=e.Actor==null?e.Point:e.Actor.Position;
                    if((other-q).sqrMagnitude<(e.Guardian?3.6f:2.05f)){clear=false;break;}
                }
                if(clear)return q;
            }
            throw new InvalidOperationException("Noria perimeter exhausted");
        }
        void Deploy(Entry e,int i)
        {
            e.Actor=e.Saved??new Combatant("noria."+Wave+"."+i,e.Point,e.Shooter)
                {Health=e.Maximum,Radius=e.Guardian?BossSize:e.Heavy?.48f:FoeSize};
            owner[e.Actor]=e;
            e.RushLeft=0;
            e.RouteAt=0;
            e.Actor.Position=e.Point;
            e.Actor.AttackState=0;
            e.Actor.Recovery=.5f+(i%9)*.115f;
            if(e.Veteran)e.NextBurst=Math.Max(e.NextBurst,1.1f);
            World.Enemies.Add(e.Actor);
        }
        void Materialize()
        {
            for(int i=0;i<entries.Count;i++)Deploy(entries[i],i);
            carry.Clear();lastMiga=World.Player.Position;State=NoriaState.Combat;
        }
        public void Step(float dt,FrameInput input)
        {
            N.Time(dt);
            if(disposed||Finished||Choosing||dt==0)return;
            dt=N.Min(dt,.1f);
            if(TitleVisible)
            {
                Delay=N.Max(0,Delay-dt);
                if(Delay>0)return;
                if(State==NoriaState.Challenge){State=NoriaState.Announcement;Delay=TitleSeconds;}
                else Warn();
                return;
            }
            PlayTime+=dt;
            if(State!=NoriaState.Combat)
            {
                Delay=N.Max(0,Delay-dt);
                input.Fire=false;input.Dodge=false;
                World.Step(dt,input);
                if(Delay>0)return;

                // Never materialize on top of a player who walked into a warning.
                bool moved=false;
                foreach(var e in entries)
                    if((e.Point-World.Player.Position).sqrMagnitude<16)
                    {e.Point=Gate((float)random.NextDouble(),e);moved=true;}
                if(moved){Delay=.65f;return;}
                Materialize();return;
            }
            still=input.Move.sqrMagnitude>.001f||input.Dodge||World.DashRemaining>0?0:still+dt;
            AdvanceFormation(dt);
            World.Step(dt,input);
            Resolve(dt);
            if(World.Defeated){State=NoriaState.Defeat;sound?.Invoke("defense.lost","",0,0);return;}
            bool lastMinute=ClockSeconds>0;
            remainingTime=Math.Max(0,remainingTime-dt);
            if(ClockSeconds>0||Wave==Limit||World.Completed)Reinforce(dt);
            if(!World.Completed){
                if(ClockSeconds>0)return;
                if(Wave==Limit){
                    if(lastMinute)sound?.Invoke("defense.warning","",0,0);
                    return;
                }
                TimedOut=true;EscapedWaves++;
                foreach(var e in entries)if(e.Actor.Alive){
                    e.Saved=e.Actor;e.Point=e.Actor.Position;carry.Add(e);
                }
            }else{
                Cleared++;
                if(!hurtThisWave)PerfectWaves++;
                Score+=Wave*10;
            }
            World.Projectiles.Clear();
            ClearAttacks();World.Needle.Cancel();
            if(Wave==Limit)
            {
                State=NoriaState.Victory;
                sound?.Invoke("defense.victory","",0,0);
                return;
            }
            State=NoriaState.Rest;Delay=0;
            Heal((TimedOut?0:BossReward?26:Wave<20?9:7)+levels[35]*3);
            if(!TimedOut)AfterWave();
            Offer();
            sound?.Invoke(TimedOut?"defense.warning":BossReward?"defense.victory":"encounter.turning_point","",0,0);
        }
        void AdvanceFormation(float dt)
        {
            FormationBuffs(dt);
            V target=World.Player.Position;
            Tides(dt,target);
            routeIn-=dt;
            if(routeIn<=0){small.Target(target);if(Wave>=5)big.Target(target);routeIn=.27f;}
            foreach(var e in entries)
            {
                var actor=e.Actor;
                if(!actor.Alive)continue;
                if(e.Dashing){RushStep(e,dt);continue;}
                if(e.Special||Wave>=12)actor.Recovery-=dt*Math.Min(.45f,Wave*.009f+.08f);
                if(e.Has(Omen.Haste))actor.Recovery-=dt*.28f;
                if(e.Has(Omen.Overload)&&actor.Health<e.Maximum*.5f)actor.Recovery-=dt*.42f;
                if(actor.AttackState!=0)continue;
                V p=actor.Position,delta=target-p;
                bool clear=!Floor.SolidEntry(p,target,actor.Radius).HasValue;
                if(!clear&&delta.magnitude<8&&Floor.Visible(p,target))clear=true;
                bool chase=!clear||delta.magnitude>(actor.Shooter?(e.Diver?4:e.Look is 6 or 25?7.4f:5.8f):1.3f);
                if(clear&&actor.Shooter&&!chase){
                    var tangent=V.Perpendicular(delta.normalized)*(e.FromWave%2==0?1:-1);
                    actor.Position=Floor.Move(p,actor.Radius,(tangent*(e.Guardian?1.3f:.8f)-(delta.magnitude<3?delta.normalized:V.zero))*dt*Slow(e));
                    p=actor.Position;
                }
                V velocity=default;
                if(chase)
                {
                    if(!clear&&(PlayTime>=e.RouteAt||(p-e.Waypoint).sqrMagnitude<.05f)){
                        e.Waypoint=(e.Guardian||e.Heavy?big:small).Next(p,target);e.RouteAt=PlayTime+.28f;
                    }
                    var next=clear?target:e.Waypoint;
                    var direction=(next-p).normalized;
                    float speed=((actor.Shooter?2.73f:2.95f)+Wave*.033f)*(e.Runner?1.58f:e.Heavy?.88f:1);
                    speed*=delta.magnitude>12?2.05f:Wave<14?1:1.13f;
                    if(e.Elite)speed*=1.2f;
                    speed*=Stride(e)*(Wave<9?.93f:1f);
                    if(e.Look is 21 or 30 or 33&&clear&&delta.magnitude>4)direction=V.Rotate(direction,Math.Sign(N.Sin(actor.Clock*2+e.Look))*27);
                    if(e.Look==5&&clear)direction=V.Rotate(direction,N.Sin(PlayTime*6+e.FromWave)*34);
                    if(e.Look==1&&clear&&delta.magnitude>3)
                        direction=V.Rotate(direction,Math.Sign(N.Sin(e.FromWave+PlayTime*2))*22);
                    // CombatWorld already advances the standard pursuer at 58/32.
                    velocity=direction*speed*Slow(e)-(actor.Shooter?V.zero:delta.normalized*(58f/32));
                    actor.Aim=direction;
                }
                foreach(var other in World.Enemies)
                {
                    if(other==actor||!other.Alive)continue;
                    V gap=p-other.Position;
                    if(gap.sqrMagnitude>4)continue;
                    float space=actor.Radius+other.Radius+.32f-gap.magnitude;
                    if(space>0)velocity+=gap.normalized*(space*3);
                }
                actor.Position=Floor.Move(p,actor.Radius,velocity*dt);
            }
            ShiftTime=Math.Max(0,ShiftTime-dt);
            int calls=0;
            foreach(var e in entries){
                if(!e.Actor.Alive)continue;
                if(e.Has(Omen.Storm)&&PlayTime>=e.StormAt&&V.Distance(target,e.Actor.Position)<11&&Floor.Visible(target,e.Actor.Position)){
                    e.StormAt=PlayTime+5.5f;
                    for(int j=-2;j<=2;j++)Throw(e,V.Rotate((target-e.Actor.Position).normalized,j*17),4.5f,13,10);
                    sound?.Invoke("enemy.warning",e.Actor.Id,0,0);
                }
                if(e.Guardian)e.Plating=Math.Min(e.Maximum*.14f,e.Plating+dt*e.Maximum/e.Endurance);
                if(!e.Guardian&&e.Look is not (4 or 6 or 7 or 8))continue;
                var delta=target-e.Actor.Position;
                if(e.Look==8&&delta.magnitude>4){e.NextBurst=.8f;continue;}
                if(e.Look!=7&&delta.magnitude>13)continue;
                if(e.NextBurst>.68f)e.Focus=delta.normalized;
                e.NextBurst-=dt;
                if(e.NextBurst>0)continue;
                if(e.Guardian){Burst(e,target);continue;}
                if(e.Look==7){
                    if(summons<6){calls+=2;summons++;}
                    e.NextBurst=8;
                }else if(e.Look==6){
                    for(int i=0;i<3;i++)Throw(e,e.Focus,8+i*1.9f,17,14);
                    e.NextBurst=3.25f;
                }else{
                    bool blast=e.Look==8;
                    float start=17+e.Volley++*37;
                    for(int j=0;j<12;j++)if(blast||j%6!=0)
                        Throw(e,V.Rotate(V.right,start+j*30),blast?5.6f:4.6f+Wave*.017f,blast?4:14,blast?16:11);
                    e.NextBurst=blast?3:3.8f-Wave*.017f;
                }
                sound?.Invoke("enemy.warning",e.Actor.Id,0,0);
            }
            if(calls>0)AddTroops(calls,true);
        }
        void Burst(Entry e,V target)
        {
            var boss=e.Actor;
            int wave=e.FromWave,burst=e.Volley++;
            bool finale=wave==Limit&&Phase==3;
            int rays=wave switch{7=>8,14=>10,21=>9,28=>12,35=>15,42=>14,49=>16,55=>15,61=>18,_=>finale?20:Phase==2?15:12};
            float aim=(float)(Math.Atan2(target.y-boss.Position.y,target.x-boss.Position.x)*180/Math.PI);
            for(int i=0;i<rays;i++){
                float u=(float)i/rays;
                float angle=wave switch{
                    14=>aim+(u-.45f)*145,
                    21=>burst*29+i/3*120+i%3*13,
                    28=>burst*-24+u*360,
                    35=>aim+i/5*120+i%5*10-20,
                    42=>u*360+burst*31+(i%2==0?7:-7),
                    49=>aim+i/4*90+i%4*9-14+burst*22,
                    55=>aim+u*360+burst*(i%2==0?12:-12),
                    61=>aim+i/6*120+burst*19+i%6*12-30,
                    67 when Phase==2=>aim+burst*31+(i/5)*120+(i%5-2)*11,
                    67 when finale=>aim+u*360+burst*(i%2==0?19:-19)+9,
                    67=>aim+u*360+burst*17,
                    _=>u*360+burst*17};
                float velocity=finale?5.2f:wave>40?4.4f:3.85f;
                if((wave==28||wave>=42)&&i%2==0)velocity*=.69f;
                Throw(e,V.Rotate(V.right,angle),velocity,16,12);
            }
            Dominion(e,target,wave,burst);
            TotalBursts++;
            e.NextBurst=finale?1.45f:wave==Limit?Phase==2?1.85f:2.2f:3.3f-wave*.016f+Math.Min(5,BossesAlive-1)*.33f;
            sound?.Invoke("enemy.warning",boss.Id,0,0);
        }
        public void Dispose(){if(disposed)return;disposed=true;World.Close();}
    }
}