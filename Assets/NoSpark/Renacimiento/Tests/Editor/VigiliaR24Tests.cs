using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
using UnityEngine;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class VigiliaR24Tests : ReviewTestScope
    {
        static SaveData Prior(bool north)
        {
            var data=PathsR23Tests.Prior();
            var prefix=new[]{WorldGraph.PathsJunction,WorldGraph.PathsMarks,WorldGraph.PathsEntry,WorldGraph.PathsRun,
                WorldGraph.PathsBoss,WorldGraph.PathsOverlook};
            var bottom=new[]{WorldGraph.PathsJunction,WorldGraph.PathsOrchard,WorldGraph.PathsGlass};
            foreach(var room in north?prefix:bottom)
            {
                data.DiscoveredSpaces=WorldGraph.Add(data.DiscoveredSpaces,room);
                if(WorldGraph.Find(room).Encounter)data.ClearedSpaces=WorldGraph.Add(data.ClearedSpaces,room);
            }
            if(!north)data.Restorations=WorldGraph.Add(data.Restorations,WorldGraph.PathsCartography);
            data.Checkpoint=data.Temporary.Space=north?WorldGraph.PathsOverlook:WorldGraph.PathsGlass;
            data.Temporary.EncounterCleared=false;
            Assert.That(data.Valid());
            return data;
        }

        static GameSession Open(FixtureRepository repo,bool vigilia=true)=>
            new(new TestPhysics(),repo,expedition:true,tramaFoundry:true,downstream:true,archiveRun:true,
                expandedRescueEdition:true,deliveryEdition:true,dungeonAccessEdition:true,randomPowerOffers:true,
                windEdition:true,cisternEdition:true,pathsEdition:true,vigiliaEdition:vigilia);

        static Connection Edge(GameSession s,string to)=>s.Connections.Single(e=>e.From==s.State.Temporary.Space&&e.To==to);
        static void Go(GameSession s,string next)
        {
            var edge=Edge(s,next);
            Assert.That(s.RouteOpen(edge),Is.True,next);
            s.Combat.Player.Position=edge.Door;
            Assert.That(s.Interact(),Is.True,s.Error);
            if(next==WorldGraph.VigiliaBench)
            {
                Assert.That(s.PendingDungeonName,Is.EqualTo(WorldGraph.VigiliaDungeonName));
                var revision=s.State.Revision;
                s.ResolveArchivePrompt(false);
                Assert.That(s.State.Revision,Is.EqualTo(revision));
                Assert.That(s.Interact(),Is.True);
                s.ResolveArchivePrompt(true);
            }
            Assert.That(s.State.Temporary.Space,Is.EqualTo(next),s.Error);
        }

        static void Finish(GameSession s)
        {
            foreach(var actor in s.Combat.Enemies)s.Combat.DamageEnemy(actor,1000);
            s.Step(.02f,default);
            Assert.That(s.State.ClearedSpaces,Does.Contain(s.State.Temporary.Space),s.Error);
        }

        [Test]
        public void PreservesTheR23GraphAndAddsTenRoomsAndAValidReturn()
        {
            Assert.That(WorldGraph.VigiliaCampaignSpaces.Take(58),Is.EqualTo(WorldGraph.PathsCampaignSpaces));
            Assert.That(WorldGraph.VigiliaCampaignConnections.Take(154),Is.EqualTo(WorldGraph.PathsCampaignConnections));
            Assert.That(WorldGraph.VigiliaCampaignSpaces.Length,Is.EqualTo(68));
            Assert.That(WorldGraph.VigiliaCampaignConnections.Length,Is.EqualTo(178));
            Assert.That(WorldGraph.ValidateVigiliaCampaign(),Is.True);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void IndependentApproachesReachTheSameNarrativeAndPersistWithoutEachOther(bool north)
        {
            using var repo=new FixtureRepository(Path.Combine(FixtureRepository.AllowedRoot,north?"r24-north":"r24-south"));
            repo.Commit(Prior(north),0);
            using var s=Open(repo);
            Go(s,north?WorldGraph.VigiliaEaves:WorldGraph.VigiliaAsh);
            Go(s,WorldGraph.VigiliaAtrium);
            Assert.That(s.RouteOpen(Edge(s,north?WorldGraph.VigiliaAsh:WorldGraph.VigiliaEaves)),Is.False);
            s.Combat.Player.Position=GameSession.VigiliaTally;
            Assert.That(s.Interact(),Is.True);
            Go(s,WorldGraph.VigiliaBench);
            s.Combat.Player.Position=WorldGraph.VigiliaLamp(0);
            var revision=s.State.Revision;
            Assert.That(s.Interact(),Is.True);
            Assert.That(s.Combat.VigiliaMirrorAimed(0),Is.True);
            Assert.That(s.Combat.VigiliaMirrorAimed(1),Is.False);
            Assert.That(s.State.Revision,Is.EqualTo(revision));
            Go(s,WorldGraph.VigiliaPlatform);
            Assert.That(s.Combat.VigiliaMirrorAimed(0),Is.False);
            Finish(s);
            Go(s,WorldGraph.VigiliaMarkers);
            Assert.That(s.Combat.Enemies.Select(e=>e.Role),Is.EquivalentTo(new[]{EnemyRole.Broncista,EnemyRole.Cimbra}));
            Finish(s);
            Go(s,WorldGraph.VigiliaRest);
            if(!north)
            {
                Go(s,WorldGraph.VigiliaSide);
                Finish(s);
                s.Combat.Player.Position=GameSession.VigiliaCopies;
                Assert.That(s.Interact(),Is.True);
                Go(s,WorldGraph.VigiliaRest);
            }
            Go(s,WorldGraph.VigiliaBoss);
            Assert.That(s.RouteOpen(Edge(s,WorldGraph.VigiliaExit)),Is.False);
            Finish(s);
            Go(s,WorldGraph.VigiliaExit);
            Assert.That(s.RouteOpen(Edge(s,WorldGraph.Delivery)),Is.False);
            s.Combat.Player.Position=GameSession.VigiliaRecord;
            Assert.That(s.Interact(),Is.True);
            var readRevision=s.State.Revision;
            Assert.That(s.Interact(),Is.True);
            Assert.That(s.State.Revision,Is.EqualTo(readRevision));
            Go(s,WorldGraph.Delivery);
            s.Combat.Player.Position=GameSession.VigiliaSira;
            Assert.That(s.Interact(),Is.True);
            var snapshot=repo.Load();
            Assert.That(snapshot.Schema,Is.EqualTo(2));
            Assert.That(snapshot.VigiliaRecordRead&&snapshot.VigiliaMapMarked,Is.True);
            Assert.That(snapshot.VigiliaCopiesFound,Is.EqualTo(!north));
        }

        [Test]
        public void R23AdmitsItsOriginalSnapshotButRejectsNewChapterProgress()
        {
            string path=Path.Combine(FixtureRepository.AllowedRoot,"r24-compat");
            using(var oldRepo=new FixtureRepository(path))
            {
                oldRepo.Commit(Prior(true),0);
                using var original=Open(oldRepo,false);
                Assert.That(original.State.Checkpoint,Is.EqualTo(WorldGraph.PathsOverlook));
            }
            using(var newRepo=new FixtureRepository(path))
            {
                using var current=Open(newRepo);
                Go(current,WorldGraph.VigiliaEaves);
            }
            using var reopened=new FixtureRepository(path);
            Assert.Throws<InvalidOperationException>(()=>Open(reopened,false));
        }

        sealed class MirrorPhysics:IWorldPhysics,IProjectileSurfacePhysics,IVigiliaMirrorPhysics
        {
            readonly object mirror=new();
            public CombatWorld World;
            public V Move(V origin,float radius,V step)=>origin+step;
            public float? SolidEntry(V from,V to,float radius)=>ProjectileSolidEntry(from,to,radius)?.Fraction;
            public bool Visible(V from,V to)=>!SolidEntry(from,to,.01f).HasValue;
            public bool ReceiverVisible(V from,V to,bool cartTarget)=>Visible(from,to);
            public void SetCart(V center,V size){}
            public bool IsVigiliaMirror(object surface)=>ReferenceEquals(surface,mirror);
            public SolidSurfaceContact? ProjectileSolidEntry(V from,V to,float radius,SolidSurfaceContact? departure=null)
            {
                if(departure.HasValue&&ReferenceEquals(departure.Value.Surface,mirror))return null;
                V center=WorldGraph.VigiliaMirrorCenter(0),axis=WorldGraph.VigiliaMirrorAxis(0,World?.VigiliaMirrorAimed(0)==true);
                var normal=V.Perpendicular(axis);
                var step=to-from;
                float dot=V.Dot(step,normal);
                if(Math.Abs(dot)<1e-5)return null;
                if(dot>0){dot=-dot;normal=-normal;}
                float t=V.Dot(center-from,normal)/dot;
                if(t<0||t>1||Math.Abs(V.Dot(V.Lerp(from,to,t)-center,axis))>1.03)return null;
                return new SolidSurfaceContact(t,normal,V.zero,mirror,null);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AlignmentReflectsDiscsToDifferentPhysicalDestinations(bool aligned)
        {
            var events=new List<string>();
            var physics=new MirrorPhysics();
            var world=new CombatWorld(physics,(k,d,_,amount)=>events.Add(k),false,NeedleKind.Thrown,
                PulseForm.Original,V.zero,space:WorldGraph.VigiliaBoss,archiveRun:true,expedition:true,vigiliaEdition:true);
            physics.World=world;
            if(aligned)world.ToggleVigiliaMirror(0);
            world.Player.Position=new V(-.8f,0);
            for(int i=0;i<220;i++)world.Step(.02f,default);
            Assert.That(events,Does.Contain("vigilia.reflect"));
            Assert.That(world.VigiliaAnchorIntact(0),Is.EqualTo(!aligned));
            Assert.That(world.VigiliaAnchorIntact(1),Is.True);
            float hp=world.VigiliaHinge.Health;
            world.DamageEnemy(world.VigiliaHinge,20);
            Assert.That(world.VigiliaHinge.Health,Is.EqualTo(hp-20));
        }

        [Test]
        public void AllCinematicPlatesAndOriginalScoreArePresentForTheApprovedReveal()
        {
            var cut=R04Presentation.VigiliaPlates;
            Assert.That(cut.Length,Is.EqualTo(6));
            Assert.That(cut[3].Text,Does.Contain("antiguo héroe"));
            Assert.That(cut[4].Text,Does.Contain(WorldGraph.VigiliaDestination));
            foreach(var plate in cut)
            {
                var image=Resources.Load<Texture2D>("NoSpark/Renacimiento/RenacerR24/relato/"+plate.Asset);
                Assert.That(image,Is.Not.Null,plate.Asset);
                Assert.That(image.width,Is.GreaterThanOrEqualTo(1600));
                Assert.That(image.width/(float)image.height,Is.EqualTo(16f/9).Within(.003f));
            }
            var score=Resources.Load<AudioClip>("NoSpark/Renacimiento/RenacerR24/r24_evacuacion");
            Assert.That(score,Is.Not.Null);
            Assert.That(score.length,Is.GreaterThanOrEqualTo(cut.Sum(plate=>plate.Seconds)));
        }
    }
}
