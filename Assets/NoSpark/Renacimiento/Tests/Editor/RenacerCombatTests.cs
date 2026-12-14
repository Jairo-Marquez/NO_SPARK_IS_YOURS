using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
using NUnit.Framework;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class RenacerCombatTests : ReviewTestScope
    {
        const float Frame = .02f;
        sealed class Trace
        {
            public readonly List<(string kind, string actor, float time, float value)> Facts = new();
            public CombatWorld World;
            public Trace(string room, bool repeat = false, IWorldPhysics physics = null)
            {
                World = new CombatWorld(physics ?? new TestPhysics(),
                    (k, a, _, value) => Facts.Add((k, a, World.Elapsed, value)), false, NeedleKind.Thrown,
                    PulseForm.Original, new V(-11, 0), space: room, foundry: true, tramaFoundry: true,
                    archiveRun: true, expedition: true, repeatPressure:repeat, repeatOvens:repeat,
                    renacerCombat:true);
            }
            public void Step(int frames, FrameInput input = default)
            {
                for (int i = 0; i < frames; i++) World.Step(Frame,input);
            }
        }

        [Test]
        public void PressureAndOvensHaveDifferentAuthoredCompositionsAndNoChangedGeometry()
        {
            var pressure = new Trace(WorldGraph.FoundryPressure).World;
            Assert.That(pressure.Enemies.Count(e => e.Alive && e.Role == EnemyRole.SootRondador), Is.EqualTo(3));
            Assert.That(pressure.Enemies.Count(e => e.Alive && e.Role == EnemyRole.CrossShuttle), Is.EqualTo(2));
            Assert.That(pressure.Enemies.Count(e => e.Alive && e.Role == EnemyRole.Porter), Is.EqualTo(1));
            var oven = new Trace(WorldGraph.FoundryOvens);
            Assert.That(oven.World.Enemies.Count(e => e.Alive), Is.EqualTo(3));
            Assert.That(oven.World.Enemies.Single(e => e.Role == EnemyRole.SlagBellows).Health, Is.EqualTo(40));
            Assert.That(pressure.Room, Is.SameAs(WorldGraph.FoundryLayout(WorldGraph.FoundryPressure)));
            Assert.That(oven.World.Room, Is.SameAs(WorldGraph.FoundryLayout(WorldGraph.FoundryOvens)));
            Assert.That(oven.World.Enemies.Count, Is.EqualTo(6));
            oven.Step(670,new FrameInput { Move=V.right });
            Assert.That(oven.Facts.Count(f => f.kind=="renacer.arrival"), Is.EqualTo(3));
        }

        [TestCase(WorldGraph.FoundryPressure, "renacer.fan.warning", 5)]
        [TestCase(WorldGraph.FoundryOvens, "renacer.ring.warning", 11)]
        public void WarningLocksRaysAndMatchesEmittedVolley(string room, string kind, int rays)
        {
            var t = new Trace(room);
            t.Step(44,new FrameInput { Move=V.right });
            var cross = t.World.Enemies.First(e => e.Role==EnemyRole.CrossShuttle);
            for (int i = 0; i < 540 && cross.AttackState != 1 && !t.World.Defeated; i++) t.Step(1);
            Assert.That(cross.AttackState, Is.EqualTo(1));
            var directions = Enumerable.Range(0,rays).Select(i => t.World.RenacerRay(cross,i)).ToArray();
            var ends = Enumerable.Range(0,rays).Select(i => t.World.RenacerRayEnd(cross,i)).ToArray();
            V origin = cross.Position;
            t.Step(12,new FrameInput { Move=new V(0,-1) });
            Assert.That(cross.Position, Is.EqualTo(origin));
            Assert.That(Enumerable.Range(0,rays).Select(i => t.World.RenacerRay(cross,i)), Is.EqualTo(directions));
            Assert.That(Enumerable.Range(0,rays).Select(i => t.World.RenacerRayEnd(cross,i)), Is.EqualTo(ends));
            for (int i = 0; i < 110 && cross.AttackState == 1; i++) t.Step(1);
            Assert.That(cross.AttackState, Is.EqualTo(3));
            var warning = t.Facts.Last(f => f.kind==kind && f.actor==cross.Id);
            var fired = t.Facts.Last(f => f.kind=="renacer.volley" && f.actor==cross.Id);
            Assert.That(fired.value, Is.EqualTo(rays));
            Assert.That(fired.time-warning.time, Is.EqualTo(warning.value).Within(.021f));
            Assert.That(t.World.Projectiles.Where(p => p.Team==Team.Enemy).Select(p => p.Direction).Distinct().Count(),
                Is.GreaterThanOrEqualTo(rays-1));
            if (rays == 11)
                Assert.That(directions.Max(d=>V.Dot(d,V.Rotate(cross.Aim,-90*cross.PatternStep))),
                    Is.LessThan(.61f), "El sector anunciado sigue vacío.");
        }

        [Test]
        public void CoverWinsAndHostileContactsKeepExistingProtection()
        {
            var physics = new TestPhysics();
            physics.Walls.Add(new Influence(new V(-9,0),V.right,.6f,2));
            var t = new Trace(WorldGraph.FoundryPressure, physics:physics);
            var w = t.World;
            var covered = w.Spawn(new V(-5,0),-V.right,20,10,12,Team.Enemy,false);
            w.TickProjectile(covered,.4f);
            Assert.That(t.Facts.Any(f=>f.kind=="projectile.cover"));
            Assert.That(w.Integrity.Value, Is.EqualTo(100));
            for (int i=0;i<3;i++)
            {
                var shot=w.Spawn(new V(-10,0),-V.right,20,10,12,Team.Enemy,false);
                w.TickProjectile(shot,.12f);
                Assert.That(shot.Active, Is.False);
            }
            Assert.That(w.Integrity.Value, Is.EqualTo(88));
            Assert.That(w.Integrity.Protection, Is.EqualTo(.65f));
            Assert.That(t.Facts.Count(f=>f.kind=="player.damage"), Is.EqualTo(1));
        }

        [Test]
        public void ProjectileTargetSweepDoesNotAllocateAnIteratorPerSegment()
        {
            var w=new CombatWorld(new TestPhysics(),null,false,NeedleKind.Thrown,PulseForm.Original,new V(-11,0));
            var shot=new Projectile(V.zero,V.right,5,200,12,Team.Enemy,1);
            for (int i=0;i<100;i++) w.TickProjectile(shot,.01f);
            long before=GC.GetAllocatedBytesForCurrentThread();
            for (int i=0;i<400;i++) w.TickProjectile(shot,.01f);
            long bytes=GC.GetAllocatedBytesForCurrentThread()-before;
            TestContext.WriteLine("Barridos=400; GC="+bytes);
            Assert.That(bytes, Is.LessThan(1024));
        }

        [TestCase(WorldGraph.FoundryPressure,false)]
        [TestCase(WorldGraph.FoundryOvens,false)]
        [TestCase(WorldGraph.FoundryPressure,true)]
        [TestCase(WorldGraph.FoundryOvens,true)]
        public void ConfirmedRoomsAndLaterExpeditionsKeepTheirMeaning(string room, bool revisit)
        {
            var seed=FoundryExpeditionReview.InitialSnapshot(trama:true,airRestored:true);
            seed.Temporary.Space=seed.Checkpoint=room;
            seed.Temporary.EncounterCleared=!revisit;
            seed.ExpeditionCount=revisit?2:1;
            seed.DiscoveredSpaces=WorldGraph.Add(WorldGraph.Add(seed.DiscoveredSpaces,WorldGraph.FoundryStore), WorldGraph.FoundryPressure);
            seed.DiscoveredSpaces=WorldGraph.Add(seed.DiscoveredSpaces,WorldGraph.FoundryOvens);
            seed.ClearedSpaces=new[]{StableIds.Encounter,WorldGraph.FoundryStore,WorldGraph.FoundryPressure,WorldGraph.FoundryOvens};
            if (revisit && room==WorldGraph.FoundryPressure)
                seed.ClearedSpaces=seed.ClearedSpaces.Where(id=>id!=room).ToArray();
            seed.Restorations=WorldGraph.Add(seed.Restorations,WorldGraph.Draft);
            seed.UnlockedRoutes=WorldGraph.Add(seed.UnlockedRoutes,WorldGraph.OvenRoute);
            using var repo=new FixtureRepository(Path.Combine(FixtureRepository.AllowedRoot,"r01"));
            repo.Commit(seed,0);
            using var session=new GameSession(new TestPhysics(),repo,expedition:true,tramaFoundry:true,
                downstream:true,archiveRun:true,renacerCombat:true);
            Assert.That(session.Combat.RenacerEncounter, Is.False);
            Assert.That(session.State.Schema, Is.EqualTo(2));
            if (!revisit)
            {
                long revision=session.State.Revision;
                session.Step(Frame,default);
                Assert.That(session.State.Revision,Is.EqualTo(revision));
                Assert.That(session.Combat.Completed,Is.True);
                Assert.That(session.Combat.Enemies.Exists(e=>e.Alive),Is.False);
            }
            else
            {
                var roles=room==WorldGraph.FoundryPressure
                    ? new[]{EnemyRole.Porter,EnemyRole.Marker,EnemyRole.Shuttle}
                    : new[]{EnemyRole.SlagBellows,EnemyRole.Shuttle};
                Assert.That(session.Combat.Enemies.Select(e=>e.Role),Is.EqualTo(roles));
                Assert.That(session.Combat.Completed,Is.False);
            }
        }
    }
}
