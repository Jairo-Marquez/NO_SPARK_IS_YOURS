using System;
using System.IO;
using NUnit.Framework;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests
{
    // Directed prepared synthetic cases. Position/integrity setup here is not an integrated campaign.
    public sealed class EcosMechanismTests:ReviewTestScope
    {
        static string Folder()=>Path.Combine(FixtureRepository.AllowedRoot,"ecos-mechanism-"+Guid.NewGuid().ToString("N"));
        static void Wait(GameSession s,int n){for(int i=0;i<n;i++)s.Step(.02f,default);}
        static void Work(GameSession s){
            s.Combat.Player.Position=GameSession.EcosConsoleA;Assert.IsTrue(s.Interact());Assert.IsTrue(s.EcosArmed);
            s.Combat.Player.Position=s.Combat.BellowsPosition+new V(-.5f,0);Assert.IsTrue(s.Combat.Request(CommandKind.Transfer,"Fuelle"));s.Step(.26f,default);Assert.IsTrue(s.Combat.Request(CommandKind.Order));s.Combat.Player.Position=GameSession.EcosConsoleB;
        }
        [Test] public void WarningCancellationAndWriteFailureCannotConfirmPermit(){
            using(var r=new FixtureRepository(Folder())){r.Commit(EcosContractTests.Prepared(WorldGraph.EchoAuthorization,true),0);using(var s=new GameSession(new TestPhysics(),r,ecos:true)){
                Work(s);Wait(s,15);Assert.AreEqual(0,s.EcosVerification);Assert.IsFalse(s.EcosConfirmed(WorldGraph.EchoPermit));
                Wait(s,12);Assert.Greater(s.EcosVerification,0);Assert.Less(s.EcosVerification,.4f);Assert.IsTrue(s.Combat.Request(CommandKind.Recover));Assert.IsFalse(s.EcosArmed);Assert.IsFalse(s.EcosConfirmed(WorldGraph.EchoPermit));Wait(s,150);
                Work(s);r.Fault=StorageFault.BeforeReplace;int limit=100;while(s.Error==""&&limit-->0)s.Step(.02f,default);Assert.Greater(limit,0);Assert.IsFalse(s.EcosConfirmed(WorldGraph.EchoPermit));Assert.IsFalse(WorldGraph.Has(r.Load().Restorations,WorldGraph.EchoPermit));
                Assert.IsTrue(s.Combat.Request(CommandKind.Recover));Wait(s,150);r.Fault=StorageFault.None;Work(s);Wait(s,70);Assert.IsTrue(s.EcosConfirmed(WorldGraph.EchoPermit));Assert.IsFalse(s.EcosArmed);Assert.IsTrue(r.Load().Valid());
            }}
        }
        [Test] public void SyntheticRetryResetsLocalWorkAndKeepsConfirmedRecords(){
            using(var r=new FixtureRepository(Folder())){r.Commit(EcosContractTests.Prepared(WorldGraph.EchoDepot),0);using(var s=new GameSession(new TestPhysics(),r,ecos:true)){
                s.Combat.Player.Position=GameSession.EcosConsoleA;Assert.IsTrue(s.Interact());Assert.IsTrue(s.EcosArmed);s.Combat.Integrity.Restore(0);Assert.IsTrue(s.Retry());Assert.IsFalse(s.EcosArmed);Assert.AreEqual(HeartLocation.Frame,s.Combat.Heart.Location);Assert.AreEqual(100,s.Combat.Integrity.Value);Assert.IsTrue(s.EcosConfirmed(WorldGraph.EchoSira));Assert.IsFalse(s.EcosConfirmed(WorldGraph.EchoSent));Assert.IsTrue(r.Load().Valid());
            }}
        }
        [Test] public void MapFrontierAndReturnReadOnlyAcrossEcosGraph(){
            using(var r=new FixtureRepository(Folder())){r.Commit(new SaveData{Content=WorldGraph.EcosContent},0);using(var s=new GameSession(new TestPhysics(),r,ecos:true)){Assert.IsFalse(ExplorationMapView.Known(s,WorldGraph.EchoWorkshop));Assert.IsFalse(ExplorationMapView.Known(s,WorldGraph.EchoEntrance));}}
            var d=EcosContractTests.Prepared(WorldGraph.EchoAntechamber);foreach(var n in WorldGraph.EcosSpaces)d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,n.Id);ExpansionContractTests.Service(d,WorldGraph.EchoService);Assert.IsTrue(d.Valid());
            using(var r=new FixtureRepository(Folder())){r.Commit(d,0);using(var s=new GameSession(new TestPhysics(),r,ecos:true)){
                string before=FixtureRepository.Encode(s.State);var path=ExplorationMapView.ReturnPath(s);Assert.Greater(path.Count,1);Assert.AreEqual(StableIds.Bank,path[path.Count-1]);Assert.IsNotEmpty(ExplorationMapView.ReturnHint(s));Assert.AreEqual(before,FixtureRepository.Encode(s.State));foreach(var edge in s.Connections)if(edge.Id.StartsWith("ecos.",StringComparison.Ordinal))foreach(var other in s.Connections)if(edge.From==other.From&&edge.Id!=other.Id)Assert.GreaterOrEqual(V.Distance(edge.Door,other.Door),2.2f);
            }}
        }
    }
}
