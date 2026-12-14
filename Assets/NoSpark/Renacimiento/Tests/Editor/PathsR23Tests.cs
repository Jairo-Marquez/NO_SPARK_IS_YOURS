using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using NoSpark.Renacimiento.Persistence;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class PathsR23Tests : ReviewTestScope
    {
        internal static SaveData Prior()
        {
            var data=CisternR22Tests.Prior();
            foreach(var room in new[]{ WorldGraph.CisternTrail,WorldGraph.CisternRefuge,WorldGraph.CisternArch,
                WorldGraph.CisternVessels,WorldGraph.CisternWell,WorldGraph.CisternSpillway,WorldGraph.CisternGallery })
            {
                data.DiscoveredSpaces=WorldGraph.Add(data.DiscoveredSpaces,room);
                if(WorldGraph.Find(room).Encounter) data.ClearedSpaces=WorldGraph.Add(data.ClearedSpaces,room);
            }
            foreach(var fact in new[]{ WorldGraph.CisternLow,WorldGraph.CisternRescue,WorldGraph.CisternRestored })
                data.Restorations=WorldGraph.Add(data.Restorations,fact);
            data.Checkpoint=data.Temporary.Space=WorldGraph.CisternRefuge;
            Assert.That(data.Valid());
            return data;
        }

        static GameSession Open(FixtureRepository repository,bool paths=true)=>
            new(new TestPhysics(),repository,expedition:true,tramaFoundry:true,downstream:true,archiveRun:true,
                expandedRescueEdition:true,deliveryEdition:true,dungeonAccessEdition:true,randomPowerOffers:true,
                windEdition:true,cisternEdition:true,pathsEdition:paths);

        static Connection Edge(GameSession s,string to)=>s.Connections.Single(edge=>edge.From==s.State.Temporary.Space&&edge.To==to);

        static void Visit(GameSession s,string to)
        {
            var edge=Edge(s,to);
            Assert.That(s.RouteOpen(edge),$"Destination closed: {to}");
            s.Combat.Player.Position=edge.Door;
            Assert.That(s.Interact(),Is.True,s.Error);
            if(to==WorldGraph.PathsSeedroom||to==WorldGraph.PathsEntry)
                Assert.That(s.PendingDungeonName,Is.Not.Null,"La incursión pide confirmación antes de guardar la entrada.");
            if(s.PendingArchivePrompt==ArchivePrompt.Enter)
            {
                var prior=s.State.Revision;
                s.ResolveArchivePrompt(false);
                Assert.That(s.State.Revision,Is.EqualTo(prior));
                Assert.That(s.Interact(),Is.True);
                s.ResolveArchivePrompt(true);
            }
            Assert.That(s.State.Temporary.Space,Is.EqualTo(to),s.Error);
        }

        static void Clear(GameSession s)
        {
            foreach(var actor in s.Combat.Enemies) s.Combat.DamageEnemy(actor,1000);
            s.Step(.02f,default);
            Assert.That(s.State.ClearedSpaces,Does.Contain(s.State.Temporary.Space),s.Error);
        }

        [Test]
        public void CampaignAddsBothRoutesAndKeepsR22Prefix()
        {
            Assert.That(WorldGraph.PathsCampaignSpaces.Take(48),Is.EqualTo(WorldGraph.CisternCampaignSpaces));
            Assert.That(WorldGraph.PathsCampaignConnections.Take(126),Is.EqualTo(WorldGraph.CisternCampaignConnections));
            Assert.That(WorldGraph.PathsCampaignSpaces.Length,Is.EqualTo(58));
            Assert.That(WorldGraph.PathsCampaignConnections.Length,Is.EqualTo(154));
            Assert.That(WorldGraph.ValidatePathsCampaign(),Is.True);
        }

        [Test]
        public void QuarryCanBeCompletedWithoutVisitingTheOrchards()
        {
            using var repository=new FixtureRepository(Path.Combine(FixtureRepository.AllowedRoot,"r23-quarry"));
            repository.Commit(Prior(),0);
            using var s=Open(repository);
            Visit(s,WorldGraph.PathsJunction);
            Assert.That(s.RouteOpen(Edge(s,WorldGraph.PathsOrchard)),Is.True);
            Assert.That(s.ExpeditionNextDoor,Is.Null);
            Visit(s,WorldGraph.PathsMarks);
            Assert.That(s.RouteOpen(Edge(s,WorldGraph.PathsGlass)),Is.False);
            Visit(s,WorldGraph.PathsEntry);
            Clear(s);
            Visit(s,WorldGraph.PathsRun);
            Clear(s);
            Visit(s,WorldGraph.PathsBoss);
            Assert.That(s.RouteOpen(Edge(s,WorldGraph.PathsOverlook)),Is.False);
            Clear(s);
            Visit(s,WorldGraph.PathsOverlook);
            Visit(s,WorldGraph.WindLookout);
            Assert.That(repository.Load().PathsMainClear,Is.True);
            Assert.That(repository.Load().DiscoveredSpaces,Does.Not.Contain(WorldGraph.PathsOrchard));
        }

        [Test]
        public void OrchardCanReturnToJunWithoutQuarryAndPersistsSecretAndPlantStock()
        {
            using var repository=new FixtureRepository(Path.Combine(FixtureRepository.AllowedRoot,"r23-orchard"));
            repository.Commit(Prior(),0);
            using var s=Open(repository);
            Visit(s,WorldGraph.PathsJunction);
            Visit(s,WorldGraph.PathsOrchard);
            Visit(s,WorldGraph.PathsGlass);
            s.Combat.Player.Position=GameSession.PathsPrint;
            Assert.That(s.Interact(),Is.True);
            var revision=s.State.Revision;
            Assert.That(s.Interact(),Is.True);
            Assert.That(s.State.Revision,Is.EqualTo(revision));
            s.Combat.Player.Position=GameSession.PathsLatch;
            Assert.That(s.Interact(),Is.True);
            Assert.That(s.RouteOpen(Edge(s,WorldGraph.PathsMarks)),Is.True);
            Visit(s,WorldGraph.PathsOrchard);
            Visit(s,WorldGraph.PathsSeedroom);
            Assert.That(s.Combat.SeedNorthClosed,Is.True);
            Assert.That(s.PathsRetreat(Edge(s,WorldGraph.PathsOrchard)),Is.True);
            Visit(s,WorldGraph.PathsOrchard);
            Assert.That(s.State.ClearedSpaces,Does.Not.Contain(WorldGraph.PathsSeedroom));
            Visit(s,WorldGraph.PathsSeedroom);
            revision=s.State.Revision;
            s.Combat.Player.Position=GameSession.PathsCrank;
            Assert.That(s.Interact(),Is.True);
            Assert.That(s.Combat.SeedNorthClosed,Is.False);
            Assert.That(s.State.Revision,Is.EqualTo(revision));
            var north=WorldGraph.SeedShutter(true);
            var south=WorldGraph.SeedShutter(false);
            Assert.That(north.Contains(new V(-1.7f,2.3f)));
            Assert.That(north.Contains(new V(-1.7f,-2.3f)),Is.False);
            Assert.That(south.Contains(new V(-1.7f,-2.3f)));
            Assert.That(s.RouteOpen(Edge(s,WorldGraph.PathsTerrace)),Is.False);
            Clear(s);
            s.Combat.Player.Position=GameSession.PathsTray;
            Assert.That(s.Interact(),Is.True);
            Visit(s,WorldGraph.PathsTerrace);
            Visit(s,WorldGraph.Grafts);
            Assert.That(repository.Load().PathsPlantsSafe,Is.True);
            Assert.That(repository.Load().PathsSecretRead,Is.True);
            Assert.That(repository.Load().PathsMainClear,Is.False);
            Assert.That(repository.Load().Schema,Is.EqualTo(2));
        }

        [Test]
        public void PreviousEditionRejectsNewCheckpointAndArchivesRemainCompatible()
        {
            using var repository=new FixtureRepository(Path.Combine(FixtureRepository.AllowedRoot,"r23-compat"));
            repository.Commit(Prior(),0);
            using(var s=Open(repository))
            {
                Assert.That(s.State.Checkpoint,Is.EqualTo(WorldGraph.CisternRefuge));
                Visit(s,WorldGraph.PathsJunction);
            }
            using var same=new FixtureRepository(Path.Combine(FixtureRepository.AllowedRoot,"r23-compat"));
            Assert.Throws<InvalidOperationException>(()=>Open(same,false));
        }

        [Test]
        public void CaballeteCanBeHurtDuringChargeAndTurnsTowardANewTarget()
        {
            var events=new List<string>();
            var world=new CombatWorld(new TestPhysics(),(k,d,_,at)=>events.Add(k),false,NeedleKind.Thrown,
                PulseForm.Original,V.zero,space:WorldGraph.PathsBoss,archiveRun:true,expedition:true,pathsEdition:true);
            var boss=world.PathsCaballete;
            world.Player.Position=new V(1.9f,0);
            world.DamageEnemy(boss,74);
            Assert.That(boss.Health,Is.EqualTo(52));
            for(int i=0;i<250&&boss.AttackState!=2;i++) world.Step(.02f,default);
            Assert.That(boss.AttackState,Is.EqualTo(2));
            world.DamageEnemy(boss,20);
            Assert.That(boss.Health,Is.EqualTo(32));
            world.Player.Position=new V(-5,2.24f);
            for(int i=0;i<110&&events.Count(e=>e=="paths.shown")<2;i++) world.Step(.02f,default);
            Assert.That(events.Count(e=>e=="paths.shown"),Is.EqualTo(2));
            Assert.That(boss.Aim.y,Is.GreaterThan(.10f));
            Assert.That(world.Integrity.Value,Is.EqualTo(100));
        }

        [Test]
        public void LimestoneStopCancelsSecondChargeAfterMigaLeavesTheAnnouncedLine()
        {
            var events=new List<string>();
            var physics=new TestPhysics();
            foreach(var rock in WorldGraph.PathsObstacles(WorldGraph.PathsBoss))
                physics.Walls.Add(new Influence(new V(rock.xMin,(rock.yMin+rock.yMax)*.5f),
                    V.right,rock.xMax-rock.xMin,rock.yMax-rock.yMin));
            var world=new CombatWorld(physics,(k,d,_,at)=>events.Add(k),false,NeedleKind.Thrown,
                PulseForm.Original,V.zero,space:WorldGraph.PathsBoss,archiveRun:true,expedition:true,pathsEdition:true);
            var boss=world.PathsCaballete;
            world.Player.Position=new V(1.2f,1.58f);
            world.DamageEnemy(boss,74);
            for(int i=0;i<200&&boss.AttackState!=1;i++) world.Step(.02f,default);
            Assert.That(boss.AttackState,Is.EqualTo(1));
            world.Player.Position=new V(1.2f,-1.55f);
            for(int i=0;i<140&&!events.Contains("paths.marker");i++) world.Step(.02f,default);
            Assert.That(events.Count(e=>e=="paths.shown"),Is.EqualTo(1));
            Assert.That(events,Does.Contain("paths.marker"));
            Assert.That(world.Integrity.Value,Is.EqualTo(100));
        }

        [Test]
        public void DesanudadoraUsesCentreAndLeavesAnUncoveredLaneInEveryCycle()
        {
            var world=new CombatWorld(new TestPhysics(),null,false,NeedleKind.Thrown,PulseForm.Original,
                V.zero,space:WorldGraph.WindCounterweight,windEdition:true,pathsEdition:true);
            var boss=world.WindGuardian;
            Assert.That(world.WindRay(boss,0).origin.y,Is.EqualTo(0));
            Assert.That(world.WindRay(boss,1).origin.y,Is.EqualTo(1.4f));
            var left=new HashSet<float>();
            for(int cycles=0;cycles<3;cycles++)
            {
                float a=world.WindRay(boss,0).origin.y,b=world.WindRay(boss,1).origin.y;
                left.Add(a);
                Assert.That(a,Is.Not.EqualTo(b));
                for(int i=0;i<700;i++)
                {
                    world.Player.Position=new V(0,new[]{0f,1.4f,-1.4f}.Single(y=>y!=a&&y!=b));
                    world.Step(.02f,default);
                    if(world.WindRay(boss,0).origin.y!=a) break;
                }
            }
            Assert.That(left,Is.EquivalentTo(new[]{0f,1.4f,-1.4f}));
            Assert.That(world.Integrity.Value,Is.EqualTo(100));
        }
    }
}
