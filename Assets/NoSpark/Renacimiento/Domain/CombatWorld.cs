using System;
using System.Collections.Generic;
namespace NoSpark.Renacimiento
{
    public sealed class Combatant
    {
        public readonly string Id;public readonly bool Shooter;public readonly bool IsPlayer;
        public EnemyRole Role {get;}public V AttackPoint;
        public bool LiveContact,LiveFollowUp; internal bool CableSideContact;public V Position,Aim=V.right;public float Health,Radius;public int PatternStep;public long LastDamageExecution;public int AttackState;public float AttackRemaining,Recovery,Clock;
        public Combatant(string id,V p,bool shooter=false,bool player=false,EnemyRole role=EnemyRole.Standard){Role=role;Id=id;Position=p;Shooter=shooter;IsPlayer=player;Health=player?100:shooter?48:56;Radius=player?10f/32:11f/32;Recovery=shooter?.92f:.7f;}
        public bool Alive=>Health>0;
        public bool Interrupt(){if(Role==EnemyRole.CableWinch||Role==EnemyRole.SlagBellows||Role==EnemyRole.Quietud||Role==EnemyRole.WaterPump||Role==EnemyRole.FurnaceBell||Role==EnemyRole.Porter&&AttackState==1||!Alive||(AttackState!=1&&!(((Role==EnemyRole.Rusher||Role==EnemyRole.Closer||Role==EnemyRole.RailKeeper)&&AttackState==2||Role==EnemyRole.Stapler&&AttackState==4))))return false;AttackState=0;AttackRemaining=0;Recovery=Role==EnemyRole.Rusher?1.6f:Shooter?1.8f:1.1f;return true;}
    }
    public sealed class Projectile
    {
        public V Position,Direction;public readonly float Speed,Damage;public float Remaining;public readonly long Execution;public readonly bool Own;public int BouncesRemaining,PiercesRemaining;public readonly System.Collections.Generic.HashSet<string> HitTargets=new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
        internal bool SplitsOnHit {get;set;}
        internal bool MarksEcho {get;set;}
        public long SplinterParent {get;internal set;}
        public bool IsSplinter=>SplinterParent>0;
        public Team Team {get;private set;}public bool Active {get;private set;}=true;public bool Deflected {get;private set;}public Influence Grace {get;private set;}
        public Projectile(V position,V direction,float speed,float range,float damage,Team team,long execution,bool own=false)
        {Position=position;Direction=direction.normalized;Speed=speed;Remaining=range;Damage=damage;Team=team;Execution=execution;Own=own;}
        public bool Deflect(Influence zone){if(!Active||Deflected)return false;Deflected=true;Team=Team.Neutral;Direction=zone.Direction;Grace=zone;return true;}
        public void Stop(){Active=false;}
        public void Advance(float distance){distance=N.Min(distance,Remaining);Position+=Direction*distance;Remaining=N.Max(0,Remaining-distance);if(Grace!=null&&!Grace.Contains(Position,.055f))Grace=null;}
        public void Bounce(V normal){Direction=(Direction- normal*(2*V.Dot(Direction,normal))).normalized;BouncesRemaining=Math.Max(0,BouncesRemaining-1);Position+=Direction*.02f;}
    }
    public sealed partial class CombatWorld
    {
        readonly IWorldPhysics physics;readonly Action<string,string,long,float> publish;readonly string spaceId;bool rhythmTurned;
        public HeartAuthority Heart {get;}=new HeartAuthority();public BellowsWork Bellows {get;}=new BellowsWork();public CartWork Cart {get;}=new CartWork();
        public Combatant Player {get;}public Integrity Integrity {get;}=new Integrity();public List<Combatant> Enemies {get;}=new List<Combatant>();
        public List<Projectile> Projectiles {get;}=new List<Projectile>();public NeedleCycle Needle {get;private set;}public PulseForm Form {get;private set;}
        public readonly V BellowsPosition=new V(-2.3f,1.25f),RailA=new V(0,-1.9f),RailB=new V(0,1.9f),CartSize=new V(.65f,1.6f);
        // Authored layout data only; both physics and presentation consume these footprints.
        public V CoverFirst {get;}=new V(3,2.5f);public V CoverSecond {get;}=new V(3,-2.5f);
        public V CartPosition=>V.Lerp(RailA,RailB,Cart.Position);
        public float Elapsed {get;private set;}public float PulseRemaining {get;private set;}public Influence PulseVolume {get;private set;}
        public float DodgeCooldown {get;private set;}public float DashRemaining {get;private set;}V dashDirection,lockedAim;long execution;bool emitted;
        readonly HashSet<string> struck=new HashSet<string>(),windAffected=new HashSet<string>();bool pulseHadEffect;
        public V NeedleDirection=>lockedAim;
        public bool Completed=>Enemies.TrueForAll(e=>!e.Alive);public bool Defeated=>Integrity.Value<=0;
        public bool OwnProjectileActive=>Projectiles.Exists(s=>s.Own&&s.Active);
        public bool TwinNeedle {get;private set;}public bool BounceNeedle {get;private set;}public bool PiercingNeedle {get;private set;}public bool CursedEmber {get;private set;}public bool TwinNeedleUsed {get;private set;}
        public bool SplinterSpool {get;private set;}
        readonly List<Projectile> pendingSplinters=new List<Projectile>();
        public bool Invulnerable=>DashRemaining>0 && .18f-DashRemaining<.12f-1e-5f;
        public CombatWorld(IWorldPhysics physics,Action<string,string,long,float> publish,bool safe,NeedleKind kind,PulseForm form,V start,bool tacticalEntrance=false,bool despertar=false,string space="",bool sinergia=false,bool foundry=false,bool twinNeedle=false,bool bounceNeedle=false,bool cursedEmber=false,bool repeatPressure=false,bool repeatOvens=false,bool tramaFoundry=false,bool archiveRun=false)
        {
            this.physics=physics??throw new ArgumentNullException(nameof(physics));this.publish=publish;spaceId=space??"";TramaFoundry=tramaFoundry;ArchiveRunEnabled=archiveRun;Player=new Combatant("miga",start,player:true);Needle=new NeedleCycle(kind);Form=form;TwinNeedle=twinNeedle;BounceNeedle=bounceNeedle;CursedEmber=cursedEmber;
            if(!safe){
                Enemies.Add(new Combatant("cerrador",tacticalEntrance?new V(.8f,1.25f):new V(-2.7f,-.1f)));
                Enemies.Add(new Combatant("lanzadera",tacticalEntrance?new V(5.4f,1.25f):new V(6.7f,2.7f),true));
                if(tacticalEntrance)Enemies.Add(new Combatant("cerrador.flanco",new V(2,-1.3f)));
            }
            if(!safe&&despertar)ComposeDespertar(space);
            if (tramaFoundry && space == StableIds.Encounter)
            {
                Enemies.Clear();
                Enemies.Add(new Combatant("lavadero.cerrador", new V(-2.35f,-.10f), role:EnemyRole.Rusher){Health=40});
            }
            if(despertar&&sinergia&&space==WorldGraph.Regulator){CoverFirst=new V(2,-.3f);CoverSecond=new V(3,2.5f);var marker=Enemies.Find(e=>e.Id=="marcador");if(marker!=null)marker.Position=new V(4.15f,.425f);}
            Room=foundry?(repeatPressure?WorldGraph.RepeatPressureLayout:archiveRun&&space==WorldGraph.EchoDepot?ReaderChamber:
                archiveRun&&space==WorldGraph.Head?HeadCrossfire:WorldGraph.FoundryLayout(space)):null;if(Room!=null){BellowsPosition=Room.Bellows;RailA=Room.RailA;RailB=Room.RailB;CoverFirst=new V((Room.Solids[0].xMin+Room.Solids[0].xMax)*.5f,(Room.Solids[0].yMin+Room.Solids[0].yMax)*.5f);CoverSecond=new V((Room.Solids[1].xMin+Room.Solids[1].xMax)*.5f,(Room.Solids[1].yMin+Room.Solids[1].yMax)*.5f);ComposeFoundryEnemies(space,repeatPressure,repeatOvens);}
            PrimeEncounterRhythm();Heart.Changed+=HeartChanged;physics.SetCart(CartPosition,HasCart?CartSize:V.zero);
        }
        void HeartChanged(string k,string d)=>Emit(k,d);
        void PrimeEncounterRhythm()
        {
            if(Enemies.Count<2)return;
            float gap=(spaceId==WorldGraph.FoundryRegulation||spaceId==WorldGraph.EchoDepot)? .42f : spaceId==WorldGraph.CosturaScreens ? .34f : .24f;
            int slot=0;
            foreach(var e in Enemies)
            {
                if(!e.Alive||e.Role==EnemyRole.FurnaceBell||e.Role==EnemyRole.WaterPump||e.Role==EnemyRole.Quietud)continue;
                e.Recovery+=slot++*gap;
            }
        }
        void Emit(string k,string d="",long e=0,float amount=0)=>publish?.Invoke(k,d,e,amount);
        public void Close(){Heart.Changed-=HeartChanged;Heart.Reset();CloseCostura();Bellows.Cancel();Cart.Cancel();foreach(var s in Projectiles)s.Stop();Projectiles.Clear();pendingSplinters.Clear();echoMarks.Clear();Needle.Cancel();PulseVolume=null;PulseRemaining=0;}
        public IHeartReceiver Receiver(string id)=>id=="Reparto"&&CosturaHasReparto?Reparto:id=="Fuelle"&&HasBellows?Bellows:id=="Carro"&&HasCart?Cart:null;
        public V ReceiverPosition(IHeartReceiver r)=>ReferenceEquals(r,Reparto)?GameSession.CosturaDesk:ReferenceEquals(r,Bellows)?BellowsPosition:CartPosition;
        public bool CanSelect(IHeartReceiver r)=>r!=null&&r.Available&&V.Distance(Player.Position,ReceiverPosition(r))<=6&&physics.ReceiverVisible(Player.Position,ReceiverPosition(r),ReferenceEquals(r,Cart));
        public bool ClocksReady=>Heart.Location==HeartLocation.Frame&&Heart.Cooldown<=1e-5f&&Needle.Phase==NeedlePhase.Ready&&!OwnProjectileActive&&DodgeCooldown<=1e-5f;
        public bool Select(NeedleKind kind,PulseForm form){if(!Enum.IsDefined(typeof(NeedleKind),kind)||!Enum.IsDefined(typeof(PulseForm),form))return false;Needle=new NeedleCycle(kind);Form=form;return true;}
        public void ConfigureExpedition(bool twin,bool bounce,bool piercing,bool cursed,bool splinterSpool=false,bool echoNeedle=false)
        {
            TwinNeedle=twin;BounceNeedle=bounce;PiercingNeedle=piercing;CursedEmber=cursed;SplinterSpool=splinterSpool;
            EchoNeedle=echoNeedle;
            if(!EchoNeedle)echoMarks.Clear();
        }
        public bool Request(CommandKind kind,string target="")
        {
            if(Defeated)return false;
            switch(kind){case CommandKind.Recover:return Heart.Recover();case CommandKind.Transfer:var r=Receiver(target);return Heart.Transfer(r,CanSelect(r));case CommandKind.Order:RefreshCosturaStaple();if(CosturaOrderBlocked()){Emit("order.rejected","Grapa: recuperar permanece disponible");return false;}return Heart.Order(Pulse);case CommandKind.Pulse:return Heart.TryPulse(Pulse);default:return false;}
        }
        public void Step(float dt,FrameInput input,bool safe=false)
        {
            N.Time(dt);if(Defeated)return;
            if(input.Aim.sqrMagnitude>.001f)Player.Aim=input.Aim.normalized;
            Heart.Step(0); // disabled receiver must return before it may do physical work
            // Priority matches C02/C05: recovery, then transfer, contextual order, explicit pulse.
            if(!safe){if(input.Recover)Request(CommandKind.Recover);else if(input.Transfer)Request(CommandKind.Transfer,input.Receiver);else if(input.Order)Request(CommandKind.Order);else if(input.Pulse)Request(CommandKind.Pulse);}
            Integrity.Step(dt);DodgeCooldown=N.Max(0,DodgeCooldown-dt);
            V move=input.Move.magnitude>1?input.Move.normalized:input.Move;
            if(!safe&&input.Dodge&&DodgeCooldown<=1e-5f&&DashRemaining<=0){dashDirection=move.sqrMagnitude>.01f?move.normalized:Player.Aim;DashRemaining=.18f;DodgeCooldown=1.1f;Emit("dodge.accepted");}
            if(DashRemaining>0){float t=N.Min(dt,DashRemaining);Player.Position=physics.Move(Player.Position,Player.Radius,dashDirection*(1.5f*t/.18f));DashRemaining=N.Max(0,DashRemaining-t);}
            else Player.Position=physics.Move(Player.Position,Player.Radius,move*(150f/32*dt));
            if(safe)return;
            // Small physical steps preserve wind/travel boundaries; one player/needle step per input frame.
            float left=dt;
            while(left>1e-6f&&!Defeated){float t=N.Min(left,.01f);if(Heart.TravelRemaining>1e-5f)t=N.Min(t,Heart.TravelRemaining);if(Bellows.Busy&&Bellows.Remaining>1e-5f)t=N.Min(t,Bellows.Remaining);StepWorld(t);left-=t;}
            if(Defeated)return;
            bool flying=OwnProjectileActive;float delay=Needle.Phase==NeedlePhase.Ready?NeedleTuning.Preparation(Needle.Kind):Needle.Phase==NeedlePhase.Preparation?Needle.Remaining:0;
            Needle.Step(dt,input.Fire,Needle.Kind==NeedleKind.Close||!OwnProjectileActive,BeginNeedle,ImpactNeedle);
            // Existing own projectile moves once; newly emitted projectile only receives residual time.
            foreach(var s in Projectiles)if(s.Active&&s.Own)TickProjectile(s,flying?dt:N.Max(0,dt-delay));
            PublishSplinters();
            Projectiles.RemoveAll(s=>!s.Active);
        }
        void StepWorld(float dt)
        {
            Elapsed+=dt;var previous=Cart.Phase;Cart.Step(dt,CanMoveCart);physics.SetCart(CartPosition,HasCart?CartSize:V.zero);if(previous!=Cart.Phase){Emit("cart.state",Cart.Phase.ToString());if(CosturaRoom&&Cart.Phase==WorkPhase.Ready&&(Cart.Position<.001f||Cart.Position>.999f)){CosturaCartTrips++;Emit("costura.cart.arrived","Carro aparcado. Su chapa detiene disparos; R recupera el latido.");}}
            Influence wind=Bellows.Phase==WorkPhase.Working&&ReferenceEquals(Heart.Host,Bellows)?new Influence(BellowsPosition,V.right,5.8f,1.65f):null;
            if(wind!=null){Push(wind,Player,2.4f*dt,"bellows");foreach(var e in Enemies)Push(wind,e,2.4f*dt,"bellows");}
            if(wind==null&&!Bellows.Busy)windAffected.Clear();
            RefreshCosturaStaple();foreach(var e in Enemies)EnemyStep(e,dt);
            foreach(var s in Projectiles)if(s.Active&&!s.Own)TickProjectile(s,dt);
            if(echoMarks.Count>0&&!Defeated)StepEchoMarks();
            Reparto.Step(dt);Bellows.Step(dt);Heart.Step(dt);bool active=PulseRemaining>0;PulseRemaining=N.Max(0,PulseRemaining-dt);if(active&&PulseRemaining<=0&&!pulseHadEffect)Emit("pulse.empty");
        }
        bool CanMoveCart(float from,float to)
        {
            var box=CartWork.Swept(V.Lerp(RailA,RailB,from),V.Lerp(RailA,RailB,to),CartSize);
            if(CartWork.Overlaps(box,Player.Position,Player.Radius+.035f))return false;
            foreach(var e in Enemies)if(e.Alive&&CartWork.Overlaps(box,e.Position,e.Radius+.035f))return false;return true;
        }
        bool Visible(Influence z,V p)=>physics.Visible(z.Origin+z.Direction*.02f,p);
        void Push(Influence z,Combatant actor,float distance,string source="pulse")
        {if(actor.Role==EnemyRole.Quietud||actor.Role==EnemyRole.WaterPump||actor.Role==EnemyRole.FurnaceBell||actor.Role==EnemyRole.Porter&&actor.AttackState==1)return;if(!actor.Alive||!z.Contains(actor.Position,actor.Radius)||!Visible(z,actor.Position))return;if(!actor.IsPlayer&&actor.Interrupt()){Emit("enemy.interrupted",actor.Id);Emit(source+".interrupted",actor.Id);}V before=actor.Position;actor.Position=physics.Move(actor.Position,actor.Radius,z.Direction*distance);if(source=="bellows"&&V.Distance(before,actor.Position)>.0001f&&windAffected.Add(actor.Id))Emit("bellows.displaced",actor.Id);}
        void Pulse()
        {
            pulseHadEffect=false;PulseVolume=Influence.Pulse(Form,Player.Position,Player.Aim);PulseRemaining=.12f;foreach(var e in Enemies){if(!e.Alive||!PulseVolume.Contains(e.Position,e.Radius)||!Visible(PulseVolume,e.Position))continue;pulseHadEffect=true;Emit("pulse.affected",e.Id);Push(PulseVolume,e,1.25f);}
        }
        void EnemyStep(Combatant e,float dt)
        {
            if(!e.Alive||Defeated)return;e.Clock+=dt;if(CosturaEnemyStep(e,dt)||LiveEnemyStep(e,dt)||PulsoEnemyStep(e,dt)||SpecialEnemyStep(e,dt))return;
            if(e.AttackState==1){e.AttackRemaining-=dt;if(e.AttackRemaining<=1e-5f){ExecuteEnemy(e);e.AttackState=0;e.Recovery=e.Shooter?1.8f:1.1f;}return;}
            e.Recovery-=dt;var delta=Player.Position-e.Position;
            if(e.Recovery<=0&&delta.magnitude<(e.Shooter?8.5f:1.45f)&&physics.Visible(e.Position,Player.Position)){BeginAttack(e,delta.normalized);return;}
            if(e.Shooter)return;var step=delta.normalized*(58f/32*dt);V before=e.Position;e.Position=physics.Move(e.Position,e.Radius,step);
            if(V.Distance(before,e.Position)<step.magnitude*.25f)e.Position=physics.Move(e.Position,e.Radius,V.Perpendicular(delta.normalized)*(Math.Sign(N.Sin(e.Clock*.35f)+.1f)*58f/32*dt));
        }
        public void BeginAttack(Combatant e,V aim){e.Aim=aim.sqrMagnitude>.001f?aim.normalized:V.right;e.AttackState=1;e.AttackRemaining=e.Shooter?.8f:.6f;Emit("enemy.warning",e.Id);}
        void ExecuteEnemy(Combatant e)
        {
            if(e.Shooter){for(int i=-1;i<=1;i++)Spawn(e.Position,V.Rotate(e.Aim,i*15),100f/32,14,10,Team.Enemy,false);return;}
            var d=Player.Position-e.Position;if(d.magnitude<=1.4f+Player.Radius&&(d.magnitude<=Player.Radius||V.Dot(d.normalized,e.Aim)>=.25f)&&physics.Visible(e.Position,Player.Position))DamagePlayer(10);
        }
        void BeginNeedle(){lockedAim=Player.Aim;struck.Clear();emitted=false;echoMarkedThisShot=false;execution++;costuraNeedleExecution=execution;if(TwinNeedle)TwinNeedleUsed=true;Emit("needle.started",Needle.Kind.ToString(),execution);}
        void ImpactNeedle()
        {
            if(Needle.Kind==NeedleKind.Thrown)
            {
                if(emitted)return;
                emitted=true;
                if(OwnProjectileActive)throw new InvalidOperationException("Own projectile cap");
                int count=TwinNeedle?2:1;
                for(int i=0;i<count;i++)
                {
                    float spread=TwinNeedle?(i==0?-7:7):0;
                    var needle=Spawn(Player.Position,V.Rotate(lockedAim,spread),420f/32,4.5f,CursedEmber?14:20,Team.Player,true);
                    needle.SplitsOnHit=SplinterSpool;
                    needle.MarksEcho=EchoNeedle;
                }
                if(CursedEmber)
                {
                    // These needles belong to the volley already admitted by ImpactNeedle.
                    for(int i=-1;i<=1;i++)
                        if(!TwinNeedle||i==0)
                            AddProjectile(Player.Position,V.Rotate(lockedAim,i*22),420f/32,4.5f,12,Team.Player,true);
                }
                return;
            }
            if(CosturaHasScreen)foreach(var t in CosturaTensors)if(InArc(t-Player.Position,.2f,lockedAim)&&physics.Visible(Player.Position,t))HitCosturaTensor(costuraNeedleExecution);
            foreach(var e in Enemies)if(e.Alive&&!struck.Contains(e.Id)&&InArc(e.Position-Player.Position,e.Radius,lockedAim)&&physics.Visible(Player.Position,e.Position)){struck.Add(e.Id);DamageEnemy(e,14,execution);}
        }
        public static bool InArc(V delta,float radius,V aim)=>delta.magnitude<=1.2f+radius&&(delta.sqrMagnitude<1e-6f||V.Dot(delta.normalized,aim.normalized)>=N.Cos(45*N.Deg2Rad)-1e-6f);
        public Projectile Spawn(V p,V aim,float speed,float range,float damage,Team team,bool own)
        {
            if(own&&OwnProjectileActive&&!TwinNeedle)throw new InvalidOperationException("Own projectile cap");
            return AddProjectile(p,aim,speed,range,damage,team,own);
        }
        Projectile AddProjectile(V p,V aim,float speed,float range,float damage,Team team,bool own)
        {
            var projectile=new Projectile(p,aim,speed,range,damage,team,++execution,own);
            if(own&&BounceNeedle)projectile.BouncesRemaining=1;
            if(own&&PiercingNeedle)projectile.PiercesRemaining=1;
            Projectiles.Add(projectile);
            Emit("projectile.emitted",team.ToString(),projectile.Execution);
            return projectile;
        }
        public void DamageEnemy(Combatant e,float damage,long id=0,V? source=null,bool projectile=false){if(!e.Alive||damage<=0)return;if(!CosturaDamageAllowed(e,source??Player.Position,id)||!FoundryDamageAllowed(e,source??Player.Position,id,projectile))return;float before=e.Health;e.Health=N.Max(0,e.Health-(e.Role==EnemyRole.LoadDistributor||e.Role==EnemyRole.Quietud||e.Role==EnemyRole.FurnaceBell||e.Role==EnemyRole.WaterPump?1:damage));if(e.Role==EnemyRole.WaterPump&&e.Alive){e.LiveFollowUp=false;e.AttackState=0;e.Recovery=1.1f;foreach(var p in Projectiles)p.Stop();Emit("guardian.phase","Cierre de bomba liberado; otro canal entra en presi?n");}if(e.Role==EnemyRole.FurnaceBell&&e.Alive){e.PatternStep++;e.AttackState=4;e.AttackRemaining=1.1f;foreach(var p in Projectiles)p.Stop();Emit("guardian.phase","Un cierre liberado; Campana se repliega");}CosturaDeliveryHit(e);if(e.Role==EnemyRole.Stapler&&e.AttackState==2){e.AttackState=0;e.Recovery=2;StapledReceiver="";Emit("costura.message","Pinza liberada con la aguja. Recuperar permanece disponible.");}if(e.Role==EnemyRole.Quietud)QuietudHit(e);if(!e.Alive)e.AttackState=0;if(projectile && e.Role==EnemyRole.DispatchProwler && e.Alive) InterruptDispatchProwler(e);PulsoImpact(e,source??Player.Position);Emit("enemy.damage",e.Id,id,before-e.Health);if(!e.Alive){if(!rhythmTurned&&Enemies.Exists(a=>a.Alive)){rhythmTurned=true;Emit("encounter.turning_point",e.Id,id,0);}Emit("enemy.defeated",e.Id,id);}}
        public void DamagePlayer(float damage)
        {
            if(CursedEmber&&damage>0&&!Invulnerable&&Integrity.Value>0)
            {
                float before=Integrity.Value;Integrity.Restore(0);Player.Health=0;Emit("player.damage","",0,before);return;
            }
            float previous=Integrity.Value;if(Integrity.Damage(damage,Invulnerable)){Player.Health=Integrity.Value;Emit("player.damage","",0,previous-Integrity.Value);}
        }
        // Continuous event ordering: solid wins ties, defense wins actor ties, then terminal contact.
        public void TickProjectile(Projectile s,float dt)
        {
            float left=dt;int budget=3;
            while(s.Active&&left>1e-6f&&budget-->0){
                float distance=N.Min(s.Speed*left,s.Remaining);V from=s.Position,to=from+s.Direction*distance;float best=1.00001f;bool solid=false;bool tensor=false;Combatant actor=null;Influence deflect=null;
                float? wall=physics.SolidEntry(from,to,.055f);if(wall.HasValue){best=wall.Value;solid=true;}
                float exit=s.Grace!=null&&s.Grace.Contains(from,.055f)?s.Grace.Exit(from,to,.055f):0;
                foreach(var e in Targets(s)){
                    if(exit>=1)continue;float offset=exit>0?N.Min(1,exit+.0001f):0;float? hit=Influence.CircleEntry(V.Lerp(from,to,offset),to,e.Position,e.Radius+.055f);
                    if(!hit.HasValue)continue;float f=offset+(1-offset)*hit.Value;if(f<best-1e-6f){best=f;actor=e;solid=false;}
                }
                if(CosturaHasScreen&&s.Own)foreach(var t in CosturaTensors){var contact=Influence.CircleEntry(from,to,t,.24f);if(contact.HasValue&&contact.Value<best-1e-6f){best=contact.Value;tensor=true;actor=null;solid=false;}}
                if(!s.Deflected){
                    if(PulseRemaining>1e-5f)FindZone(PulseVolume,from,to,ref best,ref deflect,solid);
                    if(Bellows.Phase==WorkPhase.Working&&ReferenceEquals(Heart.Host,Bellows))FindZone(new Influence(BellowsPosition,V.right,5.8f,1.65f),from,to,ref best,ref deflect,solid);
                }
                if(best>1){s.Advance(distance);if(s.Remaining<=1e-6f)s.Stop();break;}
                s.Advance(distance*best);left=N.Max(0,left-distance*best/s.Speed);
                if(deflect!=null){s.Deflect(deflect);if(ReferenceEquals(deflect,PulseVolume))pulseHadEffect=true;Emit("projectile.deflected","neutral",s.Execution);continue;}
                if(tensor){HitCosturaTensor(s.Execution);s.Stop();continue;}
                if(actor!=null)
                {
                    if(actor.IsPlayer)DamagePlayer(s.Damage);
                    else
                    {
                        float before=actor.Health;
                        DamageEnemy(actor,s.Damage,s.Execution,s.Position-s.Direction*.1f,projectile:true);
                        s.HitTargets.Add(actor.Id);
                        if(actor.Health<before)
                        {
                            if(s.SplitsOnHit)QueueSplinters(s,actor.Id);
                            if(s.MarksEcho&&EchoNeedle&&!echoMarkedThisShot)MarkEcho(s.Position,actor.Id);
                            if(s.IsSplinter)Emit("carrete.hit",actor.Id,s.Execution,before-actor.Health);
                        }
                        if(s.Own&&s.PiercesRemaining>0){s.PiercesRemaining--;s.Advance(.02f);Emit("projectile.pierce",actor.Id,s.Execution);continue;}
                    }
                    Emit("projectile.contact",actor.Id,s.Execution);
                }
                else if(s.Own&&s.BouncesRemaining>0){V normal=N.Abs(s.Direction.x)>N.Abs(s.Direction.y)?new V(0,1):new V(1,0);s.Bounce(normal);Emit("projectile.bounce","wall",s.Execution);continue;}
                else {Emit("projectile.cover","solid",s.Execution);if(CartWork.Overlaps(CartWork.Swept(CartPosition,CartPosition,CartSize),s.Position,.07f))Emit("cart.cover",s.Team.ToString(),s.Execution);}
                s.Stop();
            }
        }
        void QueueSplinters(Projectile needle,string target)
        {
            // Children first join the world after the current projectile sweep.
            for(int side=-1;side<=1;side+=2)
            {
                var shard=new Projectile(needle.Position,V.Rotate(needle.Direction,55*side),8.5f,2.7f,8,Team.Player,++execution)
                    {SplinterParent=needle.Execution};
                shard.HitTargets.Add(target);
                pendingSplinters.Add(shard);
            }
            Emit("carrete.split",target,needle.Execution);
        }
        void PublishSplinters()
        {
            foreach(var shard in pendingSplinters)
            {
                Projectiles.Add(shard);
                Emit("carrete.fragment",shard.SplinterParent.ToString(System.Globalization.CultureInfo.InvariantCulture),shard.Execution);
            }
            pendingSplinters.Clear();
        }
        IEnumerable<Combatant> Targets(Projectile s){if(s.Team!=Team.Player&&!Defeated)yield return Player;foreach(var e in Enemies)if(e.Alive&&s.Team!=Team.Enemy&&!s.HitTargets.Contains(e.Id))yield return e;}
        void FindZone(Influence z,V from,V to,ref float best,ref Influence chosen,bool solid)
        {if(z==null)return;var f=z.Entry(from,to,.055f);if(!f.HasValue||!Visible(z,V.Lerp(from,to,f.Value)))return;if(f.Value<best-1e-6f||(N.Abs(f.Value-best)<=1e-6f&&!solid)){best=f.Value;chosen=z;}}
    }
}

