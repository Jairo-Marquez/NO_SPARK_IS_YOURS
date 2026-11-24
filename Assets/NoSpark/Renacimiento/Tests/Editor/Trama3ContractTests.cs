using System;
using System.Linq;
using NUnit.Framework;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests {
 public sealed class Trama3ContractTests:ReviewTestScope {
  [Test] public void PatioArchiveDoorCrossesWhenNearerThanOverlappingObservation(){
   using(var r=new FixtureRepository(CosturaContractTests.Folder(),WorldGraph.CosturaContent)){
    var d=CosturaContractTests.Prepared();d.Temporary.Space=d.Checkpoint=StableIds.Bank;d.Temporary.EncounterCleared=false;Assert.IsTrue(d.Valid());r.Commit(d,0);
    using(var s=new GameSession(new TestPhysics(),r,costura:true)){
     s.Combat.Player.Position=s.PulsoInspectionPoint;long revision=s.State.Revision;Assert.IsTrue(s.PulsoInspectionAvailable);Assert.IsTrue(s.Interact());Assert.AreEqual(StableIds.Bank,s.State.Temporary.Space);Assert.AreEqual(revision,s.State.Revision);
     s.Combat.Player.Position=new V(-8.06404f,-2.33904f);Assert.Less(V.Distance(s.Combat.Player.Position,s.PulsoInspectionPoint),1.1f);Assert.IsFalse(s.PulsoInspectionAvailable);Assert.IsTrue(s.Interact());Assert.AreEqual(WorldGraph.EchoWorkshop,s.State.Temporary.Space);
    }
   }
  }
  [Test] public void ChoicePreviewsWithoutCommitAndTendalCanBeFirstConfirmedDestination(){
   using(var r=new FixtureRepository(CosturaContractTests.Folder(),WorldGraph.CosturaContent)){
    r.Commit(CosturaContractTests.Prepared(),0);using(var s=new GameSession(new TestPhysics(),r,costura:true)){
     s.Combat.Player.Position=GameSession.CosturaCluePosition;Assert.IsTrue(s.Interact());string before=FixtureRepository.Encode(s.State);
     s.Combat.Player.Position=GameSession.CosturaClothPosition;Assert.IsTrue(s.Interact());Assert.AreEqual(2,s.CosturaPreparedPriority);Assert.AreEqual(before,FixtureRepository.Encode(s.State));
     s.Combat.Player.Position=GameSession.CosturaDesk;Assert.IsTrue(s.Interact());CosturaContractTests.Wait(s,15);Assert.IsTrue(s.Interact());Assert.IsFalse(s.PrepareCosturaPriority(1));CosturaContractTests.Wait(s);Assert.AreEqual(2,s.State.CosturaPriority);Assert.IsFalse(WorldGraph.Has(s.State.Restorations,WorldGraph.CosturaMesa));
    }
   }
  }
  [Test] public void CancelledChosenDestinationDoesNotCommitOrOpenItsNiche(){
   using(var r=new FixtureRepository(CosturaContractTests.Folder(),WorldGraph.CosturaContent)){
    r.Commit(CosturaContractTests.Prepared(),0);using(var s=new GameSession(new TestPhysics(),r,costura:true)){
     s.Combat.Player.Position=GameSession.CosturaCluePosition;s.Interact();s.Combat.Player.Position=GameSession.CosturaClothPosition;Assert.IsTrue(s.PrepareCosturaPriority(2));s.Combat.Player.Position=GameSession.CosturaDesk;s.Interact();CosturaContractTests.Wait(s,15);s.Interact();CosturaContractTests.Wait(s,30);s.Combat.Request(CommandKind.Recover);CosturaContractTests.Wait(s);Assert.AreEqual(0,s.State.CosturaPriority);Assert.IsFalse(WorldGraph.Has(s.State.UnlockedRoutes,WorldGraph.CosturaDistribution));
    }
   }
  }
  [Test] public void EveryRoomExposesOnlyWorkingControls(){
   foreach(var id in new[]{WorldGraph.CosturaDestinations,WorldGraph.CosturaScreens,WorldGraph.CosturaAgreement,WorldGraph.CosturaGuardian}){
    var c=new CombatWorld(new TestPhysics(),null,false,NeedleKind.Close,PulseForm.Original,new V(-11,0),false,true,id,true,true);
    try{Assert.AreEqual(id==WorldGraph.CosturaScreens||id==WorldGraph.CosturaGuardian,c.CosturaHasScreen);Assert.AreEqual(id==WorldGraph.CosturaDestinations||id==WorldGraph.CosturaContinuation,c.CosturaHasReparto);Assert.AreEqual(c.CosturaHasReparto,c.ReceiverIds.Contains("Reparto"));Assert.AreEqual(c.CosturaHasReparto,c.Receiver("Reparto")!=null);}finally{c.Close();}
   }
  }
  [Test] public void CartographyHas46UniqueStableSquaresAndShortDoorsOnlyJoinTrueNeighbors(){
   var slots=WorldGraph.CosturaSpaces.Select(n=>CosturaRoomMap.Slot(n.Id)).ToArray();Assert.AreEqual(46,slots.Distinct().Count());
   foreach(var e in WorldGraph.CosturaConnections)if(CosturaRoomMap.Adjacent(e)){var delta=CosturaRoomMap.Slot(e.To)-CosturaRoomMap.Slot(e.From);Assert.AreEqual(1,delta.magnitude);Assert.AreEqual(CosturaRoomMap.DoorDirection(e),delta);}
   Assert.AreEqual(46,WorldGraph.CosturaSpaces.Length);Assert.AreEqual(132,WorldGraph.CosturaConnections.Length);
  }
  [Test] public void UnvisitedRoomDoesNotLeakItsSpecialIconOrLabel(){
   using(var r=new FixtureRepository(CosturaContractTests.Folder(),WorldGraph.CosturaContent)){r.Commit(new SaveData{Content=WorldGraph.CosturaContent},0);using(var s=new GameSession(new TestPhysics(),r,costura:true)){
    string before=FixtureRepository.Encode(s.State);foreach(var n in s.Spaces)if(!ExplorationMapView.Visited(s,n.Id)){Assert.AreEqual("",CosturaRoomMap.Symbol(s,n.Id));if(!ExplorationMapView.Known(s,n.Id))Assert.AreEqual("",ExplorationMapView.Label(s,n.Id));}Assert.AreEqual(before,FixtureRepository.Encode(s.State));
   }}
  }
 }
}
