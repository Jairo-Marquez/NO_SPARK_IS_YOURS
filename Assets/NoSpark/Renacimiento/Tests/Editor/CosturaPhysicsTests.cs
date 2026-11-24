using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests {
 public sealed class CosturaPhysicsTests {
  [Test] public void ScreenChangesRealSightMovementAndProjectileFootprintWithoutSweepingActors(){
   var root=new GameObject("Costura physics fixture");var cart=new GameObject("cart").transform;cart.SetParent(root.transform);var p=new UnityPhysics(cart);var c=new CombatWorld(p,null,true,NeedleKind.Thrown,PulseForm.Original,new V(-7,-4),false,true,WorldGraph.CosturaScreens,true,true);
   try{
    c.ConfigureCostura(1);Assert.IsFalse(p.Visible(new V(-2,1.5f),new V(6,1.5f)));Assert.IsTrue(p.Visible(new V(3.5f,-4),new V(3.5f,4)));
    V blocked=p.Move(new V(0,1.5f),.3f,new V(5,0));Assert.Less(blocked.x,2);Assert.IsTrue(c.TryRotateCostura());Assert.IsTrue(p.Visible(new V(-2,1.5f),new V(6,1.5f)));Assert.IsFalse(p.Visible(new V(3.5f,-4),new V(3.5f,4)));
    c.Player.Position=new V(2,0);Assert.IsFalse(c.TryRotateCostura());Assert.AreEqual(1,c.ScreenOrientation);
    var projectile=c.Spawn(new V(3.5f,-4),new V(0,1),12,10,20,Team.Enemy,false);c.TickProjectile(projectile,1);Assert.IsFalse(projectile.Active);Assert.Less(projectile.Position.y,0);
    c.Close();c=new CombatWorld(p,null,true,NeedleKind.Thrown,PulseForm.Original,new V(-7,-4),false,true,WorldGraph.CosturaDestinations,true,true);c.ConfigureCostura(1);Assert.IsTrue(p.Visible(new V(-8,3.6f),new V(-6,3.6f)));c.ConfigureCostura(2);Assert.IsFalse(p.Visible(new V(-8,3.6f),new V(-6,3.6f)));
   }finally{c.Close();UnityEngine.Object.DestroyImmediate(root);Physics2D.SyncTransforms();}
  }
  [TestCase(NeedleKind.Close)] [TestCase(NeedleKind.Thrown)]
  public void BothNeedlesReachTensorWithRealColliderPhysics(NeedleKind needle){
   var root=new GameObject("Costura real tensor fixture");var cart=new GameObject("cart").transform;cart.SetParent(root.transform);var p=new UnityPhysics(cart);var c=new CombatWorld(p,null,true,needle,PulseForm.Original,new V(-1,-2.6f),false,true,WorldGraph.CosturaScreens,true,true);
   try{c.ConfigureCostura(0);for(int i=0;i<35;i++)c.Step(.02f,new FrameInput{Fire=i==0,Aim=V.right});Assert.AreEqual(1,c.ScreenOrientation);Assert.IsFalse(c.OwnProjectileActive);}finally{c.Close();UnityEngine.Object.DestroyImmediate(root);Physics2D.SyncTransforms();}
  }
  [Test] public void InterruptedGrapadorApproachDoesNotStapleOrRetainHeart(){
   var c=new CombatWorld(new TestPhysics(),null,false,NeedleKind.Close,PulseForm.Original,new V(-7,-4),false,true,WorldGraph.CosturaScreens,true,true);
   try{Assert.IsTrue(c.TryRotateCostura());c.Enemies.Single(e=>e.Role==EnemyRole.Shuttle).Health=0;var e=c.Enemies.Single(x=>x.Role==EnemyRole.Stapler);int n=500;while(e.AttackState!=4&&n-->0)c.Step(.02f,default);Assert.Greater(n,0);Assert.IsTrue(e.Interrupt());Assert.AreEqual("",c.StapledReceiver);Assert.AreEqual(HeartLocation.Frame,c.Heart.Location);Assert.IsTrue(c.Heart.PulseAvailable);}finally{c.Close();}
  }
  [Test] public void EnemyProjectileExecutionsCannotRepeatOneCloseTensorImpact(){
   var c=new CombatWorld(new TestPhysics(),null,true,NeedleKind.Close,PulseForm.Original,new V(-1,-2.6f),false,true,WorldGraph.CosturaScreens,true,true);
   try{for(int i=0;i<22;i++){if(i>=6&&i<=10)c.Spawn(new V(10,5),V.right,1,1,1,Team.Enemy,false);c.Step(.02f,new FrameInput{Fire=i==0,Aim=V.right});}Assert.AreEqual(1,c.ScreenOrientation);}finally{c.Close();}
  }
 }
}
