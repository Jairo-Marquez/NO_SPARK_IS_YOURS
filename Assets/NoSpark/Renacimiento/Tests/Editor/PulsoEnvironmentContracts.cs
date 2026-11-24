using System.Linq;
using NUnit.Framework;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class PulsoEnvironmentContracts:ReviewTestScope
    {
        [Test] public void RangedRepositionRespectsCoverAndCannotWarnThroughIt(){
            var p=new TestPhysics();p.Walls.Add(new Influence(new V(5,0),V.right,1,8));
            var c=new CombatWorld(p,null,false,NeedleKind.Close,PulseForm.Original,new V(4,0),true,true,WorldGraph.FoundryPressure,true,true){PulsoEnabled=true};var e=c.Enemies.Single(x=>x.Role==EnemyRole.Shuttle);e.Recovery=0;
            V initial=e.Position;for(int i=0;i<100;i++)c.Step(.02f,default);
            Assert.AreEqual(0,e.AttackState);Assert.IsFalse(p.Visible(e.Position,c.Player.Position));Assert.Greater(V.Distance(initial,e.Position),.5f);Assert.Greater(e.Position.x,6.5f);Assert.IsFalse(c.Projectiles.Any(x=>x.Team==Team.Enemy));c.Close();
        }
        [Test] public void CommonEnemiesLimitConcurrentAnticipationsToTwo(){
            var c=new CombatWorld(new TestPhysics(),null,false,NeedleKind.Close,PulseForm.Original,V.zero){PulsoEnabled=true};c.Enemies.Clear();
            for(int i=0;i<3;i++)c.Enemies.Add(new Combatant("pulso-test-"+i,new V(.9f,i*.1f)){Recovery=0});c.Step(.01f,default);Assert.AreEqual(2,c.Enemies.Count(x=>x.AttackState==1));c.Close();
        }
    }
}
