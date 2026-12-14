using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using NoSpark.Renacimiento.Geometry5E;

namespace NoSpark.Renacimiento.Geometry5E.Tests
{
    public sealed class CorridorTests
    {
        GameObject root;
        CorridorPractice practice;
        readonly List<(string kind,string detail)> events = new List<(string,string)>();

        [SetUp] public void Open()
        {
            root = new GameObject("Prueba aislada del perímetro");
            events.Clear();
            practice = new CorridorPractice(root.transform,(kind,detail,execution,amount) => events.Add((kind,detail)));
        }

        [TearDown] public void Close()
        {
            practice?.Dispose();
            if(root) Object.DestroyImmediate(root);
        }

        [Test]
        public void FloorAndTwoOpeningsAreContinuousAndLeaveRoomForTheActor()
        {
            var g=practice.Geometry;
            Assert.AreEqual(new V(26,7),CorridorGeometry.Size(g.Floor));
            Assert.AreEqual(3,g.Floors.Count);
            Assert.AreEqual(12,g.Walls.Count);
            foreach (int side in new[] { 0,1 })
            {
                practice.Begin(side);
                var entry=g.Entrances[side];
                var body=practice.Combat.Player;
                Assert.AreEqual(side==0 ? V.right : -V.right,entry.Inward);
                Assert.AreEqual(entry.Arrival,body.Position);
                Assert.IsTrue(g.Floor.Contains(entry.Arrival,-body.Radius));
                Assert.IsFalse(g.Walls.Any(w=>w.Contains(entry.Arrival,body.Radius)));
                Assert.IsFalse(g.Walls.Any(w=>w.Contains(entry.Threshold,body.Radius)));
                Assert.IsNull(practice.Physics.SolidEntry(entry.Arrival,entry.Threshold-entry.Inward,body.Radius));
                Assert.IsTrue(practice.Physics.SolidEntry(entry.Arrival,entry.Threshold-entry.Inward*3,body.Radius).HasValue);
            }
        }

        [TestCase(0)]
        [TestCase(1)]
        public void OrdinaryMovementTraversesBothMouthsAndTheWallsStopPerpendicularMotion(int side)
        {
            practice.Begin(side);
            var c=practice.Combat;
            var entry=practice.Geometry.Entrances[side];
            var other=practice.Geometry.Entrances[1-side];
            V start=c.Player.Position;
            for(int i=0;i<17;i++)c.Step(.02f,new FrameInput { Move=-entry.Inward },true);
            Assert.Greater(V.Dot(c.Player.Position-entry.Threshold,-entry.Inward),.5f);
            for(int i=0;i<325;i++)c.Step(.02f,new FrameInput { Move=entry.Inward },true);
            Assert.Greater(V.Dot(c.Player.Position-other.Threshold,-other.Inward),.9f);
            Assert.Less(V.Distance(c.Player.Position,other.Threshold),1.8f);
            // Return to the center before testing both long walls.
            for(int i=0;i<141;i++)c.Step(.02f,new FrameInput { Move=-entry.Inward },true);
            Assert.Less(System.Math.Abs(c.Player.Position.x),3);
            Assert.Greater(V.Distance(c.Player.Position,start),8);
            for(int i=0;i<55;i++)c.Step(.02f,new FrameInput { Move=new V(0,1) },true);
            Assert.That(c.Player.Position.y,Is.EqualTo(3.5f-c.Player.Radius-.01f).Within(.025f));
            for(int i=0;i<95;i++)c.Step(.02f,new FrameInput { Move=new V(0,-1) },true);
            Assert.That(c.Player.Position.y,Is.EqualTo(-3.5f+c.Player.Radius+.01f).Within(.025f));
        }

