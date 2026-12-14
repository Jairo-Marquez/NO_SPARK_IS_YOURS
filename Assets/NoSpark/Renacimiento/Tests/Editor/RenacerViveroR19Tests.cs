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
    public sealed class RenacerViveroR19Tests : ReviewTestScope
    {
        static CombatWorld Open(string room,List<string> facts=null,bool edition=true,bool safe=false) =>
            new CombatWorld(new TestPhysics(),(kind,detail,exec,amount)=>facts?.Add(kind),safe,
                NeedleKind.Thrown,PulseForm.Original,new V(-9.2f,0),space:room,foundry:true,
                tramaFoundry:true,archiveRun:true,expedition:true,renacerExpansion:true,viveroEdition:edition);

        static void Until(CombatWorld world,Func<bool> predicate)
        {
            for(int i=0;i<500&&!predicate();i++) world.Step(.01f,default);
            Assert.That(predicate(),Is.True);
        }

        [Test]
        public void AdditionsReplaceOnlyThePendingEncounters()
        {
            var beds=Open(WorldGraph.Beds);
            Assert.That(beds.Enemies.Single(),Is.SameAs(beds.Sembradora));
            Assert.That(Open(WorldGraph.Beds,edition:false).Enemies.Count,Is.EqualTo(2));
            Assert.That(Open(WorldGraph.Beds,safe:true).Sembradora,Is.Null);
            var head=Open(WorldGraph.Head);
            Assert.That(head.StaggeredHead,Is.True);
            Assert.That(head.Enemies.Select(e=>e.Role),Is.EqualTo(new[]{EnemyRole.CableWinch,EnemyRole.CrossShuttle}));
            Assert.That(Open(WorldGraph.Head,edition:false).Enemies.Count,Is.EqualTo(3));
            Assert.That(Open(WorldGraph.Grafts,safe:true).Enemies,Is.Empty);
            Assert.That(Open(WorldGraph.Delivery,safe:true).Enemies,Is.Empty);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CapsulesLockToTheirRowAndCanBeAvoided(bool evade)
        {
            var events=new List<string>();
            var beds=Open(WorldGraph.Beds,events);
            Until(beds,()=>beds.Sembradora.AttackState==1);
            var first=beds.SeedCenter(0);
            var second=beds.SeedCenter(1);
            beds.Player.Position=first+new V(0,evade?1.5f:0);
            beds.Step(.50f,default);
            Assert.That(beds.CurrentSeed,Is.Zero);
            Assert.That(V.Distance(first,beds.SeedCenter(0)),Is.Zero);
            Until(beds,()=>beds.CurrentSeed==1);
            Assert.That(beds.Integrity.Value,Is.EqualTo(evade?100:87));
            beds.Player.Position=second+new V(0,evade?1.5f:0);
            Until(beds,()=>beds.CurrentSeed==3);
            Assert.That(events.Count(e=>e=="vivero.seed.strike"),Is.EqualTo(3));
            Assert.That(events.Count(e=>e=="vivero.seed.contact"),Is.EqualTo(evade?0:1));
            Assert.That(beds.Integrity.Value,Is.EqualTo(evade?100:87));
        }

        [Test]
        public void DefeatingBasketCancelsTheSalvoAndClosesHostileShots()
        {
            var events=new List<string>();
            var beds=Open(WorldGraph.Beds,events);
            Until(beds,()=>beds.Sembradora.AttackState==1);
            var hostile=beds.Spawn(new V(0,0),-V.right,3,5,10,Team.Enemy,false);
            beds.DamageEnemy(beds.Sembradora,60);
            beds.Step(2,default);
            Assert.That(hostile.Active,Is.False);
            Assert.That(beds.Completed,Is.True);
            Assert.That(events,Does.Not.Contain("vivero.seed.strike"));
        }

        [Test]
        public void HeadUsesTwoSeparateWindowsAndLosesSideWithThePartner()
        {
            var events=new List<string>();
            var head=Open(WorldGraph.Head,events);
            var winch=head.Enemies[0];
            Until(head,()=>winch.AttackState==1);
            var side=head.CableSideLane(winch);
            Assert.That(side,Is.Not.Null);
            head.Player.Position=new V(-9.2f,side.Origin.y);
            Until(head,()=>winch.AttackState==2);
            Assert.That(head.ViveroPrimaryActive(winch),Is.True);
            Assert.That(head.ViveroSideActive(winch),Is.False);
            Assert.That(head.Integrity.Value,Is.EqualTo(100));
            Until(head,()=>events.Contains("vivero.head.second"));
            Assert.That(head.ViveroPrimaryActive(winch),Is.False);
            Assert.That(head.ViveroSideActive(winch),Is.True);
            Assert.That(head.Integrity.Value,Is.EqualTo(84));
            head.DamageEnemy(head.Enemies[1],100);
            Assert.That(head.CableSideLane(winch),Is.Null);
        }

        [Test]
        public void OptionalReadingsNeverMutateSchemaOrJun()
        {
            var seed=MechanismDefenseTests.Seed();

            seed.Checkpoint=seed.Temporary.Space=WorldGraph.Delivery;
            seed.Temporary.EncounterCleared=false;
            var path=Path.Combine(FixtureRepository.AllowedRoot,"r19-lecturas");
            using var repo=new FixtureRepository(path);
            repo.Commit(seed,0);
            using var s=new GameSession(new TestPhysics(),repo,expedition:true,tramaFoundry:true,
                downstream:true,archiveRun:true,viveroEdition:true);
            long before=s.State.Revision;
            s.Combat.Player.Position=GameSession.WaterGauge;
            Assert.That(s.Interact(),Is.True);
            Assert.That(s.Interact(),Is.True);
            Assert.That(s.State.Revision,Is.EqualTo(before));
            Assert.That(s.State.Schema,Is.EqualTo(2));
            s.Combat.Player.Position=GameSession.JunPosition;
            Assert.That(s.Interact(),Is.True);
            Assert.That(s.State.Irrigated,Is.True);
            Assert.That(s.State.Revision,Is.EqualTo(before));
        }

        [Test]
        public void AtlasAndFourAlignedThemesLoadAtAuthoredResolution()
        {
            const string root="NoSpark/Renacimiento/RenacerR19/";
            var atlas=Resources.Load<Texture2D>(root+"sembradora");
            Assert.That(atlas,Is.Not.Null);
            Assert.That(atlas.width,Is.EqualTo(768));
            Assert.That(atlas.height,Is.EqualTo(96));
            foreach (string key in new[]{"seco","regado","bancales","cabecera"})
            {
                var clip=Resources.Load<AudioClip>(root+"r19_"+key);
                Assert.That(clip,Is.Not.Null);
                Assert.That(clip.frequency,Is.EqualTo(48000));
                Assert.That(clip.samples,Is.EqualTo(864000));
            }
        }
    }
}
