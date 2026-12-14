using System;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class RenacerArrivalTests
    {
        sealed class TestStore : ISnapshotRepository
        {
            public TestStore(SaveData state) { State=state.Copy(); }
            public SaveData State { get; private set; }
            public bool Fail { get; set; }
            public bool Recovered => false;
            public SaveData Load() => State.Copy();
            public SaveData Commit(SaveData candidate,long expected)
            {
                if (Fail) throw new IOException("Injected write failure");
                Assert.That(expected,Is.EqualTo(State.Revision));
                Assert.That(candidate.Valid(),Is.True);
                State=candidate.Copy();
                State.Revision++;
                return Load();
            }
            public void Dispose() { }
        }

        static GameSession Open(TestStore store,bool arrival=true) =>
            new GameSession(new TestPhysics(),store,expedition:true,tramaFoundry:true,downstream:true,
                archiveRun:true,arrivalEdition:arrival);

        [Test]
        public void ArrivalIsQuietVisitedAndCannotComposeCombatOrSelectEquipmentBeforeReward()
        {
            using var s=Open(new TestStore(GameSession.StartArrival()));
            Assert.That(WorldGraph.CampaignWithArrival.Length,Is.EqualTo(WorldGraph.ArchiveRunSpaces.Length+3));
            Assert.That(s.Connections.Length,Is.EqualTo(WorldGraph.ArchiveRunConnections.Length+6));
            CollectionAssert.AreEquivalent(new[]{WorldGraph.ArrivalPassage},s.State.DiscoveredSpaces);
            Assert.That(s.HasNeedle,Is.False);
            foreach (string next in new[]{WorldGraph.ArrivalGallery,WorldGraph.ArrivalWater,StableIds.Bank})
            {
                Assert.That(s.Calm,Is.True);
                Assert.That(s.Combat.Enemies,Is.Empty);
                s.Step(.02f,new FrameInput{Fire=true,Dodge=true,Move=V.right});
                Assert.That(s.Combat.Projectiles,Is.Empty);
                Assert.That(s.Travel(next),Is.True,next);
                Assert.That(s.State.DiscoveredSpaces,Does.Contain(next));
            }
            Assert.That(s.Travel(StableIds.Encounter),Is.False);
            Assert.That(s.Select(NeedleKind.Close,PulseForm.Original),Is.False);
        }

        [Test]
        public void FindingTheKeeperAndReceivingTheNeedlePersistExactlyOnce()
        {
            var store=new TestStore(GameSession.StartArrival(true));
            using(var s=Open(store))
            {
                s.Combat.Player.Position=GameSession.TesaPosition;
                Assert.That(s.Interact(),Is.True);
                Assert.That(s.State.ArrivalSearch,Is.True);
                Assert.That(s.Travel(WorldGraph.ArrivalWater),Is.True);
                s.Combat.Player.Position=GameSession.ArrivalKeeperPosition;
                Assert.That(s.Interact(),Is.True);
                Assert.That(s.State.ArrivalKeeper,Is.True);
                Assert.That(s.Travel(StableIds.Bank),Is.True);
                s.Combat.Player.Position=GameSession.TesaPosition;
                store.Fail=true;
                Assert.That(s.Interact(),Is.False);
                Assert.That(s.HasNeedle,Is.False);
                Assert.That(s.Travel(StableIds.Encounter),Is.False);
                store.Fail=false;
                Assert.That(s.Interact(),Is.True);
                Assert.That(s.HasNeedle,Is.True);
                var revision=s.State.Revision;
                s.Interact();
                Assert.That(s.State.Revision,Is.EqualTo(revision));
            }
            using var reopened=Open(store);
            Assert.That(reopened.HasNeedle,Is.True);
            Assert.That(reopened.Combat.Needle.Kind,Is.EqualTo(NeedleKind.Thrown));
            Assert.That(reopened.Travel(StableIds.Encounter),Is.True);
            Assert.That(reopened.Combat.Enemies,Is.Not.Empty);
        }

        [Test]
        public void SchemaTwoKeepsPriorEquipmentAndRefusesInvalidRewardOrLegacyComposition()
        {
            var legacy=NoSpark.Renacimiento.Unity.FoundryExpeditionReview.InitialSnapshot(true);
            using(var s=Open(new TestStore(legacy))) Assert.That(s.HasNeedle,Is.True);
            var arrived=GameSession.StartArrival(true);
            Assert.That(arrived.Schema,Is.EqualTo(2));
            Assert.That(arrived.Valid(),Is.True);
            Assert.Throws<InvalidOperationException>(()=>Open(new TestStore(arrived),false));
            arrived.Restorations=WorldGraph.Add(arrived.Restorations,"trama.llegada.aguja");
            Assert.That(arrived.Valid(),Is.False);
        }

        [Test]
        public void DisabledDodgeKeepsOrdinaryMovementAndCollisionContract()
        {
            var combat=new CombatWorld(new TestPhysics(),null,false,NeedleKind.Thrown,PulseForm.Original,
                V.zero,allowDodge:false);
            combat.Step(.02f,new FrameInput{Move=V.right,Dodge=true});
            Assert.That(combat.Player.Position.x,Is.EqualTo(.09375f).Within(1e-6));
            Assert.That(combat.DodgeCooldown,Is.Zero);
            Assert.That(combat.Invulnerable,Is.False);
            combat.Close();
        }
    }
}
