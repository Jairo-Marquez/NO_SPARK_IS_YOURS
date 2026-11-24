using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests {
 public sealed class CosturaCoreContractTests:ReviewTestScope {
  internal static SaveData BeforeEntry(){
   var d=FinalContractTests.Prepared(WorldGraph.FinalThreshold);d.Content=WorldGraph.CosturaContent;
   d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,WorldGraph.FoundryStore);d.ClearedSpaces=WorldGraph.Add(d.ClearedSpaces,WorldGraph.FoundryStore);
   d.Temporary.Space=d.Checkpoint=WorldGraph.FoundryStore;d.Temporary.EncounterCleared=true;Assert.IsTrue(d.Valid());return d;
  }
  static GameSession Open(SaveData d){var r=new FixtureRepository(CosturaContractTests.Folder(),WorldGraph.CosturaContent);try{r.Commit(d,0);return new GameSession(new TestPhysics(),r,costura:true);}catch{r.Dispose();throw;}}
  static void Enter(GameSession s,string id){CosturaContractTests.Wait(s,15);var e=s.Connections.Single(x=>x.From==s.State.Temporary.Space&&x.To==id);s.Combat.Player.Position=e.Door;Assert.IsTrue(s.Interact(),e.Id);Assert.AreEqual(id,s.State.Temporary.Space);}
  [Test] public void CoreContainsExactEightDesignedRoomsTwelvePairsAndUntouchedBase(){
   Assert.IsTrue(WorldGraph.ValidateCostura());Assert.AreEqual(46,WorldGraph.CosturaSpaces.Length);Assert.AreEqual(132,WorldGraph.CosturaConnections.Length);
   CollectionAssert.AreEquivalent(Enumerable.Range(1,8).Select(i=>"candidate.trama1.space."+i.ToString("00")),WorldGraph.CosturaSpaces.Where(x=>WorldGraph.CosturaSpace(x.Id)).Select(x=>x.Id));
   for(int i=0;i<38;i++)Assert.AreSame(WorldGraph.EvolutionSpaces[i],WorldGraph.CosturaSpaces[i]);for(int i=0;i<108;i++)Assert.AreSame(WorldGraph.EvolutionConnections[i],WorldGraph.CosturaConnections[i]);
   string[] pairs={WorldGraph.FoundryStore+"|01","01|02","02|03","03|04","04|05","05|06","06|07","07|08","08|"+WorldGraph.Delivery,"03|06","02|"+WorldGraph.Passage,"06|"+WorldGraph.EchoWorkshop};
   foreach(string pair in pairs){var v=pair.Split('|').Select(x=>x.Length==2?"candidate.trama1.space."+x:x).ToArray();Assert.AreEqual(1,WorldGraph.CosturaConnections.Count(e=>e.From==v[0]&&e.To==v[1]),pair);Assert.AreEqual(1,WorldGraph.CosturaConnections.Count(e=>e.From==v[1]&&e.To==v[0]),pair);}
  }
  [Test] public void LegitimateEntryComparisonAndTrialReachDistributionWithoutNewProgressInjection(){
   using(var s=Open(BeforeEntry())){
    Enter(s,WorldGraph.CosturaEntrance);long r=s.State.Revision;s.Combat.Player.Position=GameSession.CosturaCluePosition;Assert.IsTrue(s.Interact());Assert.AreEqual(r,s.State.Revision);
    Enter(s,WorldGraph.CosturaGallery);Assert.IsFalse(s.Travel(WorldGraph.CosturaWorkshop));s.Combat.Player.Position=GameSession.CosturaClothPosition;Assert.IsTrue(s.Interact());Assert.IsFalse(WorldGraph.Has(s.State.Restorations,WorldGraph.CosturaClue));
    s.Combat.Player.Position=GameSession.CosturaCluePosition;Assert.IsTrue(s.Interact());Assert.IsTrue(WorldGraph.Has(s.State.Restorations,WorldGraph.CosturaClue));r=s.State.Revision;Assert.IsTrue(s.Interact());Assert.AreEqual(r,s.State.Revision);
    Assert.IsTrue(s.RouteOpen(s.Connections.Single(e=>e.From==WorldGraph.CosturaGallery&&e.To==WorldGraph.Passage)));
    Enter(s,WorldGraph.CosturaWorkshop);Assert.IsFalse(s.CosturaMoldAligned);Assert.IsFalse(s.Combat.HasCart);Assert.IsFalse(s.Combat.CosturaHasReparto);s.Combat.Player.Position=GameSession.CosturaLever;Assert.IsTrue(s.Interact());Assert.IsTrue(s.CosturaMoldAligned);
    Enter(s,WorldGraph.CosturaDestinations);Assert.IsFalse(s.Travel(WorldGraph.CosturaScreens));s.Combat.Player.Position=GameSession.CosturaClothPosition;Assert.IsTrue(s.Interact());s.Combat.Player.Position=GameSession.CosturaDesk;Assert.IsTrue(s.Interact());CosturaContractTests.Wait(s,15);Assert.IsTrue(s.Interact());CosturaContractTests.Wait(s);Assert.AreEqual(2,s.State.CosturaPriority);Enter(s,WorldGraph.CosturaScreens);
    Assert.IsFalse(s.Travel(WorldGraph.CosturaAgreement));Enter(s,WorldGraph.CosturaDestinations);Assert.IsTrue(s.State.Valid());Assert.IsFalse(s.State.FinalRestored);
   }
  }
  [TestCase(NeedleKind.Close)] [TestCase(NeedleKind.Thrown)]
  public void TrialUsesActualNeedleExecutionAndNeverCreatesAnEnemyOrExtraReceiver(NeedleKind needle){
   var c=new CombatWorld(new TestPhysics(),null,true,needle,PulseForm.Original,new V(-1,-2.6f),false,true,WorldGraph.CosturaWorkshop,true,true);
   try{c.ConfigureCostura(0);Assert.IsTrue(c.Completed);Assert.IsEmpty(c.ReceiverIds);for(int i=0;i<35;i++)c.Step(.02f,new FrameInput{Fire=i==0,Aim=V.right});Assert.AreEqual(1,c.ScreenOrientation);Assert.AreEqual(1,c.CosturaScreenTurns);Assert.AreEqual(100,c.Integrity.Value);Assert.AreEqual(HeartLocation.Frame,c.Heart.Location);}finally{c.Close();}
  }
  [Test] public void AccordBeforeSentDoesNotOpenGuardianOrConferHeartProgress(){
   var d=CosturaContractTests.Prepared(WorldGraph.CosturaAgreement,2);d.DiscoveredSpaces=Array.FindAll(d.DiscoveredSpaces,x=>!WorldGraph.FinalSpace(x)&&x!=WorldGraph.EchoAntechamber);
   foreach(string fact in new[]{WorldGraph.EchoSent,WorldGraph.EchoService}){d.Restorations=Array.FindAll(d.Restorations,x=>x!=fact);d.UnlockedRoutes=Array.FindAll(d.UnlockedRoutes,x=>x!=fact);}
   Assert.IsTrue(d.Valid());using(var s=Open(d)){s.Combat.Player.Position=GameSession.CosturaDesk;Assert.IsTrue(s.Interact());Assert.IsTrue(WorldGraph.Has(s.State.Restorations,WorldGraph.CosturaAccord));Assert.IsFalse(s.Travel(WorldGraph.CosturaGuardian));Assert.IsTrue(s.RouteOpen(s.Connections.Single(e=>e.From==WorldGraph.CosturaAgreement&&e.To==WorldGraph.CosturaWorkshop)));Assert.IsFalse(s.State.FinalRestored);}
  }
  [TestCase(false,0)] [TestCase(false,1)] [TestCase(false,2)] [TestCase(true,0)] [TestCase(true,1)] [TestCase(true,2)]
  public void OriginalFinalAndServicesRemainIndependentOfAbsentPartialAndCompleteCore(bool final,int stage){
   var d=CosturaContractTests.Prepared(WorldGraph.CosturaContinuation,4,final);
   if(stage<2){d.Temporary.Space=d.Checkpoint=StableIds.Bank;d.Temporary.EncounterCleared=false;d.ClearedSpaces=Array.FindAll(d.ClearedSpaces,x=>!WorldGraph.CosturaSpace(x));d.DiscoveredSpaces=Array.FindAll(d.DiscoveredSpaces,x=>!WorldGraph.CosturaSpace(x));d.Restorations=Array.FindAll(d.Restorations,x=>!WorldGraph.CosturaFact(x));d.UnlockedRoutes=Array.FindAll(d.UnlockedRoutes,x=>!WorldGraph.CosturaFact(x));if(stage==1){d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,WorldGraph.CosturaEntrance);d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,WorldGraph.CosturaGallery);ExpansionContractTests.Service(d,WorldGraph.CosturaClue);}}
   Assert.IsTrue(d.Valid());using(var s=Open(d)){
    Assert.AreEqual(final,s.State.FinalRestored);Assert.IsTrue(s.State.TesaSupportRestored);Assert.IsTrue(s.State.AirRestored);
    var core=d.Copy();core.Content=WorldGraph.EvolutionContent;core.Restorations=Array.FindAll(core.Restorations,x=>!WorldGraph.CosturaFact(x));core.UnlockedRoutes=Array.FindAll(core.UnlockedRoutes,x=>!WorldGraph.CosturaFact(x));core.DiscoveredSpaces=Array.FindAll(core.DiscoveredSpaces,x=>!WorldGraph.CosturaSpace(x));core.ClearedSpaces=Array.FindAll(core.ClearedSpaces,x=>!WorldGraph.CosturaSpace(x));core.Temporary.Space=core.Checkpoint=StableIds.Bank;core.Temporary.EncounterCleared=false;Assert.IsTrue(core.Valid());
    using(var r=new FixtureRepository(CosturaContractTests.Folder(),WorldGraph.EvolutionContent)){r.Commit(core,0);using(var baseline=new GameSession(new TestPhysics(),r,evolution:true))foreach(var edge in WorldGraph.EvolutionConnections)Assert.AreEqual(baseline.RouteOpen(edge),s.RouteOpen(edge),edge.Id);}
   }
  }
  [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)]
  public void ForgedNewRoomDependenciesRejectBeforeReplacingValidSnapshot(int fault){
   string folder=CosturaContractTests.Folder();using(var repo=new FixtureRepository(folder,WorldGraph.CosturaContent)){
    var valid=repo.Commit(BeforeEntry(),0);string bytes=File.ReadAllText(repo.PathName);var d=CosturaContractTests.Prepared(WorldGraph.CosturaContinuation,4);
    if(fault==1)d.DiscoveredSpaces=Array.FindAll(d.DiscoveredSpaces,x=>x!=WorldGraph.CosturaGallery);
    if(fault==2)d.ClearedSpaces=Array.FindAll(d.ClearedSpaces,x=>x!=WorldGraph.CosturaGuardian);
    if(fault==3)d.Restorations=WorldGraph.Add(d.Restorations,"candidate.trama1.fact.hallazgo.01");
    if(fault==4)d.Content="r12.0-costura-prototype";
    if(fault==5)d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,"candidate.trama1.space.09");
    d.Revision=valid.Revision;Assert.IsFalse(d.Valid());if(fault==4)Assert.Throws<UnsupportedSnapshotException>(()=>repo.Commit(d,valid.Revision));else Assert.Throws<InvalidDataException>(()=>repo.Commit(d,valid.Revision));Assert.AreEqual(bytes,File.ReadAllText(repo.PathName));
   }
  }
 }
}
