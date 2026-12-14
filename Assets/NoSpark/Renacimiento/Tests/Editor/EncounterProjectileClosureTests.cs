using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
using NUnit.Framework;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class EncounterProjectileClosureTests : ReviewTestScope
    {
        const string Room = WorldGraph.FoundryRegulation;
        const float InitialIntegrity = 67;

        static string Profile(SaveData seed)
        {
            var path = Path.Combine(FixtureRepository.AllowedRoot, "cierre-" + Guid.NewGuid().ToString("N"));
            using var repository = new FixtureRepository(path);
            repository.Commit(seed, 0);
            return path;
        }

        static SaveData Regulation(float integrity = InitialIntegrity)
        {
            var seed = FoundryExpeditionReview.InitialSnapshot(trama:true, airRestored:true);
            seed.ExpeditionCount = seed.Temporary.ExpeditionNumber = 1;
            seed.Temporary.Space = seed.Checkpoint = Room;
            seed.Temporary.Integrity = integrity;
            seed.Temporary.EncounterCleared = false;
            seed.Restorations = WorldGraph.Add(seed.Restorations, WorldGraph.Draft);
            seed.UnlockedRoutes = WorldGraph.Add(seed.UnlockedRoutes, WorldGraph.OvenRoute);
            seed.ClearedSpaces = new[] { StableIds.Encounter, WorldGraph.FoundryOvens };
            seed.DiscoveredSpaces = seed.DiscoveredSpaces.Concat(seed.ClearedSpaces)
                .Append(Room).Distinct().ToArray();
            Assert.That(seed.Valid(), Is.True);
            return seed;
        }

        static GameSession Open(string path) => new GameSession(new TestPhysics(), new FixtureRepository(path),
            expedition:true, tramaFoundry:true, downstream:true, archiveRun:true, surfaceRicochet:true);

        static Combatant LastEnemy(CombatWorld world, V at)
        {
            world.Player.Position = V.zero;
            world.Enemies.Clear();
            var last = new Combatant("lanzadera.sintetica", at, shooter:true) { Health=20, Recovery=30 };
            world.Enemies.Add(last);
            return last;
        }

        static void SameIntegrity(GameSession session, float expected)
        {
            Assert.That(session.Combat.Integrity.Value, Is.EqualTo(expected));
            Assert.That(session.Combat.Player.Health, Is.EqualTo(expected));
            Assert.That(session.State.Temporary.Integrity, Is.EqualTo(expected));
        }

        [TestCase(0f)]
        [TestCase(1.7f)]
        public void FinalNeedleCancelsHostileTrajectoriesBeforeCommitAndKeepsIntegrityAcrossContinueAndTravel(float height)
        {
            string path = Profile(Regulation());
            using (var session = Open(path))
            {
                var world = session.Combat;
                var last = LastEnemy(world, new V(1,0));
                var pending = world.Spawn(new V(-1.6f,height), V.right, 2, 7, 10, Team.Enemy, false);
                var neutral = world.Spawn(new V(-2,.15f), V.right, 2, 7, 10, Team.Neutral, false);
                var friendly = world.Spawn(new V(-2,-3), V.right, 2, 6, 10, Team.Player, false);
                world.Spawn(V.zero, V.right, CombatWorld.ThrownNeedleSpeed, 4.5f, 20, Team.Player, true);

                session.Step(.10f, default);
                Assert.That(last.Alive, Is.False);
                Assert.That(pending.Active || neutral.Active, Is.False);
                Assert.That(pending.Position.x, Is.GreaterThan(-1.6f), "El proyectil avanzaba con combate activo");
                Assert.That(friendly.Active, Is.True);
                Assert.That(session.State.Temporary.EncounterCleared, Is.True);
                Assert.That(session.State.Restorations, Does.Contain(WorldGraph.Circuit));
                Assert.That(world.Projectiles.All(shot=>shot.Team == Team.Player), Is.True);
                SameIntegrity(session, InitialIntegrity);

                long committedRevision = session.State.Revision;
                for (int i = 0; i < 120; i++) session.Step(.01f, default);
                SameIntegrity(session, InitialIntegrity);
                Assert.That(session.State.Revision, Is.EqualTo(committedRevision));
            }
            using (var continued = Open(path))
            {
                Assert.That(continued.State.Schema, Is.EqualTo(2));
                Assert.That(continued.State.Checkpoint, Is.EqualTo(Room));
                Assert.That(continued.Combat.Completed, Is.True);
                Assert.That(continued.Combat.Projectiles, Is.Empty);
                SameIntegrity(continued, InitialIntegrity);
                Assert.That(continued.Travel(WorldGraph.FoundryMain), Is.True, continued.Error);
                Assert.That(continued.State.Checkpoint, Is.EqualTo(WorldGraph.FoundryMain));
                Assert.That(continued.Combat.Completed, Is.False);
                SameIntegrity(continued, InitialIntegrity);
            }
            using var repository = new FixtureRepository(path);
            var snapshot = repository.Load();
            Assert.That(snapshot.Temporary.Integrity, Is.EqualTo(InitialIntegrity));
            Assert.That(snapshot.Checkpoint, Is.EqualTo(WorldGraph.FoundryMain));
        }

        [TestCase(0f, 57f)]
        [TestCase(1.7f, InitialIntegrity)]
        public void ShotThatResolvesDuringActiveCombatKeepsItsNormalHitOrMiss(float height, float expected)
        {
            using var session = Open(Profile(Regulation()));
            var world = session.Combat;
            var last = LastEnemy(world, new V(1,0));
            var shot = world.Spawn(new V(-.8f,height), V.right, 10, 1.6f, 10, Team.Enemy, false);
            session.Step(.20f, default);
            Assert.That(last.Alive, Is.True);
            Assert.That(world.Integrity.Value, Is.EqualTo(expected));
            Assert.That(shot.Active, Is.False);

            world.Spawn(V.zero, V.right, CombatWorld.ThrownNeedleSpeed, 4.5f, 20, Team.Player, true);
            session.Step(.10f, default);
            SameIntegrity(session, expected);
        }

        [Test]
        public void NeutralFinisherCancelsALaterHostileInTheSameSubstep()
        {
            using var session = Open(Profile(Regulation()));
            var world = session.Combat;
            var last = LastEnemy(world, new V(1,1));
            world.Spawn(new V(.2f,1), V.right, 100, 2, 20, Team.Neutral, false);
            var hostile = world.Spawn(new V(-.8f,0), V.right, 100, 2, 10, Team.Enemy, false);
            session.Step(.01f, default);
            Assert.That(last.Alive || hostile.Active, Is.False);
            Assert.That(hostile.Position.x, Is.EqualTo(-.8f));
            SameIntegrity(session, InitialIntegrity);
        }

        [Test]
        public void FriendlyShotDeflectedAfterVictoryCannotReachThePlayer()
        {
            var world = new CombatWorld(new TestPhysics(), null, false, NeedleKind.Thrown, PulseForm.Original, V.zero);
            var last = LastEnemy(world, new V(1,5));
            world.Player.Aim = V.right;
            Assert.That(world.Request(CommandKind.Pulse), Is.True);
            world.DamageEnemy(last, 20);
            Assert.That(world.Completed, Is.True);

            world.Player.Position = new V(4,0);
            var shot = world.Spawn(new V(.5f,0), V.right, 100, 8, 10, Team.Player, true);
            world.TickProjectile(shot, .10f);

            Assert.That(shot.Team, Is.EqualTo(Team.Neutral));
            Assert.That(shot.Active, Is.False);
            Assert.That(shot.Position.x, Is.EqualTo(.5f));
            Assert.That(world.Integrity.Value, Is.EqualTo(100));
        }

        [Test]
        public void LethalHostileBeforeVictoryLeavesTheRoomOpenForRetry()
        {
            using var session = Open(Profile(Regulation(10)));
            var world = session.Combat;
            var last = LastEnemy(world, new V(1,0));
            world.Spawn(new V(-.8f,0), V.right, 100, 2, 10, Team.Enemy, false);
            world.Spawn(V.zero, V.right, CombatWorld.ThrownNeedleSpeed, 4.5f, 20, Team.Player, true);
            session.Step(.10f, default);
            Assert.That(session.Defeated, Is.True);
            Assert.That(last.Alive, Is.True);
            Assert.That(session.State.Temporary.EncounterCleared, Is.False);
            Assert.That(session.State.Restorations, Does.Not.Contain(WorldGraph.Circuit));
            Assert.That(session.Retry(), Is.True);
            Assert.That(session.State.Checkpoint, Is.EqualTo(Room));
            Assert.That(session.Combat.Completed, Is.False);
            Assert.That(session.Combat.Projectiles, Is.Empty);
            SameIntegrity(session, 100);
        }

        [Test]
        public void OptionalDefenseStillResolvesItsLastPendingShot()
        {
            using var session = Open(Profile(MechanismDefenseTests.Seed()));
            var world = session.Combat;
            world.Player.Position = CombatWorld.DefensePosition;
            Assert.That(session.Interact(), Is.True);
            Assert.That(world.Completed && world.DefenseActive, Is.True);
            var shot = world.Spawn(world.Player.Position - new V(.9f,0), V.right, 2, 2, 10, Team.Enemy, false);
            foreach (var enemy in world.Enemies.Where(e=>e.Alive))
                world.DamageEnemy(enemy, 100, source:enemy.Position + V.Perpendicular(enemy.Aim));
            session.Step(.10f, default);
            Assert.That(world.Defense, Is.EqualTo(DefensePhase.Fighting));
            Assert.That(shot.Active, Is.True);
            for (int i = 0; i < 100 && shot.Active; i++) session.Step(.01f, default);
            Assert.That(world.Integrity.Value, Is.EqualTo(90));
            Assert.That(world.Defense, Is.EqualTo(DefensePhase.Rest));
        }
    }
}
