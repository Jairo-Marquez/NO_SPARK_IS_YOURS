using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class RenacerRescueTests
    {
        sealed class Store : ISnapshotRepository
        {
            SaveData saved;
            public Store(SaveData seed) { saved=seed.Copy(); }
            public bool Fail { get; set; }
            public bool Recovered => false;
            public SaveData Load()=>saved.Copy();
            public SaveData Commit(SaveData candidate,long revision)
            {
                if (Fail) throw new IOException("Injected commit failure");
                Assert.That(revision,Is.EqualTo(saved.Revision));
                Assert.That(candidate.Valid(),Is.True);
                saved=candidate.Copy();
                saved.Revision++;
                return Load();
            }
            public void Dispose() { }
        }

        static GameSession Open(Store store,bool rescue=true) =>
            new GameSession(new TestPhysics(),store,expedition:true,tramaFoundry:true,downstream:true,
                archiveRun:true,arrivalEdition:true,rescueEdition:rescue);

        [Test]
        public void ThreeQuietFootprintsLeadToRefugeBeforeDungeonOrTesa()
        {
            Assert.That(WorldGraph.ValidateRescue(),Is.True);
            using var s=Open(new Store(GameSession.StartRescue()));
            CollectionAssert.AreEquivalent(new[]{WorldGraph.ArrivalPassage},s.State.DiscoveredSpaces);
            foreach (string next in new[]{WorldGraph.ArrivalGallery,WorldGraph.ArrivalWater,WorldGraph.RescueRefuge})
            {
                Assert.That(s.Calm,Is.True);
                Assert.That(s.Combat.Enemies,Is.Empty);
                Assert.That(s.Combat.Footprint.Perimeter.Count,Is.GreaterThan(4));
                Assert.That(s.CanUseNeedle,Is.False);
                Assert.That(s.Travel(next),Is.True,next);
            }
            Assert.That(s.Travel(StableIds.Bank),Is.False);
            Assert.That(s.Travel(WorldGraph.RescueDungeon),Is.False);
            Assert.That(s.State.DiscoveredSpaces,Does.Not.Contain(StableIds.Bank));
            Assert.That(s.Spaces.Length,Is.EqualTo(WorldGraph.ArchiveRunSpaces.Length+5));
            Assert.That(s.Connections.Length,Is.EqualTo(WorldGraph.ArchiveRunConnections.Length+10));
        }

        [Test]
        public void LoanRescueAndGiftCommitOnceAcrossReopensAndFailedWriting()
        {
            var store=new Store(GameSession.StartRescue(RescueReviewStart.Refuge));
            using (var s=Open(store))
            {
                s.Combat.Player.Position=GameSession.RescueParentPosition;
                store.Fail=true;
                Assert.That(s.Interact(),Is.False);
                Assert.That(s.State.RescueLoan,Is.False);
                store.Fail=false;
                Assert.That(s.Interact(),Is.True);
                Assert.That(s.HasNeedle || s.CanUseNeedle,Is.False);
                Assert.That(s.Travel(WorldGraph.RescueDungeon),Is.True);
                Assert.That(s.RescueLoanInUse,Is.True);
                Assert.That(s.Combat.Enemies.Count,Is.EqualTo(1));
                s.Combat.Player.Position=GameSession.RescueChildPosition;
                Assert.That(s.Interact(),Is.True);
                Assert.That(s.State.RescueFound,Is.False);
            }
            using (var s=Open(store))
            {
                Assert.That(s.RescueLoanInUse,Is.True);
                var events=new List<string>();
                s.Changed+=f=>events.Add(f.Kind);
                s.Step(.02f,new FrameInput{Fire=true});
                Assert.That(events,Does.Contain("needle.started"));
                WorldTests.Clear(s);
                for (int i=0;i<120;i++) s.Step(.02f,default);
                s.Combat.Player.Position=GameSession.RescueChildPosition;
                Assert.That(s.Interact(),Is.True);
                Assert.That(s.State.RescueFound,Is.True);
                Assert.That(s.Travel(WorldGraph.RescueRefuge),Is.True);
            }
            using (var s=Open(store))
            {
                Assert.That(s.State.RescueFound,Is.True);
                Assert.That(s.Travel(StableIds.Bank),Is.False);
                s.Combat.Player.Position=GameSession.RescueParentPosition;
                store.Fail=true;
                Assert.That(s.Interact(),Is.False);
                Assert.That(s.HasNeedle,Is.False);
                store.Fail=false;
                Assert.That(s.Interact(),Is.True);
                Assert.That(s.HasNeedle,Is.True);
                long revision=s.State.Revision;
                Assert.That(s.Interact(),Is.False);
                Assert.That(s.State.Revision,Is.EqualTo(revision));
            }
            using var continuing=Open(store);
            Assert.That(continuing.HasNeedle,Is.True);
            Assert.That(continuing.State.Schema,Is.EqualTo(2));
            Assert.That(continuing.Travel(StableIds.Bank),Is.True);
            Assert.That(continuing.Travel(StableIds.Encounter),Is.True);
            Assert.That(continuing.Combat.Enemies.Any(e=>e.Alive),Is.True);
        }

        [Test]
        public void SchemaTwoRejectsUncausedGiftAndKeepsThePreviousEdition()
        {
            var seed=GameSession.StartRescue(RescueReviewStart.Refuge);
            Assert.That(seed.Valid(),Is.True);
            Assert.Throws<InvalidOperationException>(()=>Open(new Store(seed),false));
            seed.Restorations=WorldGraph.Add(seed.Restorations,"trama.rescate.regalo");
            Assert.That(seed.Valid(),Is.False);
            using var older=Open(new Store(GameSession.StartArrival(true)));
            Assert.That(older.RescueActive,Is.False);
            Assert.That(older.Travel(WorldGraph.ArrivalWater),Is.True);
        }

        [Test]
        public void ApproachAllowsAnUnhurriedFirstStepBeforeNormalPursuit()
        {
            var escape=new RenacerEscape(new TestPhysics(),9.75f);
            for(int i=0;i<500;i++) escape.Step(.02f,V.zero);
            Assert.That(escape.Pursued || escape.Caught,Is.False);
            while(escape.Position.x<10) escape.Step(.02f,V.right);
            Assert.That(escape.Pursued,Is.True);
            Assert.That(escape.Position.x-escape.Threat,Is.InRange(9.9f,10.5f));
            while(!escape.Reached && !escape.Caught) escape.Step(.02f,V.right);
            Assert.That(escape.Reached,Is.True);
        }
    }
}
