using System.IO;
using System.Linq;
using NUnit.Framework;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Tests {
 public sealed class TesituraStorageTests:ReviewTestScope {
  [Test] public void ClearedEncounterDoesNotWriteAgainAfterArrivalOrReopen(){
   var state=TesituraContractTests.Prepared(WorldGraph.CosturaKiln);
   state.ClearedSpaces=WorldGraph.Add(state.ClearedSpaces,WorldGraph.CosturaKiln);
   state.Temporary.EncounterCleared=true;
   string folder=TesituraContractTests.Folder();
   using(var repository=new FixtureRepository(folder,WorldGraph.TesituraContent))repository.Commit(state,0);
   using(var repository=new FixtureRepository(folder,WorldGraph.TesituraContent))using(var session=new GameSession(new TestPhysics(),repository,tesitura:true)){
    Assert.IsTrue(session.Combat.Completed);
    var exit=session.Connections.Single(e=>e.From==WorldGraph.CosturaKiln&&e.To==WorldGraph.CosturaWorkshop);
    var back=session.Connections.Single(e=>e.From==WorldGraph.CosturaWorkshop&&e.To==WorldGraph.CosturaKiln);
    string before=File.ReadAllText(repository.PathName);
    CosturaContractTests.Wait(session,20);
    Assert.AreEqual(before,File.ReadAllText(repository.PathName),"the first tick after reopening rewrote a confirmed encounter");
    session.Combat.Player.Position=exit.Door;Assert.IsTrue(session.Travel(exit.To));
    session.Combat.Player.Position=back.Door;Assert.IsTrue(session.Travel(back.To));
    Assert.IsTrue(session.State.Temporary.EncounterCleared);
    before=File.ReadAllText(repository.PathName);
    CosturaContractTests.Wait(session,20);
    Assert.AreEqual(before,File.ReadAllText(repository.PathName),"arrival already wrote the cleared checkpoint");
   }
  }
  [Test] public void FailedAtticComparisonNeverAnnouncesOrOpensItsLinkAndRetryIsDurable(){
   string folder=TesituraContractTests.Folder();
   using(var r=new FixtureRepository(folder,WorldGraph.TesituraContent)){
    r.Commit(TesituraContractTests.Prepared(),0);using(var s=new GameSession(new TestPhysics(),r,tesitura:true)){
     s.Combat.Player.Position=GameSession.TesituraFirst;Assert.IsTrue(s.Interact());string before=File.ReadAllText(r.PathName);
     r.Fault=StorageFault.BeforeReplace;s.Combat.Player.Position=GameSession.TesituraSecond;Assert.IsFalse(s.Interact());Assert.AreEqual(before,File.ReadAllText(r.PathName));Assert.IsFalse(WorldGraph.Has(s.State.Restorations,WorldGraph.CosturaH1));StringAssert.Contains("no se confirmó",s.TesituraResponse);
     var e=s.Connections.Single(x=>x.From==WorldGraph.CosturaAttic&&x.To==WorldGraph.CosturaKiln);Assert.IsFalse(s.RouteOpen(e));
     r.Fault=StorageFault.None;Assert.IsTrue(s.Interact());Assert.IsTrue(s.RouteOpen(e));long revision=s.State.Revision;Assert.IsTrue(s.Interact());Assert.AreEqual(revision,s.State.Revision);
    }
   }
   using(var r=new FixtureRepository(folder,WorldGraph.TesituraContent)){Assert.IsTrue(WorldGraph.Has(r.Load().Restorations,WorldGraph.CosturaH1));Assert.IsTrue(r.Load().Valid());}
  }
 }
}
