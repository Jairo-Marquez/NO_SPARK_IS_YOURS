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
    public sealed class RenacerCasaTurnosTests : ReviewTestScope
    {
        const string Room=WorldGraph.EchoTurns;
        const string Lector="fichas.turnos.lector", Serie="fichas.turnos.serie";
        static readonly V West=new V(-4.55f,-.4f), East=new V(7.4f,.8f);

        sealed class Stage : IWorldPhysics,IProjectileSurfacePhysics,IAdvancedEcho,IAdvancedRicochet,ICasaTurnos
        {
            internal readonly UnityPhysics Solids;
            public Stage(Transform root) => Solids=new UnityPhysics(null,root);
            public bool CasaTurnosEnabled => true;
            public bool DoubleEchoEnabled => true;
            public bool RicochetSweepEnabled => true;
            public V Move(V at,float radius,V delta) => Solids.Move(at,radius,delta);
            public float? SolidEntry(V a,V b,float radius) => Solids.SolidEntry(a,b,radius);
            public bool Visible(V a,V b) => Solids.Visible(a,b);
            public bool ReceiverVisible(V a,V b,bool cart) => Visible(a,b);
            public void SetCart(V a,V b) { }
            public SolidSurfaceContact? ProjectileSolidEntry(V a,V b,float r,SolidSurfaceContact? departure=null)
                => Solids.ProjectileSolidEntry(a,b,r,departure);
        }

        GameObject root;
        Stage physics;
        CombatWorld world;
        readonly List<(string kind,string detail,long execution,float amount)> trace=new();

        [SetUp] public void Setup()
        {
            root=new GameObject("R15 - colisiones de la sala real");
            physics=new Stage(root.transform);
            trace.Clear();
        }
        [TearDown] public void Shutdown()
        {
            world?.Close();
            Object.DestroyImmediate(root);
        }

        void Colliders(CombatWorld combat)
        {
            foreach(Box box in combat.Room.Solids.Append(combat.ExpeditionCover.footprint))
            {
                var wall=new GameObject("Mueble");
                wall.transform.SetParent(root.transform);
                wall.transform.position=UnityPhysics.ToUnity(RoomFootprints.Center(box));
                wall.AddComponent<BoxCollider2D>().size=UnityPhysics.ToUnity(RoomFootprints.Size(box));
                wall.AddComponent<SolidTag>();
            }
            Physics2D.SyncTransforms();
        }

        CombatWorld Open(V at)
        {
            world=new CombatWorld(physics,(a,b,c,d)=>trace.Add((a,b,c,d)),false,NeedleKind.Thrown,
                PulseForm.Original,at,space:Room,foundry:true,tramaFoundry:true,archiveRun:true,
                expedition:true,surfaceRicochet:true,brassArchive:true);
            Assert.That(world.CasaTurnos,Is.True);
            Assert.That(world.Enemies.Count,Is.EqualTo(4));
            Colliders(world);
            return world;
        }

        void Shot(V heading,int steps)
        {
            world.Step(.14f,new FrameInput{ Aim=heading,Fire=true });
            for(int i=0;i<steps;i++) world.Step(.01f,default);
        }
        Combatant Actor(string id)=>world.Enemies.Single(e=>e.Id==id);

        [TestCase(false)]
        [TestCase(true)]
        public void WestBankPiercesThenReflectsAndDamagesTheThirdAuthoredActor(bool twin)
        {
            Open(West);
            world.ConfigureExpedition(twin,true,true,false,false,twin,true);
            var direction=V.Rotate(V.right,twin?23:30);
            Shot(direction,78);
            Assert.That(trace.Any(f=>f.kind=="projectile.pierce" && f.detail=="fichas.turnos.giro"),Is.True);
            Assert.That(trace.Any(f=>f.kind=="projectile.bounce"),Is.True);
            Assert.That(trace.Count(f=>f.kind=="ricochet.sweep" && f.detail==Lector),Is.EqualTo(1));
            Assert.That(trace.Any(f=>f.kind=="ricochet.sweep.hit" && f.detail==Serie),Is.True);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EastCorridorJoinsTwoCentersAndHitsBothOnce(bool sweep)
        {
            Open(East);
            world.ConfigureExpedition(true,sweep,sweep,false,false,true,sweep);
            V aim=((Actor(Lector).Position-East).normalized+(Actor(Serie).Position-East).normalized).normalized;
            Shot(aim,158);
            Assert.That(trace.Count(f=>f.kind=="echo.paired"),Is.EqualTo(1));
            Assert.That(trace.Count(f=>f.kind=="echo.double.pulsed"),Is.EqualTo(1));
            var overlap=trace.Where(f=>f.kind=="enemy.damage" && f.amount==24).Select(f=>f.detail).ToArray();
            CollectionAssert.AreEquivalent(new[]{Lector,Serie},overlap);
            Assert.That(trace.Any(f=>f.kind=="ricochet.sweep"),Is.False);
        }

        [Test]
        public void WestAndEastHaveTwoWalkableApproachesWithPhysicalOcclusion()
        {
            Open(West);
            const float radius=.34375f;
            foreach(V[] path in new[] {
                new[]{new V(-9,.65f),new V(-8,1.54f),new V(8,1.54f),new V(9,.65f)},
                new[]{new V(-9,-4.67f),new V(8,-4.67f),new V(9,.65f)} })
            {
                V here=new V(-10.38f,0);
                foreach(V stop in path)
                {
                    V there=physics.Move(here,radius,stop-here);
                    Assert.That(V.Distance(there,stop),Is.LessThan(.075f),stop.ToString());
                    here=there;
                }
            }
            Assert.That(physics.Visible(new V(2,4.15f),Actor(Lector).Position),Is.False);
            Assert.That(physics.Visible(East,Actor(Lector).Position),Is.True);
            foreach(var edge in WorldGraph.ArchiveRunConnections.Where(e=>e.From==Room))
                Assert.That(world.Room.Solids.Any(b=>b.Contains(WorldGraph.DoorArrival(edge),radius)),Is.False,edge.Id);
        }

        static SaveData Seed(string space,bool equipped)
        {
            var s=FoundryExpeditionReview.InitialSnapshot(trama:true,airRestored:true);
            s.Content=space==WorldGraph.FoundryEntry?WorldGraph.DownstreamContent:WorldGraph.ArchiveRunContent;
            s.ExpeditionCount=s.Temporary.ExpeditionNumber=2;
            s.Temporary.Space=s.Checkpoint=space;
            s.DiscoveredSpaces=s.DiscoveredSpaces.Concat(new[]{space,WorldGraph.FoundryEntry,StableIds.Beyond,
                WorldGraph.Passage,WorldGraph.Grafts,WorldGraph.Delivery,WorldGraph.Canal,WorldGraph.Head,WorldGraph.Beds,
                WorldGraph.FoundryStore,WorldGraph.FoundryPressure,WorldGraph.FoundryOvens,WorldGraph.FoundryRegulation,
                WorldGraph.FoundryMain}).Distinct().ToArray();
            s.ClearedSpaces=new[]{StableIds.Encounter,WorldGraph.Canal,WorldGraph.Beds,WorldGraph.Head,WorldGraph.FoundryStore,
                WorldGraph.FoundryPressure,WorldGraph.FoundryOvens,WorldGraph.FoundryRegulation,WorldGraph.FoundryMain};
            s.Restorations=s.Restorations.Concat(new[]{WorldGraph.Draft,WorldGraph.Circuit,WorldGraph.Heat,WorldGraph.TesaRepair,
                WorldGraph.ExpeditionCeramic,WorldGraph.CanalFlow,WorldGraph.Irrigation}).Distinct().ToArray();
            s.UnlockedRoutes=s.UnlockedRoutes.Concat(new[]{WorldGraph.OvenRoute,WorldGraph.MainRoute,WorldGraph.FoundryShortcut,
                WorldGraph.InternalShortcut}).Distinct().ToArray();
            if(equipped)
            {
                s.Temporary.TwinNeedle=s.Temporary.EchoNeedle=s.Temporary.BounceNeedle=s.Temporary.PiercingNeedle=true;
                var sites=new[]{ExpeditionOfferSite.Ventilation,ExpeditionOfferSite.Entry,ExpeditionOfferSite.Store,ExpeditionOfferSite.Regulation};
                var power=new[]{ExpeditionPower.Twin,ExpeditionPower.Bounce,ExpeditionPower.Piercing,ExpeditionPower.Echo};
                s.Temporary.PowerOffers=sites.Select((site,i)=>new ExpeditionPowerOffer {Site=site,Selected=power[i],Options=new[]{power[i]}}).ToArray();
            }
            Assert.That(s.Valid(),Is.True,"La semilla debe respetar schema 2");
            return s;
        }

        GameSession Session(string folder)=>new GameSession(physics,new FixtureRepository(folder),expedition:true,
            tramaFoundry:true,downstream:true,archiveRun:true,surfaceRicochet:true,randomPowerOffers:true,
            brassArchiveEdition:true,deliveryEdition:true,dungeonAccessEdition:true);

        [Test]
        public void CampaignServiceRouteKeepsAllFourSelectionsAndRetryUsesExistingCheckpoint()
        {
            var folder=Path.Combine(FixtureRepository.AllowedRoot,"r15-sintetico");
            using(var repo=new FixtureRepository(folder)) repo.Commit(Seed(WorldGraph.FoundryEntry,true),0);
            using(var session=Session(folder))
            {
                foreach(string destination in new[]{StableIds.Beyond,WorldGraph.Passage,WorldGraph.Grafts,WorldGraph.Delivery})
                    Assert.That(session.Travel(destination),Is.True,destination);
                Connection edge=session.Connections.Single(c=>c.Id==WorldGraph.ArchiveEntry);
                session.Combat.Player.Position=edge.Door;
                Assert.That(session.Interact(),Is.True);
                Assert.That(session.PendingArchivePrompt,Is.EqualTo(ArchivePrompt.Enter));
                session.ResolveArchivePrompt(true);
                Assert.That(session.State.Checkpoint,Is.EqualTo(Room));
                Assert.That(session.Combat.CasaTurnos,Is.True);
                Assert.That(session.State.Temporary.PowerOffers.Length,Is.EqualTo(4));
                Assert.That(session.Combat.TwinNeedle && session.Combat.PiercingNeedle && session.Combat.BounceNeedle &&
                    session.Combat.EchoNeedle,Is.True);
            }
            using var continued=Session(folder);
            Assert.That(continued.State.Schema,Is.EqualTo(2));
            Assert.That(continued.State.Checkpoint,Is.EqualTo(Room));
            Assert.That(continued.State.Temporary.PowerOffers.Length,Is.EqualTo(4));
            Assert.That(continued.Combat.LastRicochetSweep,Is.Null);
            continued.Combat.Integrity.Restore(0);
            Assert.That(continued.Retry(),Is.True);
            Assert.That(continued.Combat.Enemies.Count,Is.EqualTo(4));
            Assert.That(continued.Combat.Integrity.Value,Is.EqualTo(100));
        }
    }
}

