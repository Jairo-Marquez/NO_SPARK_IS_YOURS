using NUnit.Framework;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class V07GuardianTests
    {
        static CombatWorld World()=>new CombatWorld(new TestPhysics(),null,false,NeedleKind.Close,PulseForm.Original,new V(-8,-3),space:WorldGraph.FoundryMain,foundry:true);
        [TestCase(NeedleKind.Close)] [TestCase(NeedleKind.Thrown)]
        public void TwoLateralOpeningsNotAnInflatedHealthBarAndNoRepeatedExecution(NeedleKind needle)
        {
            var w=World();w.Select(needle,PulseForm.Original);var b=w.Enemies[0];b.Position=V.zero;b.Aim=V.right;
            w.DamageEnemy(b,100,1,new V(0,2));Assert.AreEqual(2,b.Health);
            b.AttackState=3;w.DamageEnemy(b,100,2,new V(2,0));Assert.AreEqual(2,b.Health);
            w.DamageEnemy(b,100,3,new V(0,2));Assert.AreEqual(1,b.Health);Assert.AreEqual(4,b.AttackState);
            b.AttackState=3;w.DamageEnemy(b,100,3,new V(0,2));Assert.AreEqual(1,b.Health);
            w.DamageEnemy(b,100,4,new V(0,-2));Assert.AreEqual(0,b.Health);Assert.IsTrue(w.Completed);
        }
        [Test] public void TransitionStopsProjectilesAndActivatesOnlyOneFiniteAuxiliary()
        {
            var w=World();var b=w.Enemies[0];b.Position=V.zero;b.Aim=V.right;b.AttackState=3;var p=w.Spawn(new V(-5,3),V.right,1,8,10,Team.Enemy,false);
            w.DamageEnemy(b,14,1,new V(0,2));Assert.IsFalse(p.Active);w.Step(1.2f,default);
            Assert.AreEqual(2,w.Enemies.Count);Assert.IsTrue(w.Enemies[1].Alive);Assert.AreEqual(1,b.PatternStep);
        }
        [Test] public void MissedWindowReturnsAndHeavyAttackCannotBeInterrupted()
        {
            var w=World();var b=w.Enemies[0];b.AttackState=1;b.AttackRemaining=.02f;b.Aim=V.right;Assert.IsFalse(b.Interrupt());
            w.Step(.4f,default);Assert.AreEqual(3,b.AttackState);w.Step(3.4f,default);Assert.AreEqual(1,b.AttackState);Assert.Greater(b.AttackRemaining,0);
        }
    }
}
