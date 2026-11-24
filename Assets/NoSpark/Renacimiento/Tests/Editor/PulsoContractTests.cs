using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using NoSpark.Renacimiento.Unity;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class PulsoContractTests:ReviewTestScope
    {
        string Folder()=>Path.Combine(FixtureRepository.AllowedRoot,"pulso-contract-"+Guid.NewGuid().ToString("N"));
        FixtureRepository Initial(){var r=new FixtureRepository(Folder());r.Commit(new SaveData{Content=WorldGraph.EvolutionContent},0);return r;}
        [Test] public void GraphSchemaAndUniqueAuthoritiesRemainCumulative(){using(var r=Initial())using(var s=new GameSession(new TestPhysics(),r,pulso:true)){Assert.IsTrue(s.Pulso&&s.Evolution&&s.Combat.PulsoEnabled);Assert.AreSame(WorldGraph.EvolutionSpaces,s.Spaces);Assert.AreSame(WorldGraph.EvolutionConnections,s.Connections);Assert.AreEqual(38,s.Spaces.Length);Assert.AreEqual(108,s.Connections.Length);Assert.IsTrue(s.State.Valid());Assert.AreEqual(WorldGraph.EvolutionContent,s.State.Content);}}
        [Test] public void EnvironmentalObservationReadsWithoutRevisionOrProgressWrite(){using(var r=Initial())using(var s=new GameSession(new TestPhysics(),r,pulso:true)){s.Combat.Player.Position=s.PulsoInspectionPoint;var before=FixtureRepository.Encode(s.State);Assert.IsTrue(s.PulsoInspectionAvailable);Assert.IsTrue(s.Interact());Assert.AreEqual(before,FixtureRepository.Encode(s.State));Assert.IsTrue(s.Interact());Assert.AreEqual(before,FixtureRepository.Encode(s.State));}}
        [Test] public void ForeignCampaignIsRejectedWithoutMigration(){Assert.Throws<ArgumentException>(()=>PulsoReview.Validate(Path.Combine(ReviewRoot.AuthorizedParent,"evolucion-review-protected")));PulsoReview.Validate(Path.Combine(ReviewRoot.AuthorizedParent,"pulso-qa-contract"));}
        [Test] public void RangedEnemyCreatesSpaceAndLocksAimThroughoutWarning(){
            var c=new CombatWorld(new TestPhysics(),null,false,NeedleKind.Close,PulseForm.Original,new V(7,0),true,true,WorldGraph.FoundryPressure,true,true){PulsoEnabled=true};
            var e=c.Enemies.Single(x=>x.Role==EnemyRole.Shuttle);c.Player.Position=e.Position+new V(-1,0);e.Recovery=10;float before=V.Distance(c.Player.Position,e.Position);c.Step(.2f,default);Assert.Greater(V.Distance(c.Player.Position,e.Position),before);
            e.AttackState=1;e.AttackRemaining=.9f;e.Aim=V.right;c.Player.Position=e.Position+new V(0,4);c.Step(.2f,default);Assert.AreEqual(V.right,e.Aim);c.Close();
        }
        [TestCase(NeedleKind.Close)] [TestCase(NeedleKind.Thrown)]
        public void BothNeedlesInterruptRealAnticipationWithoutChangingDamageClock(NeedleKind kind){
            var c=new CombatWorld(new TestPhysics(),null,false,kind,PulseForm.Original,new V(0,0),true,true,WorldGraph.FoundryStore,true,true){PulsoEnabled=true};var e=c.Enemies.Single();
            c.Player.Position=e.Position+new V(-.85f,0);e.AttackState=1;e.AttackRemaining=.72f;float hp=e.Health;int budget=40;
            while(e.Health==hp&&budget-->0)c.Step(.01f,new FrameInput{Aim=V.right,Fire=true});Assert.Greater(budget,0);Assert.Less(e.Health,hp);Assert.AreEqual(0,e.AttackState);Assert.Greater(e.Recovery,0);c.Close();
        }
        [Test] public void GuardedGuardianAndOneHitPerExecutionRemainUnchanged(){
            var c=new CombatWorld(new TestPhysics(),null,false,NeedleKind.Close,PulseForm.Original,new V(0,0),true,true,WorldGraph.FoundryMain,true,true){PulsoEnabled=true};var e=c.Enemies.Single(x=>x.Role==EnemyRole.FurnaceBell);e.Aim=V.right;e.AttackState=1;
            c.DamageEnemy(e,100,1,e.Position+new V(0,2));Assert.AreEqual(2,e.Health);e.AttackState=3;c.DamageEnemy(e,100,1,e.Position+new V(0,2));Assert.AreEqual(1,e.Health);c.DamageEnemy(e,100,1,e.Position+new V(0,2));Assert.AreEqual(1,e.Health);c.Close();
        }
    }
}
