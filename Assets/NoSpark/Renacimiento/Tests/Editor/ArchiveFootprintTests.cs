using System.Collections.Generic;
using System.Linq;
using NoSpark.Renacimiento.Unity;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class ArchiveFootprintTests
    {
        const string Reading = WorldGraph.EchoDepot;
        const string Distribution = WorldGraph.DistributionRoom;
        const float Radius = .3125f;

        [TestCase(Reading, 2, 6)]
        [TestCase(Distribution, 3, 22)]
        public void CampaignDoorsAndActorsHaveClearFloor(string room, int doors, int walls)
        {
            var footprint = WorldGraph.ArchiveFootprint(room);
            var graph = WorldGraph.ArchiveRunConnections;
            Assert.IsTrue(WorldGraph.ValidateArchiveRun());
            Assert.AreEqual(26,WorldGraph.ArchiveRunSpaces.Length);
            Assert.AreEqual(70,graph.Length);
            Assert.IsTrue(graph.All(edge=>graph.Count(reverse=>reverse.From==edge.To && reverse.To==edge.From)==1));
            Assert.AreEqual(walls,footprint.Perimeter.Count);
            V cutout = room == Reading ? new V(-6,-4) : new V(5,5);
            Assert.IsTrue(footprint.Bounds.Contains(cutout));
            Assert.IsFalse(footprint.Contains(cutout,Radius));

            var physics = new TestPhysics();
            var combat = new CombatWorld(physics,null,true,NeedleKind.Thrown,PulseForm.Original,
                footprint.Entry,space:room,foundry:true,archiveRun:true,expedition:true);
            try
            {
                Assert.AreSame(footprint,combat.Footprint);
                var outgoing = graph.Where(edge=>edge.From==room).ToArray();
                Assert.AreEqual(doors,outgoing.Length);
                foreach (var edge in outgoing)
                {
                    V normal = edge.To == WorldGraph.EchoWorkshop ? V.right :
                        edge.To == WorldGraph.DispatchDock ? -V.right :
                        new V(0,edge.To == WorldGraph.DispatchWalk ? -1 : 1);
                    Assert.AreEqual(normal,WorldGraph.DoorInward(edge),edge.Id);
                    Assert.Less(V.Distance(edge.Threshold+normal*1.3f,edge.Door),.001f,edge.Id);
                    Assert.IsFalse(footprint.Contains(edge.Threshold-normal*.05f),edge.Id);
                    AssertFree(WorldGraph.DoorArrival(edge),Radius,combat,edge.Id);
                }
                AssertFree(footprint.Entry,Radius,combat,"Continuar");
                CollectionAssert.AreEquivalent(new[]{EnemyRole.CableWinch,EnemyRole.CrossShuttle},
                    combat.Enemies.Select(enemy=>enemy.Role));
                foreach (var enemy in combat.Enemies)
                    AssertFree(enemy.Position,enemy.Radius,combat,enemy.Id);
                if (room==Distribution)
                    AssertFree(GameSession.DistributionTable,Radius,combat,"Mesa de distribución");
            }
            finally { combat.Close(); }
        }

        static void AssertFree(V p, float radius, CombatWorld combat, string label)
        {
            Assert.IsTrue(combat.Footprint.Contains(p,radius),label);
            Assert.IsFalse(combat.Room.Solids.Any(box=>box.Contains(p,radius)),label);
            Assert.IsFalse(combat.ExpeditionCover.footprint.Contains(p,radius),label);
        }

        [TestCase(Reading)]
        [TestCase(Distribution)]
        public void MovementCrossesFloorSeamsAndTheConcaveWallStopsBodiesAndProjectiles(string room)
        {
            var root = new GameObject("Perímetro irregular QA");
            var footprint = WorldGraph.ArchiveFootprint(room);
            var physics = new UnityPhysics(null,root.transform);
            var trace = new List<string>();
            V origin = room==Reading ? new V(-5,-1.45f) : new V(-5.8f,-5);
            var combat = new CombatWorld(physics,(kind,detail,execution,amount)=>trace.Add(kind),
                true,NeedleKind.Thrown,PulseForm.Original,origin,
                space:room,foundry:true,archiveRun:true,expedition:true);
            try
            {
                foreach (var box in footprint.Perimeter.Select(edge=>edge.Wall)
                    .Concat(combat.Room.Solids).Append(combat.ExpeditionCover.footprint))
                {
                    var wall = new GameObject("Sólido QA");
                    wall.transform.SetParent(root.transform);
                    wall.transform.position = UnityPhysics.ToUnity(RoomFootprints.Center(box));
                    wall.AddComponent<BoxCollider2D>().size = UnityPhysics.ToUnity(RoomFootprints.Size(box));
                    wall.AddComponent<SolidTag>();
                }
                Physics2D.SyncTransforms();

                V[] arms = room==Reading
                    ? new[]{new V(1.3f,-1.45f),new V(1.3f,-5.65f)}
                    : new[]{new V(-5.8f,0),new V(-2.25f,0),new V(-2.25f,-1.45f),
                        new V(7,-1.45f),new V(-2.25f,-1.45f),new V(-2.25f,0),
                        new V(-5.8f,0),new V(-5.8f,5)};
                foreach (V point in arms)
                {
                    V start = combat.Player.Position;
                    V landing = physics.Move(start,Radius,point-start);
                    Assert.Less(V.Distance(landing,point),.03f,room);
                    combat.Player.Position=landing;
                }

                V corner = room==Reading ? new V(-2.8f,-1.85f) : new V(-2.1f,-.14f);
                V outside = room==Reading ? new V(-4,-4) : new V(-.3f,.45f);
                Assert.IsTrue(footprint.Contains(physics.Move(corner,Radius,outside-corner),Radius-.025f));
                Assert.IsFalse(physics.Visible(corner,outside));
                // Isolate the projectile sweep from the actors, while using the
                // normal combat step so the player can actually fire.
                foreach (var enemy in combat.Enemies) enemy.Health=0;
                combat.Player.Position = corner;
                V aim = (outside-corner).normalized;
                for (int tick=0;tick<85 && !trace.Contains("projectile.cover");tick++)
                    combat.Step(.02f,new FrameInput { Aim=aim, Fire=true });
                Assert.Contains("projectile.cover",trace);
                Assert.IsFalse(combat.Projectiles.Any(shot=>shot.Own && !footprint.Contains(shot.Position)));
            }
            finally
            {
                combat.Close();
                Object.DestroyImmediate(root);
            }
        }
    }
}
