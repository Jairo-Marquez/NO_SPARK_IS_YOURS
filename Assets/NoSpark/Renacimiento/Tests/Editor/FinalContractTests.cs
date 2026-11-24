using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests
{
    // Explicit prepared synthetic fixtures; these tests are not OS campaigns or human evidence.
    public sealed class FinalContractTests:ReviewTestScope
    {
        internal static SaveData Prepared(string room,bool defeated=false,bool released=false,bool restored=false){
            var d=EcosContractTests.Prepared(WorldGraph.EchoAntechamber);ExpansionContractTests.Service(d,WorldGraph.EchoService);d.Content=WorldGraph.FinalContent;
            d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,WorldGraph.FinalThreshold);
            if(room!=WorldGraph.FinalThreshold){d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,WorldGraph.FinalRegulators);}
            if(room==WorldGraph.FinalLoom||room==WorldGraph.FinalQuiet||restored){ExpansionContractTests.Service(d,WorldGraph.FinalLocal);d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,WorldGraph.FinalLoom);}
            if(room==WorldGraph.FinalQuiet||restored){ExpansionContractTests.Service(d,WorldGraph.FinalCertificate);d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,WorldGraph.FinalQuiet);}
            if(defeated||released||restored)d.ClearedSpaces=WorldGraph.Add(d.ClearedSpaces,WorldGraph.FinalQuiet);
            if(released||restored)ExpansionContractTests.Service(d,WorldGraph.FinalReleased);
            if(restored)ExpansionContractTests.Service(d,WorldGraph.FinalService);
            d.Temporary.Space=d.Checkpoint=room;d.Temporary.EncounterCleared=WorldGraph.Has(d.ClearedSpaces,room);Assert.IsTrue(d.Valid(),"prepared "+room);return d;
        }
        static string Folder()=>Path.Combine(FixtureRepository.AllowedRoot,"final-contract-"+Guid.NewGuid().ToString("N"));
        static void Wait(GameSession s,int n=150){for(int i=0;i<n;i++)s.Step(.02f,default);}
        static void Start(GameSession s){s.Combat.Player.Position=s.Combat.BellowsPosition+new V(-.4f,0);Assert.IsTrue(s.Combat.Request(CommandKind.Transfer,"Fuelle"));Wait(s,15);Assert.IsTrue(s.Combat.Request(CommandKind.Order));}
        [Test] public void GraphPreservesAll80HistoricalEdgesAndAddsFourDistinctRooms(){
            Assert.IsTrue(WorldGraph.ValidateFinal());Assert.AreEqual(32,WorldGraph.FinalSpaces.Length);Assert.AreEqual(92,WorldGraph.FinalConnections.Length);
            for(int i=0;i<80;i++)Assert.AreSame(WorldGraph.EcosConnections[i],WorldGraph.FinalConnections[i]);
            Assert.AreEqual(4,WorldGraph.FinalSpaces.Count(n=>WorldGraph.FinalSpace(n.Id)));Assert.AreEqual(1,WorldGraph.FinalSpaces.Count(n=>WorldGraph.FinalSpace(n.Id)&&n.Encounter));
            foreach(var n in WorldGraph.FinalSpaces.Where(n=>WorldGraph.FinalSpace(n.Id))){var r=WorldGraph.FinalLayout(n.Id);Assert.GreaterOrEqual(r.Solids.Length,2);foreach(var b in r.Solids){Assert.IsFalse(CartWork.Overlaps(b,r.Entry,.4f));Assert.IsFalse(CartWork.Overlaps(b,r.Bellows,.4f));}}
        }
        [Test] public void PrematureEntryAndForgedFinalAreRejected(){
            var d=Prepared(WorldGraph.FinalThreshold);d.Temporary.Space=d.Checkpoint=WorldGraph.EchoAntechamber;d.DiscoveredSpaces=Array.FindAll(d.DiscoveredSpaces,x=>!WorldGraph.FinalSpace(x));d.Restorations=Array.FindAll(d.Restorations,x=>x!=WorldGraph.EchoService);d.UnlockedRoutes=Array.FindAll(d.UnlockedRoutes,x=>x!=WorldGraph.EchoService);Assert.IsTrue(d.Valid());
            using(var r=new FixtureRepository(Folder())){r.Commit(d,0);using(var s=new GameSession(new TestPhysics(),r,finalCampaign:true)){Assert.IsFalse(s.Travel(WorldGraph.FinalThreshold));Assert.IsFalse(s.State.ArchiveRestored);}}
            d=Prepared(WorldGraph.FinalThreshold);ExpansionContractTests.Service(d,WorldGraph.FinalService);Assert.IsFalse(d.Valid());
            d=Prepared(WorldGraph.FinalQuiet);ExpansionContractTests.Service(d,WorldGraph.FinalReleased);Assert.IsFalse(d.Valid());
            d=Prepared(WorldGraph.FinalLoom);d.UnlockedRoutes=Array.FindAll(d.UnlockedRoutes,x=>x!=WorldGraph.FinalLocal);Assert.IsFalse(d.Valid());
        }
        [Test] public void ContentIdentityAndUnknownIdentifiersNeverMigrate(){
            Assert.IsTrue(new SaveData{Content=WorldGraph.FinalContent}.Valid());
            FinalReview.ValidateCampaign(Path.Combine(ReviewRoot.AuthorizedParent,"latido-qa-contract"));Assert.Throws<ArgumentException>(()=>FinalReview.ValidateCampaign(Path.Combine(ReviewRoot.AuthorizedParent,"ecos-review-c02-protected")));
            using(var r=new FixtureRepository(Folder())){r.Commit(new SaveData{Content=WorldGraph.EcosContent},0);Assert.Throws<InvalidOperationException>(()=>new GameSession(new TestPhysics(),r,finalCampaign:true));}
            using(var r=new FixtureRepository(Folder())){r.Commit(new SaveData{Content=WorldGraph.FinalContent},0);Assert.Throws<InvalidOperationException>(()=>new GameSession(new TestPhysics(),r,ecos:true));}
            var d=Prepared(WorldGraph.FinalThreshold);d.Restorations=WorldGraph.Add(d.Restorations,"world.final.fact.unknown");Assert.IsFalse(d.Valid());
        }
        [Test] public void MapHidesUnknownFinalShortcutsAndProjectsOnlyRealFrontier(){
            using(var r=new FixtureRepository(Folder())){r.Commit(new SaveData{Content=WorldGraph.FinalContent},0);using(var s=new GameSession(new TestPhysics(),r,finalCampaign:true)){
                string before=FixtureRepository.Encode(s.State);Assert.IsFalse(ExplorationMapView.Known(s,WorldGraph.FinalRegulators));Assert.IsFalse(ExplorationMapView.Known(s,WorldGraph.FinalQuiet));Assert.AreEqual(before,FixtureRepository.Encode(s.State));
            }}
            using(var r=new FixtureRepository(Folder())){r.Commit(Prepared(WorldGraph.FinalThreshold),0);using(var s=new GameSession(new TestPhysics(),r,finalCampaign:true)){
                Assert.IsTrue(ExplorationMapView.Known(s,WorldGraph.FinalRegulators));Assert.IsFalse(ExplorationMapView.Visited(s,WorldGraph.FinalRegulators));Assert.IsFalse(ExplorationMapView.Known(s,WorldGraph.FinalLoom));Assert.IsFalse(ExplorationMapView.Known(s,WorldGraph.FinalQuiet));
            }}
        }
        [Test] public void LocalCertificationFailureAndRepetitionAreTransactional(){
            using(var r=new FixtureRepository(Folder())){r.Commit(Prepared(WorldGraph.FinalRegulators),0);using(var s=new GameSession(new TestPhysics(),r,finalCampaign:true)){
                s.Combat.Player.Position=GameSession.FinalConsole;r.Fault=StorageFault.BeforeReplace;Assert.IsFalse(s.Interact());Assert.IsFalse(s.Travel(WorldGraph.FinalLoom));long revision=s.State.Revision;
                r.Fault=StorageFault.None;Assert.IsTrue(s.Interact());Assert.Greater(s.State.Revision,revision);revision=s.State.Revision;Assert.IsTrue(s.Interact());Assert.AreEqual(revision,s.State.Revision);Assert.IsTrue(s.Travel(WorldGraph.FinalLoom));
                s.Combat.Player.Position=GameSession.FinalConsole;Assert.IsTrue(s.Interact());Assert.IsTrue(s.Travel(WorldGraph.FinalQuiet));Assert.IsTrue(r.Load().Valid());
            }}
        }
        [Test] public void UnreleasedRegulatorAndCancelledCycleNeverGrantFinal(){
            using(var r=new FixtureRepository(Folder())){r.Commit(Prepared(WorldGraph.FinalQuiet,true),0);using(var s=new GameSession(new TestPhysics(),r,finalCampaign:true)){
                Start(s);Wait(s);Assert.IsFalse(s.State.FinalRestored);Assert.IsTrue(s.Combat.Request(CommandKind.Recover));Wait(s);
                s.Combat.Player.Position=GameSession.FinalRegulatorPosition;Assert.IsTrue(s.Interact());Start(s);Wait(s,30);Assert.IsTrue(s.Combat.Request(CommandKind.Recover));Wait(s);Assert.IsFalse(s.State.FinalRestored);Assert.IsTrue(r.Load().Valid());
            }}
        }
        [Test] public void FailedFinalWriteThenRealCycleAndReopenPreserveSingleCompletion(){
            string folder=Folder();
            using(var r=new FixtureRepository(folder)){r.Commit(Prepared(WorldGraph.FinalQuiet,true,true),0);using(var s=new GameSession(new TestPhysics(),r,finalCampaign:true)){
                Start(s);r.Fault=StorageFault.BeforeReplace;Wait(s);Assert.IsFalse(s.State.FinalRestored);Assert.IsFalse(r.Load().FinalRestored);Assert.IsNotEmpty(s.Error);
                Assert.IsTrue(s.Combat.Request(CommandKind.Recover));Wait(s);r.Fault=StorageFault.None;Start(s);Wait(s);Assert.IsTrue(s.State.FinalRestored);Assert.AreEqual(HeartLocation.Frame,s.Combat.Heart.Location);long revision=s.State.Revision;
                s.Combat.Player.Position=GameSession.FinalRegulatorPosition;Assert.IsTrue(s.Interact());Assert.AreEqual(revision,s.State.Revision);Assert.IsTrue(s.Travel(StableIds.Bank));Assert.IsTrue(s.RouteCompleted);
                s.Combat.Player.Position=GameSession.TesaPosition;Assert.IsTrue(s.Interact());Assert.IsTrue(s.FinalSitting);Assert.IsTrue(s.State.TesaSupportRestored);revision=s.State.Revision;s.Step(.02f,new FrameInput{Move=V.right});Assert.IsFalse(s.FinalSitting);Assert.AreEqual(revision,s.State.Revision);
            }}
            using(var r=new FixtureRepository(folder))using(var s=new GameSession(new TestPhysics(),r,finalCampaign:true)){Assert.IsTrue(s.RouteCompleted);Assert.AreEqual(HeartLocation.Frame,s.Combat.Heart.Location);Assert.IsTrue(s.State.ArchiveRestored);Assert.IsTrue(s.State.Irrigated);}
        }
        [Test] public void NaturalDefeatRetryKeepsPriorServicesAndResetsQuietud(){
            using(var r=new FixtureRepository(Folder())){r.Commit(Prepared(WorldGraph.FinalQuiet),0);using(var s=new GameSession(new TestPhysics(),r,finalCampaign:true)){
                s.Combat.Player.Position=new V(0,0);int limit=4000;while(!s.Defeated&&limit-->0)s.Step(.02f,default);Assert.Greater(limit,0,"natural damage");Assert.IsFalse(s.State.FinalRestored);Assert.IsTrue(s.Retry());Assert.AreEqual(100,s.Combat.Integrity.Value);Assert.AreEqual(3,s.Combat.Enemies.Single().Health);Assert.IsTrue(s.State.ArchiveRestored);Assert.IsTrue(s.State.AirRestored);Assert.IsTrue(s.State.HeatRestored);Assert.IsTrue(s.State.WaterRestored);Assert.IsTrue(s.State.Irrigated);Assert.AreEqual(HeartLocation.Frame,s.Combat.Heart.Location);
            }}
        }
        [TestCase(NeedleKind.Close)] [TestCase(NeedleKind.Thrown)]
        public void QuietudRequiresThreeRealNeedleOpeningsWithBothTools(NeedleKind needle){
            using(var r=new FixtureRepository(Folder())){var d=Prepared(WorldGraph.FinalQuiet);d.Equipment.Needle=(int)needle;r.Commit(d,0);using(var s=new GameSession(new TestPhysics(),r,finalCampaign:true)){
                var e=s.Combat.Enemies.Single();long before=s.State.Revision;int limit=3000;
                while(!s.Combat.Completed&&limit-->0){
                    s.Combat.Player.Position=e.AttackState==3?e.Position+new V(0,needle==NeedleKind.Close?1.7f:2.3f):e.Position+new V(-4,0);
                    s.Step(.02f,new FrameInput{Aim=(e.Position-s.Combat.Player.Position).normalized,Fire=e.AttackState==3});
                }
                Assert.Greater(limit,0);Assert.AreEqual(3,e.PatternStep);Assert.IsTrue(WorldGraph.Has(s.State.ClearedSpaces,WorldGraph.FinalQuiet));Assert.Greater(s.State.Revision,before);Assert.IsFalse(s.State.FinalRestored);Assert.IsFalse(WorldGraph.Has(s.State.Restorations,WorldGraph.FinalReleased));Assert.AreEqual(HeartLocation.Frame,s.Combat.Heart.Location);
            }}
        }
    }
}
