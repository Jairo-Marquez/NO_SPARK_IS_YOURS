
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
using NUnit.Framework;
using UnityEngine;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class P12AtlasTests : ReviewTestScope
    {
        const BindingFlags HiddenStatic = BindingFlags.Static | BindingFlags.NonPublic;

        [Test]
        public void InitialMapOmitsPreknownRoomsWithoutChangingExistingReaders()
        {
            using var repo = new FixtureRepository(Profile("inicio"));
            repo.Commit(FoundryExpeditionReview.InitialSnapshot(trama:true),0);
            using var session = Open(repo);
            var visited = session.Spaces.Where(space => Visited(session,space.Id)).Select(space => space.Id);
            Assert.That(visited,Is.EqualTo(new[] {StableIds.Bank}));
            foreach (string preknown in new[]{StableIds.Encounter,StableIds.Beyond,WorldGraph.FoundryEntry})
            {
                Assert.That(ExplorationMapView.Visited(session,preknown), Is.True);
                Assert.That(Visited(session,preknown), Is.False);
            }
            Assert.That(ExplorationMapView.Known(session,WorldGraph.Passage), Is.True);
            Assert.That(Visited(session,WorldGraph.Passage), Is.False);
        }

        [Test]
        public void ConfirmedFoundryApproachSurvivesSchemaTwoContinue()
        {
            string path = Profile("confirmada");
            using (var repo = new FixtureRepository(path))
            {
                var seed = FoundryExpeditionReview.InitialSnapshot(trama:true,airRestored:true);
                seed.Temporary.Space = seed.Checkpoint = StableIds.Beyond;
                repo.Commit(seed,0);
                using var session = Open(repo);
                Assert.That(Visited(session,StableIds.Beyond),Is.True);
                Assert.That(Visited(session,WorldGraph.FoundryEntry),Is.False);
                Assert.That(session.Travel(WorldGraph.FoundryEntry),Is.True);
                Assert.That(session.Travel(StableIds.Beyond),Is.True);
            }

            using var reopened = new FixtureRepository(path);
            using var continuation = Open(reopened);
            Assert.That(continuation.State.Schema,Is.EqualTo(2));
            Assert.That(continuation.State.ExpeditionCount,Is.EqualTo(1));
            Assert.That(Visited(continuation,WorldGraph.FoundryEntry),Is.True);
            Assert.That(Visited(continuation,WorldGraph.FoundryStore),Is.False);
        }

        [Test]
        public void InitialKnowledgeOfAVisibleThresholdDoesNotDiscoverCanal()
        {
            using var repo = new FixtureRepository(Profile("canal"));
            repo.Commit(P11SectorTests.BankWithSupport(),0);
            using var session = Open(repo);
            var edge = session.Connections.Single(e => e.From==StableIds.Bank && e.To==WorldGraph.Canal);
            Assert.That(session.RouteOpen(edge) && !ExplorationMapView.Hidden(edge,session),Is.True);
            Assert.That(ExplorationMapView.Known(session,edge.To),Is.True);
            Assert.That(Visited(session,edge.To),Is.False);
            Assert.That(session.Travel(edge.To),Is.True);
            Assert.That(Visited(session,edge.To),Is.True);
            Assert.That(WorldGraph.C08Sector(session.State.Temporary.Space),Is.EqualTo(FoundrySector.Canal));
        }

        [Test]
        public void FullProjectionReadsAllTwentySixRoomsAndTheCanonicalSixSectors()
        {
            using var repo = new FixtureRepository(Profile("completa"));
            var seed = P12GameViewTests.CompleteSeed();
            Assert.That(seed.Valid(),Is.True);
            repo.Commit(seed,0);
            using var session = Open(repo);
            var seen = session.Spaces.Where(room => Visited(session,room.Id)).ToArray();
            Assert.That(seen.Length,Is.EqualTo(26));
            Assert.That(seen.Select(room => WorldGraph.C08Sector(room.Id)).Distinct().Count(),Is.EqualTo(6));
            Assert.That(session.Connections.Length,Is.EqualTo(70));
            foreach (var room in seen)
                Assert.That(session.Connections.Any(edge => edge.From == room.Id),Is.True,room.Id);
        }

        [Test]
        public void ImportsTheEditablePaperAndMigaStampWithTheirAtlasSampling()
        {
            const string root = "NoSpark/Renacimiento/CartografiaP12/";
            var paper = Resources.Load<Texture2D>(root+"trama-papel");
            var stamp = Resources.Load<Texture2D>(root+"miga-sello");
            Assert.That(paper && stamp,Is.True);
            Assert.That((paper.width,paper.height,paper.mipmapCount,paper.wrapMode),
                Is.EqualTo((256,256,1,TextureWrapMode.Repeat)));
            Assert.That((stamp.width,stamp.height,stamp.mipmapCount,stamp.filterMode),
                Is.EqualTo((64,64,1,FilterMode.Point)));
        }

        static string Profile(string tag) => Path.Combine(FixtureRepository.AllowedRoot,"p12-"+tag);

        static GameSession Open(FixtureRepository repo) =>
            new GameSession(new TestPhysics(),repo,expedition:true,tramaFoundry:true,downstream:true,archiveRun:true);

        static bool Visited(GameSession session,string room) =>
            (bool)typeof(ExplorationMapView).GetMethod("C08Visited",HiddenStatic).Invoke(null,new object[]{session,room});
    }
}

