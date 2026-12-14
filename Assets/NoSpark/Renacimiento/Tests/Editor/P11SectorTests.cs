using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
using NUnit.Framework;
using UnityEngine;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class P11SectorTests : ReviewTestScope
    {
        const string EventKind = "sector.discovered";
        const BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;

        [Test]
        public void SixMapGroupsMatchEveryOfficialRoom()
        {
            var data = (Array)typeof(R04Presentation).GetField("RoomPlans", PrivateStatic).GetValue(null);
            var rooms = new HashSet<string>();
            foreach (object plan in data)
            {
                var type = plan.GetType();
                string title = (string)type.GetField("Name").GetValue(plan);
                var slots = ((string room, Vector2 slot)[])type.GetField("Rooms").GetValue(plan);
                foreach (var slot in slots)
                {
                    Assert.That(rooms.Add(slot.room), Is.True);
                    Assert.That(WorldGraph.C08SectorName(WorldGraph.C08Sector(slot.room)), Is.EqualTo(title));
                }
                TestContext.WriteLine($"P11_MAP {title} {slots.Length}");
            }
            Assert.That(data.Length, Is.EqualTo(6));
            Assert.That(rooms, Is.EquivalentTo(WorldGraph.ArchiveRunSpaces.Select(s => s.Id)));
            Assert.That(rooms.Count, Is.EqualTo(26));
            Assert.That(WorldGraph.C08Sector("p11.unknown"), Is.EqualTo(FoundrySector.None));
        }

        [Test]
        public void FirstFoundryCrossingUsesConfirmedExpeditionAndNeverRepeats()
        {
            string path = Profile("fundicion");
            using (var repo = new FixtureRepository(path))
            {
                var seed = FoundryExpeditionReview.InitialSnapshot(trama: true, airRestored: true);
                seed.Temporary.Space = seed.Checkpoint = StableIds.Beyond;
                repo.Commit(seed, 0);
                using var session = Open(repo);
                var facts = new List<Fact>();
                session.Changed += facts.Add;
                Assert.That(session.State.DiscoveredSpaces, Does.Contain(WorldGraph.FoundryEntry));
                Assert.That(session.State.ExpeditionCount, Is.Zero);
                Assert.That(session.Travel(WorldGraph.FoundryEntry), Is.True);
                Assert.That(session.State.ExpeditionCount, Is.EqualTo(1));
                var first = facts.Single(f => f.Kind == EventKind);
                Assert.That(first.Detail, Is.EqualTo("Fundición"));
                Assert.That(first.Space, Is.EqualTo(WorldGraph.FoundryEntry));
                Assert.That(first.Generation, Is.EqualTo(session.Generation));
                Assert.That(facts.Where(f => f.Kind == "travel.confirmed" || f.Kind == "space.entered" ||
                    f.Kind == EventKind).Select(f => f.Kind), Is.EqualTo(new[] {"travel.confirmed","space.entered",EventKind}));
                Assert.That(session.Travel(StableIds.Beyond), Is.True);
                Assert.That(session.Travel(WorldGraph.FoundryEntry), Is.True);
                Assert.That(session.Travel(WorldGraph.FoundryStore), Is.True);
                Assert.That(facts.Count(f => f.Kind == EventKind), Is.EqualTo(1));
                Assert.That(session.State.DiscoveredSpaces, Does.Contain(WorldGraph.FoundryStore));
            }

            using var reopened = new FixtureRepository(path);
            Assert.That(reopened.Load().Schema, Is.EqualTo(2));
            Assert.That(reopened.Load().Temporary.Space, Is.EqualTo(WorldGraph.FoundryStore));
            using var continuation = Open(reopened);
            Assert.That(continuation.State.ExpeditionCount, Is.EqualTo(2));
            TestContext.WriteLine($"P11_PROFILE {path} {continuation.State.Revision}");
        }

        [Test]
        public void OpenButUnvisitedCanalAndViveroOnlyAnnounceAfterCommit()
        {
            string canal = Profile("canal");
            using (var repo = new FixtureRepository(canal))
            {
                repo.Commit(BankWithSupport(), 0);
                using var s = Open(repo);
                var facts = new List<Fact>();
                s.Changed += facts.Add;
                var gate = s.Connections.Single(e => e.From == StableIds.Bank && e.To == WorldGraph.Canal);
                Assert.That(s.RouteOpen(gate), Is.True);
                Assert.That(s.State.DiscoveredSpaces, Does.Not.Contain(WorldGraph.Canal));
                Assert.That(facts, Is.Empty);
                Assert.That(s.Travel(WorldGraph.Canal), Is.True);
                Assert.That(s.Travel(StableIds.Bank), Is.True);
                Assert.That(s.Travel(WorldGraph.Canal), Is.True);
                Assert.That(facts.Where(f => f.Kind == EventKind).Select(f=>f.Detail), Is.EqualTo(new[]{"Canal"}));
            }

            string nursery = Profile("vivero");
            using (var repo = new FixtureRepository(nursery))
            {
                var seed = BankWithSupport();
                seed.Temporary.Space = seed.Checkpoint = WorldGraph.Canal;
                seed.DiscoveredSpaces = WorldGraph.Add(seed.DiscoveredSpaces, WorldGraph.Canal);
                seed.ClearedSpaces = WorldGraph.Add(seed.ClearedSpaces, WorldGraph.Canal);
                seed.Restorations = WorldGraph.Add(seed.Restorations, WorldGraph.CanalFlow);
                repo.Commit(seed, 0);
                using var s = Open(repo);
                var facts = new List<Fact>();
                s.Changed += facts.Add;
                Assert.That(s.Travel(WorldGraph.Delivery), Is.True);
                Assert.That(s.Travel(WorldGraph.Beds), Is.True);
                Assert.That(facts.Where(f => f.Kind == EventKind).Select(f=>f.Detail), Is.EqualTo(new[]{"Vivero"}));
                Assert.That(s.State.DiscoveredSpaces, Does.Contain(WorldGraph.Beds));
            }
        }

        [Test]
        public void SameSectorLockedRouteFailedWriteAndLegacyEditionEmitNothing()
        {
            string path = Profile("guardas");
            using (var repo = new FixtureRepository(path))
            {
                var seed = FoundryExpeditionReview.InitialSnapshot(trama: true, airRestored: true);
                seed.ClearedSpaces = WorldGraph.Add(seed.ClearedSpaces, StableIds.Encounter);
                repo.Commit(seed, 0);
                using var s = Open(repo);
                var facts = new List<Fact>();
                s.Changed += facts.Add;
                Assert.That(s.Travel(WorldGraph.Canal), Is.False);
                Assert.That(s.Travel(StableIds.Encounter), Is.True);
                Assert.That(s.Travel(StableIds.Beyond), Is.True);
                long revision = s.State.Revision;
                repo.Fault = StorageFault.AccessDenied;
                Assert.That(s.Travel(WorldGraph.FoundryEntry), Is.False);
                Assert.That(s.State.Revision, Is.EqualTo(revision));
                Assert.That(s.State.ExpeditionCount, Is.Zero);
                Assert.That(facts.Any(f => f.Kind == EventKind), Is.False);
                repo.Fault = StorageFault.None;
                Assert.That(s.Travel(WorldGraph.FoundryEntry), Is.True);
                Assert.That(facts.Count(f => f.Kind == EventKind), Is.EqualTo(1));
            }
            using var legacyRepo = new FixtureRepository(Profile("sin-selector"));
            legacyRepo.Commit(BankWithSupport(), 0);
            using var old = Open(legacyRepo, enabled: false);
            var legacy = new List<Fact>();
            old.Changed += legacy.Add;
            Assert.That(old.Travel(WorldGraph.Canal), Is.True);
            Assert.That(legacy.Any(f => f.Kind == EventKind), Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ThreeAndAHalfSecondEnvelopeMatchesTheMotionOption(bool reduced)
        {
            float[] times = {-.02f, 0, .25f, .5f, 2.0f, 3f, 3.25f, 3.5f, 4f};
            float[] expected = reduced
                ? new[] {0f,1,1,1,1,1,1,0,0}
                : new[] {0f,0,.5f,1,1,1,.5f,0,0};
            var opacity = typeof(R04Presentation).GetMethod("SectorDiscoveryOpacity", PrivateStatic);
            for (int i=0; i<times.Length; i++)
                Assert.That((float)opacity.Invoke(null,new object[]{times[i],reduced}), Is.EqualTo(expected[i]).Within(.0001));
        }

        [Test]
        public void OrnamentAndCueKeepTheirImportedFormat()
        {
            const string root = "NoSpark/Renacimiento/SectorDiscoveryP11/";
            var frame = Resources.Load<Texture2D>(root+"ornamento");
            var cue = Resources.Load<AudioClip>(root+"sector_discovery");
            var font = Resources.Load<Font>("NoSpark/Renacimiento/MenuAtardecer/DejaVuSerif");
            Assert.That(frame && cue && font, Is.True);
            Assert.That((frame.width,frame.height,frame.mipmapCount), Is.EqualTo((640,162,1)));
            Assert.That((cue.samples,cue.frequency,cue.channels), Is.EqualTo((41280,48000,2)));
        }

        internal static SaveData BankWithSupport()
        {
            var seed = FoundryExpeditionReview.InitialSnapshot(trama: true, airRestored: true);
            seed.ExpeditionCount=1;
            foreach (string room in new[]{StableIds.Encounter,WorldGraph.FoundryOvens,WorldGraph.FoundryRegulation,WorldGraph.FoundryMain})
            {
                seed.ClearedSpaces=WorldGraph.Add(seed.ClearedSpaces,room);
                seed.DiscoveredSpaces=WorldGraph.Add(seed.DiscoveredSpaces,room);
            }
            foreach (string restoration in new[]{WorldGraph.Draft,WorldGraph.Circuit,WorldGraph.Heat,WorldGraph.ExpeditionCeramic,WorldGraph.TesaRepair})
                seed.Restorations=WorldGraph.Add(seed.Restorations,restoration);
            foreach (string route in new[]{WorldGraph.OvenRoute,WorldGraph.MainRoute,WorldGraph.InternalShortcut,WorldGraph.FoundryShortcut})
                seed.UnlockedRoutes=WorldGraph.Add(seed.UnlockedRoutes,route);
            Assert.That(seed.Valid(), Is.True);
            return seed;
        }

        static string Profile(string label) => Path.Combine(FixtureRepository.AllowedRoot,"p11-"+label);

        static GameSession Open(FixtureRepository repo,bool enabled=true) =>
            new GameSession(new TestPhysics(), repo, expedition:true,tramaFoundry:true,downstream:true,archiveRun:true,
                sectorDiscovery:enabled);
    }
}

