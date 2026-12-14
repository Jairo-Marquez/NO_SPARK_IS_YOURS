using System.Linq;
using NUnit.Framework;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class RepartoR11Tests
    {
        static CombatWorld At(string room, bool reparto)
        {
            return new CombatWorld(new TestPhysics(),(_,__,___,____)=>{},false,NeedleKind.Thrown,
                PulseForm.Original,V.zero,space:room,foundry:true,tramaFoundry:true,
                archiveRun:true,expedition:true,renacerExpansion:true,repartoEdition:reparto);
        }

        [TestCase(WorldGraph.FirstDeliveryHall)]
        [TestCase(WorldGraph.FirstDeliveryAntechamber)]
        [TestCase(WorldGraph.DistributionRoom)]
        [TestCase(WorldGraph.ReturnWorkshop)]
        public void WorkroomsReleaseTheRouteWithoutAnOrdinaryArena(string room)
        {
            Assert.That(At(room,false).Enemies.Exists(e=>e.Alive),Is.True);
            var workroom=At(room,true);
            Assert.That(workroom.Completed,Is.True);
            Assert.That(workroom.Enemies,Is.Empty);
        }

        sealed class Store : ISnapshotRepository
        {
            SaveData saved;
            public Store(SaveData seed) => saved=seed.Copy();
            public bool Recovered => false;
            public SaveData Load() => saved.Copy();
            public SaveData Commit(SaveData candidate, long expectedRevision)
            {
                Assert.That(expectedRevision, Is.EqualTo(saved.Revision));
                Assert.That(candidate.Valid(), Is.True);
                saved=candidate.Copy();
                saved.Revision++;
                return Load();
            }
            public void Dispose() {}
        }

        static SaveData HallSeed(bool reader, bool cleared)
        {
            var seed=MechanismDefenseTests.Seed();
            seed.Content=WorldGraph.ArchiveRunContent;
            seed.FirstDeliveryStarted=true;
            foreach (string room in new[] { WorldGraph.EchoTurns, WorldGraph.EchoWorkshop,
                WorldGraph.EchoDepot, WorldGraph.FirstDeliveryHall })
                seed.DiscoveredSpaces=WorldGraph.Add(seed.DiscoveredSpaces,room);
            seed.ClearedSpaces=WorldGraph.Add(seed.ClearedSpaces,WorldGraph.EchoDepot);
            seed.Restorations=WorldGraph.Add(seed.Restorations,WorldGraph.ArchiveDone);
            if (reader)
                seed.Restorations=WorldGraph.Add(seed.Restorations,WorldGraph.ArchiveRepair);
            if (cleared)
                seed.ClearedSpaces=WorldGraph.Add(seed.ClearedSpaces,WorldGraph.FirstDeliveryHall);
            seed.Checkpoint=seed.Temporary.Space=WorldGraph.FirstDeliveryHall;
            seed.Temporary.EncounterCleared=cleared;
            Assert.That(seed.Valid(), Is.True);
            return seed;
        }

        static GameSession Open(Store store, bool orientation=true) =>
            new(new TestPhysics(),store,expedition:true,tramaFoundry:true,downstream:true,
                archiveRun:true,renacerExpansion:true,deliveryEdition:true,dungeonAccessEdition:true,
                tramaOrientationEdition:orientation);

        static SaveData WorkshopSeed(bool cleared, string choice = null)
        {
            var seed = HallSeed(reader:false, cleared:true);
            foreach (string room in new[] { WorldGraph.FirstDeliveryAntechamber, WorldGraph.DistributionRoom,
                WorldGraph.DispatchDock, WorldGraph.ReturnWorkshop })
                seed.DiscoveredSpaces = WorldGraph.Add(seed.DiscoveredSpaces, room);
            foreach (string room in new[] { WorldGraph.FirstDeliveryAntechamber, WorldGraph.DistributionRoom,
                WorldGraph.DispatchDock })
                seed.ClearedSpaces = WorldGraph.Add(seed.ClearedSpaces, room);
            seed.FirstDeliveryClosed = true;
            seed.Restorations = WorldGraph.Add(seed.Restorations, WorldGraph.DistributionRestored);
            seed.Restorations = WorldGraph.Add(seed.Restorations, WorldGraph.DispatchDelivered);
            if (cleared)
                seed.ClearedSpaces = WorldGraph.Add(seed.ClearedSpaces, WorldGraph.ReturnWorkshop);
            if (choice != null)
            {
                seed.Restorations = WorldGraph.Add(seed.Restorations, WorldGraph.ReturnPiece);
                seed.Restorations = WorldGraph.Add(seed.Restorations, choice);
            }
            seed.Checkpoint = seed.Temporary.Space = WorldGraph.ReturnWorkshop;
            seed.Temporary.EncounterCleared = cleared;
            Assert.That(seed.Valid(), Is.True);
            return seed;
        }

        [Test]
        public void OrientationRecoversOnlyTheExistingCrossInAPendingWorkshop()
        {
            var seed = WorkshopSeed(cleared:false);
            using var store = new Store(seed);
            using (var session = Open(store))
            {
                var cross = session.Combat.Enemies.Single();
                Assert.That(cross.Id, Is.EqualTo("retorno.cruceta"));
                Assert.That(cross.Role, Is.EqualTo(EnemyRole.CrossShuttle));
                Assert.That(cross.Position, Is.EqualTo(new V(-5.65f,1.4f)));
                Assert.That(cross.Health, Is.EqualTo(20));
                Assert.That(cross.Radius, Is.EqualTo(.58f));
                Assert.That(session.Combat.PreparedComposition, Is.Null);
                Assert.That(session.ReturnPickupAvailable || session.ReturnBenchAvailable, Is.False);
                Assert.That(session.RouteOpen(session.Connections.Single(c => c.Id == WorldGraph.ReturnPass)), Is.False);
                Assert.That(session.State.Revision, Is.EqualTo(seed.Revision));

                session.Combat.Integrity.Restore(0);
                Assert.That(session.Retry(), Is.True);
                Assert.That(session.State.Temporary.EncounterCleared, Is.False);
                Assert.That(session.Combat.Enemies.Single().Id, Is.EqualTo(cross.Id));
            }
            using var resumed = Open(store);
            Assert.That(resumed.Combat.Enemies.Single().Id, Is.EqualTo("retorno.cruceta"));
            Assert.That(resumed.Combat.Completed, Is.False);
            Assert.That(resumed.State.Revision, Is.EqualTo(seed.Revision+1));
        }

        [TestCase(null)]
        [TestCase(WorldGraph.ReturnKept)]
        [TestCase(WorldGraph.ReturnInstalled)]
        public void OrientationPreservesAClearedWorkshopAndItsReturnChoice(string choice)
        {
            var seed = WorkshopSeed(cleared:true, choice:choice);
            using var store = new Store(seed);
            using var session = Open(store);
            int duplicateClears = 0;
            session.Changed += fact => { if (fact.Kind == "encounter.complete") duplicateClears++; };
            for (int i=0; i<25; i++)
                session.Step(.02f,default);
            Assert.That(session.Combat.Enemies, Is.Empty);
            Assert.That(session.Combat.Completed, Is.True);
            Assert.That(session.State.Revision, Is.EqualTo(seed.Revision));
            Assert.That(duplicateClears, Is.Zero);
            Assert.That(session.ReturnGateInstalled, Is.EqualTo(choice==WorldGraph.ReturnInstalled));
            Assert.That(session.ReturnPieceKept, Is.EqualTo(choice==WorldGraph.ReturnKept));
            Assert.That(session.RouteOpen(session.Connections.Single(c => c.Id == WorldGraph.ReturnPass)), Is.EqualTo(choice!=null));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void OrientationKeepsTheExistingKeeperInDiscoveredButPendingHall(bool reader)
        {
            var seed=HallSeed(reader,cleared:false);
            using var store=new Store(seed);
            using (var s=Open(store))
            {
                var keeper=s.Combat.Enemies.Single();
                Assert.That(keeper.Id, Is.EqualTo("reparto.guardavia"));
                Assert.That(keeper.Role, Is.EqualTo(EnemyRole.RailKeeper));
                Assert.That(keeper.Health, Is.EqualTo(44));
                Assert.That(s.Combat.Completed, Is.False);
                Assert.That(s.State.Revision, Is.EqualTo(seed.Revision));
                Assert.That(s.ArchiveRestoredReader, Is.EqualTo(reader));

                // A defeat taken to the ordinary retry path must keep the room pending.
                s.Combat.Integrity.Restore(0);
                Assert.That(s.Retry(), Is.True);
                Assert.That(s.State.Revision, Is.EqualTo(seed.Revision+1));
                Assert.That(s.State.Temporary.EncounterCleared, Is.False);
                Assert.That(s.Combat.Enemies.Single().Id, Is.EqualTo(keeper.Id));
            }
            using var resumed=Open(store);
            Assert.That(resumed.State.Revision, Is.EqualTo(seed.Revision+1));
            Assert.That(resumed.Combat.Enemies.Single().Alive, Is.True);
            Assert.That(resumed.Combat.Completed, Is.False);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void OrientationContinuesAnAlreadyClearedHallWithoutWritingOrCompletingAgain(bool reader)
        {
            var seed=HallSeed(reader,cleared:true);
            using var store=new Store(seed);
            using var session=Open(store);
            int repeats=0;
            session.Changed+=fact=> { if (fact.Kind=="encounter.complete") repeats++; };
            for (int i=0; i<25; i++)
                session.Step(.02f,default);
            Assert.That(session.Combat.Enemies, Is.Empty);
            Assert.That(session.Combat.Completed, Is.True);
            Assert.That(session.State.Revision, Is.EqualTo(seed.Revision));
            Assert.That(repeats, Is.Zero);
        }

        [TestCase(WorldGraph.DispatchDock,1)]
        [TestCase(WorldGraph.ReturnSluice,2)]
        public void ExteriorEncountersKeepTheirEstablishedActors(string room,int count)
        {
            var combat=At(room,true);
            Assert.That(combat.Enemies.FindAll(e=>e.Alive),Has.Count.EqualTo(count));
            Assert.That(combat.Enemies.Exists(e=>e.Role==EnemyRole.DispatchProwler),Is.True);
        }

        [Test]
        public void SortingDefenseStillStartsOnDemandWithoutBlockingTheRoom()
        {
            var combat=At(WorldGraph.DistributionRoom,true);
            Assert.That(combat.SortingDefense,Is.True);
            Assert.That(combat.Defense,Is.EqualTo(DefensePhase.Unstarted));
            Assert.That(combat.DefenseWavesTotal,Is.EqualTo(3));
            Assert.That(combat.Completed,Is.True);
        }
    }
}
