using System.Collections.Generic;
using System.IO;
using System.Linq;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
using NUnit.Framework;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class LavaderoContinuarTests : ReviewTestScope
    {
        static string Prepare(bool cleared)
        {
            var state = FoundryExpeditionReview.InitialSnapshot();
            state.Checkpoint = state.Temporary.Space = StableIds.Encounter;
            state.Temporary.EncounterCleared = cleared;
            if (!cleared)
            {
                state.ClearedSpaces = System.Array.Empty<string>();
                state.Restorations = System.Array.Empty<string>();
                state.UnlockedRoutes = System.Array.Empty<string>();
            }
            string profile = Path.Combine(FixtureRepository.AllowedRoot, "lavadero");
            using var repository = new FixtureRepository(profile);
            repository.Commit(state, 0);
            return profile;
        }

        static GameSession Open(string profile) => new GameSession(new TestPhysics(), new FixtureRepository(profile),
            expedition: true, tramaFoundry: true, downstream: true, archiveRun: true, surfaceRicochet: true);

        [Test]
        public void SameClearedSlotKeepsItsBytesAcrossTwoActiveReopens()
        {
            string profile = Prepare(true);
            string save = Path.Combine(profile, "r04-synthetic.json");
            byte[] original = File.ReadAllBytes(save);
            for (int reopen = 0; reopen < 2; reopen++)
            {
                using var session = Open(profile);
                var facts = new List<Fact>();
                session.Changed += facts.Add;
                long revision = session.State.Revision;
                Assert.That(session.State.Temporary.Space, Is.EqualTo(StableIds.Encounter));
                Assert.That(session.Combat.Completed, Is.True);
                Assert.That(session.Tick, Is.Zero);
                session.Step(.02f, default);
                Assert.That(session.Tick, Is.EqualTo(1));
                Assert.That(session.State.Revision, Is.EqualTo(revision));
                session.Step(.02f, default);
                Assert.That(facts.Any(f => f.Kind == "encounter.complete" || f.Kind == "restoration.confirmed"), Is.False);
                Assert.That(File.ReadAllBytes(save), Is.EqualTo(original));
            }
        }

        [Test]
        public void PendingFightCommitsItsFirstClearExactlyOnce()
        {
            using var session = Open(Prepare(false));
            var facts = new List<Fact>();
            session.Changed += facts.Add;
            long revision = session.State.Revision;
            session.Step(.02f, default);
            Assert.That(session.Combat.Enemies.Any(e => e.Alive), Is.True);
            Assert.That(session.State.Revision, Is.EqualTo(revision));
            foreach (var enemy in session.Combat.Enemies)
                session.Combat.DamageEnemy(enemy, 1000);
            session.Step(.02f, default);
            Assert.That(session.State.Temporary.EncounterCleared, Is.True);
            Assert.That(session.State.ClearedSpaces, Does.Contain(StableIds.Encounter));
            session.Step(.02f, default);
            Assert.That(session.State.Revision, Is.EqualTo(revision + 1));
            Assert.That(facts.Count(f => f.Kind == "encounter.complete" && f.Space == StableIds.Encounter), Is.EqualTo(1));
        }
    }
}
