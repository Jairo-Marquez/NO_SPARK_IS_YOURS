using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
using UnityEngine;
using Object=UnityEngine.Object;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class RenacerRicochetSweepTests : ReviewTestScope
    {
        const float WallFace=2.65f, ProjectileRadius=.055f;
        static readonly V Aim=V.Rotate(V.right,30);
        sealed class Lab : IWorldPhysics,IProjectileSurfacePhysics,IAdvancedRicochet,IAdvancedEcho
        {
            readonly UnityPhysics shapes;
            public Lab(Transform root,bool enabled) { shapes=new UnityPhysics(null,root); RicochetSweepEnabled=enabled; }
            public bool RicochetSweepEnabled {get;}
            public bool DoubleEchoEnabled => true;
            public Func<V,V,bool> ExtraVisibility = (_,__)=>true;
            public V Move(V position,float radius,V delta)=>position;
            public float? SolidEntry(V a,V b,float r)=>shapes.SolidEntry(a,b,r);
            public bool Visible(V a,V b)=>ExtraVisibility(a,b)&&shapes.Visible(a,b);
            public bool ReceiverVisible(V a,V b,bool cart)=>Visible(a,b);
            public void SetCart(V a,V b) { }
            public SolidSurfaceContact? ProjectileSolidEntry(V a,V b,float r,SolidSurfaceContact? departure=null)=>
                shapes.ProjectileSolidEntry(a,b,r,departure);
        }

        readonly List<(string kind,string target,long execution,float amount)> trace=new();
        GameObject root;
        Lab physics;
        CombatWorld world;

        void Colliders(bool enabled=true,bool wall=true)
        {
            root=new GameObject("R14 colisiones sintéticas");
            if(wall)
            {
                var box=root.AddComponent<BoxCollider2D>();
                root.AddComponent<SolidTag>();
                root.transform.position=new Vector2(4,WallFace+.10f);
                box.size=new Vector2(30,.20f);
            }
            Physics2D.SyncTransforms();
            physics=new Lab(root.transform,enabled);
        }

        void Open(bool enabled=true,bool wall=true)
        {
            Colliders(enabled,wall);
            world=new CombatWorld(physics,(a,b,c,d)=>trace.Add((a,b,c,d)),false,NeedleKind.Thrown,
                PulseForm.Original,V.zero,space:WorldGraph.FoundryPressure,foundry:true,
                tramaFoundry:true,archiveRun:true,expedition:true,surfaceRicochet:true);
            world.Enemies.Clear();
        }

        [SetUp] public void BeforeCase()=>trace.Clear();
        [TearDown] public void AfterCase() { world?.Close(); if(root) Object.DestroyImmediate(root); }

        static V Reflection(V outbound)=>new V(outbound.x,-outbound.y);
        static V WallImpact(V outbound)=>outbound*((WallFace-ProjectileRadius)/outbound.y);
        static V ReturnPoint(V outbound,float distance)=>WallImpact(outbound)+Reflection(outbound)*distance;

        Combatant Target(string id,V position,float radius=.16f,EnemyRole role=EnemyRole.Standard)
        {
            var actor=new Combatant(id,position,true,role:role){Health=100,Radius=radius,Recovery=60};
            world.Enemies.Add(actor);
            return actor;
        }

        void Path(V heading,string suffix="",EnemyRole first=EnemyRole.Standard,EnemyRole second=EnemyRole.Standard)
        {
            Target("primero"+suffix,heading*1.9f,.13f,first);
            Target("segundo"+suffix,ReturnPoint(heading,1.52f),.13f,second);
        }

        void Shoot(V aim)
        {
            world.Step(.14f,new FrameInput { Aim=aim,Fire=true });
            for(int i=0;i<105;i++) world.Step(.01f,default);
        }

        [Test]
        public void PhysicalBankAppliesOneOrderedSweepAndCapsAtThreeDamageableTargets()
        {
            Open();
            world.ConfigureExpedition(false,true,true,false,false,false,true);
            Path(Aim);
            V pivot=ReturnPoint(Aim,1.52f-.13f-ProjectileRadius);
            V direction=Reflection(Aim);
            var blocked=Target("porton",pivot+direction*.69f,.12f,EnemyRole.SlagBellows);
            var shared=pivot+V.Rotate(direction,12)*1.26f;
            var z=Target("z-empate",shared);
            var a=Target("a-empate",shared);
            var near=Target("cercano",pivot+V.Rotate(direction,-14)*1.03f);
            var far=Target("cuarto",pivot+direction*1.65f);
            var outside=Target("largo",pivot+direction*2.57f);
            var angle=Target("angulo",pivot+V.Rotate(direction,39)*1.15f);
            var covered=Target("oculto",pivot+V.Rotate(direction,30)*1.12f);
            var protectedActor=Target("quietud",pivot+V.Rotate(direction,7)*.85f,.11f,EnemyRole.Quietud);
            var wall=new GameObject("pantalla entre impacto secundario y blanco");
            wall.transform.SetParent(root.transform);
            wall.transform.position=UnityPhysics.ToUnity(V.Lerp(pivot,covered.Position,.55f));
            wall.AddComponent<BoxCollider2D>().size=new Vector2(.09f,.09f);
            wall.AddComponent<SolidTag>();
            Physics2D.SyncTransforms();
            Assert.That(physics.Visible(pivot,covered.Position),Is.False);
            Assert.That(physics.Visible(pivot,shared),Is.True);
            Assert.That(physics.Visible(pivot,near.Position),Is.True);
            Shoot(Aim);
            var sequence=trace.Where(f=>f.kind=="projectile.pierce"||f.kind=="projectile.bounce"||f.kind=="ricochet.sweep").Select(f=>f.kind);
            CollectionAssert.AreEqual(new[]{"projectile.pierce","projectile.bounce","ricochet.sweep"},sequence);
            CollectionAssert.AreEqual(new[]{near.Id,a.Id,z.Id},trace.Where(f=>f.kind=="ricochet.sweep.hit").Select(f=>f.target));
            Assert.That(new[]{a.Health,z.Health,near.Health},Is.All.EqualTo(84));
            Assert.That(new[]{far.Health,outside.Health,angle.Health,covered.Health,blocked.Health,protectedActor.Health},Is.All.EqualTo(100));
            Assert.That(world.Enemies.Take(2).Select(e=>e.Health),Is.All.EqualTo(80));
            Assert.That(V.Distance(world.LastRicochetSweep.Origin,pivot),Is.LessThan(.02f));
            Assert.That(V.Dot(world.LastRicochetSweep.Direction,direction),Is.GreaterThan(.999f));
            Assert.That(world.LastRicochetSweep.Hits.Count,Is.EqualTo(3));
            world.Close();
            Assert.That(world.LastRicochetSweep,Is.Null);
        }

        [TestCase("prestado")]
        [TestCase("guardia-inicial")]
        [TestCase("guardia-final")]
        [TestCase("antes-de-perforar")]
        [TestCase("sin-pared")]
        [TestCase("mismo-blanco")]
        [TestCase("anterior")]
        public void InvalidSequencesStillUseTheOrdinaryProjectileRules(string variant)
        {
            Open(variant!="anterior",variant!="sin-pared");
            world.ConfigureExpedition(false,true,true,false,false,false,variant!="prestado");
            if(variant=="antes-de-perforar")
            {
                Target("primero",ReturnPoint(Aim,1.05f));
                Target("segundo",ReturnPoint(Aim,2.3f));
            }
            else if(variant=="mismo-blanco") Target("primero",Aim*1.95f);
            else if(variant=="sin-pared")
            {
                Target("primero",Aim*1.9f);
                Target("segundo",Aim*3.5f);
            }
            else Path(Aim,first:variant=="guardia-inicial"?EnemyRole.SlagBellows:EnemyRole.Standard,
                second:variant=="guardia-final"?EnemyRole.SlagBellows:EnemyRole.Standard);
            Shoot(Aim);
            Assert.That(trace.Count(f=>f.kind=="projectile.pierce"),Is.EqualTo(1));
            Assert.That(trace.Count(f=>f.kind=="projectile.bounce"),Is.EqualTo(variant=="sin-pared"?0:1));
            Assert.That(trace.Any(f=>f.kind=="ricochet.sweep"),Is.False);
            Assert.That(world.LastRicochetSweep,Is.Null);
            if(variant.StartsWith("guardia",StringComparison.Ordinal))
                Assert.That(trace.Any(f=>f.kind=="enemy.guard"),Is.True);
            if(variant=="mismo-blanco") Assert.That(trace.Count(f=>f.kind=="enemy.damage"),Is.EqualTo(1));
        }

        static IEnumerable<TestCaseData> Powers()
        {
            for(int a=1;a<=6;a++) for(int b=a+1;b<=6;b++)
                yield return new TestCaseData((ExpeditionPower)a,(ExpeditionPower)b);
        }

        [TestCaseSource(nameof(Powers))]
        public void PowerPairRegression(ExpeditionPower a,ExpeditionPower b)
        {
            bool Has(ExpeditionPower p)=>p==a||p==b;
            string[] Result(bool enabled)
            {
                Open(enabled);
                bool twin=Has(ExpeditionPower.Twin), bounce=Has(ExpeditionPower.Bounce), ember=Has(ExpeditionPower.Ember);
                world.ConfigureExpedition(twin,bounce,Has(ExpeditionPower.Piercing),ember,Has(ExpeditionPower.Spool),Has(ExpeditionPower.Echo),bounce);
                if(twin)
                {
                    Path(V.Rotate(Aim,-7),"-izquierda");
                    Path(V.Rotate(Aim,7),"-derecha");
                }
                else Path(Aim);
                world.Step(.14f,new FrameInput {Aim=Aim,Fire=true});
                Assert.That(world.Projectiles.Count,Is.EqualTo(ember?(twin?3:4):twin?2:1));
                for(int i=0;i<190;i++) world.Step(.01f,default);
                var result=trace.Select(f=>$"{f.kind}:{f.target}:{f.execution}:{f.amount}").ToArray();
                world.Close();
                Object.DestroyImmediate(root);
                trace.Clear();
                return result;
            }
            var baseline=Result(false);
            var candidate=Result(true);
            if(Has(ExpeditionPower.Bounce)&&Has(ExpeditionPower.Piercing))
                Assert.That(candidate.Count(e=>e.StartsWith("ricochet.sweep:",StringComparison.Ordinal)),Is.EqualTo(1));
            else CollectionAssert.AreEqual(baseline,candidate);
        }

        [Test]
        public void BothGemelaNeedlesCanCompleteTheSequenceButOnlyOneSweepsAndEchoStaysIndependent()
        {
            Open();
            world.ConfigureExpedition(true,true,true,false,true,true,true);
            Path(V.Rotate(Aim,-7),"-izquierda");
            Path(V.Rotate(Aim,7),"-derecha");
            Shoot(Aim);
            Assert.That(trace.Count(f=>f.kind=="ricochet.sweep"),Is.EqualTo(1));
            Assert.That(trace.Count(f=>f.kind=="echo.paired"),Is.EqualTo(1));
            Assert.That(trace.Count(f=>f.kind=="projectile.pierce"),Is.EqualTo(2));
            Assert.That(trace.Count(f=>f.kind=="carrete.split"),Is.EqualTo(4));
            for(int i=0;i<90;i++) world.Step(.01f,default);
            Assert.That(trace.Count(f=>f.kind=="echo.double.pulsed"),Is.EqualTo(1));
            Assert.That(trace.Count(f=>f.kind=="echo.marked"),Is.EqualTo(1));
            Assert.That(trace.Count(f=>f.kind=="ricochet.sweep"),Is.EqualTo(1));
        }

        [Test]
        public void EmberExtraCanPierceAndBankButDoesNotSweep()
        {
            Open();
            world.ConfigureExpedition(true,true,true,true,false,false,true);
            Path(Aim);
            Shoot(Aim);
            Assert.That(trace.Count(f=>f.kind=="projectile.pierce"),Is.EqualTo(1));
            Assert.That(trace.Where(f=>f.kind=="enemy.damage").Select(f=>f.amount),Is.All.EqualTo(12));
            Assert.That(trace.Count(f=>f.kind=="enemy.damage"),Is.EqualTo(2));
            Assert.That(world.LastRicochetSweep,Is.Null);
        }

        static SaveData Seed()
        {
            var s=FoundryExpeditionReview.InitialSnapshot(trama:true,airRestored:true);
            s.ExpeditionCount=s.Temporary.ExpeditionNumber=2;
            s.Checkpoint=s.Temporary.Space=WorldGraph.FoundryPressure;
            s.ClearedSpaces=new[]{StableIds.Encounter,WorldGraph.FoundryStore};
            s.DiscoveredSpaces=WorldGraph.Add(WorldGraph.Add(s.DiscoveredSpaces,WorldGraph.FoundryStore),WorldGraph.FoundryPressure);
            s.Temporary.BounceNeedle=s.Temporary.PiercingNeedle=true;
            s.Temporary.PowerOffers=new[]
            {
                new ExpeditionPowerOffer {Site=ExpeditionOfferSite.Entry,Options=new[]{ExpeditionPower.Bounce},Selected=ExpeditionPower.Bounce},
                new ExpeditionPowerOffer {Site=ExpeditionOfferSite.Store,Options=new[]{ExpeditionPower.Piercing},Selected=ExpeditionPower.Piercing}
            };
            return s;
        }

        GameSession Session(string folder)=>new GameSession(physics,new FixtureRepository(folder),expedition:true,
            tramaFoundry:true,downstream:true,archiveRun:true,surfaceRicochet:true,randomPowerOffers:true);

        [TestCase("reintento")]
        [TestCase("sala")]
        [TestCase("continuar")]
        public void PauseAndCombatReplacementUseTheExistingClockAndSchema(string exit)
        {
            Colliders();
            var path=System.IO.Path.Combine(FixtureRepository.AllowedRoot,"r14-sintetico");
            using(var repo=new FixtureRepository(path)) repo.Commit(Seed(),0);
            using(var session=Session(path))
            {
                world=session.Combat;
                world.Enemies.Clear();
                world.Player.Position=V.zero;
                Path(Aim);
                session.Step(.14f,new FrameInput {Aim=Aim,Fire=true});
                for(int i=0;i<100&&world.LastRicochetSweep==null;i++) session.Step(.01f,default);
                var arc=world.LastRicochetSweep;
                Assert.That(arc,Is.Not.Null);
                float before=world.Elapsed;
                session.SetPaused(true);
                session.Step(2,default);
                Assert.That(world.Elapsed,Is.EqualTo(before));
                Assert.That(world.LastRicochetSweep.Until,Is.EqualTo(arc.Until));
                session.SetPaused(false);
                if(exit=="reintento")
                {
                    world.Integrity.Restore(0);
                    Assert.That(session.Retry(),Is.True);
                }
                else if(exit=="sala")
                {
                    foreach(var target in world.Enemies) target.Health=0;
                    for(int i=0;i<80&&!world.ClocksReady;i++) session.Step(.01f,default);
                    Assert.That(session.Travel(WorldGraph.FoundryStore),Is.True);
                }
                if(exit!="continuar")
                {
                    Assert.That(world.LastRicochetSweep,Is.Null);
                    Assert.That(session.Combat.LastRicochetSweep,Is.Null);
                }
            }
            using var continued=Session(path);
            Assert.That(continued.State.Schema,Is.EqualTo(2));
            Assert.That(continued.Combat.LastRicochetSweep,Is.Null);
            Assert.That(continued.State.Temporary.PowerOffers.Length,Is.EqualTo(2));
        }
    }
}
