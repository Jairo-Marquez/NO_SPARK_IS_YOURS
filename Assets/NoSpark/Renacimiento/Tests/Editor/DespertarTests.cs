using System;
using System.Collections.Generic;
using NUnit.Framework;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class DespertarTests
    {
        [TestCase("D:/Unity/OperacionForja/F03.1/ReviewRuns/editor-prior")]
        [TestCase("D:/Unity/OperacionForja/F03.1/ReviewRuns/f04-test-prior")]
        public void EditionRejectsForeignCampaignBeforeStorage(string path)
        {Assert.Throws<ArgumentException>(()=>Unity.ReviewStorageBootstrap.ValidateDespertarCampaign(path));}
        [TestCase("D:/Unity/OperacionForja/F03.1/ReviewRuns/despertar-review-new")]
        [TestCase("D:/Unity/OperacionForja/F03.1/ReviewRuns/despertar-qa-new")]
        public void EditionAcceptsOwnPurposeWithoutChangingReviewRoot(string path)
        {Assert.DoesNotThrow(()=>Unity.ReviewStorageBootstrap.ValidateDespertarCampaign(path));}
        static CombatWorld World(TestPhysics p=null,string space=WorldGraph.Regulator,Action<string,string,long,float> log=null)
            =>new CombatWorld(p??new TestPhysics(),log,false,NeedleKind.Thrown,PulseForm.Original,new V(-3,0),despertar:true,space:space);
        [Test] public void MarkerLocksVisibleGroundAndMovingOutAvoidsDamage()
        {
            var w=World();var e=w.Enemies[0];foreach(var other in w.Enemies)other.Recovery=100;
            e.Recovery=0;w.Step(.01f,default);Assert.AreEqual(1,e.AttackState);V point=e.AttackPoint;
            w.Step(.8f,new FrameInput{Move=new V(0,-1)});Assert.AreEqual(point.x,e.AttackPoint.x);Assert.AreEqual(point.y,e.AttackPoint.y);
            w.Step(.2f,default);Assert.AreEqual(100,w.Integrity.Value);Assert.AreEqual(0,e.AttackState);Assert.Greater(e.Recovery,2);w.Close();
        }
        [Test] public void RusherWarnsLocksDirectionAndPulseCanInterruptCharge()
        {
            var w=World();foreach(var e in w.Enemies)e.Recovery=100;var rush=w.Enemies[1];rush.Recovery=0;
            w.Player.Position=rush.Position+new V(3,0);w.Step(.01f,default);Assert.AreEqual(1,rush.AttackState);Assert.AreEqual(.85f,rush.AttackRemaining,.02f);
            w.Step(.86f,default);Assert.AreEqual(2,rush.AttackState);V direction=rush.Aim;
            Assert.IsTrue(rush.Interrupt());Assert.AreEqual(0,rush.AttackState);Assert.AreEqual(1.6f,rush.Recovery,.01f);Assert.AreEqual(direction.x,rush.Aim.x);w.Close();
        }
        [Test] public void RusherSolidClipsChargeAndNeverHitsThroughWall()
        {
            var p=new TestPhysics();p.Walls.Add(new Influence(new V(0,-2.7f),V.right,.3f,4));var w=World(p);
            var e=w.Enemies[1];foreach(var other in w.Enemies)other.Recovery=100;
            w.Player.Position=new V(2,-2.7f);e.Aim=V.right;e.AttackState=2;e.AttackRemaining=.55f;
            w.Step(.55f,default);Assert.Less(e.Position.x,0);Assert.AreEqual(100,w.Integrity.Value);Assert.AreEqual(0,e.AttackState);w.Close();
        }
        [Test] public void BothCompositionsDifferAndOriginalAndId01RemainAvailable()
        {
            var a=new CombatWorld(new TestPhysics(),null,false,NeedleKind.Close,PulseForm.Original,V.zero);
            var id=new CombatWorld(new TestPhysics(),null,false,NeedleKind.Close,PulseForm.Original,V.zero,true);
            var entry=World(space:StableIds.Encounter);var air=World();
            Assert.AreEqual(2,a.Enemies.Count);Assert.AreEqual(3,id.Enemies.Count);Assert.AreEqual(-2.7f,a.Enemies[0].Position.x);
            Assert.IsTrue(entry.Enemies.TrueForAll(e=>e.Role==EnemyRole.Standard));Assert.AreEqual(EnemyRole.Marker,air.Enemies[0].Role);Assert.AreEqual(EnemyRole.Rusher,air.Enemies[1].Role);
            Assert.AreEqual(NeedleTuning.Damage(NeedleKind.Thrown),20);Assert.AreEqual(HeartAuthority.CooldownTime,2);
            a.Close();id.Close();entry.Close();air.Close();
        }
    }
}
