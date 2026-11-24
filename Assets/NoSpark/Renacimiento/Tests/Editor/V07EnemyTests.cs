using System;
using NUnit.Framework;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class V07EnemyTests
    {
        static CombatWorld World(string room)=>new CombatWorld(new TestPhysics(),null,false,NeedleKind.Thrown,PulseForm.Original,new V(-10,0),space:room,foundry:true);
        [Test] public void FourAuthoredRolesHaveDifferentPatternsAndOldRolesRemain()
        {
            Assert.AreEqual(0,(int)EnemyRole.Standard);Assert.AreEqual(1,(int)EnemyRole.Rusher);Assert.AreEqual(2,(int)EnemyRole.Marker);
            Assert.AreEqual(EnemyRole.Closer,World(WorldGraph.FoundryStore).Enemies[0].Role);
            Assert.IsTrue(World(WorldGraph.FoundryPressure).Enemies.Exists(e=>e.Role==EnemyRole.Shuttle));
            Assert.AreEqual(EnemyRole.Porter,World(WorldGraph.FoundryOvens).Enemies[0].Role);
            Assert.IsTrue(World(WorldGraph.FoundryRegulation).Enemies.Exists(e=>e.Role==EnemyRole.Marker));
        }
        [TestCase(NeedleKind.Close)] [TestCase(NeedleKind.Thrown)]
        public void PorterBlocksFrontAllowsLateralAndRecoveryForBothNeedles(NeedleKind kind)
        {
            var w=World(WorldGraph.FoundryOvens);w.Select(kind,PulseForm.Original);var e=w.Enemies[0];e.Position=V.zero;e.Aim=V.right;float hp=e.Health;
            w.DamageEnemy(e,14,1,new V(2,0));Assert.AreEqual(hp,e.Health);
            w.DamageEnemy(e,14,2,V.zero);Assert.AreEqual(hp,e.Health);
            w.DamageEnemy(e,14,3,new V(0,2));Assert.AreEqual(hp-14,e.Health);
            e.AttackState=1;Assert.IsFalse(e.Interrupt());e.AttackState=3;w.DamageEnemy(e,14,4,new V(2,0));Assert.AreEqual(hp-28,e.Health);
        }
        [Test] public void ShuttleUsesOneCompatibleProjectileInsteadOfLegacyFan()
        {
            var w=World(WorldGraph.FoundryPressure);var e=w.Enemies.Find(a=>a.Role==EnemyRole.Shuttle);foreach(var a in w.Enemies)if(a!=e)a.Health=0;
            e.Position=new V(-5,0);e.AttackState=1;e.AttackRemaining=.001f;e.Aim=V.right;w.Player.Position=new V(-8,-3);w.Step(.01f,default);
            Assert.AreEqual(1,w.Projectiles.Count);Assert.AreEqual(3,e.AttackState);Assert.AreEqual(1,e.PatternStep);
        }
        [Test] public void CloserLocksDirectionThenRecoversAfterShortLunge()
        {
            var w=World(WorldGraph.FoundryStore);var e=w.Enemies[0];e.Position=new V(-6,0);e.Aim=V.right;e.AttackState=1;e.AttackRemaining=.01f;w.Player.Position=new V(-6,-3);
            w.Step(.02f,default);Assert.AreEqual(2,e.AttackState);float x=e.Position.x;
            w.Step(.3f,default);Assert.Greater(e.Position.x,x);Assert.AreEqual(3,e.AttackState);Assert.Greater(e.Recovery,0);
        }
        [Test] public void MarkerLocksOneGroundPointAndSecondWarningRemainsSeparate()
        {
            var w=World(WorldGraph.FoundryRegulation);var e=w.Enemies.Find(a=>a.Role==EnemyRole.Marker);foreach(var a in w.Enemies)if(a!=e)a.Health=0;
            e.Position=new V(-6,0);e.AttackPoint=new V(-7,0);e.AttackState=1;e.AttackRemaining=.1f;w.Player.Position=new V(-7,3);
            w.Step(.2f,default);Assert.AreEqual(100,w.Integrity.Value);Assert.AreEqual(3,e.AttackState);Assert.AreEqual(1,e.PatternStep);
            w.Step(.7f,default);w.Step(.02f,default);Assert.AreEqual(1,e.AttackState);Assert.Greater(e.AttackRemaining,.5f);Assert.AreEqual(w.Player.Position,e.AttackPoint);
        }
    }
}
