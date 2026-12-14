using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
using NUnit.Framework;
using UnityEngine;
using Object=UnityEngine.Object;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class RenacerCustodioTests : ReviewTestScope
    {
        const string Dock=WorldGraph.DispatchDock;

        static CombatWorld Arena(IWorldPhysics physics, List<string> events=null,bool edition=true,
            string room=Dock) => new CombatWorld(physics,(kind,detail,execution,amount)=>events?.Add(kind),
            false,NeedleKind.Thrown,PulseForm.Original,new V(-10.94f,0),space:room,foundry:true,
            expedition:true,tramaFoundry:true,archiveRun:true,repartoEdition:true,renacerExpansion:true,dockBoss:edition);

        static void Until(CombatWorld world,CustodioAction action,float seconds=8)
        {
            for (int i=0;i<seconds*100 && world.CustodioState!=action;i++) world.Step(.01f,default);
            Assert.That(world.CustodioState,Is.EqualTo(action));
        }

        [Test]
        public void BossReplacesOnlyTheDockProwler()
        {
            var current=Arena(new TestPhysics());
            Assert.That(current.Enemies.Single(),Is.SameAs(current.Custodio));
            Assert.That(Arena(new TestPhysics(),edition:false).Enemies.Single().Id,Is.EqualTo(CombatWorld.DispatchProwler));
            var returnRoom=Arena(new TestPhysics(),room:WorldGraph.ReturnSluice);
            Assert.That(returnRoom.Custodio,Is.Null);
            Assert.That(returnRoom.Enemies.Any(e=>e.Id==CombatWorld.DispatchProwler),Is.True);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RopeWarnsLockedSegmentThenStrikesOnlyThatSegment(bool move)
        {
            var trace=new List<string>();
            var world=Arena(new TestPhysics(),trace);
            world.Player.Position=new V(-6,-1.3f);
            Until(world,CustodioAction.RopeWarning);
            V locked=world.CustodioRopeEnd;
            world.Player.Position=V.Lerp(world.CustodioRopeStart,locked,.55f);
            if (move) world.Step(.30f,new FrameInput{Move=V.Perpendicular(world.Custodio.Aim)});
            Assert.That(V.Distance(locked,world.CustodioRopeEnd),Is.Zero);
            Assert.That(world.Integrity.Value,Is.EqualTo(100));
            Until(world,CustodioAction.RopeStrike);
            Assert.That(world.Integrity.Value,Is.EqualTo(move?100:88));
            Until(world,CustodioAction.Walk);
            Assert.That(trace,Does.Contain("custodio.open"));
        }

        [Test]
        public void ThresholdIsClampedOnceAndPhaseTwoUsesNormalDamage()
        {
            var world=Arena(new TestPhysics());
            Until(world,CustodioAction.Walk);
            world.Step(.80f,default);
            V before=world.Custodio.Position;
            world.DamageEnemy(world.Custodio,150);
            world.DamageEnemy(world.Custodio,150);
            Assert.That(world.Custodio.Health,Is.EqualTo(80));
            Assert.That(world.CustodioState,Is.EqualTo(CustodioAction.Release));
            Until(world,CustodioAction.HaulWarning);
            Assert.That(world.Custodio.Position.x,Is.GreaterThan(before.x));
            world.DamageEnemy(world.Custodio,20);
            Assert.That(world.Custodio.Health,Is.EqualTo(60));
            Assert.That(world.CustodioSecondPhase,Is.True);
        }

        [Test]
        public void HaulSweepsOneHitAndVictoryClosesPendingShots()
        {
            var facts=new List<string>();
            var world=Arena(new TestPhysics(),facts);
            world.DamageEnemy(world.Custodio,80);
            Until(world,CustodioAction.HaulWarning);
            world.Player.Position=new V(1,-2.85f);
            Until(world,CustodioAction.Haul);
            Assert.That(world.Integrity.Value,Is.EqualTo(100));
            Until(world,CustodioAction.Arrival);
            Assert.That(world.Integrity.Value,Is.EqualTo(86));
            Assert.That(facts.Count(x=>x=="custodio.haul.contact"),Is.EqualTo(1));
            var pending=world.Spawn(new V(2,-2.85f),-V.right,3,5,10,Team.Enemy,false);
            world.DamageEnemy(world.Custodio,80);
            Assert.That(world.CustodioState,Is.EqualTo(CustodioAction.Fallen));
            Assert.That(world.Completed,Is.True);
            Assert.That(pending.Active,Is.False);
        }

        [Test]
        public void AuthoredCrossingRemainsFreeInUnityPhysics()
        {
            var root=new GameObject("R18 synthetic dock");
            try
            {
                var physics=new UnityPhysics(null,root.transform);
                var world=Arena(physics);
                foreach (Box box in world.Room.Solids.Append(world.ExpeditionCover.footprint))
                {
                    var item=new GameObject("Dock collider");
                    item.transform.SetParent(root.transform);
                    item.transform.position=UnityPhysics.ToUnity(RoomFootprints.Center(box));
                    item.AddComponent<BoxCollider2D>().size=UnityPhysics.ToUnity(RoomFootprints.Size(box));
                    item.AddComponent<SolidTag>();
                }
                Physics2D.SyncTransforms();
                for (int i=1;i<CombatWorld.CustodioPathCount;i++)
                    Assert.That(physics.SolidEntry(CombatWorld.CustodioPathPoint(i-1),
                        CombatWorld.CustodioPathPoint(i),CombatWorld.CustodioRadius),Is.Null,i.ToString());
                Until(world,CustodioAction.Arrival,12);
                Assert.That(world.Custodio.Position.x,Is.EqualTo(4.9f).Within(.04f));
            }
            finally { Object.DestroyImmediate(root); }
        }

        static SaveData Seed(bool cleared)
        {
            var d=FoundryExpeditionReview.InitialSnapshot(airRestored:true);
            d.Content=WorldGraph.ArchiveRunContent;
            d.ExpeditionCount=d.Temporary.ExpeditionNumber=1;
            d.Temporary.Space=d.Checkpoint=Dock;
            d.Temporary.EncounterCleared=cleared;
            d.FirstDeliveryStarted=d.FirstDeliveryClosed=true;
            d.ClearedSpaces=new[]{StableIds.Encounter,WorldGraph.FoundryStore,WorldGraph.FoundryPressure,
                WorldGraph.FoundryOvens,WorldGraph.FoundryRegulation,WorldGraph.FoundryMain,WorldGraph.Canal,
                WorldGraph.Beds,WorldGraph.Head,WorldGraph.EchoTurns,WorldGraph.EchoDepot,WorldGraph.FirstDeliveryHall,
                WorldGraph.FirstDeliveryAntechamber,WorldGraph.DistributionRoom};
            if (cleared) d.ClearedSpaces=d.ClearedSpaces.Append(Dock).ToArray();
            d.DiscoveredSpaces=d.DiscoveredSpaces.Concat(d.ClearedSpaces).Concat(new[]{WorldGraph.Delivery,
                WorldGraph.EchoWorkshop,Dock}).Distinct().ToArray();
            d.Restorations=d.Restorations.Concat(new[]{WorldGraph.Draft,WorldGraph.Circuit,WorldGraph.Heat,
                WorldGraph.ExpeditionCeramic,WorldGraph.TesaRepair,WorldGraph.CanalFlow,WorldGraph.Irrigation,
                WorldGraph.ArchiveDone,WorldGraph.DistributionRestored}).ToArray();
            d.UnlockedRoutes=d.UnlockedRoutes.Concat(new[]{WorldGraph.OvenRoute,WorldGraph.MainRoute,
                WorldGraph.InternalShortcut,WorldGraph.FoundryShortcut}).ToArray();
            return d;
        }

        static GameSession Open(string path) => new GameSession(new TestPhysics(),new FixtureRepository(path),
            expedition:true,tramaFoundry:true,downstream:true,archiveRun:true,renacerExpansion:true,
            deliveryEdition:true,brassArchiveEdition:true,dockBoss:true);

        [TestCase(true)]
        [TestCase(false)]
        public void ReopenedProfileKeepsClearSeparateFromDelivery(bool previouslyCleared)
        {
            string path=Path.Combine(FixtureRepository.AllowedRoot,"muelle-"+Guid.NewGuid().ToString("N"));
            using (var repo=new FixtureRepository(path)) repo.Commit(Seed(previouslyCleared),0);
            using (var start=Open(path))
            {
                if (!previouslyCleared)
                {
                    start.Combat.DamageEnemy(start.Combat.Custodio,160);
                    for (int i=0;i<130;i++) start.Step(.01f,default);
                    start.Combat.DamageEnemy(start.Combat.Custodio,80);
                    start.Step(.02f,default);
                }
                Assert.That(start.DispatchReceiverAvailable,Is.True);
                Assert.That(start.DispatchComplete,Is.False);
            }
            using (var continued=Open(path))
            {
                Assert.That(continued.Combat.Custodio,Is.Null);
                Assert.That(continued.State.Schema,Is.EqualTo(2));
                Assert.That(continued.DispatchComplete,Is.False);
                continued.Combat.Player.Position=GameSession.DispatchReceiver;
                Assert.That(continued.Interact(),Is.True);
                Assert.That(continued.DispatchComplete,Is.True);
            }
            using var delivered=Open(path);
            Assert.That(delivered.DispatchComplete,Is.True);
            Assert.That(delivered.DispatchReceiverAvailable,Is.False);
            Assert.That(delivered.RouteOpen(delivered.Connections.Single(c=>c.From==Dock && c.To==WorldGraph.ReturnWorkshop)),Is.True);
        }

        [Test]
        public void AtlasAndAlignedMusicAreImportable()
        {
            const string folder="NoSpark/Renacimiento/RenacerR18/";
            var ship=Resources.Load<Texture2D>(folder+"custodio");
            Assert.That(ship,Is.Not.Null);
            Assert.That((ship.width,ship.height),Is.EqualTo((3072,512)));
            var first=Resources.Load<AudioClip>(folder+"r18_amarre");
            var second=Resources.Load<AudioClip>(folder+"r18_arrastre");
            Assert.That(first,Is.Not.Null);
            Assert.That(second,Is.Not.Null);
            Assert.That(first.samples,Is.EqualTo(second.samples));
            Assert.That(first.frequency,Is.EqualTo(48000));
        }
    }
}
