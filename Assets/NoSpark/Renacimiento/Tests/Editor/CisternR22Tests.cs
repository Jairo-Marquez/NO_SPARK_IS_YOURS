using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using NoSpark.Renacimiento.Persistence;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class CisternR22Tests : ReviewTestScope
    {
        internal static SaveData Prior()
        {
            var data=MechanismDefenseTests.Seed(68);
            data.Content=WorldGraph.ArchiveRunContent;
            data.FirstDeliveryStarted=data.FirstDeliveryClosed=true;
            data.Checkpoint=data.Temporary.Space=WorldGraph.Delivery;
            data.Temporary.EncounterCleared=false;
            foreach(var room in new[]{WorldGraph.ArrivalPassage,WorldGraph.ArrivalGallery,WorldGraph.ArrivalWater,
                WorldGraph.RescueRefuge,WorldGraph.RescueDungeon,WorldGraph.RescueCrossing,WorldGraph.RescueCell,
                WorldGraph.EchoTurns,WorldGraph.EchoWorkshop,WorldGraph.EchoDepot,WorldGraph.FirstDeliveryHall,
                WorldGraph.FirstDeliveryAntechamber,WorldGraph.DistributionRoom,WorldGraph.DispatchDock,
                WorldGraph.ReturnWorkshop,WorldGraph.ReturnSluice})
            {
                data.DiscoveredSpaces=WorldGraph.Add(data.DiscoveredSpaces,room);
                if (WorldGraph.Find(room).Encounter) data.ClearedSpaces=WorldGraph.Add(data.ClearedSpaces,room);
            }
            foreach(var fact in GameSession.StartRescue(RescueReviewStart.Dungeon).Restorations.Concat(new[]{
                "trama.rescate.hallazgo","trama.rescate.regalo",WorldGraph.ArchiveDone,WorldGraph.DistributionRestored,
                WorldGraph.DispatchDelivered,WorldGraph.ReturnPiece,WorldGraph.ReturnInstalled,
                "archive.campaign.completed"}))
                data.Restorations=WorldGraph.Add(data.Restorations,fact);
            foreach(var room in new[]{WorldGraph.WindEscarpment,WorldGraph.WindCourt,WorldGraph.WindPortal,
                WorldGraph.WindGallery,WorldGraph.WindSails,WorldGraph.WindCounterweight})
            {
                data.DiscoveredSpaces=WorldGraph.Add(data.DiscoveredSpaces,room);
                if (WorldGraph.Find(room).Encounter) data.ClearedSpaces=WorldGraph.Add(data.ClearedSpaces,room);
            }
            data.Restorations=WorldGraph.Add(data.Restorations,WorldGraph.WindRestored);
            data.Checkpoint=data.Temporary.Space=WorldGraph.WindCourt;
            Assert.That(data.Valid(),Is.True);
            return data;
        }

        static GameSession Open(FixtureRepository repo,bool cisternEdition=true)=>
            new GameSession(new TestPhysics(),repo,expedition:true,tramaFoundry:true,downstream:true,archiveRun:true,
                expandedRescueEdition:true,deliveryEdition:true,dungeonAccessEdition:true,randomPowerOffers:true,
                windEdition:true,cisternEdition:cisternEdition);

        static Connection To(GameSession session,string to)=>
            session.Connections.Single(edge=>edge.From==session.State.Temporary.Space&&edge.To==to);

        static void Go(GameSession session,string to)
        {
            session.Combat.Player.Position=To(session,to).Door;
            Assert.That(session.Interact(),Is.True,session.Error);
            if(session.PendingArchivePrompt==ArchivePrompt.Enter) session.ResolveArchivePrompt(true);
            Assert.That(session.State.Temporary.Space,Is.EqualTo(to),session.Error);
        }

        static void Clear(GameSession s)
        {
            foreach(var actor in s.Combat.Enemies)s.Combat.DamageEnemy(actor,1000);
            s.Step(.02f,default);
            Assert.That(s.State.ClearedSpaces,Does.Contain(s.State.Temporary.Space),s.Error);
        }

        [Test]
        public void CampaignAppendsEightRoomsAndTwentyFourDirectedEdges()
        {
            Assert.That(WorldGraph.ValidateCisternCampaign(),Is.True);
            Assert.That(WorldGraph.CisternCampaignSpaces.Take(40),Is.EqualTo(WorldGraph.WindCampaignSpaces));
            Assert.That(WorldGraph.CisternCampaignConnections.Take(102),Is.EqualTo(WorldGraph.WindCampaignConnections));
            Assert.That(WorldGraph.CisternCampaignSpaces.Length,Is.EqualTo(48));
            Assert.That(WorldGraph.CisternCampaignConnections.Length,Is.EqualTo(126));
        }

        [Test]
        public void WaterGatesAndCollidersShareBothAuthoredLevels()
        {
            var high=WorldGraph.CisternFloodBarrier(false);
            var low=WorldGraph.CisternFloodBarrier(true);
            V north=new V(-.8f,2.4f),south=new V(-.8f,-2.4f);
            Assert.That(high.Contains(south),Is.True);
            Assert.That(high.Contains(north),Is.False);
            Assert.That(low.Contains(north),Is.True);
            Assert.That(low.Contains(south),Is.False);
            using var repo=new FixtureRepository(Path.Combine(FixtureRepository.AllowedRoot,"r22-water"));
            repo.Commit(Prior(),0);
            using var session=Open(repo);
            Go(session,WorldGraph.CisternTrail);
            Go(session,WorldGraph.CisternRefuge);
            Go(session,WorldGraph.CisternArch);
            Clear(session);
            Go(session,WorldGraph.CisternVessels);
            Assert.That(session.State.CisternWaterLow,Is.False);
            Assert.That(session.RouteOpen(To(session,WorldGraph.CisternWell)),Is.False);
            Clear(session);
            Assert.That(session.RouteOpen(To(session,WorldGraph.CisternDrying)),Is.True);
            session.Combat.Player.Position=GameSession.CisternCrank;
            Assert.That(session.Interact(),Is.True,session.Error);
            Assert.That(session.State.CisternWaterLow);
            Assert.That(repo.Load().CisternWaterLow);
            Assert.That(session.RouteOpen(To(session,WorldGraph.CisternDrying)),Is.False);
            Assert.That(session.RouteOpen(To(session,WorldGraph.CisternWell)));
            Go(session,WorldGraph.CisternWell);
            Assert.That(session.RouteOpen(To(session,WorldGraph.CisternSpillway)),Is.False);
            session.Combat.Player.Position=GameSession.CisternLatch;
            Assert.That(session.Interact(),Is.True,session.Error);
            Assert.That(repo.Load().CisternIvoSafe);
            Go(session,WorldGraph.CisternSpillway);
            Assert.That(session.RouteOpen(To(session,WorldGraph.CisternGallery)),Is.False);
            session.Combat.Player.Position=V.zero;
            for(int i=0;i<500&&session.Combat.Bivalva.AttackState!=3;i++)session.Step(.02f,default);
            Assert.That(session.Combat.Bivalva.AttackState,Is.EqualTo(3));
            Clear(session);
            session.Combat.Player.Position=GameSession.CisternWheel;
            Assert.That(session.Interact(),Is.True,session.Error);
            Assert.That(repo.Load().CisternReopened);
            Assert.That(session.Interact(),Is.False);
            Go(session,WorldGraph.CisternGallery);
            Go(session,WorldGraph.Delivery);
            Assert.That(repo.Load().Schema,Is.EqualTo(2));
        }

        [Test]
        public void APreWindOrForeignSnapshotCannotClaimTheWaterRestored()
        {
            var data=Prior();
            data.Restorations=WorldGraph.Add(data.Restorations,WorldGraph.CisternRestored);
            Assert.That(data.Valid(),Is.False);
            using var repo=new FixtureRepository(Path.Combine(FixtureRepository.AllowedRoot,"r22-version"));
            repo.Commit(Prior(),0);
            using var r22=Open(repo);
            Go(r22,WorldGraph.CisternTrail);
            Assert.That(repo.Load().Valid(),Is.True);
            Assert.Throws<InvalidOperationException>(()=>Open(repo,false));
        }

        [Test]
        public void BivalvaAlternatesCoverAndIntroducesTheReturningWaveAfterHalfIntegrity()
        {
            var events=new List<string>();
            var combat=new CombatWorld(new TestPhysics(),(kind,_,_,_)=>events.Add(kind),false,
                NeedleKind.Thrown,PulseForm.Original,V.zero,space:WorldGraph.CisternSpillway,
                archiveRun:true,expedition:true,cisternEdition:true);
            combat.Player.Position=new V(-4.3f,0);
            var boss=combat.Bivalva;
            Assert.That(boss,Is.Not.Null);
            combat.DamageEnemy(boss,80);
            Assert.That(boss.Health,Is.EqualTo(CombatWorld.BivalvaIntegrity));
            Until(combat,()=>boss.AttackState==3);
            Assert.That(combat.CisternHingeNorth,Is.False);
            combat.DamageEnemy(boss,64);
            Until(combat,()=>boss.AttackState==2);
            Assert.That(combat.CisternHingeNorth,Is.True);
            Assert.That(boss.LiveFollowUp);
            Until(combat,()=>boss.AttackState==4);
            float before=combat.CisternWaveRadius(boss);
            combat.Step(.05f,default);
            Assert.That(combat.CisternWaveRadius(boss),Is.LessThan(before));
            Assert.That(events,Does.Contain("cistern.ebb"));
        }

        static void Until(CombatWorld combat,Func<bool> condition)
        {
            for(int i=0;i<850&&!condition();i++)combat.Step(.02f,default);
            Assert.That(condition());
        }
    }
}
