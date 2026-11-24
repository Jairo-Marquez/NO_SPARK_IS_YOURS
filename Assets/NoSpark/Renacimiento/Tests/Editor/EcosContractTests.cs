using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class EcosContractTests:ReviewTestScope
    {
        internal static SaveData Prepared(string room,bool clear=false){
            var d=PatioPresentationTests.Snapshot(2);ExpansionContractTests.Service(d,WorldGraph.Irrigation);d.Content=WorldGraph.EcosContent;
            d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,WorldGraph.EchoEntrance);
            string[] rooms={WorldGraph.EchoTurns,WorldGraph.EchoMemories,WorldGraph.EchoAuthorization,WorldGraph.EchoWorkshop,WorldGraph.EchoDepot,WorldGraph.EchoAntechamber};
            string[] facts={WorldGraph.EchoTurn,WorldGraph.EchoRecord,WorldGraph.EchoPermit,WorldGraph.EchoSira,WorldGraph.EchoSent,WorldGraph.EchoService};
            int at=Array.IndexOf(rooms,room);
            for(int i=0;i<at;i++){d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,rooms[i]);if(WorldGraph.Find(rooms[i]).Encounter)d.ClearedSpaces=WorldGraph.Add(d.ClearedSpaces,rooms[i]);ExpansionContractTests.Service(d,facts[i]);}
            d.Temporary.Space=d.Checkpoint=room;d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,room);
            if(clear&&WorldGraph.Find(room).Encounter)d.ClearedSpaces=WorldGraph.Add(d.ClearedSpaces,room);
            Assert.IsTrue(d.Valid(),"Prepared synthetic ECOS fixture "+room);return d;
        }
        static string Folder()=>Path.Combine(FixtureRepository.AllowedRoot,"ecos-contract-"+Guid.NewGuid().ToString("N"));
        [Test] public void GraphPreservesHistoricalIdentitiesAndBudgets(){
            Assert.IsTrue(WorldGraph.ValidateEcos());Assert.AreEqual(28,WorldGraph.EcosSpaces.Length);Assert.AreEqual(80,WorldGraph.EcosConnections.Length);
            for(int i=0;i<62;i++)Assert.AreSame(WorldGraph.ExpandedConnections[i],WorldGraph.EcosConnections[i]);
            Assert.AreEqual(7,WorldGraph.EcosSpaces.Count(s=>WorldGraph.EcosSpace(s.Id)));Assert.AreEqual(4,WorldGraph.EcosSpaces.Count(s=>WorldGraph.EcosSpace(s.Id)&&s.Encounter));
            foreach(var n in WorldGraph.EcosSpaces.Where(s=>WorldGraph.EcosSpace(s.Id))){var w=new CombatWorld(new TestPhysics(),null,!n.Encounter,NeedleKind.Close,PulseForm.Original,new V(-11,0),despertar:true,space:n.Id,foundry:true);foreach(var e in w.Enemies)foreach(var b in w.Room.Solids)Assert.IsFalse(CartWork.Overlaps(b,e.Position,e.Radius+.02f),n.Id+" "+e.Id);w.Close();}
        }
        [Test] public void StrictContentAndDependenciesRejectPrematureProgress(){
            Assert.IsTrue(new SaveData{Content=WorldGraph.EcosContent}.Valid());
            var d=new SaveData{Content=WorldGraph.EcosContent};d.Temporary.Space=d.Checkpoint=WorldGraph.EchoEntrance;Assert.IsFalse(d.Valid());
            d=Prepared(WorldGraph.EchoTurns);ExpansionContractTests.Service(d,WorldGraph.EchoService);Assert.IsFalse(d.Valid());
            d=Prepared(WorldGraph.EchoTurns);d.Content=WorldGraph.ExpansionContent;Assert.IsFalse(d.Valid());
            d=Prepared(WorldGraph.EchoTurns);d.Restorations=WorldGraph.Add(d.Restorations,"world.ecos.fact.unknown");Assert.IsFalse(d.Valid());
            d=Prepared(WorldGraph.EchoTurns);d.Equipment=null;Assert.IsFalse(d.Valid());
        }
        [Test] public void EntryRequiresIrrigationAndDoesNotGrantIt(){
            var d=Prepared(WorldGraph.EchoEntrance);d.Temporary.Space=d.Checkpoint=WorldGraph.Distributor;d.DiscoveredSpaces=Array.FindAll(d.DiscoveredSpaces,x=>!WorldGraph.EcosSpace(x));d.Restorations=Array.FindAll(d.Restorations,x=>x!=WorldGraph.Irrigation);d.UnlockedRoutes=Array.FindAll(d.UnlockedRoutes,x=>x!=WorldGraph.Irrigation);
            using(var r=new FixtureRepository(Folder())){r.Commit(d,0);using(var s=new GameSession(new TestPhysics(),r,ecos:true)){Assert.IsFalse(s.Travel(WorldGraph.EchoEntrance));Assert.IsFalse(s.State.Irrigated);}}
            d=Prepared(WorldGraph.EchoEntrance);d.Temporary.Space=d.Checkpoint=WorldGraph.Distributor;
            using(var r=new FixtureRepository(Folder())){r.Commit(d,0);using(var s=new GameSession(new TestPhysics(),r,ecos:true))Assert.IsTrue(s.Travel(WorldGraph.EchoEntrance));}
        }
        [Test] public void OwnEditionAndRepositoryRejectForeignCampaign(){
            EcosReview.ValidateCampaign(Path.Combine(ReviewRoot.AuthorizedParent,"ecos-qa-test"));
            Assert.Throws<ArgumentException>(()=>EcosReview.ValidateCampaign(Path.Combine(ReviewRoot.AuthorizedParent,"trama-expansion-review-t065-test")));
            using(var r=new FixtureRepository(Folder())){r.Commit(new SaveData{Content=WorldGraph.EcosContent},0);Assert.Throws<InvalidOperationException>(()=>new GameSession(new TestPhysics(),r,expansion:true));}
            using(var r=new FixtureRepository(Folder())){r.Commit(new SaveData{Content=WorldGraph.ExpansionContent},0);Assert.Throws<InvalidOperationException>(()=>new GameSession(new TestPhysics(),r,ecos:true));}
        }
        [Test] public void WriteFailureAndRepeatedSiraDoNotDuplicateProgress(){
            using(var r=new FixtureRepository(Folder())){r.Commit(Prepared(WorldGraph.EchoWorkshop),0);using(var s=new GameSession(new TestPhysics(),r,ecos:true)){
                s.Combat.Player.Position=GameSession.SiraPosition;long before=s.State.Revision;r.Fault=StorageFault.BeforeReplace;Assert.IsFalse(s.Interact());Assert.AreEqual(before,s.State.Revision);Assert.IsFalse(s.EcosConfirmed(WorldGraph.EchoSira));
                r.Fault=StorageFault.None;Assert.IsTrue(s.Interact());long after=s.State.Revision;Assert.IsTrue(s.Interact());Assert.AreEqual(after,s.State.Revision);Assert.IsTrue(r.Load().Valid());Assert.IsTrue(s.Travel(StableIds.Bank));
            }}
        }
    }
}
