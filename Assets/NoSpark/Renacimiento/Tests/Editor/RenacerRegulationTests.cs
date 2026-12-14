using System.Collections.Generic;
using System.Linq;
using NoSpark.Renacimiento.Unity;
using NUnit.Framework;
using UnityEngine;
using Object=UnityEngine.Object;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class RenacerRegulationTests
    {
        sealed class Stage : IWorldPhysics,IProjectileSurfacePhysics,IRegulationEncounter
        {
            readonly UnityPhysics physics;
            public Stage(Transform root,bool enabled) { physics=new UnityPhysics(null,root); RegulationEncounterEnabled=enabled; }
            public bool RegulationEncounterEnabled { get; }
            public V Move(V at,float radius,V delta)=>physics.Move(at,radius,delta);
            public float? SolidEntry(V a,V b,float r)=>physics.SolidEntry(a,b,r);
            public bool Visible(V a,V b)=>physics.Visible(a,b);
            public bool ReceiverVisible(V a,V b,bool cart)=>Visible(a,b);
            public void SetCart(V at,V size) { }
            public SolidSurfaceContact? ProjectileSolidEntry(V a,V b,float r,SolidSurfaceContact? departure=null)
                =>physics.ProjectileSolidEntry(a,b,r,departure);
        }

        static CombatWorld Open(Stage stage,V at, List<(string kind,string actor,float amount)> facts=null) =>
            new CombatWorld(stage,(kind,actor,execution,amount)=>facts?.Add((kind,actor,amount)),false,
                NeedleKind.Thrown,PulseForm.Original,at,space:WorldGraph.FoundryRegulation,foundry:true,
                tramaFoundry:true,archiveRun:true,expedition:true,renacerExpansion:true);

        static void Solids(Transform parent,CombatWorld world)
        {
            foreach(Box box in world.Room.Solids.Append(world.ExpeditionCover.footprint))
            {
                var part=new GameObject("Sólido de Regulación");
                part.transform.SetParent(parent);
                part.transform.position=UnityPhysics.ToUnity(RoomFootprints.Center(box));
                part.AddComponent<BoxCollider2D>().size=UnityPhysics.ToUnity(RoomFootprints.Size(box));
                part.AddComponent<SolidTag>();
            }
            Physics2D.SyncTransforms();
        }

        [Test]
        public void RegulationKeepsItsExistingRosterHealthSolidsAndDoors()
        {
            var root=new GameObject("Regulación R16 sintética");
            try
            {
                var old=Open(new Stage(root.transform,false),new V(-11,0));
                var world=Open(new Stage(root.transform,true),new V(-11,0));
                Assert.That(world.RegulationEncounter,Is.True);
                Assert.That(old.RegulationEncounter,Is.False);
                CollectionAssert.AreEquivalent(old.Enemies.Select(e=>(e.Id,e.Role,e.Health,e.Radius)),
                    world.Enemies.Select(e=>(e.Id,e.Role,e.Health,e.Radius)));
                Assert.That(world.Room,Is.SameAs(old.Room));
                Assert.That(world.Enemies[0].Role,Is.EqualTo(EnemyRole.CinderPress));
                Assert.That(world.Enemies[1].Position.y,Is.GreaterThan(2));
                Assert.That(world.Enemies[2].Position.y,Is.LessThan(0));
                foreach(var edge in WorldGraph.ArchiveRunConnections.Where(e=>e.From==WorldGraph.FoundryRegulation))
                    Assert.That(world.Room.Solids.Any(box=>box.Contains(WorldGraph.DoorArrival(edge),Combatant.PlayerRadius)),Is.False,edge.Id);
                old.Close();
                world.Close();
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void TelegraphLocksEvasionAndOpeningAreAvailableToTheInitialNeedle()
        {
            var root=new GameObject("Regulación R16 física");
            try
            {
                var facts=new List<(string kind,string actor,float amount)>();
                var world=Open(new Stage(root.transform,true), new V(-3.68f,.55f),facts);
                Solids(root.transform,world);
                var press=world.Enemies[0];
                for(int i=0;i<90 && press.AttackState!=1;i++) world.Step(.01f,default);
                Assert.That(press.AttackState,Is.EqualTo(1));
                V aim=press.Aim;
                V landing=world.RenacerRushEnd(press);
                for(int i=0;i<38;i++) world.Step(.01f,new FrameInput{Move=new V(0,1)});
                Assert.That(press.Aim,Is.EqualTo(aim));
                Assert.That(world.RenacerRushEnd(press),Is.EqualTo(landing));
                for(int i=0;i<140 && press.AttackState!=3;i++) world.Step(.01f,default);
                Assert.That(press.AttackState,Is.EqualTo(3));
                Assert.That(world.Integrity.Value,Is.EqualTo(100));
                V attack=(press.Position-world.Player.Position).normalized;
                world.Step(.14f,new FrameInput{Aim=attack,Fire=true});
                for(int i=0;i<32;i++) world.Step(.01f,default);
                Assert.That(facts.Any(f=>f.kind=="r04.press.charge" && f.actor==press.Id),Is.True);
                Assert.That(facts.Any(f=>f.kind=="enemy.opening" && f.actor==press.Id),Is.True);
                Assert.That(press.Health,Is.EqualTo(20));
                world.Close();
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
