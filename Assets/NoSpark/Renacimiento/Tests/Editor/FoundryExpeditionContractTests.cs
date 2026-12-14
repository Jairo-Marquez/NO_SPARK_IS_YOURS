using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class FoundryExpeditionContractTests:ReviewTestScope
    {
        [Test]
        public void ExpeditionCombatCannotBorrowHeartThroughLegacyControls()
        {
            using var session = Open(Folder());
            ToStore(session);
            var combat = session.Combat;
            combat.Player.Position = combat.BellowsPosition - new V(1, 0);
            Assert.IsFalse(combat.CanSelect(combat.Bellows));
            Assert.IsNull(combat.Receiver("Fuelle"));
            Assert.IsFalse(session.AllowsHeartInputs);
            Assert.AreEqual(Rejection.Unavailable, session.Execute(
                new Command(CommandKind.Transfer, session.Id, session.Generation, 1, "Fuelle")));
            var origin = combat.Player.Position;
            session.Step(.02f, new FrameInput { Move = V.right, Aim = V.right, Transfer = true, Receiver = "Fuelle" });
            Assert.Greater(combat.Player.Position.x, origin.x);
            Assert.AreEqual(HeartLocation.Frame, combat.Heart.Location);
        }

        [Test]
        public void AllArchiveRoomsComposeWithoutLegacyReceiversAndKeepTheirCoverFootprints()
        {
            var complete = CartographyArchiveSeed();
            complete.Content = WorldGraph.ArchiveRunContent;
            complete.DiscoveredSpaces = WorldGraph.ArchiveRunSpaces.Select(r => r.Id).ToArray();
            complete.ClearedSpaces = WorldGraph.ArchiveRunSpaces.Where(r => WorldGraph.Find(r.Id).Encounter)
                .Select(r => r.Id).ToArray();
            complete.FirstDeliveryStarted = complete.FirstDeliveryClosed = true;
            foreach (string fact in new[]{WorldGraph.ArchiveDone,WorldGraph.DistributionRestored,
                WorldGraph.DispatchDelivered,WorldGraph.ReturnPiece,WorldGraph.ReturnInstalled})
                complete.Restorations = WorldGraph.Add(complete.Restorations,fact);

            var kinds = new System.Collections.Generic.HashSet<ExpeditionCoverKind>();
            int retained=0;
            var arrivalAt=typeof(GameSession).GetMethod("ArrivalAt",
                System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(arrivalAt);
            foreach (var room in WorldGraph.ArchiveRunSpaces)
            {
                var seed = complete.Copy();
                seed.Checkpoint = seed.Temporary.Space = room.Id;
                seed.Temporary.EncounterCleared = WorldGraph.Has(seed.ClearedSpaces,room.Id);
                using var repo = new FixtureRepository(Folder());
                repo.Commit(seed,0);
                using var s = new GameSession(new TestPhysics(),repo,expedition:true,tramaFoundry:true,downstream:true,archiveRun:true);
                var c = s.Combat;
                Assert.IsFalse(s.AllowsHeartInputs,room.Id);
                Assert.IsFalse(c.HasCart||c.HasBellows,room.Id);
                Assert.IsEmpty(c.ReceiverIds,room.Id);
                Assert.IsFalse(c.Cart.Available||c.Bellows.Available,room.Id);
                Assert.IsFalse(c.Heart.Transfer(c.Bellows,true),room.Id);
                Assert.IsNull(c.Receiver("Carro"),room.Id);
                Assert.IsNull(c.Receiver("Fuelle"),room.Id);
                Assert.IsFalse(c.Request(CommandKind.Transfer,"Fuelle"),room.Id);
                Assert.IsFalse(c.Request(CommandKind.Transfer,"Carro"),room.Id);
                Assert.IsFalse(c.Request(CommandKind.Recover),room.Id);
                Assert.AreEqual(new V(.65f,1.6f),c.CartSize);
                Assert.AreEqual(c.RailA,c.CartPosition,room.Id);
                s.Step(.02f,new FrameInput{Recover=true,Transfer=true,Receiver="Carro"});
                Assert.AreEqual(HeartLocation.Frame,c.Heart.Location);
                var cover=c.ExpeditionCover;
                Assert.AreEqual(room.Encounter&&room.Id!=WorldGraph.Regulator,cover.kind!=ExpeditionCoverKind.None,room.Id);
                if(cover.kind!=ExpeditionCoverKind.None)
                {
                    retained++;
                    kinds.Add(cover.kind);
                    Assert.AreEqual(new Box(c.RailA,c.CartSize),cover.footprint,room.Id);
                    foreach(var door in s.Connections.Where(edge=>edge.From==room.Id))
                    {
                        Assert.IsFalse(cover.footprint.Contains(door.Door,c.Player.Radius),door.Id);
                        var arrival=(V)arrivalAt.Invoke(null,new object[]{door,c});
                        Assert.IsFalse(cover.footprint.Contains(arrival,c.Player.Radius),door.Id);
                        Assert.Less(V.Distance(arrival,door.Door),GameSession.DoorUseRadius,door.Id);
                    }
                    foreach(var enemy in c.Enemies)
                        Assert.IsFalse(cover.footprint.Contains(enemy.Position,enemy.Radius),room.Id+" "+enemy.Id);
                }
                TestContext.WriteLine(room.Id+" | "+cover.kind+" | "+c.RailA.x+","+c.RailA.y);
            }
            Assert.AreEqual(17,retained);
            Assert.AreEqual(10,kinds.Count);
        }

        [Test]
        public void FreshExpeditionRepairsVentilationOnOneInteractionAndRetainsTheConfirmedRevision()
        {
            string folder=Folder();
            var initial=FoundryExpeditionReview.InitialSnapshot(true);
            Assert.IsFalse(initial.AirRestored);
            CollectionAssert.DoesNotContain(initial.UnlockedRoutes,WorldGraph.Shortcuts);
            long revision;
            using(var repo=new FixtureRepository(folder))
            {
                repo.Commit(initial,0);
                using var s=new GameSession(new TestPhysics(),repo,expedition:true,tramaFoundry:true,downstream:true,archiveRun:true);
                Assert.IsTrue(s.Travel(StableIds.Encounter));
                WorldTests.Clear(s);
                Assert.IsTrue(s.Travel(StableIds.Beyond));
                Assert.IsFalse(s.Travel(WorldGraph.FoundryEntry));
                Assert.IsTrue(s.Travel(WorldGraph.Regulator));
                s.Step(.5f,default);
                Assert.IsFalse(s.State.AirRestored);
                Assert.IsFalse(s.RegulatorMechanism.Open||s.RegulatorMechanism.ReturnOpen);
                Assert.IsFalse(s.NearExpeditionVentilation);
                Assert.IsFalse(s.RestoreService());
                Assert.AreEqual(s.ServicePosition,ExplorationMapView.InteriorAction(s).position);
                Assert.IsFalse(s.VinculoInteractionAvailable);
                int confirmation=0;
                s.Changed += fact=>{
                    if(fact.Kind=="restoration.confirmed"&&fact.Detail==WorldGraph.Air)confirmation++;
                    Assert.IsFalse(fact.Kind=="transfer.accepted"||fact.Kind=="recover.accepted");
                };
                var c=s.Combat;
                c.Player.Position=s.ServicePosition;
                Assert.IsTrue(s.NearExpeditionVentilation);
                long before=s.State.Revision;
                repo.Fault=StorageFault.BeforeReplace;
                Assert.IsFalse(s.Interact());
                Assert.AreEqual(before,s.State.Revision);
                Assert.AreEqual(0,confirmation);
                Assert.IsFalse(s.RegulatorMechanism.Open||s.State.AirRestored);
                Assert.IsTrue(s.NearExpeditionVentilation);

                repo.Fault=StorageFault.None;
                Assert.IsTrue(s.Interact());
                Assert.AreEqual(before+1,s.State.Revision);
                Assert.AreEqual(1,confirmation);
                Assert.IsTrue(s.State.AirRestored);
                Assert.IsTrue(s.RegulatorMechanism.Open&&s.RegulatorMechanism.ReturnOpen);
                Assert.AreEqual(HeartLocation.Frame,c.Heart.Location);
                Assert.IsFalse(s.NearExpeditionVentilation);
                Assert.IsFalse(s.Interact());
                Assert.AreEqual(before+1,s.State.Revision);
                Assert.AreEqual(1,confirmation);
                Assert.IsTrue(s.Travel(StableIds.Beyond));
                Assert.IsTrue(s.RouteOpen(s.Connections.Single(e=>e.Id=="galeria.fundicion")));
                Assert.IsTrue(s.Travel(WorldGraph.Regulator));
                Assert.IsTrue(s.RegulatorMechanism.Open&&s.RegulatorMechanism.ReturnOpen);
                revision=s.State.Revision;
            }
            using var reopened=new FixtureRepository(folder);
            using var continued=new GameSession(new TestPhysics(),reopened,expedition:true,tramaFoundry:true,downstream:true,archiveRun:true);
            Assert.AreEqual(revision,continued.State.Revision);
            Assert.IsTrue(continued.State.AirRestored&&continued.RegulatorMechanism.Open);
            Assert.IsFalse(FoundryExpeditionReview.InitialSnapshot(true).AirRestored);
        }

        [Test]
        public void ArchivePairedDoorsHaveDifferentDirections()
        {
            Assert.IsTrue(WorldGraph.ValidateArchiveRun());
            Assert.AreEqual(26,WorldGraph.ArchiveRunSpaces.Length);
            Assert.AreEqual(70,WorldGraph.ArchiveRunConnections.Length);
            foreach(var link in WorldGraph.ArchiveRunConnections)
            {
                var reverse=WorldGraph.ArchiveRunConnections.Single(x=>x.From==link.To&&x.To==link.From);
                Assert.AreNotEqual(WorldGraph.Direction(link),WorldGraph.Direction(reverse),link.Id);
            }
        }

        [Test]
        public void C05ReportedCrossingsKeepPhysicalEndsAndMapKinds()
        {
            var links=WorldGraph.ArchiveRunConnections;
            var canalToPatio=links.Single(x=>x.Id=="canal.patio");
            var patioToCanal=links.Single(x=>x.Id=="patio.canal");
            Assert.AreEqual("Sur",WorldGraph.Direction(canalToPatio));
            Assert.AreEqual("Oeste",WorldGraph.Direction(patioToCanal));
            Assert.AreEqual("giro",WorldGraph.TransitionKind(canalToPatio));
            Assert.AreEqual("giro",WorldGraph.TransitionKind(patioToCanal));

            var graftsToPassage=links.Single(x=>x.Id=="injertos.servicio");
            var passageToGrafts=links.Single(x=>x.Id=="injertos.servicio.vuelta");
            Assert.AreEqual("Sur",WorldGraph.Direction(graftsToPassage));
            Assert.AreEqual("Norte",WorldGraph.Direction(passageToGrafts));
            Assert.AreEqual("atajo",WorldGraph.TransitionKind(graftsToPassage));

            var patioToPassage=links.Single(x=>x.Id=="patio.paso");
            var patioToFoundry=links.Single(x=>x.Id=="patio.fundicion");
            Assert.AreEqual("Norte",WorldGraph.Direction(patioToPassage));
            Assert.AreEqual("Norte",WorldGraph.Direction(patioToFoundry));
            Assert.GreaterOrEqual(Math.Abs(patioToPassage.Door.x-patioToFoundry.Door.x),4f);
        }

        [Test]
        public void FirstDeliveryKeepsHistoricalAntechamberAndStagesTwoThreats()
        {
            Assert.IsTrue(WorldGraph.ArchiveRoom(WorldGraph.FirstDeliveryHall));
            Assert.IsTrue(WorldGraph.ArchiveRoom(WorldGraph.FirstDeliveryAntechamber));
            Assert.IsFalse(WorldGraph.ArchiveRoom(WorldGraph.EchoAntechamber));
            Assert.IsFalse(WorldGraph.Find(WorldGraph.EchoAntechamber).Encounter);
            var start=WorldGraph.ArchiveRunConnections.Single(e=>e.Id=="fichas.reparto");
            var seal=WorldGraph.ArchiveRunConnections.Single(e=>e.Id=="fichas.sello");
            var back=WorldGraph.ArchiveRunConnections.Single(e=>e.Id=="fichas.regreso");
            Assert.AreEqual(WorldGraph.FirstDeliveryRoute,start.RequiredRoute);
            Assert.AreEqual(WorldGraph.FirstDeliveryReturn,back.RequiredRoute);
            Assert.AreEqual("Archivo · Antesala del Telar",WorldGraph.ArchiveLabel(WorldGraph.FirstDeliveryAntechamber));
            var first=new CombatWorld(new TestPhysics(),null,false,NeedleKind.Thrown,PulseForm.Original,new V(-10,0),space:WorldGraph.FirstDeliveryHall,foundry:true,tramaFoundry:true,archiveRun:true);
            Assert.AreEqual(1,first.Enemies.Count);Assert.AreEqual(EnemyRole.RailKeeper,first.Enemies[0].Role);first.Close();
            var second=new CombatWorld(new TestPhysics(),null,false,NeedleKind.Thrown,PulseForm.Original,new V(-10,0),space:WorldGraph.FirstDeliveryAntechamber,foundry:true,tramaFoundry:true,archiveRun:true);
            Assert.AreEqual(2,second.Enemies.Count);Assert.IsTrue(second.Enemies.Any(e=>e.Role==EnemyRole.CableWinch));Assert.IsTrue(second.Enemies.Any(e=>e.Role==EnemyRole.CrossShuttle));second.Close();
        }

        [Test]
        public void ArchiveCancelDoesNotMoveAndAbandonRetainsTheRepairedReader()
        {
            using var repo=new FixtureRepository(Folder());
            repo.Commit(CartographyArchiveSeed(),0);
            using var s=new GameSession(new TestPhysics(),repo,expedition:true,tramaFoundry:true,downstream:true,archiveRun:true);
            var gate=s.Connections.Single(e=>e.Id==WorldGraph.ArchiveEntry);
            Assert.AreEqual("Mazmorra · Casa de las Fichas",s.DoorDestination(gate));
            Assert.AreSame(gate,s.ExpeditionNextDoor);
            StringAssert.Contains(s.ExpeditionDoorLabel(gate),s.Objective);
            s.Combat.Player.Position=WorldGraph.DoorArrival(gate);
            V position=s.Combat.Player.Position;
            long revision=s.State.Revision;
            Assert.IsFalse(s.Travel(WorldGraph.EchoTurns));
            Assert.IsTrue(s.Interact());
            Assert.AreEqual(ArchivePrompt.Enter,s.PendingArchivePrompt);
            s.Step(.3f,new FrameInput{Move=V.right});
            s.ResolveArchivePrompt(false);
            Assert.AreEqual(position,s.Combat.Player.Position);
            Assert.AreEqual(revision,s.State.Revision);
            Assert.IsTrue(s.Interact());
            s.ResolveArchivePrompt(true);
            Assert.IsTrue(s.InsideArchive);
            Assert.AreEqual(WorldGraph.ArchiveRunContent,s.State.Content);
            Clear(s);
            Assert.IsTrue(s.Travel(WorldGraph.EchoWorkshop));
            s.Combat.Player.Position=GameSession.ArchiveSpoolPosition;
            Assert.IsTrue(s.Interact());
            Assert.IsTrue(s.State.ArchiveSpool);
            s.Combat.Player.Position=GameSession.ArchiveReaderPosition;
            Assert.IsTrue(s.Interact());
            s.ResolveArchivePrompt(true);
            Assert.IsTrue(s.ArchiveRestoredReader);
            Assert.IsFalse(s.State.ArchiveSpool);
            Assert.IsTrue(s.Travel(WorldGraph.EchoTurns));
            s.Combat.Player.Position=WorldGraph.DoorArrival(s.Connections.Single(e=>e.Id==WorldGraph.ArchiveExit));
            Assert.IsTrue(s.Interact());
            s.ResolveArchivePrompt(true);
            Assert.AreEqual(WorldGraph.Delivery,s.State.Temporary.Space);
            Assert.IsFalse(WorldGraph.Has(s.State.ClearedSpaces,WorldGraph.EchoTurns));
            Assert.IsTrue(s.State.Irrigated&&s.ArchiveRestoredReader);
            Assert.IsTrue(s.Interact());
            s.ResolveArchivePrompt(true);
            Assert.IsFalse(s.Combat.Completed);
        }

        static SaveData CartographyArchiveSeed()
        {
            var data=NoSpark.Renacimiento.Unity.FoundryExpeditionReview.InitialSnapshot(airRestored:true);
            data.Content=WorldGraph.DownstreamContent;
            data.ExpeditionCount=1;
            foreach(var id in new[]{WorldGraph.FoundryOvens,WorldGraph.FoundryRegulation,WorldGraph.FoundryMain,WorldGraph.Canal,WorldGraph.Beds,WorldGraph.Head})
            {
                data.ClearedSpaces=WorldGraph.Add(data.ClearedSpaces,id);
                data.DiscoveredSpaces=WorldGraph.Add(data.DiscoveredSpaces,id);
            }
            data.DiscoveredSpaces=WorldGraph.Add(data.DiscoveredSpaces,WorldGraph.Delivery);
            foreach(var id in new[]{WorldGraph.Draft,WorldGraph.Circuit,WorldGraph.Heat,WorldGraph.TesaRepair,WorldGraph.CanalFlow,WorldGraph.Irrigation})
                data.Restorations=WorldGraph.Add(data.Restorations,id);
            foreach(var id in new[]{WorldGraph.OvenRoute,WorldGraph.MainRoute,WorldGraph.InternalShortcut,WorldGraph.FoundryShortcut})
                data.UnlockedRoutes=WorldGraph.Add(data.UnlockedRoutes,id);
            data.Temporary.Space=data.Checkpoint=WorldGraph.Delivery;
            return data;
        }

        [Test]
        public void CartographyUsesLocalCombatAndDirectionalRoutePermissions()
        {
            using var repo = new FixtureRepository(Folder());
            var initial = FoundryExpeditionReview.InitialSnapshot(true);
            initial.Restorations = initial.UnlockedRoutes = Array.Empty<string>();
            initial.DiscoveredSpaces = new[]{StableIds.Bank};
            repo.Commit(initial,0);
            using var s = new GameSession(new TestPhysics(),repo,expedition:true,tramaFoundry:true,downstream:true,archiveRun:true);
            var canal = s.Connections.Single(e => e.Id == "patio.canal");
            var retreat = s.Connections.Single(e => e.Id == "canal.patio");
            Assert.IsTrue(ExplorationMapView.Hidden(canal,s));
            Assert.AreEqual(ExplorationMapView.PassageState.Conditioned,ExplorationMapView.Passage(s,canal));
            Assert.AreEqual(ExplorationMapView.PassageState.Permitted,ExplorationMapView.Passage(s,retreat));
            Assert.AreEqual(StableIds.Encounter,ExplorationMapView.UsefulExit(s)?.To);
            Assert.IsTrue(s.Travel(StableIds.Encounter));
            var east = s.Connections.Single(e => e.Id == "entrada.galeria");
            var west = s.Connections.Single(e => e.From == StableIds.Encounter && e.To == StableIds.Bank);
            Assert.AreEqual(ExplorationMapView.PassageState.CombatBlocked,ExplorationMapView.Passage(s,west));
            Assert.AreEqual(ExplorationMapView.PassageState.Conditioned,ExplorationMapView.Passage(s,east));
            Clear(s);
            Assert.AreEqual(s.ServicePosition,ExplorationMapView.InteriorAction(s).position);
            Assert.IsNull(ExplorationMapView.UsefulExit(s));
            s.Combat.Player.Position = s.ServicePosition;
            Assert.IsTrue(s.Interact());
            Assert.AreEqual(ExplorationMapView.PassageState.LocalOpen,ExplorationMapView.Passage(s,east));
            Assert.AreSame(east,ExplorationMapView.UsefulExit(s));
        }

        [Test]
        public void CartographyMovesFromValveToReturnDoor()
        {
            using var repo = new FixtureRepository(Folder());
            var data = CartographyArchiveSeed();
            data.Restorations = data.Restorations.Where(id => id != WorldGraph.Irrigation).ToArray();
            data.Temporary.Space = data.Checkpoint = WorldGraph.Head;
            data.Temporary.EncounterCleared = true;
            repo.Commit(data,0);
            using var s = new GameSession(new TestPhysics(),repo,expedition:true,tramaFoundry:true,downstream:true,archiveRun:true);
            var exit = s.Connections.Single(e => e.From == WorldGraph.Head && e.To == WorldGraph.Delivery);
            Assert.AreEqual(ExplorationMapView.PassageState.Conditioned,ExplorationMapView.Passage(s,exit));
            Assert.AreEqual((GameSession.IrrigationValve,"Abre la válvula de riego",true),ExplorationMapView.InteriorAction(s));
            s.Combat.Player.Position = GameSession.IrrigationValve;
            Assert.IsTrue(s.Interact());
            Assert.IsNull(ExplorationMapView.InteriorAction(s).label);
            Assert.AreSame(exit,ExplorationMapView.UsefulExit(s));
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void SiraClosesCampaignOnceOnlyAfterTheResolvedReturn(bool resolved, bool install)
        {
            using var repo = new FixtureRepository(Folder());
            var data = CartographyArchiveSeed();
            data.Content = WorldGraph.ArchiveRunContent;
            var seen = new[]{ WorldGraph.EchoTurns, WorldGraph.EchoWorkshop, WorldGraph.EchoDepot,
                WorldGraph.FirstDeliveryHall, WorldGraph.FirstDeliveryAntechamber, WorldGraph.DistributionRoom,
                WorldGraph.DispatchDock };
            foreach (var room in seen)
            {
                data.DiscoveredSpaces = WorldGraph.Add(data.DiscoveredSpaces,room);
                if (WorldGraph.Find(room).Encounter) data.ClearedSpaces = WorldGraph.Add(data.ClearedSpaces,room);
            }
            data.FirstDeliveryStarted = data.FirstDeliveryClosed = true;
            foreach (var fact in new[]{WorldGraph.ArchiveDone,WorldGraph.DistributionRestored,WorldGraph.DispatchDelivered})
                data.Restorations = WorldGraph.Add(data.Restorations,fact);
            string origin = install ? WorldGraph.ReturnSluice : WorldGraph.FirstDeliveryAntechamber;
            if (resolved)
            {
                foreach (var room in new[]{WorldGraph.ReturnWorkshop,WorldGraph.ReturnSluice})
                {
                    data.DiscoveredSpaces = WorldGraph.Add(data.DiscoveredSpaces,room);
                    data.ClearedSpaces = WorldGraph.Add(data.ClearedSpaces,room);
                }
                data.Restorations = WorldGraph.Add(WorldGraph.Add(data.Restorations,WorldGraph.ReturnPiece),
                    install ? WorldGraph.ReturnInstalled : WorldGraph.ReturnKept);
            }
            data.Temporary.Space = data.Checkpoint = origin;
            data.Temporary.EncounterCleared = true;
            const string completion = "archive.campaign.completed";
            var premature = data.Copy();
            premature.Restorations = WorldGraph.Add(premature.Restorations,completion);
            premature.ClearedSpaces = premature.ClearedSpaces.Where(room => room != WorldGraph.ReturnSluice).ToArray();
            Assert.IsFalse(premature.Valid());
            repo.Commit(data,0);
            using var s = new GameSession(new TestPhysics(),repo,expedition:true,tramaFoundry:true,downstream:true,archiveRun:true);
            var facts = new System.Collections.Generic.List<Fact>();
            s.Changed += facts.Add;
            var exit = s.Connections.Single(e => e.From == origin && e.To == WorldGraph.Delivery);
            Assert.AreSame(exit,ExplorationMapView.UsefulExit(s));
            s.Combat.Player.Position = exit.Door;
            Assert.IsTrue(s.Interact());
            Assert.AreEqual(WorldGraph.Delivery,s.State.Temporary.Space);
            var arrival = s.Combat.Player.Position;
            Assert.Greater(V.Distance(arrival,GameSession.ArchiveReturnSiraPosition),1.2f);
            var interior = ExplorationMapView.InteriorAction(s);
            Assert.IsTrue(interior.active);
            Assert.AreEqual(GameSession.ArchiveReturnSiraPosition,interior.position);
            Assert.IsNull(ExplorationMapView.UsefulExit(s));
            Assert.AreEqual(resolved,s.ArchiveReturnResolved);
            Assert.IsFalse(s.ArchiveCampaignCompleted);
            var revision = s.State.Revision;
            s.Combat.Player.Position = interior.position;
            if (resolved)
            {
                repo.Fault = StorageFault.BeforeReplace;
                Assert.IsFalse(s.Interact());
                Assert.AreEqual(revision,s.State.Revision);
                Assert.IsFalse(s.ArchiveCampaignCompleted);
                Assert.IsFalse(facts.Any(f => f.Kind == completion || f.Kind == "archive.return.read"));
                repo.Fault = StorageFault.None;
            }
            Assert.IsTrue(s.Interact());
            Assert.AreEqual(revision + (resolved ? 1 : 0),s.State.Revision);
            Assert.AreEqual(resolved,s.ArchiveCampaignCompleted);
            Assert.AreEqual(resolved ? 1 : 0,facts.Count(f => f.Kind == completion));
            if (!resolved) return;

            Assert.AreEqual(install ? "instalar" : "conservar",facts.Single(f => f.Kind == completion).Detail);
            Assert.AreEqual(s.ArchiveReturnReading,facts.Single(f => f.Kind == "archive.return.read").Detail);
            Assert.IsFalse(ExplorationMapView.InteriorAction(s).active);
            Assert.AreEqual("Campaña completada",s.ExpeditionObjective);
            byte[] saved = File.ReadAllBytes(repo.PathName);
            Assert.IsTrue(s.Interact());
            Assert.AreEqual(revision + 1,s.State.Revision);
            Assert.AreEqual(1,facts.Count(f => f.Kind == completion));
            CollectionAssert.AreEqual(saved,File.ReadAllBytes(repo.PathName));
            string folder = Path.GetDirectoryName(repo.PathName);
            s.Dispose();
            using var reopened = new FixtureRepository(folder);
            using var continued = new GameSession(new TestPhysics(),reopened,expedition:true,tramaFoundry:true,downstream:true,archiveRun:true);
            Assert.IsTrue(continued.ArchiveCampaignCompleted);
            Assert.AreEqual(install,continued.ReturnGateInstalled);
            Assert.AreEqual(!install,continued.ReturnPieceKept);
            Assert.AreEqual("Campaña completada",continued.ExpeditionObjective);
            CollectionAssert.AreEqual(saved,File.ReadAllBytes(reopened.PathName));
        }

        [Test]
        public void ArchiveKeeperDeflectsUntilTheEndOfItsCharge()
        {
            var combat=new CombatWorld(new TestPhysics(),null,false,NeedleKind.Thrown,PulseForm.Original,
                new V(0,0),space:WorldGraph.EchoTurns,foundry:true,tramaFoundry:true,archiveRun:true);
            var keeper=combat.Enemies.Single(CombatWorld.IsArchiveKeeper);
            float health=keeper.Health;
            combat.DamageEnemy(keeper,20,source:keeper.Position+V.Perpendicular(keeper.Aim));
            Assert.AreEqual(health,keeper.Health);
            for(int i=0;i<100&&keeper.AttackState!=1;i++)combat.Step(.02f,default);
            Assert.AreEqual(1,keeper.AttackState);
            Assert.That(CombatWorld.ArchiveChargeRange(keeper),Is.EqualTo(5.8f).Within(.01f));
            for(int i=0;i<150&&keeper.AttackState!=3;i++)
                combat.Step(.02f,new FrameInput{Move=new V(0,1)});
            Assert.AreEqual(3,keeper.AttackState);
            Assert.AreEqual(100,combat.Integrity.Value);
            combat.DamageEnemy(keeper,20,source:keeper.Position+keeper.Aim);
            Assert.AreEqual(health,keeper.Health);
            combat.DamageEnemy(keeper,20,source:keeper.Position+V.Perpendicular(keeper.Aim));
            Assert.AreEqual(health-20,keeper.Health);
            combat.Close();
        }

        [TestCase(1,84)]
        [TestCase(-1,100)]
        public void CabeceraShowsAndCoversOnlyOneExit(int side,int integrity)
        {
            var c=new CombatWorld(new TestPhysics(),null,false,NeedleKind.Thrown,
                PulseForm.Original,new V(-4,0),space:WorldGraph.Head,foundry:true,tramaFoundry:true,archiveRun:true);
            var winch=c.Enemies.Single(e=>e.Role==EnemyRole.CableWinch);
            c.Enemies.Single(e=>e.Role==EnemyRole.CrossShuttle).Recovery=9;
            for(int i=0;i<85&&winch.AttackState==0;i++)c.Step(.02f,default);
            Assert.AreEqual(1,winch.AttackState);
            Assert.That(c.CableSideLane(winch).Origin.y,Is.EqualTo(1.25f).Within(.01f));
            c.Player.Position=new V(-4,1.27f*side);
            for(int i=0;i<100;i++)c.Step(.02f,default);
            Assert.AreEqual(integrity,c.Integrity.Value);
            c.Close();
        }

        [Test]
        public void ViveroDoorsUseTheCounterpartAndLeaveFootprintClear()
        {
            Assert.IsTrue(WorldGraph.ValidateDownstream());
            Assert.AreEqual(16,WorldGraph.DownstreamSpaces.Length);
            Assert.AreEqual(42,WorldGraph.DownstreamConnections.Length);
            foreach (var edge in WorldGraph.DownstreamConnections)
            {
                var reverse=WorldGraph.DownstreamConnections.Single(e=>e.From==edge.To&&e.To==edge.From);
                var arrival=WorldGraph.DoorArrival(reverse);
                Assert.That(V.Distance(arrival,reverse.Door),Is.EqualTo(.76f).Within(.001f),edge.Id);
                var room=WorldGraph.FoundryLayout(edge.To);
                Assert.That(Math.Abs(arrival.x),Is.LessThan(room==null?8.9f:12.5f),edge.Id);
                Assert.That(Math.Abs(arrival.y),Is.LessThan(room==null?4f:6.5f),edge.Id);
                if(room!=null) Assert.IsFalse(room.Solids.Any(b=>b.Contains(arrival,.33f)),edge.Id);
            }
            var right=WorldGraph.ExpeditionConnections.Single(e=>e.Id=="entrada.galeria");
            Assert.That(WorldGraph.DoorArrival(right).x,Is.EqualTo(7.34f).Within(.001f));
            var high=WorldGraph.DownstreamConnections.Single(e=>e.Id=="vivero.injertos");
            Assert.That(WorldGraph.DoorArrival(high).x,Is.EqualTo(6));
        }

        [Test]
        public void CableWarnsAndHitsOnceBeforeItsMechanismOpens()
        {

            {
                var world=new CombatWorld(new TestPhysics(),null,false,NeedleKind.Thrown,
                    PulseForm.Original,new V(-4,0),space:WorldGraph.Beds,foundry:true,tramaFoundry:true);
                var winch=world.Enemies.Single();
                for(int i=0;i<53;i++)world.Step(.02f,default);
                Assert.AreEqual(EnemyRole.CableWinch,winch.Role);
                Assert.AreEqual(1,winch.AttackState);
                Assert.AreEqual(100,world.Integrity.Value);
                world.DamageEnemy(winch,20,1,world.Player.Position,true);
                Assert.AreEqual(48,winch.Health);
                for(int i=0;i<100;i++)world.Step(.02f,default);
                Assert.AreEqual(3,winch.AttackState);
                Assert.AreEqual(78,world.Integrity.Value);
                world.DamageEnemy(winch,20,2,world.Player.Position,true);
                Assert.AreEqual(28,winch.Health);
                world.Close();
            }
        }

        [Test]
        public void GallerySouthArrivalUsesTheCenterWhenSupplementalCoverIsRemoved()
        {
            using var repo=new FixtureRepository(Folder());
            repo.Commit(NoSpark.Renacimiento.Unity.FoundryExpeditionReview.InitialSnapshot(airRestored:true),0);
            using var session=new GameSession(new TestPhysics(),repo,expedition:true,tramaFoundry:true,downstream:true);
            Assert.IsTrue(session.Travel(StableIds.Encounter));
            Assert.IsTrue(session.Travel(WorldGraph.Passage));
            Assert.IsTrue(session.Travel(StableIds.Beyond));
            var combat=session.Combat;
            var door=session.Connections.Single(e=>e.Id=="galeria.paso");
            Assert.Less(V.Distance(door.Door,combat.Player.Position),GameSession.DoorUseRadius);
            Assert.AreEqual(ExpeditionCoverKind.None,combat.ExpeditionCover.kind);
            Assert.AreEqual(WorldGraph.DoorArrival(door),combat.Player.Position);
        }

        [Test]
        public void TramaSteamWarnsBeforeContactAndExposesTheBellows()
        {
            var world = new CombatWorld(new TestPhysics(), null, false, NeedleKind.Thrown,
                PulseForm.Original, new V(-3,0), space:WorldGraph.FoundryOvens, foundry:true, tramaFoundry:true);
            var bellows = world.Enemies.Single();
            Assert.AreEqual(EnemyRole.SlagBellows,bellows.Role);
            for (int i=0; i<48; i++) world.Step(.02f,default);
            Assert.AreEqual(1,bellows.AttackState);
            Assert.AreEqual(100,world.Integrity.Value);
            world.DamageEnemy(bellows,20,1,world.Player.Position,true);
            Assert.AreEqual(40,bellows.Health);
            for (int i=0; i<55; i++) world.Step(.02f,default);
            Assert.AreEqual(84,world.Integrity.Value);
            for (int i=0; i<35; i++) world.Step(.02f,default);
            Assert.AreEqual(3,bellows.AttackState);
            Assert.AreEqual(84,world.Integrity.Value);
            world.DamageEnemy(bellows,20,2,world.Player.Position,true);
            Assert.AreEqual(20,bellows.Health);
            world.Close();
        }

        [Test]
        public void TramaSteamCanBeDodgedAcrossTheAnnouncedLane()
        {
            var world = new CombatWorld(new TestPhysics(), null, false, NeedleKind.Thrown,
                PulseForm.Original, new V(-3,0), space:WorldGraph.FoundryOvens, foundry:true, tramaFoundry:true);
            var bellows = world.Enemies.Single();
            for (int i=0; i<48; i++) world.Step(.02f,default);
            var lane=world.SlagLane(bellows);
            Assert.IsTrue(lane.Contains(world.Player.Position));
            for (int i=0; i<25; i++) world.Step(.02f,new FrameInput{Move=V.Perpendicular(lane.Direction)});
            Assert.IsFalse(lane.Contains(world.Player.Position,world.Player.Radius));
            for (int i=0; i<75; i++) world.Step(.02f,default);
            Assert.AreEqual(3,bellows.AttackState);
            Assert.AreEqual(100,world.Integrity.Value);
            world.Close();
        }


        static string Folder()=>Path.Combine(FixtureRepository.AllowedRoot,"expedicion-c01-"+Guid.NewGuid().ToString("N"));
        static GameSession Open(string folder)
        {
            var r=new FixtureRepository(folder);
            r.Commit(NoSpark.Renacimiento.Unity.FoundryExpeditionReview.InitialSnapshot(airRestored:true),0);
            return new GameSession(new TestPhysics(),r,foundryCampaign:true,expedition:true);
        }
        static void Clear(GameSession s)
        {
            long execution=0;foreach(var e in s.Combat.Enemies){while(e.Alive){e.AttackState=3;s.Combat.DamageEnemy(e,100,++execution,source:e.Position+V.Perpendicular(e.Aim));}}
            s.Step(.02f,default);
        }
        static void ToStore(GameSession s){Assert.IsTrue(s.Travel(StableIds.Encounter));Assert.IsTrue(s.Travel(StableIds.Beyond));Assert.IsTrue(s.Travel(WorldGraph.FoundryEntry));Assert.IsTrue(s.Travel(WorldGraph.FoundryStore));}
        [Test]
        public void InitialWorkshopOffersTwinAndBounceAndReturnClearsTemporaryEffects()
        {
            string folder=Folder();
            using(var s=Open(folder))
            {
                Assert.IsTrue(s.FoundryExpedition&&s.Safe);
                ToStore(s);s.Combat.Player.Position=GameSession.TwinPosition;Assert.IsTrue(s.Interact());Assert.IsTrue(s.State.Temporary.TwinNeedle);Clear(s);
                Assert.IsTrue(s.Travel(WorldGraph.FoundryPressure));s.Combat.Player.Position=GameSession.BouncePosition;Assert.IsTrue(s.Interact());Assert.IsTrue(s.State.Temporary.BounceNeedle);
                Clear(s);Assert.IsTrue(s.Travel(WorldGraph.FoundryOvens));Clear(s);Assert.IsTrue(WorldGraph.Has(s.State.Restorations,WorldGraph.Draft),s.State.Temporary.Space+" rev "+s.State.Revision);Assert.IsTrue(s.Travel(WorldGraph.FoundryRegulation));Clear(s);Assert.IsTrue(s.Travel(WorldGraph.FoundryMain));Clear(s);s.Step(.02f,default);
                Assert.IsTrue(WorldGraph.Has(s.State.Restorations,WorldGraph.ExpeditionCeramic),"ceramic "+string.Join(",",s.State.Restorations));
var back=WorldGraph.Edge(s.State.Temporary.Space,StableIds.Bank,true);Assert.IsNotNull(back,"back edge from "+s.State.Temporary.Space);
Assert.IsTrue(s.RouteOpen(back),"route "+string.Join(",",s.State.UnlockedRoutes));
Assert.IsTrue(s.Combat.ClocksReady,"clocks "+s.Combat.Heart.Location+" "+s.Combat.Needle.Phase);
Assert.IsTrue(s.Travel(StableIds.Bank));
                Assert.IsFalse(s.State.Temporary.TwinNeedle||s.State.Temporary.BounceNeedle||s.State.Temporary.CursedEmber);Assert.IsTrue(s.State.TesaSupportRestored);
            }
            using(var r=new FixtureRepository(folder))using(var reopened=new GameSession(new TestPhysics(),r,foundryCampaign:true,expedition:true))
            {Assert.IsTrue(WorldGraph.Has(reopened.State.Restorations,WorldGraph.ExpeditionCeramic));Assert.IsTrue(reopened.State.Valid());}
        }
        [Test]
        public void LoomInstallConsumesTwinAfterItWasUsed()
        {
            using(var s=Open(Folder()))
            {
                ToStore(s);s.Combat.Player.Position=GameSession.TwinPosition;Assert.IsTrue(s.Interact());Clear(s);Assert.IsTrue(s.Travel(WorldGraph.FoundryPressure));Clear(s);Assert.IsTrue(s.Travel(WorldGraph.FoundryOvens));Clear(s);Assert.IsTrue(WorldGraph.Has(s.State.Restorations,WorldGraph.Draft),s.State.Temporary.Space+" rev "+s.State.Revision);Assert.IsTrue(s.Travel(WorldGraph.FoundryRegulation));
                s.Step(.5f,new FrameInput{Aim=V.right,Fire=true});s.Combat.Player.Position=GameSession.LoomPosition;Assert.IsTrue(s.Interact());Assert.IsTrue(s.LoomChoicePending);s.ResolveLoomChoice(true);
                Assert.IsFalse(s.State.Temporary.TwinNeedle);Assert.IsTrue(WorldGraph.Has(s.State.Restorations,WorldGraph.ExpeditionLoom));
            }
        }
        [Test]
        public void KeepBranchRetainsTwinUntilTheExpeditionEnds()
        {
            using(var s=Open(Folder()))
            {
                ToStore(s);s.Combat.Player.Position=GameSession.TwinPosition;Assert.IsTrue(s.Interact());Clear(s);Assert.IsTrue(s.Travel(WorldGraph.FoundryPressure));Clear(s);Assert.IsTrue(s.Travel(WorldGraph.FoundryOvens));Clear(s);Assert.IsTrue(WorldGraph.Has(s.State.Restorations,WorldGraph.Draft),s.State.Temporary.Space+" rev "+s.State.Revision);Assert.IsTrue(s.Travel(WorldGraph.FoundryRegulation));
                s.Step(.5f,new FrameInput{Aim=V.right,Fire=true});s.Combat.Player.Position=GameSession.LoomPosition;Assert.IsTrue(s.Interact());s.ResolveLoomChoice(false);
                Assert.IsTrue(s.State.Temporary.TwinNeedle);Assert.IsFalse(WorldGraph.Has(s.State.Restorations,WorldGraph.ExpeditionLoom));
            }
        }
        [Test]
        public void LastEmberRequiresInteractionAndDefeatResetsIt()
        {
            using(var s=Open(Folder()))
            {
                ToStore(s);Clear(s);Assert.IsTrue(s.Travel(WorldGraph.FoundryPressure));Clear(s);Assert.IsTrue(s.Travel(WorldGraph.FoundryOvens));s.Combat.Player.Position=GameSession.LastEmberPosition;Assert.IsTrue(s.Interact());Assert.AreEqual(20,s.State.Temporary.Integrity);Assert.IsTrue(s.State.Temporary.CursedEmber);
                s.Combat.DamagePlayer(25);s.Step(.8f,default);s.Combat.DamagePlayer(25);s.Step(.8f,default);Assert.IsTrue(s.Defeated);Assert.IsTrue(s.Retry());Assert.IsFalse(s.State.Temporary.CursedEmber);
            }
        }

        [Test]
        public void SecondOvensEncounterPreservesTheEarnedRouteAcrossReopen()
        {
            string folder=Folder();
            using(var s=Open(folder))
            {
                ToStore(s);Clear(s);
                Assert.IsTrue(s.Travel(WorldGraph.FoundryPressure));Clear(s);
                Assert.IsTrue(s.Travel(WorldGraph.FoundryOvens));
                Assert.AreEqual(EnemyRole.Porter,s.Combat.Enemies[0].Role);
                Clear(s);
                Assert.IsTrue(s.Travel(WorldGraph.FoundryRegulation));Clear(s);
                Assert.IsTrue(s.Travel(WorldGraph.FoundryMain));Clear(s);
                Assert.IsTrue(s.Travel(StableIds.Bank));
                ToStore(s);
                Assert.IsTrue(s.Travel(WorldGraph.FoundryPressure));Clear(s);
                Assert.IsTrue(s.Travel(WorldGraph.FoundryOvens));
                Assert.IsTrue(s.State.Valid());
                Assert.IsTrue(WorldGraph.Has(s.State.ClearedSpaces,WorldGraph.FoundryOvens));
                Assert.IsTrue(WorldGraph.Has(s.State.Restorations,WorldGraph.Draft));
                Assert.IsFalse(s.State.SecondOvensCleared);
                Assert.AreEqual(2,s.Combat.Enemies.Count);
            }
            using(var repository=new FixtureRepository(folder))
            using(var s=new GameSession(new TestPhysics(),repository,expedition:true))
            {
                var edge=WorldGraph.Edge(WorldGraph.FoundryOvens,WorldGraph.FoundryRegulation,true);
                Assert.IsTrue(s.RouteOpen(edge));
                Assert.IsFalse(s.Combat.Completed);
                Assert.IsFalse(s.Travel(WorldGraph.FoundryRegulation));
                Clear(s);
                Assert.IsTrue(s.State.SecondOvensCleared);
                Assert.IsTrue(s.Travel(WorldGraph.FoundryRegulation));
                Assert.IsTrue(s.Travel(WorldGraph.FoundryOvens));
                Assert.IsTrue(s.Combat.Completed);
            }
            using(var repository=new FixtureRepository(folder))
            using(var s=new GameSession(new TestPhysics(),repository,expedition:true))
            {
                Assert.IsTrue(s.State.SecondOvensCleared);
                Assert.IsTrue(s.State.Temporary.EncounterCleared);
                Assert.IsTrue(s.Combat.Completed);
                var revision=s.State.Revision;
                s.Step(.02f,default);
                Assert.AreEqual(revision,s.State.Revision);
            }
        }

        [Test]
        public void SecondVisitOffersExclusiveChoiceAndPerforatesTwoTargets()
        {
            var d=NoSpark.Renacimiento.Unity.FoundryExpeditionReview.InitialSnapshot(airRestored:true);
            d.ExpeditionCount=2;d.Temporary.Space=d.Checkpoint=WorldGraph.FoundryEntry;d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,WorldGraph.FoundryEntry);
            string folder=Folder();
            using(var r=new FixtureRepository(folder,WorldGraph.ExpeditionContent))
            {
                r.Commit(d,0);
                using(var s=new GameSession(new TestPhysics(),r,foundryCampaign:true,expedition:true))
                {
                    s.Combat.Player.Position=GameSession.SecondBouncePosition;Assert.IsTrue(s.Interact());Assert.IsTrue(s.State.Temporary.BounceNeedle);Assert.IsFalse(s.State.Temporary.PiercingNeedle);
                }
            }
            var w=new CombatWorld(new TestPhysics(),null,false,NeedleKind.Thrown,PulseForm.Original,new V(-11,0),space:WorldGraph.FoundryPressure,foundry:true);
            w.ConfigureExpedition(true,false,true,false);w.Player.Position=V.zero;w.Enemies[0].Position=new V(1,0);w.Enemies[1].Position=new V(2.5f,0);
            w.Step(.5f,new FrameInput{Aim=V.right,Fire=true});
            Assert.Less(w.Enemies[0].Health,56);Assert.Less(w.Enemies[1].Health,48);w.Close();
        }
    }
}













