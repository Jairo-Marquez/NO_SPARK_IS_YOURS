using System;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class RenacerR08CTests
    {
        sealed class Store:ISnapshotRepository
        {
            SaveData snapshot;
            public Store(SaveData current){snapshot=current.Copy();}
            public SaveData Load()=>snapshot.Copy();
            public bool Recovered=>false;
            public bool Fail{get;set;}
            public SaveData Commit(SaveData value,long expected)
            {
                if(Fail) throw new IOException("fallo simulado");
                Assert.That(expected,Is.EqualTo(snapshot.Revision));
                Assert.That(value.Valid(),Is.True);
                snapshot=value.Copy();snapshot.Revision++;
                return Load();
            }
            public void Dispose(){}
        }
        static GameSession Open(Store store,bool expanded=true)=>new GameSession(new TestPhysics(),store,
            expedition:true,tramaFoundry:true,downstream:true,archiveRun:true,rescueEdition:true,expandedRescueEdition:expanded);

        [Test]
        public void PhysicalApproachWarnsBeforeMovementAndCannotCatchDuringEntrance()
        {
            var escape=new RenacerEscape(new TestPhysics(),7.3f,true);
            while(!escape.Approaching) escape.Step(.02f,V.right);
            float first=escape.Threat;
            for(int i=0;i<28;i++) escape.Step(.02f,V.zero);
            Assert.That(escape.Threat,Is.EqualTo(first));
            Assert.That(escape.Pursued||escape.Caught,Is.False);
            for(int i=0;i<85;i++) escape.Step(.02f,V.zero);
            Assert.That(escape.Threat,Is.GreaterThan(first));
            Assert.That(escape.Pursued||escape.Caught,Is.False);
            for(int i=0;i<600&&!escape.Caught;i++) escape.Step(.02f,V.zero);
            Assert.That(escape.Caught,Is.True);
            escape.Reset();
            Assert.That(escape.Approaching||escape.Caught,Is.False);
            for(int i=0;i<2000&&!escape.Caught&&!escape.Reached;i++) escape.Step(.02f,V.right);
            Assert.That(escape.Reached,Is.True);
        }

        [Test]
        public void FasterPhysicalEntranceMovesContinuouslyAndLeavesARunningLead()
        {
            var escape = new RenacerEscape(new TestPhysics(), 7.3f, true);
            float peak = 0, smallestLead = float.MaxValue;
            for (int i = 0; i < 1500 && !escape.Reached && !escape.Caught; i++)
            {
                float previous = escape.Threat;
                escape.Step(.02f, V.right);
                float distance = escape.Reached ? 0 : .02f * escape.ThreatSpeed;
                Assert.That(escape.Threat - previous, Is.EqualTo(distance).Within(.00002f));
                if (escape.Pursued) smallestLead = Math.Min(smallestLead, escape.Position.x - escape.Threat);
                else peak = Math.Max(peak, escape.ThreatSpeed);
            }
            Assert.That(peak, Is.GreaterThan(18f));
            Assert.That(smallestLead, Is.GreaterThan(3.5f));
            Assert.That(escape.Reached, Is.True);
            Assert.That(escape.Elapsed, Is.LessThan(20f));
        }

        [Test]
        public void NewGalleryRouteOmitsPassageAndResumesAtWater()
        {
            var seed=GameSession.StartRescue(RescueReviewStart.Gallery);
            Assert.IsTrue(seed.Valid());
            Assert.AreEqual(WorldGraph.ArrivalGallery,seed.Checkpoint);
            var store=new Store(seed);
            using(var s=Open(store))
            {
                Assert.AreEqual(WorldGraph.ArrivalGallery,s.State.Temporary.Space);
                Assert.IsFalse(Array.Exists(s.Spaces,n=>n.Id==WorldGraph.ArrivalPassage));
                Assert.IsFalse(Array.Exists(s.Connections,e=>e.From==WorldGraph.ArrivalPassage||e.To==WorldGraph.ArrivalPassage));
                Assert.IsFalse(s.Travel(WorldGraph.ArrivalPassage));
                Assert.IsTrue(s.Travel(WorldGraph.ArrivalWater));
            }
            using(var resumed=Open(store))
            {
                Assert.AreEqual(WorldGraph.ArrivalWater,resumed.State.Temporary.Space);
                Assert.IsTrue(resumed.Travel(WorldGraph.ArrivalGallery));
                Assert.IsFalse(resumed.Travel(WorldGraph.ArrivalPassage));
                Assert.IsTrue(resumed.Travel(WorldGraph.ArrivalWater));
                Assert.IsTrue(resumed.Travel(WorldGraph.RescueRefuge));
            }
        }

        [Test]
        public void FootprintsUseRealScaleAndStayOnTheSameArrivalRoute()
        {
            Assert.That(WorldGraph.ValidateExpandedRescue(),Is.True);
            using var s=Open(new Store(GameSession.StartRescue()));
            foreach(string room in new[]{WorldGraph.ArrivalGallery,WorldGraph.ArrivalWater,WorldGraph.RescueRefuge})
            {
                var bounds=s.Combat.Footprint.Bounds;
                Assert.That(bounds.xMax-bounds.xMin,Is.GreaterThan(46f));
                Assert.That(s.Calm,Is.True);
                Assert.That(s.Combat.Enemies,Is.Empty);
                Assert.That(s.Travel(room),Is.True);
            }
            Assert.That(s.Travel(StableIds.Bank),Is.False);
        }

        [Test]
        public void TwoSeparatedEncountersAndEscortCommitThroughTheSameRepository()
        {
            var store=new Store(GameSession.StartRescue(RescueReviewStart.Refuge));
            using(var session=Open(store))
            {
                session.Combat.Player.Position=GameSession.RescueParentPosition;
                Assert.That(session.Interact(),Is.True);
                Assert.That(session.Travel(WorldGraph.RescueDungeon),Is.True);
                Assert.That(session.RescueLoanInUse,Is.True);
                Assert.That(session.Combat.Enemies.Count,Is.EqualTo(1));
                Assert.That(session.Travel(WorldGraph.RescueCrossing),Is.False);
                Assert.That(session.Travel(WorldGraph.RescueRefuge),Is.True);
                Assert.That(session.Travel(WorldGraph.RescueDungeon),Is.True);
                WorldTests.Clear(session);
                Assert.That(session.Travel(WorldGraph.RescueCrossing),Is.True);
                Assert.That(session.Combat.Enemies.Count,Is.EqualTo(2));
                Assert.That(session.Combat.Enemies.Count(e=>e.Shooter),Is.EqualTo(1));
                Assert.That(session.Travel(WorldGraph.RescueCell),Is.False);
                WorldTests.Clear(session);
                Assert.That(session.Travel(WorldGraph.RescueCell),Is.True);
                session.Combat.Player.Position=GameSession.RescueCellChild;
                Assert.That(session.Interact(),Is.True);
                Assert.That(session.DaughterAccompanying,Is.True);
            }
            using var s=Open(store);
            Assert.That(s.State.Schema,Is.EqualTo(2));
            Assert.That(s.DaughterAccompanying,Is.True);
            V start=s.DaughterPosition;
            for(int i=0;i<40;i++) s.Step(.02f,new FrameInput{Move=V.right});
            Assert.That(s.DaughterPosition.x,Is.GreaterThan(start.x+1f));
            Assert.That(s.DaughterPosition.x,Is.LessThan(s.Combat.Player.Position.x));
            for(int i=0;i<150;i++) s.Step(.02f,default);
            var settled=s.DaughterPosition;
            for(int i=0;i<20;i++) s.Step(.02f,default);
            Assert.That(s.DaughterPosition,Is.EqualTo(settled));
            foreach(string room in new[]{WorldGraph.RescueCrossing,WorldGraph.RescueDungeon,WorldGraph.RescueRefuge})
            {
                var edge=Array.Find(s.Connections,e=>e.From==s.State.Temporary.Space&&e.To==room);
                s.Combat.Player.Position=edge.Door;
                for(int i=0;i<240;i++) s.Step(.02f,default);
                Assert.That(s.Travel(room),Is.True,room);
            }
            s.Combat.Player.Position=GameSession.RescueParentPosition;
            for(int i=0;i<200;i++) s.Step(.02f,default);
            store.Fail=true;
            Assert.That(s.Interact(),Is.False);
            Assert.That(s.DaughterAccompanying,Is.True);
            store.Fail=false;
            Assert.That(s.Interact(),Is.True);
            Assert.That(s.State.RescueGift,Is.True);
            long revision=s.State.Revision;
            Assert.That(s.Interact(),Is.False);
            Assert.That(s.State.Revision,Is.EqualTo(revision));
            Assert.That(s.Travel(StableIds.Bank),Is.True);
        }

        [Test]
        public void PreviousLoanFoundAndGiftOpenWithoutRewritingTheSnapshot()
        {
            var prior=new Store(GameSession.StartRescue(RescueReviewStart.Dungeon));
            foreach(string phase in new[]{"loan","found","gift"})
            {
                if(phase!="loan")
                {
                    using var previous=Open(prior,false);
                    if(phase=="found")
                    {
                        WorldTests.Clear(previous);
                        previous.Combat.Player.Position=GameSession.RescueChildPosition;
                        Assert.That(previous.Interact(),Is.True);
                    }
                    else
                    {
                        Assert.That(previous.Travel(WorldGraph.RescueRefuge),Is.True);
                        previous.Combat.Player.Position=GameSession.RescueParentPosition;
                        Assert.That(previous.Interact(),Is.True);
                    }
                }
                long revision=prior.Load().Revision;
                using var updated=Open(prior);
                Assert.That(updated.State.Revision,Is.EqualTo(revision));
                Assert.That(updated.State.RescueLoan,Is.True);
                Assert.That(updated.DaughterAccompanying,Is.EqualTo(phase=="found"));
                Assert.That(updated.HasNeedle,Is.EqualTo(phase=="gift"));
            }
        }
    }
}
