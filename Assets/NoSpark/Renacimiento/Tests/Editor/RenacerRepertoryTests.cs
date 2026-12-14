using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
using NUnit.Framework;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class RenacerRepertoryTests : ReviewTestScope
    {
        [TestCase("horquilla")]
        [TestCase("condensador")]
        [TestCase("bobinador")]
        public void AtlasAndCuesImportWithTheirProductionContract(string name)
        {
            const string path="NoSpark/Renacimiento/RenacerR17/";
            var atlas=UnityEngine.Resources.Load<UnityEngine.Texture2D>(path+name);
            Assert.That(atlas,Is.Not.Null);
            Assert.That(atlas.width,Is.EqualTo(1152));
            Assert.That(atlas.height,Is.EqualTo(96));
            Assert.That(atlas.filterMode,Is.EqualTo(UnityEngine.FilterMode.Point));
            foreach (string cue in new[]{"aviso","accion","caida"})
            {
                var audio=UnityEngine.Resources.Load<UnityEngine.AudioClip>(path+"r17_"+name+"_"+cue);
                Assert.That(audio,Is.Not.Null,cue);
                Assert.That(audio.frequency,Is.EqualTo(48000));
                Assert.That(audio.channels,Is.EqualTo(1));
                Assert.That(audio.length,Is.GreaterThan(.24f));
            }
        }

        static CombatWorld World(string room, IWorldPhysics physics=null, List<string> trace=null,int visit=3) =>
            new CombatWorld(physics??new TestPhysics(),(kind,actor,execution,amount)=>trace?.Add(kind+"/"+actor),
                false,NeedleKind.Thrown,PulseForm.Original,new V(-11,0),space:room,
                foundry:true,tramaFoundry:true,archiveRun:true,expedition:true,repertoryVisit:visit,allowDodge:false);

        static void Until(CombatWorld world, Func<bool> condition, float seconds=4)
        {
            for(int i=0;i<(int)(seconds*100)&&!condition();i++) world.Step(.01f,default);
            Assert.That(condition(),Is.True);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void HorquillaLocksPredictedStepAndWalkingCanReverseIt(bool stay)
        {
            var world=World(WorldGraph.FoundryStore);
            var actor=world.Enemies.Single();
            world.Player.Position=actor.Position-new V(1.65f,0);
            actor.Recovery=0;
            world.Step(.01f,new FrameInput { Move=new V(0,1) });
            V mark=actor.AttackPoint;
            Assert.That(actor.AttackState,Is.EqualTo(1));
            Assert.That(mark.y-world.Player.Position.y,Is.GreaterThan(.85f));
            if (stay) world.Player.Position=mark;
            else world.Step(.20f,new FrameInput { Move=new V(0,-1) });
            Assert.That(V.Distance(mark,actor.AttackPoint),Is.Zero);
            Until(world,()=>actor.AttackState==3);
            Assert.That(world.Integrity.Value,Is.EqualTo(stay?89:100));
            Assert.That(actor.Recovery,Is.GreaterThan(1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CondensadorAlternatesWarnedLanesAndCoverClipsItsDischarge(bool covered)
        {
            var physics=new TestPhysics();
            if (covered) physics.Walls.Add(new Influence(new V(1,0),V.right,.20f,4.2f));
            var trace=new List<string>();
            var world=World(WorldGraph.FoundryPressure,physics,trace);
            var vent=world.Enemies[0];
            world.Enemies[1].Recovery=30;
            V target=new V(-1.2f,-1.07f);
            world.Player.Position=target;
            Until(world,()=>vent.AttackState==1);
            Assert.That(vent.PatternStep,Is.EqualTo(0));
            V end=world.VentEnd(vent,0);
            Assert.That(end.x,covered?Is.GreaterThan(1):Is.LessThan(target.x));
            Until(world,()=>vent.AttackState==2);
            Assert.That(vent.PatternStep,Is.EqualTo(1));
            Assert.That(world.Integrity.Value,Is.EqualTo(covered?100:90));
            Until(world,()=>vent.AttackState==3);
            Assert.That(world.Integrity.Value,Is.EqualTo(covered?100:90));
            Assert.That(trace.Count(x=>x=="r17.strike/r17.condensador"),Is.EqualTo(2));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BobinadorAnnouncesOneRepositionInRecoveryAndDefeatCutsTheCable(bool cut)
        {
            var world=World(WorldGraph.FoundryPressure,visit:4);
            var support=world.Enemies.Single(e=>e.Role==EnemyRole.Bobinador);
            var ally=world.ReelAlly;
            world.Enemies[0].Recovery=30;
            world.Player.Position=new V(3,-.9f);
            support.Recovery=0;
            ally.AttackState=3;
            ally.Recovery=1.4f;
            ally.PatternStep=1;
            float health=ally.Health;
            V position=ally.Position;
            Until(world,()=>support.AttackState==1);
            V goal=world.ReelDestination;
            Assert.That(V.Distance(goal,position),Is.GreaterThan(1.6f));
            if (cut) world.DamageEnemy(support,100);
            else Until(world,()=>support.AttackState==3);
            if (cut) world.Step(1.04f,default);
            Assert.That(ally.Health,Is.EqualTo(health));
            Assert.That(ally.PatternStep,Is.EqualTo(1));
            Assert.That(ally.Position.x,cut?Is.GreaterThan(position.x):Is.LessThan(position.x-.9f));
        }

        [Test]
        public void BobinadorAfterAllyFallsUsesOrdinaryProjectileAndVictoryCancelsIt()
        {
            var world=World(WorldGraph.FoundryPressure,visit:4);
            var support=world.Enemies.Single(e=>e.Role==EnemyRole.Bobinador);
            world.DamageEnemy(world.ReelAlly,100);
            world.DamageEnemy(world.Enemies[0],100);
            world.Player.Position=support.Position-new V(3,0);
            Until(world,()=>world.Projectiles.Exists(x=>x.Active&&x.Team==Team.Enemy));
            var shot=world.Projectiles.Single();
            world.DamageEnemy(support,100);
            Assert.That(world.Completed,Is.True);
            Assert.That(shot.Active,Is.False);
            world.Step(2,default);
            Assert.That(world.Integrity.Value,Is.EqualTo(100));
        }

        static SaveData Seed(string room, int visit, bool cleared=false)
        {
            var seed=FoundryExpeditionReview.InitialSnapshot(trama:true,airRestored:true);
            seed.ExpeditionCount=visit;
            seed.Temporary.ExpeditionNumber=room==StableIds.Beyond ? 0 : visit;
            seed.Checkpoint=seed.Temporary.Space=room;
            seed.Temporary.EncounterCleared=cleared;
            seed.SecondOvensCleared=visit>=2;
            seed.Restorations=WorldGraph.Add(seed.Restorations,WorldGraph.Draft);
            seed.UnlockedRoutes=WorldGraph.Add(seed.UnlockedRoutes,WorldGraph.OvenRoute);
            seed.ClearedSpaces=new[] {StableIds.Encounter,WorldGraph.FoundryRegulation,WorldGraph.FoundryOvens};
            if (cleared) seed.ClearedSpaces=seed.ClearedSpaces.Concat(new[]
                {WorldGraph.FoundryStore,WorldGraph.FoundryPressure}).ToArray();
            seed.DiscoveredSpaces=seed.DiscoveredSpaces.Concat(seed.ClearedSpaces).Append(room).Distinct().ToArray();
            return seed;
        }

        static string Profile(SaveData seed)
        {
            Assert.That(seed.Valid(),Is.True);
            string path=Path.Combine(FixtureRepository.AllowedRoot,"arquetipos-"+Guid.NewGuid().ToString("N"));
            using var repo=new FixtureRepository(path);
            repo.Commit(seed,0);
            return path;
        }

        static GameSession Open(string path,bool feature=true) => new GameSession(new TestPhysics(),
            new FixtureRepository(path),expedition:true,tramaFoundry:true,downstream:true,archiveRun:true,
            renacerCombat:true,repertory:feature);

        [TestCase(1,true,false)]
        [TestCase(2,true,false)]
        [TestCase(3,false,false)]
        [TestCase(3,true,true)]
        [TestCase(4,true,true)]
        [TestCase(5,true,false)]
        public void OnlyPendingRepertoryExpeditionsUseNewRoles(int visit,bool enabled,bool newRoles)
        {
            using var session=Open(Profile(Seed(WorldGraph.FoundryPressure,visit)),enabled);
            Assert.That(session.Combat.Enemies.Any(a=>CombatWorld.IsRepertoryEnemy(a.Role)),Is.EqualTo(newRoles));
            Assert.That(session.Combat.RenacerEncounter,Is.EqualTo(visit==1));
        }

        [TestCase(2)]
        [TestCase(3)]
        public void GalleryStartsRepertoryExpeditionsUsingExistingClearMarkers(int previous)
        {
            using var session=Open(Profile(Seed(StableIds.Beyond,previous,true)));
            Assert.That(session.Travel(WorldGraph.FoundryEntry),Is.True);
            int visit=previous+1;
            Assert.That(session.State.ExpeditionCount,Is.EqualTo(visit));
            Assert.That(session.State.ClearedSpaces,Does.Contain(WorldGraph.FoundryRegulation));
            Assert.That(session.State.ClearedSpaces,Does.Contain(WorldGraph.FoundryOvens));
            Assert.That(session.State.ClearedSpaces.Any(room=>CombatWorld.RepertoryRoom(room,visit)),Is.False);
            Assert.That(session.State.SecondOvensCleared,Is.True);
            Assert.That(session.Travel(WorldGraph.FoundryStore),Is.True);
            if (visit==3) Assert.That(session.Combat.Enemies.Single().Role,Is.EqualTo(EnemyRole.Horquilla));
            else
            {
                Assert.That(session.Combat.Completed,Is.True);
                Assert.That(session.Travel(WorldGraph.FoundryPressure),Is.True);
                Assert.That(session.Combat.ReelAlly,Is.Not.Null);
            }
        }

        [Test]
        public void DefeatRetryVictoryAndReopenKeepSchemaAndIntegrity()
        {
            string path=Profile(Seed(WorldGraph.FoundryPressure,4));
            using (var session=Open(path))
            {
                while (!session.Defeated)
                {
                    session.Combat.DamagePlayer(25);
                    session.Step(.80f,default);
                }
                Assert.That(session.Retry(),Is.True);
                Assert.That(session.Combat.RepertoryEncounter,Is.True);
                session.Combat.DamagePlayer(20);
                foreach (var actor in session.Combat.Enemies) session.Combat.DamageEnemy(actor,100);
                session.Step(.01f,default);
                Assert.That(session.State.Temporary.EncounterCleared,Is.True);
                Assert.That(session.State.Temporary.Integrity,Is.EqualTo(80));
            }
            using var continued=Open(path);
            Assert.That(continued.State.Schema,Is.EqualTo(2));
            Assert.That(continued.State.ExpeditionCount,Is.EqualTo(4));
            Assert.That(continued.Combat.Completed,Is.True);
            Assert.That(continued.Combat.RepertoryEncounter,Is.False);
            Assert.That(continued.Combat.Integrity.Value,Is.EqualTo(80));
        }
    }
}
