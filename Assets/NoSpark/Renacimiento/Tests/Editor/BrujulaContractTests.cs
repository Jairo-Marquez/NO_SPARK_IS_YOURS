using System;
using System.Linq;
using NUnit.Framework;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests {
 public sealed class BrujulaContractTests:ReviewTestScope {
  static CombatWorld Screen()=>new CombatWorld(new TestPhysics(),null,false,NeedleKind.Close,PulseForm.Original,new V(-11,0),false,true,WorldGraph.CosturaScreens,true,true);
  [Test] public void EntryAllowsSafeRotationBeforeVoluntaryChallenge(){
   var c=Screen();try{
    for(int i=0;i<500;i++)c.Step(.02f,default);
    Assert.IsFalse(c.CosturaEncounterAwake);Assert.AreEqual(100,c.Integrity.Value);Assert.IsTrue(c.Enemies.All(e=>e.AttackState==0));Assert.IsFalse(c.Projectiles.Any());
    Assert.IsTrue(c.TryRotateCostura());Assert.IsFalse(c.CosturaEncounterAwake);Assert.AreEqual(1,c.CosturaScreenTurns);Assert.IsFalse(c.CosturaStaplerAwake);
    c.Enemies.Single(e=>e.Role==EnemyRole.Shuttle).Health=0;c.Step(.02f,default);Assert.IsTrue(c.CosturaStaplerAwake);
   }finally{c.Close();}
  }
  [Test] public void CartBorrowIsSafeAndCrossingStartsThreats(){
   var c=Screen();try{c.Player.Position=c.CartPosition+new V(-1,0);Assert.IsTrue(c.Request(CommandKind.Transfer,"Carro"));for(int i=0;i<30;i++)c.Step(.02f,default);Assert.IsFalse(c.CosturaEncounterAwake);Assert.IsFalse(c.CosturaStaplerAwake);c.Player.Position=new V(4.5f,0);c.Step(.02f,default);Assert.IsTrue(c.CosturaEncounterAwake);}finally{c.Close();}
  }
  [Test] public void PreviewAndRotationShareBodyBlockingAndExactFootprint(){
   var c=Screen();try{
    V next=c.CosturaScreenPreviewSize;c.Player.Position=c.ScreenCenter;Assert.AreSame(c.Player,c.CosturaScreenBlocker);Assert.IsFalse(c.TryRotateCostura());Assert.AreEqual(0,c.CosturaScreenTurns);
    c.Player.Position=new V(-8,0);var e=c.Enemies[0];V old=e.Position;e.Position=c.ScreenCenter;Assert.AreSame(e,c.CosturaScreenBlocker);Assert.IsFalse(c.TryRotateCostura());e.Position=old;
    Assert.IsNull(c.CosturaScreenBlocker);Assert.IsTrue(c.TryRotateCostura());Assert.AreEqual(next,c.ScreenSize);
   }finally{c.Close();}
  }
  [Test] public void WorkshopContainsNoInvisibleTensorOrScreen(){
   var c=new CombatWorld(new TestPhysics(),null,true,NeedleKind.Thrown,PulseForm.Original,new V(-1,-2.6f),false,true,WorldGraph.CosturaDestinations,true,true);
   try{Assert.IsFalse(c.CosturaHasScreen);Assert.IsFalse(c.TryRotateCostura());var p=c.Spawn(new V(-1,-2.6f),V.right,1,3,20,Team.Player,true);c.TickProjectile(p,1.5f);Assert.IsTrue(p.Active);Assert.AreEqual(0,c.CosturaScreenTurns);}finally{c.Close();}
  }
  [Test] public void ChoiceAndLearningProjectionDoNotWriteOrAutoInvertOnReopen(){
   string path=CosturaContractTests.Folder();using(var r=new FixtureRepository(path,WorldGraph.CosturaContent)){r.Commit(CosturaContractTests.Prepared(WorldGraph.CosturaDestinations,1),0);using(var s=new GameSession(new TestPhysics(),r,costura:true)){
    Assert.AreEqual(1,s.CosturaPreparedPriority);string before=FixtureRepository.Encode(s.State);long tick=s.Tick;
    for(int i=0;i<20;i++){CosturaLearning.Focus(s);CosturaLearning.Preview(s);CosturaLearning.Receiver(s);var objective=s.CosturaObjective;}
    Assert.AreEqual(before,FixtureRepository.Encode(s.State));Assert.AreEqual(tick,s.Tick);s.Combat.Player.Position=GameSession.CosturaClothPosition;Assert.IsTrue(s.PrepareCosturaPriority(2));Assert.AreEqual(before,FixtureRepository.Encode(s.State));Assert.AreEqual(GameSession.CosturaDesk,CosturaLearning.Focus(s));
   }}using(var r=new FixtureRepository(path,WorldGraph.CosturaContent))using(var s=new GameSession(new TestPhysics(),r,costura:true))Assert.AreEqual(1,s.CosturaPreparedPriority,"Unconfirmed preview must not replace confirmed distribution");
  }
  [Test] public void ClosedPinIsNotOpenedByPulseButBothNeedlesStillRelease(){
   foreach(var needle in new[]{NeedleKind.Close,NeedleKind.Thrown}){var c=Screen();try{
    c.Select(needle,PulseForm.Original);c.Player.Position=new V(-6,2.8f);c.Enemies.Single(e=>e.Role==EnemyRole.Shuttle).Health=0;Assert.IsTrue(c.TryRotateCostura());
    for(int i=0;i<1000&&c.StapledReceiver=="";i++)c.Step(.02f,default);Assert.AreNotEqual("",c.StapledReceiver);
    var e=c.Enemies.Single(a=>a.Role==EnemyRole.Stapler);c.Player.Position=e.Position-new V(.8f,0);c.Player.Aim=V.right;Assert.IsTrue(c.Request(CommandKind.Pulse));Assert.AreNotEqual("",c.StapledReceiver,"Pulse only interrupts approach, not a closed pin");
    c.Player.Position=e.Position-new V(needle==NeedleKind.Close?1:2.4f,0);for(int i=0;i<40;i++)c.Step(.02f,new FrameInput{Fire=i==0,Aim=V.right});Assert.AreEqual("",c.StapledReceiver);
   }finally{c.Close();}}
  }
 }
}
