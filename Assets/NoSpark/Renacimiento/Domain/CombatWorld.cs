using System;
using System.Collections.Generic;
namespace NoSpark.Renacimiento
{
    public sealed class Combatant
    {
        public readonly string Id;public readonly bool Shooter;public readonly bool IsPlayer;
        public EnemyRole Role {get;}public V AttackPoint;
        internal V[] RenacerWarningEnds;
        internal float AtrioLastreUntil,AtrioLastreResistsUntil;
        public bool LiveContact,LiveFollowUp; internal bool CableSideContact;public V Position,Aim=V.right;public float Health,Radius;public int PatternStep;public long LastDamageExecution;public int AttackState;public float AttackRemaining,Recovery,Clock;
        public const float PlayerRadius = 10f/32;
        public Combatant(string id,V p,bool shooter=false,bool player=false,EnemyRole role=EnemyRole.Standard){Role=role;Id=id;Position=p;Shooter=shooter;IsPlayer=player;Health=player?100:shooter?48:56;Radius=player?PlayerRadius:11f/32;Recovery=shooter?.92f:.7f;}
        public bool Alive=>Health>0;
        public bool Interrupt(){if(Role==EnemyRole.CableWinch||Role==EnemyRole.SlagBellows||Role==EnemyRole.Quietud||Role==EnemyRole.WaterPump||Role==EnemyRole.FurnaceBell||Role==EnemyRole.Porter&&AttackState==1||!Alive||(AttackState!=1&&!(((Role==EnemyRole.Rusher||Role==EnemyRole.Closer||Role==EnemyRole.RailKeeper)&&AttackState==2||Role==EnemyRole.Stapler&&AttackState==4))))return false;AttackState=0;AttackRemaining=0;Recovery=Role==EnemyRole.Rusher?1.6f:Shooter?1.8f:1.1f;return true;}
    }
    public sealed class Projectile
    {
        internal bool RelicShard, StoryMain;
        internal NoriaRun.Entry NoriaOwner;
        public bool BreaksBarrier=>NoriaOwner?.Breaker==true;
        internal readonly V LaunchPosition;
        public V Position,Direction;public readonly float Speed,Damage;public float Remaining;public readonly long Execution;public readonly bool Own;public int BouncesRemaining,PiercesRemaining;public readonly System.Collections.Generic.HashSet<string> HitTargets=new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
        internal bool SplitsOnHit {get;set;}
        internal bool MarksEcho {get;set;}
        internal long EchoVolley {get;set;}
        internal RicochetSweepVolley SweepVolley {get;set;}
        internal string PiercedForSweep {get;set;}
        internal bool ReflectedAfterPierce {get;set;}
        public bool VigiliaDisc { get; internal set; }
        internal void ReturnVigiliaDisc(){Team=Team.Player;Deflected=true;}
        internal AtrioVolley AtrioPowerVolley {get;set;}
        internal string DefenseSource { get; set; }
        public bool TargetsDefense => DefenseSource != null;
        internal bool SureCrit;public long SplinterParent {get;internal set;}
        public bool IsSplinter=>SplinterParent>0;
        public bool SurfaceRicochet { get; internal set; }
        V surfaceOrigin;
        internal SolidSurfaceContact? SurfaceDeparture {get;private set;}
        public Team Team {get;private set;}public bool Active {get;private set;}=true;public bool Deflected {get;private set;}public Influence Grace {get;private set;}
        public Projectile(V position,V direction,float speed,float range,float damage,Team team,long execution,bool own=false)
        {LaunchPosition=Position=position;Direction=direction.normalized;Speed=speed;Remaining=range;Damage=damage;Team=team;Execution=execution;Own=own;}
        public bool Deflect(Influence zone){if(!Active||Deflected)return false;Deflected=true;Team=Team.Neutral;Direction=zone.Direction;Grace=zone;return true;}
        public void Stop(){Active=false;}
        public void Advance(float distance)
        {
            distance=N.Min(distance,Remaining);
            Position+=Direction*distance;
            Remaining=N.Max(0,Remaining-distance);
            if(Grace!=null&&!Grace.Contains(Position,.055f))Grace=null;
            if(SurfaceDeparture.HasValue&&(Position-surfaceOrigin).sqrMagnitude>1e-10f)SurfaceDeparture=null;
        }
        public void Bounce(V normal){Direction=(Direction- normal*(2*V.Dot(Direction,normal))).normalized;BouncesRemaining=Math.Max(0,BouncesRemaining-1);Position+=Direction*.02f;}

