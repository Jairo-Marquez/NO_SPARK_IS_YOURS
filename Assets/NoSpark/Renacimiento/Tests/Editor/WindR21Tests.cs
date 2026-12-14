using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using NoSpark.Renacimiento.Persistence;
using UnityEngine;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class WindR21Tests : ReviewTestScope
    {
        static SaveData Prior(bool install=true)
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
                WorldGraph.DispatchDelivered,WorldGraph.ReturnPiece,install?WorldGraph.ReturnInstalled:WorldGraph.ReturnKept,
                "archive.campaign.completed"}))
                data.Restorations=WorldGraph.Add(data.Restorations,fact);
            Assert.That(data.Valid(),Is.True);
            return data;
        }

        static GameSession Open(FixtureRepository repo,bool wind=true)=>
            new GameSession(new TestPhysics(),repo,expedition:true,tramaFoundry:true,downstream:true,archiveRun:true,
                expandedRescueEdition:true,deliveryEdition:true,dungeonAccessEdition:true,randomPowerOffers:true,windEdition:wind);

        static Connection Select(GameSession session,string to)=>
            session.Connections.Single(e=>e.From==session.State.Temporary.Space&&e.To==to);

        static void Go(GameSession session,string to)
        {
            session.Combat.Player.Position=Select(session,to).Door;
            Assert.That(session.Interact(),Is.True,session.Error);
            if (session.PendingArchivePrompt==ArchivePrompt.Enter) session.ResolveArchivePrompt(true);
            Assert.That(session.State.Temporary.Space,Is.EqualTo(to));
        }

        [Test]
        public void RegionAppendsSevenRoomsAndPreservesTheExistingDirectedGraph()
        {
            Assert.That(WorldGraph.ValidateWindCampaign(),Is.True);
            Assert.That(WorldGraph.WindCampaignSpaces.Take(WorldGraph.ExpandedRescueSpaces.Length),
                Is.EqualTo(WorldGraph.ExpandedRescueSpaces));
            Assert.That(WorldGraph.WindCampaignConnections.Take(WorldGraph.ExpandedRescueConnections.Length),
                Is.EqualTo(WorldGraph.ExpandedRescueConnections));
            Assert.That(WorldGraph.WindCampaignSpaces.Count(s=>WorldGraph.WindSpace(s.Id)),Is.EqualTo(7));
            Assert.That(WorldGraph.WindCampaignConnections.Count(WorldGraph.WindLink),Is.EqualTo(18));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void R20ProfileOpensAndBothReturnBranchesReachTheSameChapter(bool install)
        {
            using var repo=new FixtureRepository(Path.Combine(FixtureRepository.AllowedRoot,"r21-archive"));
            repo.Commit(Prior(install),0);
            using var session=Open(repo);
            long revision=session.State.Revision;
            Assert.That(session.State.Schema,Is.EqualTo(2));
            Assert.That(session.State.Temporary.Space,Is.EqualTo(WorldGraph.Delivery));
            Assert.That(repo.Load().Revision,Is.EqualTo(revision));
            Go(session,WorldGraph.WindEscarpment);
            Go(session,WorldGraph.WindLookout);
            session.Combat.Player.Position=GameSession.WindSupply;
            Assert.That(session.Interact(),Is.True);
            Assert.That(session.Combat.Integrity.Value,Is.EqualTo(93));
            revision=session.State.Revision;
            Assert.That(session.Interact(),Is.True);
            Assert.That(session.State.Revision,Is.EqualTo(revision));
            Go(session,WorldGraph.WindCourt);
            session.Combat.Player.Position=Select(session,WorldGraph.WindPortal).Door;
            revision=session.State.Revision;
            Assert.That(session.Interact(),Is.True);
            Assert.That(session.PendingDungeonName,Is.EqualTo(WorldGraph.WindDungeonName));
            session.ResolveArchivePrompt(false,cancel:true);
            Assert.That(session.State.Revision,Is.EqualTo(revision));
            Go(session,WorldGraph.WindPortal);
            Assert.That(session.AvailablePowerOfferSite,Is.EqualTo(ExpeditionOfferSite.WindPortal));
            session.Combat.Player.Position=GameSession.WindFirstOffer;
            Assert.That(session.Interact(),Is.True,session.Error);
            Assert.That(session.AcceptPowerOffer(session.CurrentPowerOffer.Options[0]),Is.True);
            Assert.That(repo.Load().Valid(),Is.True);
        }

        [Test]
        public void R20ClosedBranchCannotBeBypassedByAddingOnlyTheNewRoom()
        {
            var data=Prior();
            data.Restorations=data.Restorations.Where(id=>id!="archive.campaign.completed").ToArray();
            Assert.That(data.Valid(),Is.True);
            data.DiscoveredSpaces=WorldGraph.Add(data.DiscoveredSpaces,WorldGraph.WindEscarpment);
            Assert.That(data.Valid(),Is.False);
        }

        [Test]
        public void FirstAndSecondEncountersUseDifferentNewRoles()
        {
            var gallery=Fight(WorldGraph.WindGallery);
            Assert.That(gallery.Enemies.Single().Role,Is.EqualTo(EnemyRole.Tirabrida));
            var sails=Fight(WorldGraph.WindSails);
            Assert.That(sails.Enemies.Select(e=>e.Role),Is.EqualTo(new[]{EnemyRole.Velero,EnemyRole.Tirabrida}));
            Assert.That(gallery.WindLaneCount(gallery.Enemies[0]),Is.EqualTo(2));
            Assert.That(sails.WindLaneCount(sails.Enemies[0]),Is.EqualTo(3));
        }

        [Test]
        public void DefeatRetryRestoreAndReturnCommitInTheExistingRepository()
        {
            using var repo=new FixtureRepository(Path.Combine(FixtureRepository.AllowedRoot,"r21-restore"));
            repo.Commit(Prior(),0);
            using var s=Open(repo);
            Go(s,WorldGraph.WindEscarpment);
            Go(s,WorldGraph.WindCourt);
            Go(s,WorldGraph.WindPortal);
            Go(s,WorldGraph.WindGallery);
            for(int i=0;i<6&&!s.Defeated;i++)
            {
                s.Combat.DamagePlayer(25);
                if(!s.Defeated) s.Step(.66f,default);
            }
            Assert.That(s.Defeated,Is.True);
            Assert.That(s.Retry(),Is.True);
            Assert.That(s.Combat.Integrity.Value,Is.EqualTo(100));
            Assert.That(s.Combat.Enemies.Single().Role,Is.EqualTo(EnemyRole.Tirabrida));
            s.Combat.DamageEnemy(s.Combat.Enemies.Single(),100);
            s.Step(.02f,default);
            Go(s,WorldGraph.WindSails);
            foreach(var actor in s.Combat.Enemies)
                s.Combat.DamageEnemy(actor,100);
            s.Step(.02f,default);
            Go(s,WorldGraph.WindCounterweight);
            Assert.That(s.WindControlAvailable,Is.False);
            s.Combat.Player.Position=V.zero;
            var boss=s.Combat.WindGuardian;
            Until(s.Combat,()=>boss.AttackState==3);
            s.Combat.DamageEnemy(boss,100);
            s.Step(.02f,default);
            Assert.That(s.WindControlAvailable,Is.True);
            Assert.That(s.State.SignalRestored,Is.False);
            s.Combat.Player.Position=GameSession.WindControl;
            long before=s.State.Revision;
            Assert.That(s.Interact(),Is.True);
            Assert.That(s.State.Revision,Is.EqualTo(before+1));
            Assert.That(s.State.SignalRestored,Is.True);
            Assert.That(s.Interact(),Is.False);
            Go(s,WorldGraph.WindCourt);
            Assert.That(repo.Load().SignalRestored,Is.True);
            Assert.That(repo.Load().Schema,Is.EqualTo(2));
        }

        static CombatWorld Fight(string room,List<string> facts=null)=>new CombatWorld(new TestPhysics(),
            (kind,detail,execution,amount)=>facts?.Add(kind),false,NeedleKind.Thrown,PulseForm.Original,
            new V(0,0),space:room,archiveRun:true,expedition:true,windEdition:true);

        static void Until(CombatWorld combat,Func<bool> done)
        {
            for(int i=0;i<900&&!done();i++) combat.Step(.02f,default);
            Assert.That(done(),Is.True);
        }

        [Test]
        public void GuardianAlternatesPerchesAndAddsASecondCurrentOnlyInItsSecondPhase()
        {
            var events=new List<string>();
            var combat=Fight(WorldGraph.WindCounterweight,events);
            var boss=combat.WindGuardian;
            combat.DamageEnemy(boss,25);
            Assert.That(boss.Health,Is.EqualTo(100));
            Until(combat,()=>combat.ActiveWindLane(boss)==0);
            var first=combat.WindRay(boss,0).origin;
            combat.Player.Position=first+new V(-2,0);
            float x=combat.Player.Position.x;
            combat.Step(.06f,default);
            Assert.That(combat.Player.Position.x,Is.LessThan(x));
            Until(combat,()=>boss.AttackState==3);
            combat.Player.Position=V.zero;
            combat.DamageEnemy(boss,55);
            Assert.That(boss.Health,Is.EqualTo(45));
            Until(combat,()=>combat.ActiveWindLane(boss)==0);
            var second=combat.WindRay(boss,0).origin;
            Assert.That(first.y,Is.EqualTo(-second.y));
            Until(combat,()=>combat.ActiveWindLane(boss)==1);
            Assert.That(events.Count(e=>e=="wind.phase"),Is.EqualTo(1));
            Until(combat,()=>boss.AttackState==3);
            combat.DamageEnemy(boss,45);
            Assert.That(combat.Completed,Is.True);
            Assert.That(combat.Projectiles.Where(p=>p.Team==Team.Enemy).All(p=>!p.Active),Is.True);
        }

        [Test]
        public void OriginalMusicAndPaintedResourcesLoad()
        {
            const string asset="NoSpark/Renacimiento/RenacerR21/";
            foreach(var key in new[]{"ladera","desanudadora","lua","nilo","tirabrida","velero","tarima","pano"})
                Assert.That(Resources.Load<Texture2D>(asset+key),Is.Not.Null,key);
            foreach(var key in new[]{"ladera","telar","restaurado","ambiente"})
                Assert.That(Resources.Load<AudioClip>(asset+"r21_"+key),Is.Not.Null,key);
        }
    }
}
