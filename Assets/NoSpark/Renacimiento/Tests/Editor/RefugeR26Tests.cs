using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using NoSpark.Renacimiento.Persistence;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class RefugeR26Tests : ReviewTestScope
    {
        internal static SaveData Prior(string start, bool reunion = true, bool copy = true)
        {
            var data = PathsR23Tests.Prior();
            foreach (string room in new[] { WorldGraph.PathsJunction, WorldGraph.PathsOrchard, WorldGraph.PathsGlass,
                WorldGraph.VigiliaAsh, WorldGraph.VigiliaAtrium, WorldGraph.VigiliaBench, WorldGraph.VigiliaPlatform,
                WorldGraph.VigiliaMarkers, WorldGraph.VigiliaRest, WorldGraph.VigiliaBoss, WorldGraph.VigiliaExit,
                WorldGraph.Delivery, WorldGraph.AtrioBridge, WorldGraph.AtrioSquare, WorldGraph.AtrioPorch,
                WorldGraph.AtrioTable, WorldGraph.AtrioTower, WorldGraph.AtrioGuides, WorldGraph.AtrioPit,
                WorldGraph.AtrioBoss, WorldGraph.AtrioWells, WorldGraph.AtrioSeals, WorldGraph.CisternDrying,
                WorldGraph.WindLookout })
            {
                data.DiscoveredSpaces = WorldGraph.Add(data.DiscoveredSpaces, room);
                if (WorldGraph.Find(room).Encounter) data.ClearedSpaces = WorldGraph.Add(data.ClearedSpaces, room);
            }
            foreach (string fact in new[] { WorldGraph.PathsCartography, WorldGraph.VigiliaLedger, WorldGraph.VigiliaSiraMark,
                WorldGraph.AtrioArrivals, WorldGraph.AtrioMatrix })
                data.Restorations = WorldGraph.Add(data.Restorations, fact);
            if (reunion) data.Restorations = WorldGraph.Add(data.Restorations, WorldGraph.AtrioAgreement);
            if (copy) data.Restorations = WorldGraph.Add(data.Restorations, WorldGraph.AtrioMaraCopy);
            data.Checkpoint = data.Temporary.Space = start;
            data.Temporary.EncounterCleared = false;
            Assert.That(data.Valid(), Is.True);
            return data;
        }

        static string Profile() => Path.Combine(FixtureRepository.AllowedRoot, "r26-refugios");
        static GameSession Open(FixtureRepository repository, bool refuges = true) =>
            new(new TestPhysics(),repository,expedition:true,tramaFoundry:true,downstream:true,
                archiveRun:true,expandedRescueEdition:true,deliveryEdition:true,dungeonAccessEdition:true,
                randomPowerOffers:true,windEdition:true,cisternEdition:true,pathsEdition:true,
                vigiliaEdition:true,atrioEdition:true,refugeEdition:refuges);

        static void Touch(GameSession session, V position)
        {
            session.Combat.Player.Position = position;
            Assert.That(session.Interact(), Is.True, session.Error);
        }

        static Connection Edge(GameSession session, string room) =>
            session.Connections.Single(e => e.From == session.State.Temporary.Space && e.To == room);

        static void Visit(GameSession session, string room, bool prompt = false)
        {
            var edge = Edge(session,room);
            Assert.That(session.RouteOpen(edge), Is.True, edge.Id);
            Touch(session,edge.Door);
            if (prompt)
            {
                Assert.That(session.PendingDungeonName, Is.EqualTo(WorldGraph.Label(room)));
                long revision = session.State.Revision;
                session.ResolveArchivePrompt(false);
                Assert.That(session.State.Revision, Is.EqualTo(revision));
                Touch(session,edge.Door);
                session.ResolveArchivePrompt(true);
            }
            Assert.That(session.State.Checkpoint, Is.EqualTo(room), session.Error);
        }

        static void Win(GameSession session)
        {
            foreach (var actor in session.Combat.Enemies) session.Combat.DamageEnemy(actor, 1000);
            session.Step(.02f,default);
            Assert.That(session.State.ClearedSpaces, Does.Contain(session.State.Checkpoint), session.Error);
        }

        [Test]
        public void GraphPreservesR25AndAddsEightReachableSpaces()
        {
            Assert.That(WorldGraph.ValidateRefugeCampaign(), Is.True);
            Assert.That(WorldGraph.RefugeCampaignSpaces.Length, Is.EqualTo(88));
            Assert.That(WorldGraph.RefugeCampaignConnections.Length, Is.EqualTo(234));
            Assert.That(WorldGraph.RefugeCampaignSpaces.Take(80), Is.EqualTo(WorldGraph.AtrioCampaignSpaces));
            Assert.That(WorldGraph.RefugeCampaignConnections.Take(210), Is.EqualTo(WorldGraph.AtrioCampaignConnections));
        }

        [TestCase(false,true,WorldGraph.AtrioPorch,WorldGraph.RefugeSewing)]
        [TestCase(true,false,WorldGraph.PathsOrchard,WorldGraph.RefugeShade)]
        public void AccessUsesConfirmedProgress(bool reunited, bool copy, string start, string room)
        {
            using var repository = new FixtureRepository(Profile());
            repository.Commit(Prior(start,reunited,copy),0);
            using var session = Open(repository);
            Assert.That(session.RouteOpen(Edge(session,room)), Is.False);
            Assert.That(session.Travel(room), Is.False);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void BedListBranchesPersistAndRejectAForeignEdition(bool names)
        {
            string profile = Profile();
            string expected = names ? WorldGraph.RefugeNames : WorldGraph.RefugeMarks;
            string other = names ? WorldGraph.RefugeMarks : WorldGraph.RefugeNames;
            using (var repository = new FixtureRepository(profile))
            {
                repository.Commit(Prior(WorldGraph.AtrioPorch),0);
                using var session = Open(repository);
                Visit(session,WorldGraph.RefugeSewing);
                Visit(session,WorldGraph.RefugeLaundry);
                Assert.That(session.RouteOpen(Edge(session,WorldGraph.AtrioUpper)), Is.False);
                Visit(session,WorldGraph.RefugeSewing);
                Touch(session,names ? GameSession.RefugeBedNames : GameSession.RefugeBedMarks);
                long revision = session.State.Revision;
                Touch(session,names ? GameSession.RefugeBedMarks : GameSession.RefugeBedNames);
                Assert.That(session.State.Revision, Is.EqualTo(revision));
                Visit(session,WorldGraph.RefugeLaundry);
                Visit(session,WorldGraph.AtrioUpper);
            }
            using (var repository = new FixtureRepository(profile))
            using (var reopened = Open(repository))
            {
                Assert.That(reopened.State.Restorations, Does.Contain(expected).And.Not.Contain(other));
                var contradictory = reopened.State.Copy();
                contradictory.Restorations = WorldGraph.Add(contradictory.Restorations,other);
                Assert.That(contradictory.Valid(), Is.False);
                Visit(reopened,WorldGraph.RefugeLaundry);
            }
            using var foreign = new FixtureRepository(profile);
            Assert.Throws<InvalidOperationException>(() => Open(foreign,false));
        }

        [Test]
        public void SeedsOpenAReversibleShortcutAfterDiscovery()
        {
            using var repository = new FixtureRepository(Profile());
            repository.Commit(Prior(WorldGraph.PathsOrchard),0);
            using var session = Open(repository);
            Visit(session,WorldGraph.RefugeShade);
            Visit(session,WorldGraph.RefugeGarden);
            Assert.That(session.RouteOpen(Edge(session,WorldGraph.AtrioTable)), Is.False);
            Touch(session,GameSession.RefugePlant);
            long revision = session.State.Revision;
            Touch(session,GameSession.RefugePlant);
            Assert.That(session.State.Revision, Is.EqualTo(revision));
            Visit(session,WorldGraph.AtrioTable);
            Visit(session,WorldGraph.RefugeGarden);
        }

        [TestCase(WorldGraph.CisternDrying,WorldGraph.RefugeKeys,WorldGraph.RefugeSluice,WorldGraph.CisternGallery,WorldGraph.RefugeWater)]
        [TestCase(WorldGraph.WindLookout,WorldGraph.RefugeSignal,WorldGraph.RefugeBridge,WorldGraph.AtrioUpper,WorldGraph.RefugeSignalReady)]
        public void IncursionsAllowRetreatAndRemainCleared(string start,string staging,string arena,string exit,string fact)
        {
            string profile = Profile();
            using (var repository = new FixtureRepository(profile))
            {
                repository.Commit(Prior(start),0);
                using var session = Open(repository);
                Visit(session,staging);
                Visit(session,arena,true);
                Assert.That(session.Combat.Enemies.Count(e => e.Alive), Is.EqualTo(3));
                Assert.That(session.State.Temporary.Mampara || session.State.Temporary.Lastre, Is.False);
                Assert.That(session.RouteOpen(Edge(session,exit)), Is.False);
                Assert.That(session.Objective, Does.Not.Contain("confirmado").And.Not.Contain("izada"));
                Assert.That(session.RefugeAction.label, Is.Null);
                var invalid = session.State.Copy();
                invalid.Restorations = WorldGraph.Add(invalid.Restorations,fact);
                Assert.That(invalid.Valid(), Is.False);
                Visit(session,staging);
                Visit(session,arena,true);
                Win(session);
                bool water = arena == WorldGraph.RefugeSluice;
                string instruction = water ? "Acciona la rueda" : "Iza el paño";
                string destination = water ? "Galería de retorno" : "Paso Alto";
                V mechanism = water ? GameSession.RefugeWheel : GameSession.RefugePennant;
                Assert.That(session.Objective, Does.StartWith(instruction));
                Assert.That(session.RefugeAction.label, Is.Not.Null);
                Assert.That(session.RouteOpen(Edge(session,exit)), Is.False);
                Touch(session,mechanism);
                Assert.That(session.Objective, Does.Contain(destination).And.Not.Contain(instruction));
                Assert.That(session.RefugeAction.label, Is.Null);
                Assert.That(session.RefugeInteractionLabel, Does.Contain(water ? "consultar" : "comprobar"));
                long confirmed = session.State.Revision;
                Touch(session,mechanism);
                Assert.That(session.State.Revision, Is.EqualTo(confirmed));
                Visit(session,exit);
            }
            using var reopened = new FixtureRepository(profile);
            using var continuation = Open(reopened);
            Visit(continuation,arena);
            Assert.That(continuation.State.Restorations,Does.Contain(fact));
            Assert.That(continuation.Combat.Completed,Is.True);
            Assert.That(continuation.Combat.Enemies.All(e => !e.Alive),Is.True);
            Assert.That(continuation.Objective, Does.Contain(arena == WorldGraph.RefugeSluice
                ? "Turno de agua confirmado" : "Señal de relevo izada"));
            Assert.That(continuation.RefugeAction.label, Is.Null);
            Assert.That(continuation.RouteOpen(Edge(continuation,exit)), Is.True);
            long revision = continuation.State.Revision;
            continuation.Step(.02f,default);
            Assert.That(continuation.State.Revision, Is.EqualTo(revision));
        }

        [TestCase(WorldGraph.RefugeSluice)]
        [TestCase(WorldGraph.RefugeBridge)]
        public void CompositionsVaryByOrdinaryExpeditionAndFitThePhysicalFloor(string room)
        {
            CombatWorld Compose(int visit) => new(new TestPhysics(),(_,_,_,_)=>{}, false, NeedleKind.Thrown,
                PulseForm.Original, V.zero, space:room, foundry:true, archiveRun:true, expedition:true,
                atrioEdition:true, refugeEdition:true, refugeVisit:visit);
            var first = Compose(3);
            var second = Compose(4);
            Assert.That(first.Enemies.Select(e=>e.Position), Is.Not.EqualTo(second.Enemies.Select(e=>e.Position)));
            foreach (var actor in first.Enemies.Concat(second.Enemies))
            {
                Assert.That(first.Footprint.Contains(actor.Position), Is.True);
                foreach (var box in WorldGraph.RefugeCover(room))
                    Assert.That(actor.Position.x + actor.Radius <= box.xMin || actor.Position.x - actor.Radius >= box.xMax ||
                        actor.Position.y + actor.Radius <= box.yMin || actor.Position.y - actor.Radius >= box.yMax, Is.True, actor.Id);
            }
        }
    }
}
