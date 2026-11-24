using System;
using System.IO;
using NUnit.Framework;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Tests
{
    // Arranged domain fixtures, not a claim of traversing the integrated chapter.
    public sealed class V07RestorationTests:ReviewTestScope
    {
        static string Folder()=>Path.Combine(FixtureRepository.AllowedRoot,"v07-services-"+Guid.NewGuid().ToString("N"));
        static SaveData At(string room,bool draft=false,bool circuit=false){
            var d=new SaveData{Content=WorldGraph.FoundryContent};
            d.Restorations=new[]{StableIds.Lighting,WorldGraph.Air};d.UnlockedRoutes=new[]{WorldGraph.East,WorldGraph.Shortcuts};
            d.Temporary.Space=d.Checkpoint=room;d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,room);
            d.ClearedSpaces=new[]{WorldGraph.FoundryOvens};
            if(draft){d.Restorations=WorldGraph.Add(d.Restorations,WorldGraph.Draft);d.UnlockedRoutes=WorldGraph.Add(d.UnlockedRoutes,WorldGraph.OvenRoute);}
            if(circuit){d.ClearedSpaces=WorldGraph.Add(d.ClearedSpaces,WorldGraph.FoundryRegulation);d.Restorations=WorldGraph.Add(d.Restorations,WorldGraph.Circuit);d.UnlockedRoutes=WorldGraph.Add(WorldGraph.Add(d.UnlockedRoutes,WorldGraph.MainRoute),WorldGraph.InternalShortcut);}
            return d;
        }
        static void Work(GameSession s){s.Combat.Player.Position=s.Combat.BellowsPosition+new V(-.5f,0);Assert.IsTrue(s.Combat.Request(CommandKind.Transfer,"Fuelle"));s.Step(.26f,default);Assert.IsTrue(s.Combat.Request(CommandKind.Order));}
        static void Finish(GameSession s){for(int i=0;i<180;i++)s.Step(.01f,default);}
        [Test] public void DraftNeedsCompletedCycleAndCancellationDoesNotGrantRoute(){
            using(var r=new FixtureRepository(Folder())){r.Commit(At(WorldGraph.FoundryOvens),0);using(var s=new GameSession(new TestPhysics(),r,foundryCampaign:true)){
                Work(s);s.Step(.4f,default);Assert.IsFalse(WorldGraph.Has(s.State.Restorations,WorldGraph.Draft));s.Combat.Request(CommandKind.Recover);Finish(s);
                Assert.IsFalse(WorldGraph.Has(s.State.UnlockedRoutes,WorldGraph.OvenRoute));s.Step(1,default);Work(s);Finish(s);
                Assert.IsTrue(WorldGraph.Has(s.State.Restorations,WorldGraph.Draft));Assert.IsTrue(s.State.Valid());long rev=s.State.Revision;s.Step(3,default);Assert.AreEqual(rev,s.State.Revision);
            }}
        }
        [Test] public void FailedWriteDoesNotProjectHeatAndAnotherFullCycleCanRetry(){
            using(var r=new FixtureRepository(Folder())){var d=At(WorldGraph.FoundryMain,true,true);d.ClearedSpaces=WorldGraph.Add(d.ClearedSpaces,WorldGraph.FoundryMain);r.Commit(d,0);
            using(var s=new GameSession(new TestPhysics(),r,foundryCampaign:true)){
                s.Step(.01f,default);Work(s);r.Fault=StorageFault.BeforeReplace;Finish(s);Assert.IsFalse(s.State.HeatRestored||r.Load().HeatRestored);Assert.IsNotEmpty(s.Error);
                r.Fault=StorageFault.None;s.Step(.3f,default);Assert.IsTrue(s.Combat.Request(CommandKind.Order));Finish(s);Assert.IsTrue(s.State.HeatRestored);Assert.IsFalse(s.State.TesaSupportRestored);
                s.Step(.3f,default);Assert.IsTrue(s.Travel(StableIds.Bank));Assert.IsTrue(s.State.TesaSupportRestored&&s.RouteCompleted);Assert.IsTrue(s.TesaText.Contains("cuenco"));Assert.IsTrue(s.TesaText.Contains("Aún"));
            }}
        }
        [Test] public void RegulationRequiresCartAtFarStopBeforeEligibleCycle(){
            using(var r=new FixtureRepository(Folder())){var d=At(WorldGraph.FoundryRegulation,true);d.ClearedSpaces=WorldGraph.Add(d.ClearedSpaces,WorldGraph.FoundryRegulation);r.Commit(d,0);
            using(var s=new GameSession(new TestPhysics(),r,foundryCampaign:true)){
                Work(s);Finish(s);Assert.IsFalse(WorldGraph.Has(s.State.Restorations,WorldGraph.Circuit));s.Combat.Request(CommandKind.Recover);s.Step(.3f,default);
                s.Combat.Player.Position=s.Combat.CartPosition+new V(-2,0);Assert.IsTrue(s.Combat.Request(CommandKind.Transfer,"Carro"));s.Step(.3f,default);Assert.IsTrue(s.Combat.Request(CommandKind.Order));s.Step(2.6f,default);
                Assert.Greater(s.Combat.Cart.Position,.8f);s.Combat.Request(CommandKind.Recover);s.Step(.3f,default);Work(s);Finish(s);
                Assert.IsTrue(WorldGraph.Has(s.State.Restorations,WorldGraph.Circuit));Assert.IsTrue(WorldGraph.Has(s.State.UnlockedRoutes,WorldGraph.InternalShortcut));Assert.IsTrue(s.State.Valid());
            }}
        }
        [Test] public void CompleteSnapshotReopensWithoutReplayOrAdditionalRevision(){
            string folder=Folder();long rev;
            using(var r=new FixtureRepository(folder)){var d=At(WorldGraph.FoundryMain,true,true);d.ClearedSpaces=WorldGraph.Add(d.ClearedSpaces,WorldGraph.FoundryMain);d.Restorations=WorldGraph.Add(d.Restorations,WorldGraph.Heat);d.UnlockedRoutes=WorldGraph.Add(d.UnlockedRoutes,WorldGraph.FoundryShortcut);r.Commit(d,0);
                using(var s=new GameSession(new TestPhysics(),r,foundryCampaign:true)){Assert.IsTrue(s.Travel(StableIds.Bank));rev=s.State.Revision;}}
            using(var r=new FixtureRepository(folder))using(var s=new GameSession(new TestPhysics(),r,foundryCampaign:true)){
                Assert.AreEqual(rev,s.State.Revision);Assert.IsTrue(s.RouteCompleted&&s.State.Valid());Assert.IsTrue(s.Objective.Contains("Vivero"));Assert.AreEqual(2,s.State.Schema);
                Assert.IsTrue(s.Travel(WorldGraph.FoundryMain));Assert.IsTrue(s.Combat.Completed);Assert.IsTrue(s.Travel(StableIds.Bank));Assert.IsTrue(s.RouteCompleted);
            }
        }
    }
}
