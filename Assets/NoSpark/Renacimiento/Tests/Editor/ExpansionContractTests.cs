using System;
using System.IO;
using NUnit.Framework;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class ExpansionContractTests:ReviewTestScope
    {
        internal static SaveData Heated(string space){
            var d=new SaveData{Content=WorldGraph.ExpansionContent};d.Restorations=new[]{StableIds.Lighting,WorldGraph.Air,WorldGraph.Draft,WorldGraph.Circuit,WorldGraph.Heat,WorldGraph.TesaRepair};d.UnlockedRoutes=new[]{WorldGraph.East,WorldGraph.Shortcuts,WorldGraph.OvenRoute,WorldGraph.MainRoute,WorldGraph.InternalShortcut,WorldGraph.FoundryShortcut};d.ClearedSpaces=new[]{WorldGraph.FoundryOvens,WorldGraph.FoundryRegulation,WorldGraph.FoundryMain};d.Temporary.Space=d.Checkpoint=space;d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,space);return d;
        }
        internal static void Service(SaveData d,string id){d.Restorations=WorldGraph.Add(d.Restorations,id);d.UnlockedRoutes=WorldGraph.Add(d.UnlockedRoutes,id);}
        static string Folder()=>Path.Combine(FixtureRepository.AllowedRoot,"expansion-contract-"+Guid.NewGuid().ToString("N"));
        [Test] public void GraphAndHistoricalCompositionsHaveSeparateBudgets(){Assert.IsTrue(WorldGraph.ValidateExpansion());Assert.AreEqual(21,WorldGraph.ExpandedSpaces.Length);Assert.AreEqual(11,WorldGraph.SpacesFor(true).Length);Assert.AreEqual(5,WorldGraph.Spaces.Length);Assert.AreEqual(28,WorldGraph.ConnectionsFor(true).Length);Assert.AreEqual(62,WorldGraph.ExpandedConnections.Length);Assert.IsTrue(new SaveData{Content=WorldGraph.ExpansionContent}.Valid());}
        [Test] public void InvalidWaterIrrigationAndUnknownIdsRejected(){
            var d=Heated(WorldGraph.Head);Service(d,WorldGraph.Irrigation);Assert.IsFalse(d.Valid());d=Heated(WorldGraph.Head);Service(d,WorldGraph.Water);Assert.IsFalse(d.Valid());d=Heated(WorldGraph.Head);d.Restorations=WorldGraph.Add(d.Restorations,"unknown.future");Assert.IsFalse(d.Valid());d=Heated(WorldGraph.Head);d.Restorations=null;Assert.IsFalse(d.Valid());
        }
        [Test] public void AuthoredSpawnsDoNotOverlapSolids(){
            foreach(var space in WorldGraph.ExpandedSpaces){if(!WorldGraph.ExpansionSpace(space.Id))continue;
                var w=new CombatWorld(new TestPhysics(),null,!space.Encounter,NeedleKind.Close,PulseForm.Original,new V(-11,0),despertar:true,space:space.Id,foundry:true);
                foreach(var e in w.Enemies)foreach(var box in w.Room.Solids)Assert.IsFalse(CartWork.Overlaps(box,e.Position,e.Radius+.02f),space.Id+" spawn "+e.Id);
                w.Close();
            }
        }
        [Test] public void EditionsDoNotOpenEachOthersSnapshots(){using(var r=new FixtureRepository(Folder())){r.Commit(new SaveData{Content=WorldGraph.ExpansionContent},0);Assert.Throws<InvalidOperationException>(()=>new GameSession(new TestPhysics(),r,foundryCampaign:true));}using(var r=new FixtureRepository(Folder())){r.Commit(new SaveData{Content=WorldGraph.FoundryContent},0);Assert.Throws<InvalidOperationException>(()=>new GameSession(new TestPhysics(),r,expansion:true));}}
        [Test] public void GateCancellationFaultAndIdempotentConfirmation(){
            var d=Heated(WorldGraph.Gates);Service(d,WorldGraph.Conduit);d.ClearedSpaces=WorldGraph.Add(d.ClearedSpaces,WorldGraph.Gates);
            using(var r=new FixtureRepository(Folder())){r.Commit(d,0);using(var s=new GameSession(new TestPhysics(),r,expansion:true)){
                s.Combat.Player.Position=GameSession.ExpansionControl;Assert.IsTrue(s.Interact());s.Combat.Player.Position=GameSession.ExpansionLatch;Assert.IsTrue(s.Interact());s.Combat.Player.Position=new V(-4,0);s.Step(1,default);Assert.IsTrue(s.ExpansionBarrierClosed);
                s.Combat.Player.Position=GameSession.ExpansionLatch;r.Fault=StorageFault.BeforeReplace;Assert.IsTrue(s.Interact());s.Step(1,default);Assert.IsTrue(s.ExpansionBarrierClosed);Assert.IsNotEmpty(s.Error);
                r.Fault=StorageFault.None;Assert.IsTrue(s.Interact());s.Step(1,default);Assert.IsFalse(s.ExpansionBarrierClosed);long rev=s.State.Revision;s.Step(3,default);Assert.AreEqual(rev,s.State.Revision);Assert.IsTrue(r.Load().Valid());
            }}
        }
        [Test] public void BridgeNeedsChannelCartAndCompletedWork(){
            var d=Heated(WorldGraph.Bridge);Service(d,WorldGraph.Conduit);Service(d,WorldGraph.Gate);d.ClearedSpaces=WorldGraph.Add(WorldGraph.Add(d.ClearedSpaces,WorldGraph.Gates),WorldGraph.Bridge);
            using(var r=new FixtureRepository(Folder())){r.Commit(d,0);using(var s=new GameSession(new TestPhysics(),r,expansion:true)){
                s.Combat.Player.Position=GameSession.ExpansionLatch;Assert.IsFalse(s.Interact());s.Combat.Player.Position=GameSession.ExpansionControl;s.Interact();s.Combat.Player.Position=GameSession.ExpansionLatch;Assert.IsFalse(s.Interact());
                Assert.IsTrue(s.Combat.Cart.Begin());s.Combat.Cart.Step(2.6f,(a,b)=>true);Assert.IsTrue(s.Interact());s.Step(1,default);Assert.IsFalse(s.ExpansionBarrierClosed);
            }}
        }
        [Test] public void SecretsAreUniqueOptionalAndCannotGrantIrrigation(){
            var d=Heated(WorldGraph.Beds);d.ClearedSpaces=WorldGraph.Add(d.ClearedSpaces,WorldGraph.Beds);
            using(var r=new FixtureRepository(Folder())){r.Commit(d,0);using(var s=new GameSession(new TestPhysics(),r,expansion:true)){
                s.Combat.Player.Position=new V(-7,-4.5f);Assert.IsTrue(s.Interact());long rev=s.State.Revision;Assert.IsTrue(s.Interact());Assert.AreEqual(rev,s.State.Revision);Assert.IsFalse(s.State.Irrigated||s.State.WaterRestored);Assert.IsTrue(WorldGraph.Has(s.State.Restorations,WorldGraph.SecretPath));
            }}
        }
        static SaveData WaterReady(string space){var d=Heated(space);foreach(var id in new[]{WorldGraph.Conduit,WorldGraph.Gate,WorldGraph.Crossing})Service(d,id);foreach(var room in new[]{WorldGraph.Gates,WorldGraph.Bridge,WorldGraph.Pump,WorldGraph.Head})d.ClearedSpaces=WorldGraph.Add(d.ClearedSpaces,room);return d;}
        static void Work(GameSession s){s.Combat.Player.Position=s.Combat.BellowsPosition+new V(-.5f,0);Assert.IsTrue(s.Combat.Request(CommandKind.Transfer,"Fuelle"));s.Step(.26f,default);Assert.IsTrue(s.Combat.Request(CommandKind.Order));}
        static void Finish(GameSession s){for(int i=0;i<120;i++)s.Step(.02f,default);}
        [Test] public void WaterAndLocalIrrigationCommitSeparatelyAndReopen(){
            string path=Folder();using(var r=new FixtureRepository(path)){var d=WaterReady(WorldGraph.Distributor);r.Commit(d,0);using(var s=new GameSession(new TestPhysics(),r,expansion:true)){
                Work(s);r.Fault=StorageFault.BeforeReplace;Finish(s);Assert.IsFalse(s.State.WaterRestored||r.Load().WaterRestored);r.Fault=StorageFault.None;s.Combat.Request(CommandKind.Recover);s.Step(.3f,default);Work(s);Finish(s);Assert.IsTrue(s.State.WaterRestored);Assert.IsFalse(s.State.Irrigated);
                Assert.IsTrue(s.Travel(WorldGraph.Head));Assert.IsFalse(s.State.Irrigated);Work(s);r.Fault=StorageFault.BeforeReplace;Finish(s);Assert.IsFalse(s.State.Irrigated);r.Fault=StorageFault.None;s.Combat.Request(CommandKind.Recover);s.Step(.3f,default);Work(s);Finish(s);Assert.IsTrue(s.State.Irrigated);
            }}using(var r=new FixtureRepository(path))using(var s=new GameSession(new TestPhysics(),r,expansion:true)){Assert.IsTrue(s.State.WaterRestored&&s.State.Irrigated);Assert.AreEqual(2,s.State.Schema);}
        }
        [Test] public void LastProjectileDefeatCannotConfirmWater(){
            using(var r=new FixtureRepository(Folder())){r.Commit(WaterReady(WorldGraph.Distributor),0);using(var s=new GameSession(new TestPhysics(),r,expansion:true)){
                Work(s);s.Combat.Bellows.Step(1.745f);s.Combat.Integrity.Restore(10);s.Combat.Spawn(s.Combat.Player.Position,V.right,1,1,10,Team.Enemy,false);s.Step(.02f,default);Assert.IsTrue(s.Defeated);Assert.IsFalse(s.State.WaterRestored||r.Load().WaterRestored);
            }}
        }
    }
}
