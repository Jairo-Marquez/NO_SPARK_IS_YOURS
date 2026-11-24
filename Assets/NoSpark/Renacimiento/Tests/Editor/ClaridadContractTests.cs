using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests {
 public sealed class ClaridadContractTests:ReviewTestScope {
  [Test] public void DiscoveryBorrowOrderArrivalAndScreenPracticeRemainSafeWithoutSaveWrites(){
   using(var r=new FixtureRepository(CosturaContractTests.Folder(),WorldGraph.CosturaContent)){r.Commit(CosturaContractTests.Prepared(WorldGraph.CosturaScreens,1),0);using(var s=new GameSession(new TestPhysics(),r,costura:true)){
    var c=s.Combat;string before=FixtureRepository.Encode(s.State);c.Player.Position=c.CartPosition+new V(-1,0);Assert.IsTrue(s.CosturaInteractionAvailable);Assert.IsTrue(s.Interact());CosturaContractTests.Wait(s,15);Assert.AreSame(c.Cart,c.Heart.Host);Assert.IsTrue(s.Interact());CosturaContractTests.Wait(s,140);
    Assert.AreEqual(1,c.CosturaCartTrips);Assert.AreEqual(1,c.Cart.Position,.001);Assert.IsFalse(c.CosturaEncounterAwake);Assert.IsFalse(c.CosturaStaplerAwake);Assert.AreEqual(100,c.Integrity.Value);Assert.IsFalse(c.Projectiles.Any());Assert.IsTrue(c.Request(CommandKind.Recover));CosturaContractTests.Wait(s,15);
    c.Player.Position=GameSession.CosturaLever;Assert.IsTrue(s.Interact());Assert.AreEqual(1,c.CosturaScreenTurns);CosturaContractTests.Wait(s,200);Assert.IsFalse(c.CosturaEncounterAwake);Assert.AreEqual(before,FixtureRepository.Encode(s.State));
    c.Player.Position=new V(4.5f,0);s.Step(.02f,default);Assert.IsTrue(c.CosturaEncounterAwake);Assert.IsFalse(c.CosturaStaplerAwake);c.Enemies.Single(e=>e.Role==EnemyRole.Shuttle).Health=0;s.Step(.02f,default);Assert.IsTrue(c.CosturaStaplerAwake);
   }}
  }
  [Test] public void RemovingIrrelevantMachinesRemovesSelectionAndRealCollision(){
   var root=new GameObject("CLARIDAD real cart fixture");var cart=new GameObject("Carro").transform;cart.SetParent(root.transform);cart.gameObject.AddComponent<SolidTag>();cart.gameObject.AddComponent<BoxCollider2D>();var physics=new UnityPhysics(cart);CombatWorld c=null;
   try{foreach(string room in new[]{WorldGraph.CosturaDestinations,WorldGraph.CosturaScreens,WorldGraph.CosturaAgreement,WorldGraph.CosturaGuardian}){
    c?.Close();c=new CombatWorld(physics,null,true,NeedleKind.Close,PulseForm.Original,new V(-10,0),false,true,room,true,true);Assert.IsFalse(c.HasBellows);Assert.IsNull(c.Receiver("Fuelle"));Assert.IsFalse(c.Request(CommandKind.Transfer,"Fuelle"));Assert.AreEqual(c.HasCart,cart.gameObject.activeSelf);Assert.AreEqual(c.HasCart,c.ReceiverIds.Contains("Carro"));
    if(!c.HasCart){Assert.IsNull(c.Receiver("Carro"));Assert.IsTrue(physics.Visible(c.RailA-new V(2,0),c.RailA+new V(2,0)));}
    else {Assert.IsFalse(physics.Visible(c.CartPosition-new V(2,0),c.CartPosition+new V(2,0)));var shot=c.Spawn(c.CartPosition+new V(2,0),new V(-1,0),10,4,10,Team.Enemy,false);c.TickProjectile(shot,.4f);Assert.IsFalse(shot.Active);}
   }}finally{c?.Close();UnityEngine.Object.DestroyImmediate(root);Physics2D.SyncTransforms();}
  }
  [Test] public void BlockedCartResumesAndCancellationDoesNotCountAsArrival(){
   var c=new CombatWorld(new TestPhysics(),null,true,NeedleKind.Close,PulseForm.Original,new V(-6,-1.8f),false,true,WorldGraph.CosturaScreens,true,true);
   try{Assert.IsTrue(c.Request(CommandKind.Transfer,"Carro"));for(int i=0;i<15;i++)c.Step(.02f,default);Assert.IsTrue(c.Request(CommandKind.Order));c.Player.Position=c.CartPosition;for(int i=0;i<20;i++)c.Step(.02f,default);Assert.AreEqual(WorkPhase.Blocked,c.Cart.Phase);Assert.AreEqual(0,c.CosturaCartTrips);c.Player.Position=new V(-7,-3);for(int i=0;i<30;i++)c.Step(.02f,default);Assert.Greater(c.Cart.Position,0);Assert.IsTrue(c.Request(CommandKind.Recover));for(int i=0;i<40;i++)c.Step(.02f,default);Assert.AreEqual(0,c.CosturaCartTrips);Assert.AreEqual(HeartLocation.Frame,c.Heart.Location);Assert.IsFalse(c.CosturaEncounterAwake);}finally{c.Close();}
  }
  [Test] public void NearbyCartDoesNotStealTheGuardianLeverInteraction(){
   using(var r=new FixtureRepository(CosturaContractTests.Folder(),WorldGraph.CosturaContent)){r.Commit(CosturaContractTests.Prepared(WorldGraph.CosturaGuardian,3),0);using(var s=new GameSession(new TestPhysics(),r,costura:true)){
    s.Combat.Player.Position=GameSession.CosturaLever;Assert.IsFalse(s.CosturaNearCart);Assert.IsTrue(s.Interact());Assert.AreEqual(1,s.Combat.ScreenOrientation);Assert.AreEqual(HeartLocation.Frame,s.Combat.Heart.Location);
    s.Combat.Player.Position=s.Combat.CartPosition+new V(-.8f,0);Assert.IsTrue(s.CosturaNearCart);Assert.IsTrue(s.Interact());CosturaContractTests.Wait(s,15);Assert.AreSame(s.Combat.Cart,s.Combat.Heart.Host);
   }}
  }
  [Test] public void RealGrapadorCanSeeReachAndPinTheSolidMovingCart(){
   var root=new GameObject("CLARIDAD grapador contact fixture");var cart=new GameObject("Carro").transform;cart.SetParent(root.transform);cart.gameObject.AddComponent<SolidTag>();cart.gameObject.AddComponent<BoxCollider2D>();var physics=new UnityPhysics(cart);
   var c=new CombatWorld(physics,null,false,NeedleKind.Close,PulseForm.Original,new V(-6,-1.8f),false,true,WorldGraph.CosturaScreens,true,true);
   try{c.ConfigureCostura(0);Assert.IsTrue(c.TryRotateCostura());Assert.IsTrue(c.Request(CommandKind.Transfer,"Carro"));for(int i=0;i<15;i++)c.Step(.02f,default);Assert.IsTrue(c.Request(CommandKind.Order));c.Enemies.Single(e=>e.Role==EnemyRole.Shuttle).Health=0;
    for(int i=0;i<1500&&c.StapledReceiver=="";i++)c.Step(.02f,default);Assert.AreEqual("Carro",c.StapledReceiver);Assert.AreEqual(1,c.Cart.Position,.001);Assert.IsFalse(c.Request(CommandKind.Order));Assert.IsTrue(c.Request(CommandKind.Recover));for(int i=0;i<20;i++)c.Step(.02f,default);Assert.AreEqual(HeartLocation.Frame,c.Heart.Location);
   }finally{c.Close();UnityEngine.Object.DestroyImmediate(root);Physics2D.SyncTransforms();}
  }
  [Test] public void ShootingThreatIsAnExplicitAlternativeToCrossingTheSeam(){
   var c=new CombatWorld(new TestPhysics(),null,false,NeedleKind.Close,PulseForm.Original,new V(-8,0),false,true,WorldGraph.CosturaScreens,true,true);try{c.DamageEnemy(c.Enemies.Single(e=>e.Role==EnemyRole.Shuttle),14,1);c.Step(.02f,default);Assert.IsTrue(c.CosturaEncounterAwake);Assert.IsFalse(c.CosturaStaplerAwake);}finally{c.Close();}
  }
 }
}
