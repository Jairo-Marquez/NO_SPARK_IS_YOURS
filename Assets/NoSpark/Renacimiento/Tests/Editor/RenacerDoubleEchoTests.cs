using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
using System.IO;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class RenacerDoubleEchoTests
    {
        sealed class EchoPhysics : IWorldPhysics, IAdvancedEcho
        {
            public EchoPhysics(bool enabled=true) { DoubleEchoEnabled=enabled; }
            public bool DoubleEchoEnabled { get; }
            public Func<V,V,bool> Visibility = (_,__) => true;
            public V Move(V position,float radius,V delta) => position;
            public float? SolidEntry(V from,V to,float radius) => null;
            public bool Visible(V from,V to) => Visibility(from,to);
            public bool ReceiverVisible(V from,V to,bool cart) => Visible(from,to);
            public void SetCart(V position,V size) { }
        }

        readonly List<(string kind,string detail,long execution,float amount)> facts = new();
        CombatWorld world;

        CombatWorld NewWorld(EchoPhysics physics=null,string space=WorldGraph.FoundryPressure)
        {
            var result=new CombatWorld(physics??new EchoPhysics(),(kind,detail,id,amount)=>facts.Add((kind,detail,id,amount)),
                false,NeedleKind.Thrown,PulseForm.Original,V.zero,space:space,foundry:true,tramaFoundry:true,
                expedition:true,archiveRun:true,surfaceRicochet:true);
            result.Enemies.Clear();
            return result;
        }

        [SetUp]
        public void ResetTrace() => facts.Clear();

        [TearDown]
        public void Dispose() => world?.Close();

        Combatant Target(string name,V at,float radius=.16f,EnemyRole role=EnemyRole.Standard)
        {
            var target = new Combatant(name,at,shooter:true,role:role){Health=100,Recovery=50,Radius=radius};
            world.Enemies.Add(target);
            return target;
        }

        void PairTargets()
        {
            Target("izquierdo",V.Rotate(V.right,-7)*2.55f);
            Target("derecho",V.Rotate(V.right,7)*3.10f);
        }

        static void Advance(CombatWorld w,float seconds)
        {
            for(float passed=0;passed<seconds-.0001f;)
            {
                float dt=Math.Min(.01f,seconds-passed);
                w.Step(dt,default);
                passed+=dt;
            }
        }

        void Shoot() => world.Step(.14f,new FrameInput{Fire=true,Aim=V.right});

        void Equip(ExpeditionPower a,ExpeditionPower b)
        {
            bool Has(ExpeditionPower power) => a==power||b==power;
            world.ConfigureExpedition(Has(ExpeditionPower.Twin),Has(ExpeditionPower.Bounce),
                Has(ExpeditionPower.Piercing),Has(ExpeditionPower.Ember),Has(ExpeditionPower.Spool),Has(ExpeditionPower.Echo));
        }

        [TestCase(ExpeditionPower.Twin,ExpeditionPower.Bounce)]
        [TestCase(ExpeditionPower.Twin,ExpeditionPower.Piercing)]
        [TestCase(ExpeditionPower.Twin,ExpeditionPower.Ember)]
        [TestCase(ExpeditionPower.Twin,ExpeditionPower.Spool)]
        [TestCase(ExpeditionPower.Twin,ExpeditionPower.Echo)]
        [TestCase(ExpeditionPower.Bounce,ExpeditionPower.Piercing)]
        [TestCase(ExpeditionPower.Bounce,ExpeditionPower.Ember)]
        [TestCase(ExpeditionPower.Bounce,ExpeditionPower.Spool)]
        [TestCase(ExpeditionPower.Bounce,ExpeditionPower.Echo)]
        [TestCase(ExpeditionPower.Piercing,ExpeditionPower.Ember)]
        [TestCase(ExpeditionPower.Piercing,ExpeditionPower.Spool)]
        [TestCase(ExpeditionPower.Piercing,ExpeditionPower.Echo)]
        [TestCase(ExpeditionPower.Ember,ExpeditionPower.Spool)]
        [TestCase(ExpeditionPower.Ember,ExpeditionPower.Echo)]
        [TestCase(ExpeditionPower.Spool,ExpeditionPower.Echo)]
        public void LegalPairKeepsItsPriorEffects(ExpeditionPower a,ExpeditionPower b)
        {
            bool Has(ExpeditionPower power) => a==power||b==power;
            string[] Run(bool enabled)
            {
                facts.Clear();
                world=NewWorld(new EchoPhysics(enabled));
                Equip(a,b);
                bool twin=Has(ExpeditionPower.Twin),ember=Has(ExpeditionPower.Ember);
                if(twin) PairTargets();
                else
                {
                    Target("uno",new V(1.65f,0));
                    Target("dos",new V(3.55f,0));
                }
                Shoot();
                var shots=world.Projectiles.Where(p=>p.Own).ToArray();
                Assert.That(shots.Length,Is.EqualTo(ember?(twin?3:4):twin?2:1));
                Assert.That(shots[0].Damage,Is.EqualTo(ember?14:20));
                Assert.That(shots.All(p=>p.BouncesRemaining==(Has(ExpeditionPower.Bounce)?4:0)),Is.True);
                Assert.That(shots.All(p=>p.PiercesRemaining==(Has(ExpeditionPower.Piercing)?1:0)),Is.True);
                Advance(world,1.75f);
                Assert.That(facts.Any(f=>f.kind=="carrete.fragment"),Is.EqualTo(Has(ExpeditionPower.Spool)));
                Assert.That(facts.Any(f=>f.kind=="projectile.pierce"),Is.EqualTo(Has(ExpeditionPower.Piercing)));
                Assert.That(facts.Count(f=>f.kind=="echo.pulsed"),Is.EqualTo(Has(ExpeditionPower.Echo)?1:0));
                Assert.That(facts.Count(f=>f.kind=="echo.paired"),Is.EqualTo(enabled&&twin&&Has(ExpeditionPower.Echo)?1:0));
                var trace=facts.Select(f=>$"{f.kind} {f.detail} {f.execution} {f.amount}").ToArray();
                world.Close();
                return trace;
            }
            var baseline=Run(false);
            var candidate=Run(true);
            if(!(Has(ExpeditionPower.Twin)&&Has(ExpeditionPower.Echo))) CollectionAssert.AreEqual(baseline,candidate);
        }

        [TestCase(0,24)]
        [TestCase(1,12)]
        [TestCase(2,12)]
        [TestCase(3,0)]
        public void OnePulseAppliesTheVisibleContributions(int occlusion,int damage)
        {
            var physics=new EchoPhysics();
            world=NewWorld(physics);
            Equip(ExpeditionPower.Twin,ExpeditionPower.Echo);
            PairTargets();
            Shoot();
            Advance(world,.25f);
            var mark=world.EchoMarks.Single();
            float due=mark.PulseAt;
            Assert.That(mark.SecondaryPosition.HasValue,Is.True);
            Assert.That(facts.Single(f=>f.kind=="echo.marked").amount,Is.EqualTo(1.25f));
            float remainder=facts.Single(f=>f.kind=="echo.paired").amount;
            Assert.That(remainder,Is.InRange(1.18f,1.24f));
            var overlap=Target("solape",new V(3f,1f));
            var edge=Target("borde",mark.SecondaryPosition.Value+new V(2.24f,0));
            physics.Visibility=(from,to)=>!to.Equals(overlap.Position) ||
                !(from.Equals(mark.Position)&&(occlusion&1)!=0 || from.Equals(mark.SecondaryPosition.Value)&&(occlusion&2)!=0);
            Advance(world,due-world.Elapsed-.018f);
            Assert.That(mark.Pulsed,Is.False);
            Assert.That(overlap.Health,Is.EqualTo(100));
            Advance(world,.03f);
            Assert.That(mark.Pulsed,Is.True);
            Assert.That(overlap.Health,Is.EqualTo(100-damage));
            Assert.That(edge.Health,Is.EqualTo(88));
            Assert.That(facts.Count(f=>f.kind=="echo.hit"&&f.detail==overlap.Id),Is.EqualTo(damage>0?1:0));
            Assert.That(facts.Count(f=>f.kind=="enemy.damage"&&f.detail==overlap.Id),Is.EqualTo(damage>0?1:0));
            Assert.That(facts.Single(f=>f.kind=="echo.pulsed").execution,Is.EqualTo(facts.Single(f=>f.kind=="echo.double.pulsed").execution));
            Advance(world,.6f);
            Assert.That(world.EchoMarks,Is.Empty);
            Assert.That(overlap.Health,Is.EqualTo(100-damage));
            Assert.That(facts.Count(f=>f.kind=="echo.marked"),Is.EqualTo(1),"Pulses do not trigger Echo");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ASecondPiercingHitFromOneNeedleNeverAddsACenter(bool gemela)
        {
            world=NewWorld();
            world.ConfigureExpedition(gemela,false,true,false,echoNeedle:true);
            var axis=V.Rotate(V.right,gemela?-7:0);
            Target("primero",axis*2.25f);
            Target("segundo",axis*3.50f);
            Shoot();
            Advance(world,.4f);
            Assert.That(facts.Count(f=>f.kind=="enemy.damage"),Is.EqualTo(2));
            Assert.That(facts.Where(f=>f.kind=="enemy.damage").Select(f=>f.execution).Distinct().Count(),Is.EqualTo(1));
            Assert.That(world.EchoMarks.Single().SecondaryPosition,Is.Null);
        }

        [Test]
        public void TwoMainNeedlesHittingOneTargetUseOneCenter()
        {
            world=NewWorld();
            Equip(ExpeditionPower.Twin,ExpeditionPower.Echo);
            Target("unico",new V(2.55f,0),.45f);
            Shoot();
            Advance(world,.35f);
            Assert.That(facts.Where(f=>f.kind=="enemy.damage").Select(f=>f.execution).Distinct().Count(),Is.EqualTo(2));
            Assert.That(world.EchoMarks.Single().SecondaryPosition,Is.Null);
        }

        [Test]
        public void BrasaExtraCanDamageADifferentTargetWithoutAddingCenter()
        {
            world=NewWorld();
            world.ConfigureExpedition(true,false,false,true,echoNeedle:true);
            Target("principal",V.Rotate(V.right,-7)*2.15f,.12f);
            Target("brasa",new V(3.3f,0),.12f);
            Shoot();
            Advance(world,.42f);
            Assert.That(facts.Single(f=>f.kind=="enemy.damage"&&f.detail=="brasa").amount,Is.EqualTo(12));
            Assert.That(world.EchoMarks.Single().SecondaryPosition,Is.Null);
        }

        [Test]
        public void SplinterCanDamageADifferentTargetWithoutAddingCenter()
        {
            world=NewWorld();
            world.ConfigureExpedition(true,false,false,false,splinterSpool:true,echoNeedle:true);
            Target("principal",V.Rotate(V.right,-7)*2.3f,.12f);
            Shoot();
            for(int i=0;i<32&&!world.Projectiles.Any(p=>p.IsSplinter);i++) world.Step(.01f,default);
            var shard=world.Projectiles.First(p=>p.IsSplinter);
            Target("astilla",shard.Position+shard.Direction*.45f,.10f);
            Advance(world,.65f);
            Assert.That(facts.Any(f=>f.kind=="carrete.hit"&&f.detail=="astilla"),Is.True);
            Assert.That(world.EchoMarks.Single().SecondaryPosition,Is.Null);
        }

        [Test]
        public void ASecondMainNeedleAfterDeadlineDoesNotPair()
        {
            world=NewWorld();
            Equip(ExpeditionPower.Twin,ExpeditionPower.Echo);
            PairTargets();
            Shoot();
            var late=world.Projectiles.Last();
            world.Projectiles.Remove(late);
            Advance(world,1.65f);
            world.TickProjectile(late,.50f);
            Assert.That(facts.Any(f=>f.kind=="enemy.damage"&&f.detail=="derecho"&&f.execution==late.Execution),Is.True);
            Assert.That(facts.Count(f=>f.kind=="echo.pulsed"),Is.EqualTo(1));
            Assert.That(facts.Any(f=>f.kind=="echo.paired"),Is.False);
        }

        [Test]
        public void PendingMarksFromDifferentVolleysDoNotShareCenters()
        {
            world=NewWorld();
            Equip(ExpeditionPower.Twin,ExpeditionPower.Echo);
            var earlier=Target("primera-descarga",V.Rotate(V.right,-7)*2.55f);
            Shoot();
            Advance(world,.73f);
            earlier.Health=0;
            Target("segunda-descarga",V.Rotate(V.right,7)*2.55f);
            Shoot();
            Advance(world,.25f);
            Assert.That(world.EchoMarks.Count,Is.EqualTo(2));
            Assert.That(world.EchoMarks.All(m=>!m.SecondaryPosition.HasValue&&!m.Pulsed),Is.True);
            Assert.That(world.EchoMarks[0].PulseAt,Is.LessThan(world.EchoMarks[1].PulseAt));
            Assert.That(facts.Count(f=>f.kind=="echo.marked"),Is.EqualTo(2));
        }

        [TestCase(false,0)]
        [TestCase(true,12)]
        public void DirectionalGuardUsesFirstVisibleCenter(bool firstOccluded,int damage)
        {
            var physics=new EchoPhysics();
            world=NewWorld(physics);
            Equip(ExpeditionPower.Twin,ExpeditionPower.Echo);
            PairTargets();
            Shoot();
            Advance(world,.25f);
            var mark=world.EchoMarks.Single();
            var guard=Target("portero",V.Lerp(mark.Position,mark.SecondaryPosition.Value,.5f),role:EnemyRole.Porter);
            guard.Aim=(mark.Position-guard.Position).normalized;
            if(firstOccluded) physics.Visibility=(from,to)=>!from.Equals(mark.Position)||!to.Equals(guard.Position);
            Advance(world,1.32f);
            Assert.That(guard.Health,Is.EqualTo(100-damage));
        }

        [TestCase(EnemyRole.FurnaceBell,false)]
        [TestCase(EnemyRole.FurnaceBell,true)]
        [TestCase(EnemyRole.WaterPump,false)]
        [TestCase(EnemyRole.WaterPump,true)]
        [TestCase(EnemyRole.Quietud,false)]
        [TestCase(EnemyRole.Quietud,true)]
        public void ProtectedGuardiansNeverLoseTwoClosures(EnemyRole role,bool exposed)
        {
            world=NewWorld();
            Equip(ExpeditionPower.Twin,ExpeditionPower.Echo);
            PairTargets();
            Shoot();
            Advance(world,.24f);
            var mark=world.EchoMarks.Single();
            Advance(world,mark.PulseAt-world.Elapsed-.02f);
            var guardian=Target("cierre",V.Lerp(mark.Position,mark.SecondaryPosition.Value,.5f),role:role);
            guardian.Health=3;
            if(exposed)
            {
                guardian.AttackState=3;
                guardian.Aim=V.Perpendicular((guardian.Position-mark.Position).normalized);
            }
            Advance(world,.03f);
            Assert.That(guardian.Health,Is.EqualTo(exposed?2:3));
            Assert.That(facts.Count(f=>f.kind=="enemy.damage"&&f.detail==guardian.Id),Is.EqualTo(exposed?1:0));
        }
    }

    public sealed class RenacerDoubleEchoLifecycleTests : ReviewTestScope
    {
        sealed class EchoPhysics : IWorldPhysics, IAdvancedEcho
        {
            public bool DoubleEchoEnabled => true;
            public V Move(V position,float radius,V delta) => position;
            public float? SolidEntry(V from,V to,float radius) => null;
            public bool Visible(V from,V to) => true;
            public bool ReceiverVisible(V from,V to,bool cart) => true;
            public void SetCart(V position,V size) { }
        }

        static SaveData Seed()
        {
            var state=FoundryExpeditionReview.InitialSnapshot(trama:true,airRestored:true);
            state.ExpeditionCount=state.Temporary.ExpeditionNumber=2;
            state.Temporary.Space=state.Checkpoint=WorldGraph.FoundryPressure;
            state.ClearedSpaces=new[]{StableIds.Encounter,WorldGraph.FoundryStore};
            foreach(var room in new[]{WorldGraph.FoundryStore,WorldGraph.FoundryPressure})
                state.DiscoveredSpaces=WorldGraph.Add(state.DiscoveredSpaces,room);
            state.Temporary.TwinNeedle=state.Temporary.EchoNeedle=true;
            state.Temporary.PowerOffers=new[]
            {
                new ExpeditionPowerOffer { Site=ExpeditionOfferSite.Entry,Options=new[]{ExpeditionPower.Twin,ExpeditionPower.Bounce},Selected=ExpeditionPower.Twin },
                new ExpeditionPowerOffer { Site=ExpeditionOfferSite.Store,Options=new[]{ExpeditionPower.Echo,ExpeditionPower.Piercing},Selected=ExpeditionPower.Echo }
            };
            return state;
        }

        static GameSession Open(string root) => new GameSession(new EchoPhysics(),new FixtureRepository(root),
            expedition:true,tramaFoundry:true,downstream:true,archiveRun:true,randomPowerOffers:true);

        static CombatWorld Prime(GameSession session)
        {
            var w=session.Combat;
            Assert.That(w.TwinNeedle&&w.EchoNeedle,Is.True);
            w.Enemies.Clear();
            w.Player.Position=V.zero;
            for(int i=-1;i<=1;i+=2)
                w.Enemies.Add(new Combatant("aguja"+i,V.Rotate(V.right,i*7)*2.7f,true){Health=100,Recovery=50});
            session.Step(.14f,new FrameInput { Aim=V.right,Fire=true });
            for(int i=0;i<28;i++) session.Step(.01f,default);
            Assert.That(w.EchoMarks.Single().SecondaryPosition.HasValue,Is.True);
            return w;
        }

        [Test]
        public void PauseFreezesTheOriginalDeadline()
        {
            var root=Path.Combine(FixtureRepository.AllowedRoot,"r13-pausa");
            using(var repo=new FixtureRepository(root)) repo.Commit(Seed(),0);
            using var session=Open(root);
            var world=Prime(session);
            var mark=world.EchoMarks.Single();
            float pausedAt=world.Elapsed;
            session.SetPaused(true);
            session.Step(2,default);
            Assert.That(world.Elapsed,Is.EqualTo(pausedAt));
            Assert.That(world.EchoMarks.Single().Pulsed,Is.False);
            session.SetPaused(false);
            for(int i=0;i<130&&!mark.Pulsed;i++) session.Step(.01f,default);
            Assert.That(mark.Pulsed,Is.True);
            Assert.That(world.Elapsed-mark.PulseAt,Is.InRange(0,.0101f));
        }

        [TestCase("retry")]
        [TestCase("travel")]
        [TestCase("continue")]
        public void NewCombatDiscardsPendingTransientPulse(string action)
        {
            var root=Path.Combine(FixtureRepository.AllowedRoot,"r13-nueva-sala");
            using(var repo=new FixtureRepository(root)) repo.Commit(Seed(),0);
            long revision;
            using(var session=Open(root))
            {
                var previous=Prime(session);
                revision=session.State.Revision;
                if(action=="retry")
                {
                    previous.Integrity.Restore(0);
                    Assert.That(session.Retry(),Is.True);
                }
                else if(action=="travel")
                {
                    foreach(var target in previous.Enemies) target.Health=0;
                    for(int i=0;i<60;i++) session.Step(.01f,default);
                    Assert.That(previous.EchoMarks.Single().Pulsed,Is.False);
                    Assert.That(session.Travel(WorldGraph.FoundryStore),Is.True);
                }
                if(action!="continue")
                {
                    Assert.That(session.Combat,Is.Not.SameAs(previous));
                    Assert.That(previous.EchoMarks,Is.Empty);
                    Assert.That(session.Combat.EchoMarks,Is.Empty);
                }
            }
            using var reopened=Open(root);
            Assert.That(reopened.State.Schema,Is.EqualTo(2));
            Assert.That(reopened.State.Temporary.PowerOffers.Length,Is.EqualTo(2));
            Assert.That(reopened.Combat.EchoMarks,Is.Empty);
            if(action=="continue")
            {
                Assert.That(reopened.State.Revision,Is.EqualTo(revision));
                Assert.That(reopened.Combat.TwinNeedle&&reopened.Combat.EchoNeedle,Is.True);
            }
        }
    }
}