        [Test]
        public void OriginalShuttleDetectsFiresMovesAndCanBeDefeatedUsingTheNeedle()
        {
            practice.Begin(1);
            var c=practice.Combat;
            var enemy=practice.Enemy;
            Assert.AreEqual(1,c.Enemies.Count);
            Assert.AreEqual(EnemyRole.Shuttle,enemy.Role);
            Assert.AreEqual(48,enemy.Health);
            Assert.AreEqual(new V(6,1),enemy.Position);
            for(int i=0;i<230&&!c.Projectiles.Any(p=>p.Team==Team.Enemy);i++)c.Step(.02f,default);
            Assert.IsTrue(events.Contains(("enemy.warning",CorridorPractice.EnemyId)));
            Assert.IsTrue(c.Projectiles.Any(p=>p.Team==Team.Enemy && p.Damage==10));
            V start=c.Player.Position;
            c.Step(.02f,new FrameInput { Move=new V(0,1), Dodge=true });
            for(int i=0;i<42;i++)c.Step(.02f,default);
            Assert.IsTrue(events.Any(e=>e.kind=="dodge.accepted"));
            Assert.Greater(c.Player.Position.y-start.y,1.45f);
            Assert.Less(V.Distance(c.Player.Position,start),1.55f);
            Assert.Greater(V.Distance(enemy.Position,new V(6,1)),.5f);
            Assert.AreEqual(100,c.Integrity.Value);

            for(int i=0;i<480&&!c.Completed&&!c.Defeated;i++)
            {
                V offset=enemy.Position-c.Player.Position;
                V direction=offset.normalized;
                c.Step(.02f,new FrameInput { Aim=direction, Fire=true, Move=offset.magnitude>2.8f ? direction : V.zero });
            }
            Assert.IsTrue(c.Completed,"La distancia, el muro y la cadencia originales deben permitir resolver el encuentro.");
            Assert.IsFalse(c.Defeated);
            Assert.IsTrue(events.Contains(("enemy.defeated",CorridorPractice.EnemyId)));
        }

        [Test]
        public void TheWallsOccludeAndStopActualProjectiles()
        {
            practice.Begin(1);
            var c=practice.Combat;
            var start=c.Player.Position;
            Assert.IsFalse(practice.Physics.Visible(start,start+new V(0,5)));
            for(int i=0;i<90&&!events.Any(e=>e.kind=="projectile.cover");i++)
                c.Step(.02f,new FrameInput { Aim=new V(0,1), Fire=true });
            Assert.IsTrue(events.Any(e=>e.kind=="projectile.cover" && e.detail=="solid"));
            Assert.IsFalse(c.Projectiles.Any(p=>p.Own&&p.Position.y>3.5f));
        }

        [TestCase(1280,720)]
        [TestCase(1366,768)]
        [TestCase(1024,768)]
        public void CameraAndBothMapScalesKeepTheSameContourThresholdsAndActor(int width,int height)
        {
            var g=practice.Geometry;
            float ortho=g.CameraSize((float)width/height);
            Assert.Less(g.Bounds.xMax,ortho*width/height);
            Assert.Less(g.Bounds.yMax,ortho);
            var large=new Rect(20,30,840,213);
            var mini=new Rect(15,2,282,68);
            foreach (var entry in g.Entrances)
            {
                var p=g.MapPoint(large,entry.Threshold);
                var q=g.MapPoint(mini,entry.Threshold);
                float a=(p.x-g.MapBox(large,g.Bounds).xMin)/g.MapBox(large,g.Bounds).width;
                float b=(q.x-g.MapBox(mini,g.Bounds).xMin)/g.MapBox(mini,g.Bounds).width;
                Assert.That(a,Is.EqualTo(b).Within(.00001f));
                Assert.IsTrue(g.MapBox(large,g.Bounds).Contains(p));
                Assert.IsTrue(g.MapBox(mini,g.Floor).Contains(g.MapPoint(mini,entry.Arrival)));
            }
            Assert.AreEqual(26f/7f,g.MapBox(large,g.Floor).width/g.MapBox(large,g.Floor).height,.00001f);
        }
    }
}
