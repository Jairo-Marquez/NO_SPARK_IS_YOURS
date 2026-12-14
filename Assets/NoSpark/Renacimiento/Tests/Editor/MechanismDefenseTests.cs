using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class MechanismDefenseTests : ReviewTestScope
    {
        internal const float Tick = .02f;
        internal static string Folder => Path.Combine(FixtureRepository.AllowedRoot, "p06");

        internal static SaveData Seed(float health = 100, bool irrigation = true, bool cleared = true)
        {
            var seed = FoundryExpeditionReview.InitialSnapshot(trama: true, airRestored: true);
            seed.Content = WorldGraph.DownstreamContent;
            seed.ExpeditionCount = 1;
            var clearedRooms = new[] { StableIds.Encounter, WorldGraph.FoundryOvens,
                WorldGraph.FoundryRegulation, WorldGraph.FoundryMain, WorldGraph.Canal };
            seed.DiscoveredSpaces = seed.DiscoveredSpaces.Concat(clearedRooms)
                .Concat(new[] { WorldGraph.Delivery, WorldGraph.Beds }).Distinct().ToArray();
            seed.ClearedSpaces = clearedRooms;
            if (cleared) seed.ClearedSpaces = WorldGraph.Add(seed.ClearedSpaces, WorldGraph.Beds);
            foreach (string fact in new[] { WorldGraph.Draft, WorldGraph.Circuit, WorldGraph.Heat,
                WorldGraph.TesaRepair, WorldGraph.CanalFlow })
                seed.Restorations = WorldGraph.Add(seed.Restorations, fact);
            foreach (string route in new[] { WorldGraph.OvenRoute, WorldGraph.MainRoute,
                WorldGraph.InternalShortcut, WorldGraph.FoundryShortcut })
                seed.UnlockedRoutes = WorldGraph.Add(seed.UnlockedRoutes, route);
            if (irrigation)
            {
                seed.DiscoveredSpaces = WorldGraph.Add(seed.DiscoveredSpaces, WorldGraph.Head);
                seed.ClearedSpaces = WorldGraph.Add(seed.ClearedSpaces, WorldGraph.Head);
                seed.Restorations = WorldGraph.Add(seed.Restorations, WorldGraph.Irrigation);
            }
            seed.Checkpoint = seed.Temporary.Space = WorldGraph.Beds;
            seed.Temporary.EncounterCleared = cleared;
            seed.Temporary.Integrity = health;
            Assert.That(seed.Valid(), Is.True);
            return seed;
        }

        static GameSession Open(FixtureRepository repo, TestPhysics physics) =>
            new GameSession(physics, repo, expedition: true, tramaFoundry: true, downstream: true, archiveRun: true);

        static void Activate(GameSession s)
        {
            s.Combat.Player.Position = CombatWorld.DefensePosition;
            Assert.That(s.AtDoor && s.DefenseInteractionAvailable, Is.True);
            Assert.That(s.Interact(), Is.True, s.Error);
        }

        internal static void Until(GameSession s, Func<bool> finished, int frames, string label)
        {
            for (int i = 0; i < frames && !finished() && !s.Defeated; i++) s.Step(Tick, default);
            Assert.That(finished(), Is.True, label + " at " + s.Combat.Elapsed);
        }

        static void Kill(GameSession s, Func<Combatant, bool> targets)
        {
            foreach (var enemy in s.Combat.Enemies.Where(e => e.Alive && targets(e)))
                s.Combat.DamageEnemy(enemy, 100, source: enemy.Position + V.Perpendicular(enemy.Aim));
        }

        static void AdvanceWave(GameSession s, int number)
        {
            while (s.Combat.DefenseWaveNumber < number)
            {
                int prior = s.Combat.DefenseWaveNumber;
                Kill(s, _ => true);
                Until(s, () => s.Combat.Defense == DefensePhase.Rest, 20, "Descanso");
                Assert.That(s.Combat.DefenseRestRemaining, Is.EqualTo(3f).Within(.021f));
                Until(s, () => s.Combat.DefenseWaveNumber > prior, 155, "Siguiente oleada");
            }
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void ActivationRequiresIrrigationOrdinaryClearProximityAndInteraction(bool irrigated, bool cleared)
        {
            using var repo = new FixtureRepository(Folder);
            repo.Commit(Seed(irrigation: irrigated, cleared: cleared), 0);
            using var s = Open(repo, new TestPhysics());
            Assert.That(s.Combat.Enemies.Select(e => e.Role), Is.EqualTo(new[] { EnemyRole.CableWinch }));
            // The ordinary spawn is next to the west door. Test E outside both interaction ranges.
            s.Combat.Player.Position = new V(-5, 0);
            Assert.That(s.DefenseInteractionAvailable, Is.False);
            Assert.That(s.Interact(), Is.False);
            s.Combat.Player.Position = CombatWorld.DefensePosition;
            for (int i = 0; i < 40; i++) s.Step(Tick, default);
            Assert.That(s.Combat.Defense, Is.EqualTo(DefensePhase.Unstarted));
            Assert.That(s.DefenseInteractionAvailable, Is.EqualTo(irrigated && cleared));
            if (!irrigated || !cleared) return;

            repo.Fault = StorageFault.BeforeReplace;
            Assert.That(s.Interact(), Is.False);
            Assert.That(s.State.DefenseAttemptUsed, Is.False);
            Assert.That(s.Combat.Enemies.Count, Is.EqualTo(1));
            repo.Fault = StorageFault.None;
            Activate(s);
            Assert.That(s.State.DefenseAttemptUsed && s.State.Valid(), Is.True);
            Assert.That(s.Combat.DefenseIntegrity, Is.EqualTo(3));
            Assert.That(s.Interact(), Is.False);
        }

        [Test]
        public void BlocksPhysicalAttackWithCoverAndMeasuresWarningsAndDamageSpacingThroughDefeat()
        {
            var physics = new TestPhysics();
            physics.Walls.Add(new Influence(new V(4.7f, 0), V.right, .20f, 25));
            using var repo = new FixtureRepository(Folder);
            repo.Commit(Seed(), 0);
            using var s = Open(repo, physics);
            Activate(s);
            Kill(s, e => e != s.Combat.DefenseAttacker);
            var trace = new List<(string kind, float at, float amount)>();
            s.Changed += e =>
            {
                trace.Add((e.Kind, s.Combat.Elapsed, e.Amount));
                if (e.Kind != "defense.hit") return;
                V position = s.Combat.DefenseAttacker.Position;
                Assert.That(V.Distance(position, CombatWorld.DefensePosition), Is.LessThanOrEqualTo(1.35f));
                Assert.That(physics.Visible(position, CombatWorld.DefensePosition), Is.True);
            };
            for (int i = 0; i < 175; i++) s.Step(Tick, default);
            Assert.That(trace.Any(e => e.kind == "defense.warning" || e.kind == "defense.hit"), Is.False);
            Assert.That(s.Combat.DefenseAttacker.Position.x, Is.GreaterThan(4.7f));
            physics.Walls.Clear();

            Until(s, () => s.Combat.Defense == DefensePhase.Lost, 650, "Derrota del distribuidor");
            var warnings = trace.Where(e => e.kind == "defense.warning").ToArray();
            var hits = trace.Where(e => e.kind == "defense.hit").ToArray();
            Assert.That(hits.Select(e => e.amount), Is.EqualTo(new[] { 2f, 1f, 0f }));
            for (int i = 0; i < hits.Length; i++)
            {
                Assert.That(hits[i].at - warnings[i].at, Is.GreaterThanOrEqualTo(1.199f));
                if (i > 0) Assert.That(hits[i].at - hits[i - 1].at, Is.GreaterThanOrEqualTo(2f));
            }
            Assert.That(s.Combat.Integrity.Value, Is.EqualTo(100));
            Assert.That(R04Presentation.DefenseStatus(s), Does.StartWith("Derrota"));
            Assert.That(s.State.Irrigated && s.State.Temporary.EncounterCleared && !s.State.DefenseVictory, Is.True);
            Assert.That(s.Travel(WorldGraph.Delivery), Is.True);
        }

        [Test]
        public void RosterAndObjectiveAreCorrectAndEachNestGetsTwoBirthsWithOneActive()
        {
            var physics = new TestPhysics();
            using var repo = new FixtureRepository(Folder);
            repo.Commit(Seed(), 0);
            using var s = Open(repo, physics);
            Activate(s);
            var roles = new[] { EnemyRole.Closer, EnemyRole.Porter, EnemyRole.RailKeeper, EnemyRole.CrossShuttle };
            var pressure = new[]
            {
                new[] { EnemyRole.Closer }, new[] { EnemyRole.SootRondador },
                new[] { EnemyRole.NestBuilder }, new[] { EnemyRole.SootRondador, EnemyRole.NestBuilder }
            };
            var births = new List<(string id, float time)>();
            s.Changed += f => { if (f.Kind == "picket.spawned") births.Add((f.Detail, s.Combat.Elapsed)); };
            for (int i = 0; i < roles.Length; i++)
            {
                AdvanceWave(s, i + 1);
                var c = s.Combat;
                Assert.That(c.DefenseAttacker.Role, Is.EqualTo(roles[i]));
                Assert.That(c.Enemies.Where(e => e.Alive && e != c.DefenseAttacker).Select(e => e.Role),
                    Is.EqualTo(pressure[i]));
                if (i < 2) continue;
                float waveStart = c.Elapsed;
                Kill(s, e => e.Role != EnemyRole.NestBuilder);
                for (int count = 1; count <= 2; count++)
                {
                    Until(s, () => c.Enemies.Any(e => e.Alive && e.Role == EnemyRole.Picket), 170, "Nacimiento");
                    if (count == 1) Assert.That(births.Last().time - waveStart, Is.EqualTo(2.8f).Within(.031f));
                    for (int hold = 0; hold < 35; hold++)
                    {
                        s.Step(Tick, default);
                        Assert.That(c.Enemies.Count(e => e.Alive && e.Role == EnemyRole.Picket), Is.EqualTo(1));
                    }
                    Kill(s, e => e.Role == EnemyRole.Picket);
                }
                for (int hold = 0; hold < 210; hold++) s.Step(Tick, default);
                Assert.That(births.Count(b => b.id.StartsWith("p06." + (i + 1) + ".")), Is.EqualTo(2));
            }
        }

        [Test]
        public void CrucetaRequiresClearTrajectoryAndSolidStopsItsProjectileInFlight()
        {
            var physics = new TestPhysics();
            using var repo = new FixtureRepository(Folder);
            repo.Commit(Seed(), 0);
            using var s = Open(repo, physics);
            Activate(s);
            AdvanceWave(s, 4);
            Kill(s, e => e != s.Combat.DefenseAttacker);
            var wall = new Influence(new V(5.4f, 0), V.right, .20f, 5);
            physics.Walls.Add(wall);
            var c = s.Combat;
            for (int i = 0; i < 100; i++) s.Step(Tick, default);
            Assert.That(c.DefenseAttacker.AttackState, Is.Zero);
            physics.Walls.Clear();
            Until(s, () => c.Projectiles.Any(p => p.Active && p.TargetsDefense), 75, "Disparo de Cruceta");
            physics.Walls.Add(wall);
            for (int i = 0; i < 60; i++) s.Step(Tick, default);
            Assert.That(c.DefenseIntegrity, Is.EqualTo(3));
            Assert.That(c.Integrity.Value, Is.EqualTo(100));
            physics.Walls.Clear();
            Until(s, () => c.Projectiles.Any(p => p.Active && p.TargetsDefense), 80, "Segundo disparo");
            Kill(s, _ => true);
            s.Step(Tick, default);
            Assert.That(c.Defense, Is.EqualTo(DefensePhase.Fighting), "Un proyectil vivo aún cuenta como amenaza");
            Until(s, () => s.State.DefenseVictory, 120, "Victoria tras resolver el proyectil");
            Assert.That(c.DefenseIntegrity, Is.EqualTo(2));
        }

        [TestCase(55, 85)]
        [TestCase(90, 100)]
        public void VictoryAndCappedRewardCommitOnceTogetherEvenOnRetry(float initial, float expected)
        {
            long revision;
            using (var repo = new FixtureRepository(Folder))
            {
                repo.Commit(Seed(initial), 0);
                using var s = Open(repo, new TestPhysics());
                Activate(s);
                AdvanceWave(s, 4);
                Kill(s, _ => true);
                repo.Fault = StorageFault.BeforeReplace;
                s.Step(Tick, default);
                Assert.That(s.Combat.Defense, Is.EqualTo(DefensePhase.Won));
                Assert.That(s.State.DefenseVictory, Is.False);
                Assert.That(s.Combat.Integrity.Value, Is.EqualTo(initial));
                repo.Fault = StorageFault.None;
                s.Step(Tick, default);
                Assert.That(s.State.DefenseVictory, Is.True);
                Assert.That(s.State.Temporary.Integrity, Is.EqualTo(expected));
                Assert.That(s.Combat.Integrity.Value, Is.EqualTo(expected));
                revision = s.State.Revision;
                for (int i = 0; i < 50; i++) s.Step(Tick, default);
                Assert.That(s.State.Revision, Is.EqualTo(revision));
            }
            using var reopenedRepo = new FixtureRepository(Folder);
            using var reopened = Open(reopenedRepo, new TestPhysics());
            Assert.That(reopened.State.Revision, Is.EqualTo(revision));
            Assert.That(reopened.State.Schema, Is.EqualTo(2));
            Assert.That(reopened.Combat.Integrity.Value, Is.EqualTo(expected));
            Assert.That(reopened.DefenseInteractionAvailable, Is.False);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void LeavingOrReloadingCannotRestartTheOptionalAttempt(bool leave)
        {
            using (var repo = new FixtureRepository(Folder))
            {
                repo.Commit(Seed(71), 0);
                using var s = Open(repo, new TestPhysics());
                Activate(s);
                if (leave)
                {
                    Assert.That(s.Travel(WorldGraph.Delivery), Is.True);
                    Assert.That(s.Travel(WorldGraph.Beds), Is.True);
                    Assert.That(s.Combat.Enemies.Select(e => e.Role), Is.EqualTo(new[] { EnemyRole.CableWinch }));
                }
            }
            using var reopenedRepo = new FixtureRepository(Folder);
            using var reopened = Open(reopenedRepo, new TestPhysics());
            reopened.Combat.Player.Position = CombatWorld.DefensePosition;
            Assert.That(reopened.State.DefenseAttemptUsed && !reopened.State.DefenseVictory, Is.True);
            Assert.That(reopened.DefenseInteractionAvailable || reopened.Interact(), Is.False);
            Assert.That(reopened.Combat.Integrity.Value, Is.EqualTo(71));
            Assert.That(reopened.Travel(WorldGraph.Head), Is.True);
        }
    }
}