        internal bool ReflectSurface(SolidSurfaceContact contact)
        {
            const float tolerance = .00001f;
            var normal = contact.Normal;
            if (SurfaceDeparture.HasValue || V.Dot(Direction, normal) >= -tolerance) return false;
            V outgoing = Direction - normal * (2 * V.Dot(Direction, normal));
            var corner = contact.CornerNormal;
            if (V.Dot(outgoing, corner) < -tolerance)
                outgoing -= corner * (2 * V.Dot(outgoing, corner));
            if (V.Dot(outgoing, normal) < -tolerance || V.Dot(outgoing, corner) < -tolerance) return false;
            Direction = outgoing.normalized;
            SurfaceDeparture = contact;
            surfaceOrigin = Position;
            BouncesRemaining--;
            return true;
        }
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
        public bool Expedition { get; }
        public RoomFootprint Footprint { get; }
        public V CartPosition=>V.Lerp(RailA,RailB,Cart.Position);
        public float Elapsed {get;private set;}public float PulseRemaining {get;private set;}public Influence PulseVolume {get;private set;}
        public float DodgeCooldown {get;private set;}public float DashRemaining {get;private set;}V dashDirection,lockedAim;long execution;bool emitted;
        readonly HashSet<string> struck=new HashSet<string>(),windAffected=new HashSet<string>();bool pulseHadEffect;
        public V NeedleDirection=>lockedAim;
        // An optional defense never invalidates an already-cleared campaign encounter.
        public bool Completed=>DefenseActive||!RenacerReinforcementsPending&&Enemies.TrueForAll(e=>!e.Alive);public bool Defeated=>Integrity.Value<=0;
        public bool OwnProjectileActive=>Projectiles.Exists(s=>s.Own&&s.Active);
        public bool TwinNeedle {get;private set;}public bool BounceNeedle {get;private set;}public bool PiercingNeedle {get;private set;}public bool CursedEmber {get;private set;}public bool TwinNeedleUsed {get;private set;}
        public const int SurfaceRicochetLimit = 4;
        public const float SurfaceRicochetRange = 12;
        public const float ThrownNeedleSpeed = 13.125f;
        public bool SurfaceRicochetEnabled { get; }
        public bool SplinterSpool {get;private set;}
        readonly bool allowDodge;
        readonly List<Projectile> pendingSplinters=new List<Projectile>();
        public bool Invulnerable=>DashRemaining>0 && .18f-DashRemaining<.12f-1e-5f;
        public CombatWorld(IWorldPhysics physics,Action<string,string,long,float> publish,bool safe,NeedleKind kind,PulseForm form,V start,bool tacticalEntrance=false,bool despertar=false,string space="",bool sinergia=false,bool foundry=false,bool twinNeedle=false,bool bounceNeedle=false,bool cursedEmber=false,bool repeatPressure=false,bool repeatOvens=false,bool tramaFoundry=false,bool archiveRun=false,bool expedition=false,
            PreparedEnemyComposition? preparedComposition=null,IReadOnlyList<V> preparedPositions=null,bool surfaceRicochet=false,bool renacerCombat=false,bool renacerExpansion=false,bool alternateCampanaFlank=false,bool allowDodge=true,bool rescueArrival=false,bool expandedRescue=false,bool brassArchive=false,bool repartoEdition=false,int repertoryVisit=0,bool dockBoss=false,bool viveroEdition=false,bool windEdition=false,bool cisternEdition=false,bool pathsEdition=false,bool vigiliaEdition=false,bool atrioEdition=false, bool refugeEdition=false, int refugeVisit=0, bool intenseRegulation=false, bool recoverFirstDeliveryKeeper=false, bool recoverReturnWorkshopCross=false)
        {
            this.allowDodge=allowDodge;
            windUsesThreeLanes=pathsEdition;
            BrassArchive=brassArchive&&expedition&&archiveRun&&IsCasaRoom(space);
            this.physics=physics??throw new ArgumentNullException(nameof(physics));this.publish=publish;spaceId=space??"";TramaFoundry=tramaFoundry;Expedition=expedition;ArchiveRunEnabled=archiveRun;Player=new Combatant("miga",start,player:true);Needle=new NeedleCycle(kind);Form=form;TwinNeedle=twinNeedle;BounceNeedle=bounceNeedle;CursedEmber=cursedEmber;
            SurfaceRicochetEnabled=expedition&&tramaFoundry&&surfaceRicochet;
            RenacerExpansion=expedition&&tramaFoundry&&archiveRun&&renacerExpansion;
            campanaAlternateFlank=CampanaRedesignEnabled&&alternateCampanaFlank;
            bool keepWorkshopCross = recoverReturnWorkshopCross && repartoEdition && archiveRun &&
                expedition && !safe && spaceId == WorldGraph.ReturnWorkshop && !preparedComposition.HasValue;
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
            CasaTurnos=BrassArchive && spaceId==WorldGraph.EchoTurns && physics is ICasaTurnos turnos && turnos.CasaTurnosEnabled;
            Room=foundry?(CasaTurnos?TurnosLayout:repeatPressure?WorldGraph.RepeatPressureLayout:archiveRun&&space==WorldGraph.EchoDepot?ReaderChamber:
                archiveRun&&space==WorldGraph.Head?HeadCrossfire:WorldGraph.FoundryLayout(space)):null;
            RenacerEncounter = renacerCombat && !safe && foundry && expedition && tramaFoundry && Room != null &&
                !preparedComposition.HasValue && (spaceId == WorldGraph.FoundryPressure && !repeatPressure ||
                spaceId == WorldGraph.FoundryOvens && !repeatOvens);
            RepertoryEncounter = !safe && expedition && tramaFoundry && Room != null &&
                !preparedComposition.HasValue && !repeatPressure && !repeatOvens && !RenacerEncounter &&
                RepertoryRoom(spaceId,repertoryVisit);
            if (Room != null)
            {
                BellowsPosition=Room.Bellows;RailA=Room.RailA;RailB=Room.RailB;
                CoverFirst=new V((Room.Solids[0].xMin+Room.Solids[0].xMax)*.5f,(Room.Solids[0].yMin+Room.Solids[0].yMax)*.5f);
                CoverSecond=new V((Room.Solids[1].xMin+Room.Solids[1].xMax)*.5f,(Room.Solids[1].yMin+Room.Solids[1].yMax)*.5f);
                if (!RepertoryEncounter && !CasaTurnos && !RenacerEncounter && !keepWorkshopCross && !preparedComposition.HasValue && !safe && Expedition && TramaFoundry)
                    (preparedComposition, preparedPositions) = CampaignEnemyExpansion(space, repeatPressure, repeatOvens, archiveRun);
                if (RepertoryEncounter) ComposeRepertory(repertoryVisit);
                else if (RenacerEncounter) ComposeRenacerEncounter();
                else if (!preparedComposition.HasValue && (safe || !ComposePilotEncounter()))
                    ComposeFoundryEnemies(space, repeatPressure, repeatOvens);
            }
            Footprint = (expandedRescue ? WorldGraph.ExpandedRescueFootprint(spaceId) : rescueArrival ? WorldGraph.RescueFootprint(spaceId) : null) ??
                (archiveRun ? WorldGraph.ArchiveFootprint(spaceId)??WorldGraph.WindFootprint(spaceId)??(cisternEdition?WorldGraph.CisternFootprint(spaceId):null)??(pathsEdition?WorldGraph.PathsFootprint(spaceId):null)??(vigiliaEdition?WorldGraph.VigiliaFootprint(spaceId):null)??(atrioEdition?WorldGraph.AtrioFootprint(spaceId):null)??(refugeEdition?WorldGraph.RefugeFootprint(spaceId):null) : null);
            if (rescueArrival && spaceId==WorldGraph.RescueDungeon && !safe)
            {
                Enemies.Clear();
                Enemies.Add(new Combatant("rescate.rondador",new V(1.46f,.15f),role:EnemyRole.Rusher)
                    { Health=28, Recovery=.85f });
            }
            if (expandedRescue && spaceId==WorldGraph.RescueCrossing && !safe)
            {
                Enemies.Clear();
                Enemies.Add(new Combatant("rescate.cerrador.cruce",new V(-.4f,.6f),role:EnemyRole.Rusher)
                    { Health=30, Recovery=1.3f });
                Enemies.Add(new Combatant("rescate.lanzadera.cruce",new V(5.2f,1.6f),shooter:true)
                    { Health=27, Recovery=1.5f });
            }
            if (Expedition) Cart.Available=Bellows.Available=false;
            PreparedComposition=preparedComposition;
            if(preparedComposition.HasValue)
            {
                if(safe)throw new ArgumentException("A prepared composition requires an active encounter.",nameof(preparedComposition));
                ComposeEnemyExpansion(preparedComposition.Value,preparedPositions);
            }
            bool repartoRoom = repartoEdition && archiveRun && expedition && InReparto(spaceId);
            if (RenacerExpansion && !safe && !preparedComposition.HasValue && !repartoRoom) ComposeRenacerExpansionRoom();
            RegulationEncounter=RenacerExpansion && foundry && spaceId==WorldGraph.FoundryRegulation && !preparedComposition.HasValue &&
                physics is IRegulationEncounter regulation && regulation.RegulationEncounterEnabled;
            if (RegulationEncounter && !safe) ArrangeRegulationEncounter(intenseRegulation);
            if (BrassArchive && !safe && spaceId==WorldGraph.EchoDepot) ComposeBrassIndex();
            if (CasaTurnos && !safe && !preparedComposition.HasValue) ComposeCasaTurnos();
            if (dockBoss && repartoRoom && spaceId==WorldGraph.DispatchDock && !safe && !preparedComposition.HasValue)
                ComposeCustodio();
            if (viveroEdition && archiveRun && expedition && !safe && !preparedComposition.HasValue)
                ComposeViveroEncounter();
            if (windEdition && !safe && WorldGraph.WindSpace(spaceId)) ComposeWindEncounter(spaceId);
            if (atrioEdition && !safe && WorldGraph.AtrioSpace(spaceId)) ComposeAtrioEncounter(spaceId);
            if (refugeEdition && !safe && WorldGraph.RefugeSpace(spaceId)) ComposeRefugeEncounter(spaceId,refugeVisit);
            if (vigiliaEdition && !safe && WorldGraph.VigiliaSpace(spaceId)) ComposeVigiliaEncounter(spaceId);
            if (pathsEdition && !safe && WorldGraph.PathsSpace(spaceId)) ComposePathsCombat(spaceId);
            if (cisternEdition && !safe && WorldGraph.CisternSpace(spaceId)) ComposeCisternEncounter(spaceId);
            bool keepDeliveryGuard = recoverFirstDeliveryKeeper && spaceId == WorldGraph.FirstDeliveryHall;
            if (repartoRoom && RepartoWorkroom(spaceId) && !keepDeliveryGuard && !keepWorkshopCross)
                Enemies.Clear();
            if (BrassArchive && spaceId==WorldGraph.EchoTurns)
                foreach (var actor in Enemies)
                {
                    if (actor.Role==EnemyRole.NestBuilder) actor.Health=36;
                    else if (actor.Role==EnemyRole.RailKeeper) actor.Health=40;
                }
            if (!RenacerEncounter && pilotActors == null && Compas == null) PrimeEncounterRhythm();
            Heart.Changed+=HeartChanged;physics.SetCart(CartPosition,HasCart?CartSize:V.zero);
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
        public void Close(){Heart.Changed-=HeartChanged;Heart.Reset();CloseCostura();Bellows.Cancel();Cart.Cancel();foreach(var s in Projectiles)s.Stop();Projectiles.Clear();pendingSplinters.Clear();echoMarks.Clear();echoMarkThisShot=null;LastRicochetSweep=null;Needle.Cancel();PulseVolume=null;PulseRemaining=0;}
        public IHeartReceiver Receiver(string id)=>Expedition?null:id=="Reparto"&&CosturaHasReparto?Reparto:id=="Fuelle"&&HasBellows?Bellows:id=="Carro"&&HasCart?Cart:null;
        public V ReceiverPosition(IHeartReceiver r)=>ReferenceEquals(r,Reparto)?GameSession.CosturaDesk:ReferenceEquals(r,Bellows)?BellowsPosition:CartPosition;
        public bool CanSelect(IHeartReceiver r)=>!Expedition&&r!=null&&r.Available&&V.Distance(Player.Position,ReceiverPosition(r))<=6&&physics.ReceiverVisible(Player.Position,ReceiverPosition(r),ReferenceEquals(r,Cart));
        public bool ClocksReady=>Heart.Location==HeartLocation.Frame&&Heart.Cooldown<=1e-5f&&Needle.Phase==NeedlePhase.Ready&&!OwnProjectileActive&&DodgeCooldown<=1e-5f;
        public bool Select(NeedleKind kind,PulseForm form){if(!Enum.IsDefined(typeof(NeedleKind),kind)||!Enum.IsDefined(typeof(PulseForm),form))return false;Needle=new NeedleCycle(kind);Form=form;return true;}
        public void ConfigureExpedition(bool twin,bool bounce,bool piercing,bool cursed,bool splinterSpool=false,bool echoNeedle=false)
            => ConfigureExpedition(twin,bounce,piercing,cursed,splinterSpool,echoNeedle,false);
        public void ConfigureExpedition(bool twin,bool bounce,bool piercing,bool cursed,bool splinterSpool,bool echoNeedle,bool acquiredBounce)
        {
            TwinNeedle=twin;BounceNeedle=bounce;PiercingNeedle=piercing;CursedEmber=cursed;SplinterSpool=splinterSpool;
            ricochetAcquired=acquiredBounce;
            EchoNeedle=echoNeedle;
            if(!EchoNeedle)echoMarks.Clear();
        }
        public bool Request(CommandKind kind,string target="")
        {
            if(Defeated||Expedition)return false;
            switch(kind){case CommandKind.Recover:return Heart.Recover();case CommandKind.Transfer:var r=Receiver(target);return Heart.Transfer(r,CanSelect(r));case CommandKind.Order:RefreshCosturaStaple();if(CosturaOrderBlocked()){Emit("order.rejected","Grapa: recuperar permanece disponible");return false;}return Heart.Order(Pulse);case CommandKind.Pulse:return Heart.TryPulse(Pulse);default:return false;}
        }
        internal static V Walk(IWorldPhysics physics,V origin,float radius,V move,float dt)
            => physics.Move(origin,radius,move*(150f/32*dt));

        public void Step(float dt,FrameInput input,bool safe=false,bool allowSafeNeedle=false)
        {
            N.Time(dt);if(Defeated)return;
            if(input.Aim.sqrMagnitude>.001f)Player.Aim=input.Aim.normalized;
            Heart.Step(0); // disabled receiver must return before it may do physical work
            // Priority matches C02/C05: recovery, then transfer, contextual order, explicit pulse.
            if(!safe){if(input.Recover)Request(CommandKind.Recover);else if(input.Transfer)Request(CommandKind.Transfer,input.Receiver);else if(input.Order)Request(CommandKind.Order);else if(input.Pulse)Request(CommandKind.Pulse);}
            Integrity.Step(dt);DodgeCooldown=N.Max(0,DodgeCooldown-dt);
            V move=input.Move.magnitude>1?input.Move.normalized:input.Move;
            V playerBefore=Player.Position;
            if(allowDodge&&!safe&&input.Dodge&&DodgeCooldown<=1e-5f&&DashRemaining<=0){dashDirection=move.sqrMagnitude>.01f?move.normalized:Player.Aim;DashRemaining=.18f;DodgeCooldown=Noria?.DodgeTime??1.1f;Emit("dodge.accepted");}
            if(DashRemaining>0){float t=N.Min(dt,DashRemaining);Player.Position=physics.Move(Player.Position,Player.Radius,dashDirection*((Noria?.DashDistance??1.5f)*t/.18f));DashRemaining=N.Max(0,DashRemaining-t);}
            else Player.Position=Walk(physics,Player.Position,Player.Radius,move,dt*(Noria?.WalkRate??(HasRelic(18)?1.04f:1)));
            walking=V.Distance(playerBefore,Player.Position)>.00001f;
            stationary=walking?0:stationary+dt;
            if (TowerActive)
            {
                Elapsed+=dt;
                StepTowers(dt,playerBefore);
                if (!Defeated) StepNeedle(dt,input.Fire);
                Projectiles.RemoveAll(s=>!s.Active);
                return;
            }
            if (safe)
            {
                if (allowSafeNeedle)
                {
                    StepNeedle(dt,input.Fire);
                    Projectiles.RemoveAll(s=>!s.Active);
                }
                return;
            }
            if (RenacerExpansion || RepertoryEncounter) renacerWalkDirection = move;
            if (RenacerEncounter && dt > 0) renacerPlayerVelocity = (Player.Position - playerBefore) / dt;
            // Small physical steps preserve wind/travel boundaries; one player/needle step per input frame.
            float left=dt;
            while(left>1e-6f&&!Defeated){float t=N.Min(left,.01f);if(Heart.TravelRemaining>1e-5f)t=N.Min(t,Heart.TravelRemaining);if(Bellows.Busy&&Bellows.Remaining>1e-5f)t=N.Min(t,Bellows.Remaining);StepWorld(t);left-=t;}
            if(Defeated)
            {
                if (RenacerEncounter) { ClearRenacerThreatsOnDefeat(); Projectiles.RemoveAll(s=>!s.Active); }
                return;
            }
            StepNeedle(dt,input.Fire);
            CloseHostileProjectilesOnVictory();
            Projectiles.RemoveAll(s=>!s.Active);
        }

        void StepNeedle(float dt, bool fire)
        {
            long beforeShot=execution;bool flying=OwnProjectileActive;float delay=Needle.Phase==NeedlePhase.Ready?NeedleTuning.Preparation(Needle.Kind):Needle.Phase==NeedlePhase.Preparation?Needle.Remaining:0;
            Needle.StoryClock=HasRelic(1);
            Needle.Step(dt,fire,Needle.Kind==NeedleKind.Close||Noria!=null||!OwnProjectileActive,BeginNeedle,ImpactNeedle);
            // Existing own projectile moves once; newly emitted projectile only receives residual time.
            foreach(var s in Projectiles)if(s.Active&&s.Own)TickProjectile(s,(Noria!=null?s.Execution<=beforeShot:flying)?dt:N.Max(0,dt-delay));
            PublishSplinters();
        }
        void StepWorld(float dt)
        {
            Elapsed+=dt;
            RelicStep(dt);
            StepAtrioMechanisms(dt);
            if (!Expedition)
            {
                var previous=Cart.Phase;Cart.Step(dt,CanMoveCart);physics.SetCart(CartPosition,HasCart?CartSize:V.zero);if(previous!=Cart.Phase){Emit("cart.state",Cart.Phase.ToString());if(CosturaRoom&&Cart.Phase==WorkPhase.Ready&&(Cart.Position<.001f||Cart.Position>.999f)){CosturaCartTrips++;Emit("costura.cart.arrived","Carro aparcado. Su chapa detiene disparos; R recupera el latido.");}}
            }
            Influence wind=Bellows.Phase==WorkPhase.Working&&ReferenceEquals(Heart.Host,Bellows)?new Influence(BellowsPosition,V.right,5.8f,1.65f):null;
            if(wind!=null){Push(wind,Player,2.4f*dt,"bellows");foreach(var e in Enemies)Push(wind,e,2.4f*dt,"bellows");}
            if(wind==null&&!Bellows.Busy)windAffected.Clear();
            RefreshCosturaStaple();
            if (RenacerEncounter) StepRenacerActors(dt);
            else
            {
                foreach(var e in Enemies) EnemyStep(e,dt);
                if (pilotActors != null) ResolvePilotTurn();
            }
            if (RenacerEncounter && Defeated) ClearRenacerThreatsOnDefeat();
            CloseHostileProjectilesOnVictory();
            foreach(var s in Projectiles)if(s.Active&&!s.Own)TickProjectile(s,dt);
            if(echoMarks.Count>0&&!Defeated)StepEchoMarks();
            ActivatePendingPicket();
            StepDefense();
            Reparto.Step(dt);Bellows.Step(dt);Heart.Step(dt);bool active=PulseRemaining>0;PulseRemaining=N.Max(0,PulseRemaining-dt);if(active&&PulseRemaining<=0&&!pulseHadEffect)Emit("pulse.empty");
        }
        void CloseHostileProjectilesOnVictory()
        {
            // Completed also covers an already-cleared room hosting an optional defense.
            if (!Defeated && !DefenseActive && Completed) StopHostileProjectiles(victory:true);
        }

        void StopHostileProjectiles(bool victory=false)
        {
            foreach (var shot in Projectiles)
            {
                if (!shot.Active || shot.Team == Team.Player&&!shot.VigiliaDisc) continue;
                shot.Stop();
                if (victory) Emit("projectile.cancelled","victory",shot.Execution);
            }
        }

        bool CanMoveCart(float from,float to)
        {
            var box=CartWork.Swept(V.Lerp(RailA,RailB,from),V.Lerp(RailA,RailB,to),CartSize);
            if(CartWork.Overlaps(box,Player.Position,Player.Radius+.035f))return false;
            foreach(var e in Enemies)if(e.Alive&&CartWork.Overlaps(box,e.Position,e.Radius+.035f))return false;return true;
        }
        bool Visible(Influence z,V p)=>physics.Visible(z.Origin+z.Direction*.02f,p);
        void Push(Influence z,Combatant actor,float distance,string source="pulse")
        {if(actor==Bivalva||IsExpansionAnchored(actor.Role)||actor.Role==EnemyRole.Quietud||actor.Role==EnemyRole.WaterPump||actor.Role==EnemyRole.FurnaceBell||actor.Role==EnemyRole.Porter&&actor.AttackState==1)return;if(!actor.Alive||!z.Contains(actor.Position,actor.Radius)||!Visible(z,actor.Position))return;if(!actor.IsPlayer&&actor.Interrupt()){Emit("enemy.interrupted",actor.Id);Emit(source+".interrupted",actor.Id);}V before=actor.Position;actor.Position=physics.Move(actor.Position,actor.Radius,z.Direction*distance);if(source=="bellows"&&V.Distance(before,actor.Position)>.0001f&&windAffected.Add(actor.Id))Emit("bellows.displaced",actor.Id);}
        void Pulse()
        {
            pulseHadEffect=false;PulseVolume=Influence.Pulse(Form,Player.Position,Player.Aim);PulseRemaining=.12f;foreach(var e in Enemies){if(!e.Alive||e==Bivalva||IsExpansionAnchored(e.Role)||!PulseVolume.Contains(e.Position,e.Radius)||!Visible(PulseVolume,e.Position))continue;pulseHadEffect=true;Emit("pulse.affected",e.Id);Push(PulseVolume,e,1.25f);}
        }
        void EnemyStep(Combatant e,float dt)
        {
            if(!e.Alive||Defeated)return;
            if (IsAtrioEnemy(e.Role)) { StepAtrioEnemy(e,dt); return; }
            if (IsVigiliaEnemy(e.Role)) { StepVigiliaEnemy(e,dt); return; }
            if (IsPathsEnemy(e.Role)) { StepPathsEnemy(e,dt); return; }
            if (IsCisternEnemy(e.Role)) { StepCisternEnemy(e,dt); return; }
            if (IsWindEnemy(e.Role)) { StepWindEnemy(e,dt); return; }
            if (e == Sembradora) { e.Clock+=dt; StepSembradora(dt); return; }
            if (e == Custodio) { e.Clock+=dt; StepCustodio(dt); return; }
            if (e == Compas) { e.Clock += dt; StepCompas(e, dt); return; }
            if (GateCompasCompanion(e)) return;
            if (RepertoryEncounter && StepRepertory(e,dt)) return;
            e.Clock+=dt;if(ReferenceEquals(e,BrassIndex)){StepBrassIndex(e,dt);return;}if(StepPilotActor(e,dt)||StepDefenseAttacker(e,dt)||StepRenacerExpansionEnemy(e,dt)||RenacerEnemyStep(e,dt)||EnemyExpansionStep(e,dt)||CosturaEnemyStep(e,dt)||LiveEnemyStep(e,dt)||PulsoEnemyStep(e,dt)||SpecialEnemyStep(e,dt))return;
            if(e.AttackState==1){e.AttackRemaining-=dt;if(e.AttackRemaining<=1e-5f){ExecuteEnemy(e);e.AttackState=0;e.Recovery=e.Shooter?1.8f:1.1f;}return;}
            e.Recovery-=dt;var delta=Player.Position-e.Position;
            if(e.Recovery<=0&&delta.magnitude<(e.Shooter?8.5f:1.45f)&&physics.Visible(e.Position,Player.Position)){BeginAttack(e,delta.normalized);return;}
            if(e.Shooter)return;float walk=AtrioWalking(e);var step=delta.normalized*(58f/32*walk*dt);V before=e.Position;e.Position=physics.Move(e.Position,e.Radius,step);
            if(V.Distance(before,e.Position)<step.magnitude*.25f)e.Position=physics.Move(e.Position,e.Radius,V.Perpendicular(delta.normalized)*(Math.Sign(N.Sin(e.Clock*.35f)+.1f)*58f/32*walk*dt));
        }
        public void BeginAttack(Combatant e,V aim){e.Aim=aim.sqrMagnitude>.001f?aim.normalized:V.right;e.AttackState=1;e.AttackRemaining=e.Shooter?.8f:.6f;Emit("enemy.warning",e.Id);}
        void ExecuteEnemy(Combatant e)
        {
            if(Noria!=null){Noria.Swing(e);return;}
            if(e.Shooter){for(int i=-1;i<=1;i++)Spawn(e.Position,V.Rotate(e.Aim,i*15),100f/32,14,10,Team.Enemy,false);return;}
            var d=Player.Position-e.Position;if(d.magnitude<=1.4f+Player.Radius&&(d.magnitude<=Player.Radius||V.Dot(d.normalized,e.Aim)>=.25f)&&physics.Visible(e.Position,Player.Position))DamagePlayer(10);
        }
        void BeginNeedle(){lockedAim=Player.Aim;struck.Clear();emitted=false;echoMarkThisShot=null;execution++;costuraNeedleExecution=execution;if(TwinNeedle)TwinNeedleUsed=true;Emit("needle.started",Needle.Kind.ToString(),execution);}
        void ImpactNeedle()
        {
            if(Needle.Kind==NeedleKind.Thrown)
            {
                if(emitted)return;
                emitted=true;
                if(Noria!=null){lockedAim=Player.Aim;Noria.Shoot();return;}if(OwnProjectileActive)throw new InvalidOperationException("Own projectile cap");
                bool ricochet = SurfaceRicochetEnabled && BounceNeedle;
                var sweepVolley=PrepareSweepVolley(ricochet);
                var atrioVolley=PrepareAtrioVolley();
                float range = ricochet ? SurfaceRicochetRange : NeedleTuning.Range(NeedleKind.Thrown);
                if(HasRelic(3))range+=1;
                int count=TwinNeedle?2:1;
                long echoVolley=TwinNeedle && EchoNeedle && physics is IAdvancedEcho echo && echo.DoubleEchoEnabled
                    ? execution + 1 : 0;
                for(int i=0;i<count;i++)
                {
                    float spread=TwinNeedle?(i==0?-7:7):0;
                    var needle=AddProjectile(Player.Position,V.Rotate(lockedAim,spread),ThrownNeedleSpeed*(HasRelic(4)?1.12f:1),range,
                        CursedEmber?14:NeedleTuning.Damage(NeedleKind.Thrown),Team.Player,true,ricochet);
                    needle.StoryMain=LiveRelics!=null;
                    needle.SplitsOnHit=SplinterSpool;
                    needle.MarksEcho=EchoNeedle;
                    needle.EchoVolley=echoVolley;
                    needle.SweepVolley=sweepVolley;
                    needle.AtrioPowerVolley=atrioVolley;
                }
                RelicShot(CursedEmber?14:20,range);
                if(CursedEmber)
                {
                    // These needles belong to the volley already admitted by ImpactNeedle.
                    for(int i=-1;i<=1;i++)
                        if(!TwinNeedle||i==0)
                            AddProjectile(Player.Position,V.Rotate(lockedAim,i*22),ThrownNeedleSpeed,range,12,Team.Player,true,ricochet);
                }
                return;
            }
            if (TowerMoment==TowerBeat.Open && InArc(TowerTarget-Player.Position,AnchorRadius,lockedAim) &&
                physics.Visible(Player.Position,TowerTarget)) FastenTower(execution);
            if(CosturaHasScreen)foreach(var t in CosturaTensors)if(InArc(t-Player.Position,.2f,lockedAim)&&physics.Visible(Player.Position,t))HitCosturaTensor(costuraNeedleExecution);
            var closeVolley=lastrePower?PrepareAtrioVolley():null;
            foreach(var e in Enemies)
            {
                if(!e.Alive||struck.Contains(e.Id)||!InArc(e.Position-Player.Position,e.Radius,lockedAim)||!physics.Visible(Player.Position,e.Position))continue;
                struck.Add(e.Id);
                float before=e.Health;
                DamageEnemy(e,14,execution);
                if(e.Health<before)ApplyAtrioLastre(closeVolley,e,execution);
            }
        }
        public static bool InArc(V delta,float radius,V aim)=>delta.magnitude<=1.2f+radius&&(delta.sqrMagnitude<1e-6f||V.Dot(delta.normalized,aim.normalized)>=N.Cos(45*N.Deg2Rad)-1e-6f);
        public Projectile Spawn(V p,V aim,float speed,float range,float damage,Team team,bool own)
        {
            if(own&&OwnProjectileActive&&!TwinNeedle)throw new InvalidOperationException("Own projectile cap");
            return AddProjectile(p,aim,speed,range,damage,team,own);
        }
        Projectile AddProjectile(V p,V aim,float speed,float range,float damage,Team team,bool own,bool ricochet=false)
        {
            var projectile=new Projectile(p,aim,team==Team.Enemy?speed*(Noria?.EnemyTempo??1):speed,range,damage,team,++execution,own){SurfaceRicochet=ricochet};
            if(own&&BounceNeedle)projectile.BouncesRemaining=ricochet?SurfaceRicochetLimit:1;
            if(own&&PiercingNeedle)projectile.PiercesRemaining=1;
            Projectiles.Add(projectile);
            Emit("projectile.emitted",team.ToString(),projectile.Execution);
            return projectile;
        }
        public void DamageEnemy(Combatant e,float damage,long id=0,V? source=null,bool projectile=false,V? launchPosition=null){if(!e.Alive||damage<=0)return;if(Noria!=null){damage=Noria.LimitHit(e,damage);if(damage<=0)return;}damage=CustodioDamage(e,damage);if(damage<=0||!WindDamageAllowed(e,id)||!CisternDamageAllowed(e,id))return;if(!BrassDamageAllowed(e,id,source??Player.Position)||!CosturaDamageAllowed(e,source??Player.Position,id)||!FoundryDamageAllowed(e,source??Player.Position,id,projectile,launchPosition??Player.Position))return;float before=e.Health;e.Health=N.Max(0,e.Health-(e.Role==EnemyRole.LoadDistributor||e.Role==EnemyRole.Quietud||e.Role==EnemyRole.FurnaceBell||e.Role==EnemyRole.WaterPump||e.Role==EnemyRole.BrassIndex?1:damage));BrassSealHit(e);CustodioHit(e);if(e.Role==EnemyRole.WaterPump&&e.Alive){e.LiveFollowUp=false;e.AttackState=0;e.Recovery=1.1f;foreach(var p in Projectiles)p.Stop();Emit("guardian.phase","Cierre de bomba liberado; otro canal entra en presi?n");}if(e.Role==EnemyRole.FurnaceBell&&e.Alive){e.PatternStep++;e.AttackState=4;e.AttackRemaining=1.1f;foreach(var p in Projectiles)p.Stop();Emit("guardian.phase","Un cierre liberado; Campana se repliega");}PilotActorDamaged(e);RenacerExpansionHit(e,source??Player.Position);CosturaDeliveryHit(e);if(e.Role==EnemyRole.Stapler&&e.AttackState==2){e.AttackState=0;e.Recovery=2;StapledReceiver="";Emit("costura.message","Pinza liberada con la aguja. Recuperar permanece disponible.");}if(e.Role==EnemyRole.Quietud)QuietudHit(e);if(!e.Alive){e.AttackState=0;if(e==Compas)ReleaseCompasSupports();if(e.Role==EnemyRole.Picket)ResolvePicket(e);}if(projectile && e.Role==EnemyRole.DispatchProwler && e.Alive) InterruptDispatchProwler(e);PulsoImpact(e,source??Player.Position);Emit("enemy.damage",e.Id,id,before-e.Health);
            if (e.Alive) return;
            ClearAtrioOnVictory(e);
            if (!rhythmTurned && Enemies.Exists(a=>a.Alive))
            {
                rhythmTurned=true;
                Emit("encounter.turning_point",e.Id,id);
            }
            Emit("enemy.defeated",e.Id,id);
            CloseHostileProjectilesOnVictory();
        }
        public void DamagePlayer(float damage)
        {
            if(CursedEmber&&damage>0&&!Invulnerable&&Integrity.Value>0)
            {
                float before=Integrity.Value;Integrity.Restore(0);Player.Health=0;Emit("player.damage","",0,before);return;
            }
            if(HasRelic(87)&&Integrity.Value<=50)damage*=.92f;
            damage=Noria?.Hurt(damage)??damage;float previous=Integrity.Value;if(Integrity.Damage(damage,Invulnerable)){Player.Health=Integrity.Value;Emit("player.damage","",0,previous-Integrity.Value);RelicHurt(previous);}
        }
        // Continuous event ordering: solid wins ties, defense wins actor ties, then terminal contact.
        public void TickProjectile(Projectile s,float dt)
        {
            Noria?.Track(s,dt);float left=dt;int budget=s.SurfaceRicochet ? SurfaceRicochetLimit+4 : 3;
            while(s.Active&&left>1e-6f&&budget-->0){
                if(s.SurfaceRicochet&&s.Remaining<=1e-6f){s.Stop();break;}
                float distance=N.Min(s.Speed*left,s.Remaining);V from=s.Position,to=from+s.Direction*distance;float best=1.00001f;bool solid=false;bool tensor=false;Combatant actor=null;Influence deflect=null;
                SolidSurfaceContact? surface=null;
                float? wall;
                if((s.SurfaceRicochet||s.VigiliaDisc||s.AtrioPowerVolley?.Mampara==true) && physics is IProjectileSurfacePhysics surfaces){
                    surface=surfaces.ProjectileSolidEntry(from,to,.055f,s.SurfaceDeparture);wall=surface?.Fraction;
                }else wall=physics.SolidEntry(from,to,.055f);
                if(wall.HasValue){best=wall.Value;solid=true;}
                float exit=s.Grace!=null&&s.Grace.Contains(from,.055f)?s.Grace.Exit(from,to,.055f):0;
                if (exit < 1)
                {
                    float offset = exit > 0 ? N.Min(1, exit + .0001f) : 0;
                    if (s.TargetsDefense && !s.Deflected)
                    {
                        if (Defense == DefensePhase.Fighting && defenseMechanism.Alive)
                            FindProjectileTarget(s, defenseMechanism, from, to, offset, ref best, ref actor, ref solid);
                    }
                    else
                    {
                        if (s.Team != Team.Player && !Defeated)
                            FindProjectileTarget(s, Player, from, to, offset, ref best, ref actor, ref solid);
                        if (s.Team != Team.Enemy)
                            foreach (var target in Enemies)
                                if (target.Alive && !s.HitTargets.Contains(target.Id))
                                    FindProjectileTarget(s, target, from, to, offset, ref best, ref actor, ref solid);
                    }
                }
                int vigiliaAnchor=VigiliaAnchorContact(s,from,to,ref best);
                if(vigiliaAnchor>=0){actor=null;solid=false;}
                if(CosturaHasScreen&&s.Own)foreach(var t in CosturaTensors){var contact=Influence.CircleEntry(from,to,t,.24f);if(contact.HasValue&&contact.Value<best-1e-6f){best=contact.Value;tensor=true;actor=null;solid=false;}}
                if(!s.Deflected){
                    if(PulseRemaining>1e-5f)FindZone(PulseVolume,from,to,ref best,ref deflect,solid);
                    if(Bellows.Phase==WorkPhase.Working&&ReferenceEquals(Heart.Host,Bellows))FindZone(new Influence(BellowsPosition,V.right,5.8f,1.65f),from,to,ref best,ref deflect,solid);
                }
                bool screenHit=AtrioScreenContact(s,from,to,ref best);
                if(TowerMoment==TowerBeat.Open && TowerIntercept(s,from,to,best)) break;
                if(best>1){s.Advance(distance);if(s.Remaining<=1e-6f)s.Stop();break;}
                s.Advance(distance*best);left=N.Max(0,left-distance*best/s.Speed);
                if(screenHit){ConsumeAtrioScreen(s);continue;}
                if(deflect!=null)
                {
                    s.Deflect(deflect);
                    if(ReferenceEquals(deflect,PulseVolume))pulseHadEffect=true;
                    Emit("projectile.deflected","neutral",s.Execution);
                    CloseHostileProjectilesOnVictory();
                    continue;
                }
                if(vigiliaAnchor>=0){CutVigiliaAnchor(vigiliaAnchor,s);s.Stop();continue;}
                if(tensor){HitCosturaTensor(s.Execution);s.Stop();continue;}
                if(actor!=null)
                {
                    if(actor==defenseMechanism)DamageDefense(s.DefenseSource);
                    else if(actor.IsPlayer){
                        if(Noria!=null&&s.NoriaOwner!=null)Noria.Land(s.NoriaOwner,s.Damage);
                        else DamagePlayer(s.Damage);
                    }
                    else
                    {
                        float before=actor.Health;
                        if(s.RelicShard)Secondary(actor,s.Damage);
                        else DamageEnemy(actor,s.StoryMain?RelicDamage(actor,s.Damage,s.LaunchPosition):Noria?.Damage(s,actor)??s.Damage,s.Execution,s.Position-s.Direction*.1f,projectile:true,launchPosition:s.LaunchPosition);
                        s.HitTargets.Add(actor.Id);
                        bool damaged=actor.Health<before;
                        if(damaged)
                        {
                            if(s.StoryMain)RelicHit(actor);
                            if(s.Own)Noria?.Hit(actor);ApplyAtrioLastre(s.AtrioPowerVolley,actor,s.Execution);
                            if(s.SplitsOnHit)QueueSplinters(s,actor.Id);
                            if(s.MarksEcho&&EchoNeedle)MarkEcho(s,actor.Id);
                            if(s.IsSplinter)Emit("carrete.hit",actor.Id,s.Execution,before-actor.Health);
                            TryRicochetSweep(s,actor);
                        }
                        if(s.Own&&s.PiercesRemaining>0){
                            if(damaged&&s.SweepVolley!=null&&!s.Deflected) s.PiercedForSweep=actor.Id;
                            s.PiercesRemaining--;if(!s.SurfaceRicochet)s.Advance(.02f);
                            Emit("projectile.pierce",actor.Id,s.Execution);
                            if(s.SurfaceRicochet&&s.Remaining<=1e-6f)s.Stop();continue;
                        }
                    }
                    Emit("projectile.contact",actor.Id,s.Execution);
                }
                else
                {
                    if(solid)PlaceAtrioScreen(s,surface);
                    if(TryVigiliaReflection(s,surface)||TryProjectileBounce(s,surface))continue;
                    Emit("projectile.cover","solid",s.Execution);
                    if(!Expedition&&CartWork.Overlaps(CartWork.Swept(CartPosition,CartPosition,CartSize),s.Position,.07f))
                        Emit("cart.cover",s.Team.ToString(),s.Execution);
                }
                s.Stop();
            }
        }

        bool TryProjectileBounce(Projectile shot,SolidSurfaceContact? surface)
        {
            if(!shot.Own||shot.BouncesRemaining<=0)return false;
            if(shot.SurfaceRicochet)
            {
                if(shot.Remaining<=1e-6f||!surface.HasValue||!shot.ReflectSurface(surface.Value))return false;
                if(shot.PiercedForSweep!=null) shot.ReflectedAfterPierce=true;
                Emit("projectile.bounce","wall",shot.Execution,SurfaceRicochetLimit-shot.BouncesRemaining);
                return true;
            }
            V normal=N.Abs(shot.Direction.x)>N.Abs(shot.Direction.y)?new V(0,1):new V(1,0);
            shot.Bounce(normal);
            Emit("projectile.bounce","wall",shot.Execution);
            return true;
        }
        void QueueSplinters(Projectile needle,string target)
        {
            // Children first join the world after the current projectile sweep.
            for(int side=-1;side<=1;side+=2)
            {
                if(Noria!=null&&pendingSplinters.Count+Projectiles.Count>=240)break;
                var shard=Noria!=null?Noria.Shard(needle,side,++execution):
                    new Projectile(needle.Position,V.Rotate(needle.Direction,55*side),8.5f,2.7f,8,Team.Player,++execution)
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
        static void FindProjectileTarget(Projectile shot, Combatant target, V from, V to, float offset,
            ref float best, ref Combatant actor, ref bool solid)
        {
            float? hit = Influence.CircleEntry(V.Lerp(from, to, offset), to, target.Position, target.Radius + .055f);
            if (!hit.HasValue) return;
            float fraction = offset + (1 - offset) * hit.Value;
            // The winning solid has already resolved contact at this position.
            if (shot.SurfaceDeparture.HasValue && fraction <= 1e-6f && V.Dot(from - target.Position, shot.Direction) >= 0)
                return;
            if (fraction >= best - 1e-6f) return;
            best = fraction;
            actor = target;
            solid = false;
        }
        void FindZone(Influence z,V from,V to,ref float best,ref Influence chosen,bool solid)
        {if(z==null)return;var f=z.Entry(from,to,.055f);if(!f.HasValue||!Visible(z,V.Lerp(from,to,f.Value)))return;if(f.Value<best-1e-6f||(N.Abs(f.Value-best)<=1e-6f&&!solid)){best=f.Value;chosen=z;}}
    }
}
