using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class RenacerExpansionTests : ReviewTestScope
    {
        const float Frame = .02f;

        sealed class Arena : IDisposable
        {
            public CombatWorld World;
            public TestPhysics Flat;
            public readonly IWorldPhysics Physics;
            public readonly List<(string kind,string actor,float time,float amount)> Facts = new();
            readonly GameObject root;

            public Arena(string room,V position,bool physical = false,bool expansion = true)
            {
                root = physical ? new GameObject("Colliders Renacer R-04") : null;
                Flat = physical ? null : new TestPhysics();
                IWorldPhysics physics = physical ? new UnityPhysics(null,root.transform) : Flat;
                Physics = physics;
                World = new CombatWorld(physics,(kind,actor,_,amount)=>Facts.Add((kind,actor,World.Elapsed,amount)),
                    false,NeedleKind.Thrown,PulseForm.Original,position,despertar:true,space:room,foundry:true,
                    tramaFoundry:true,archiveRun:true,expedition:true,surfaceRicochet:true,renacerCombat:true,
                    renacerExpansion:expansion);
                if (!root) return;
                var perimeter = World.Footprint == null ? RoomFootprints.Perimeter(World.Room != null) :
                    World.Footprint.Perimeter.Select(p=>p.Wall).ToArray();
                foreach (var box in perimeter.Concat(World.Room?.Solids ?? Array.Empty<Box>())
                    .Concat(World.ExpeditionCover.kind == ExpeditionCoverKind.None ?
                        Array.Empty<Box>() : new[]{World.ExpeditionCover.footprint}))
                {
                    var wall = new GameObject("Sólido QA");
                    wall.transform.SetParent(root.transform);
                    wall.transform.position = UnityPhysics.ToUnity(RoomFootprints.Center(box));
                    wall.AddComponent<BoxCollider2D>().size = UnityPhysics.ToUnity(RoomFootprints.Size(box));
                    wall.AddComponent<SolidTag>();
                }
                Physics2D.SyncTransforms();
            }

            public Combatant Single(EnemyRole role) => World.Enemies.Single(e=>e.Role==role);
            public void Until(Func<bool> done,float seconds,Func<FrameInput> input=null)
            {
                for (int i=0;i<seconds/Frame && !done() && !World.Defeated;i++)
                    World.Step(Frame,input==null?default:input());
                Assert.IsTrue(done(),string.Join(" | ",Facts.TakeLast(12)));
            }
            public void Dispose()
            {
                World.Close();
                if (root) Object.DestroyImmediate(root);
            }
        }

        [TestCase(StableIds.Encounter,EnemyRole.CinderPress,2)]
        [TestCase(WorldGraph.ReturnSluice,EnemyRole.RotarySieve,3)]
        [TestCase(WorldGraph.FoundryRegulation,EnemyRole.CinderPress,3)]
        [TestCase(WorldGraph.Beds,EnemyRole.WaxSealer,2)]
        [TestCase(WorldGraph.Head,EnemyRole.CinderPress,3)]
        [TestCase(WorldGraph.EchoDepot,EnemyRole.WaxSealer,3)]
        [TestCase(WorldGraph.FirstDeliveryHall,EnemyRole.RotarySieve,2)]
        [TestCase(WorldGraph.DispatchDock,EnemyRole.WaxSealer,2)]
        public void EightAuthoredRoomsKeepTheirGraphAndFreeActorSpawns(string room, EnemyRole role, int alive)
        {
            using var a = new Arena(room,new V(-8,0));
            var actor = a.Single(role);
            Assert.AreEqual(alive,a.World.Enemies.Count(e=>e.Alive));
            Assert.IsTrue(CombatWorld.RenacerNewRoom(room));
            Assert.IsTrue(a.World.Footprint?.Contains(actor.Position,actor.Radius) ?? true);
            Assert.IsFalse(a.World.Room?.Solids.Any(b=>b.Contains(actor.Position,actor.Radius)) ?? false);
            Assert.IsTrue(a.World.ExpeditionCover.kind == ExpeditionCoverKind.None ||
                !a.World.ExpeditionCover.footprint.Contains(actor.Position,actor.Radius));
            Assert.AreEqual(26,WorldGraph.ArchiveRunSpaces.Length);
            Assert.AreEqual(70,WorldGraph.ArchiveRunConnections.Length);
            using var old = new Arena(room,new V(-8,0),expansion:false);
            Assert.IsFalse(old.World.Enemies.Exists(e=>CombatWorld.IsRenacerExpansionRole(e.Role)));
            Assert.AreSame(old.World.Room,a.World.Room);
        }

        [TestCase(WorldGraph.FoundryStore,EnemyRole.RollingScreen,2)]
        [TestCase(WorldGraph.FirstDeliveryAntechamber,EnemyRole.RopeRegulator,3)]
        public void ExistingPilotStateMachineRemainsSelected(string room,EnemyRole role,int count)
        {
            using var a = new Arena(room,new V(-8,0));
            Assert.IsFalse(CombatWorld.RenacerNewRoom(room));
            Assert.AreEqual(count,a.World.Enemies.Count(e=>e.Alive));
            Assert.IsTrue(a.Single(role).Alive);
        }

        [TestCase(StableIds.Encounter,EnemyRole.CinderPress,"r04.press.charge")]
        [TestCase(WorldGraph.ReturnSluice,EnemyRole.RotarySieve,"r04.sieve.fan")]
        [TestCase(WorldGraph.Beds,EnemyRole.WaxSealer,"r04.seal.stamp")]
        public void DistinctWarningsLockAndPermitAnOrdinaryEscape(string room,EnemyRole role,string resolution)
        {
            using var a = new Arena(room,new V(0,0));
            var e = a.Single(role);
            foreach (var other in a.World.Enemies.Where(x=>x!=e)) other.Health=0;
            a.World.Player.Position=e.Position+new V(-2,0);
            a.Until(()=>e.AttackState==1,4);
            V aim=e.Aim, point=e.AttackPoint;
            for (int f=0;f<30;f++)
            {
                a.World.Step(Frame,new FrameInput{Move=new V(0,1)});
                Assert.AreEqual(aim,e.Aim);
                Assert.AreEqual(point,e.AttackPoint);
            }
            a.Until(()=>a.Facts.Any(f=>f.kind==resolution),2);
            a.Until(()=>e.AttackState==3,2);
            Assert.AreEqual(100,a.World.Integrity.Value);
            Assert.AreEqual(role==EnemyRole.RotarySieve ? 3 : 0,a.Facts.Count(f=>f.kind=="projectile.emitted"));
        }

        [Test]
        public void ChargeStopsAtSolidAndDoesNotDamageBeyondIt()
        {
            using var a = new Arena(StableIds.Encounter,new V(0,0));
            var e=a.Single(EnemyRole.CinderPress);
            foreach (var other in a.World.Enemies.Where(x=>x!=e)) other.Health=0;
            a.World.Player.Position=e.Position+new V(2.2f,0);
            a.Until(()=>e.AttackState==1,4);
            float wall=e.Position.x+1.25f;
            a.Flat.Walls.Add(new Influence(new V(wall,e.Position.y),V.right,.2f,3));
            a.Until(()=>e.AttackState==3,3);
            Assert.Less(e.Position.x,wall);
            Assert.AreEqual(100,a.World.Integrity.Value);
        }

        [Test]
        public void PressArmorsTheFrontDuringTravelButCanBeInterruptedFromAFlank()
        {
            using var a = new Arena(StableIds.Encounter,new V(0,0));
            var e = a.Single(EnemyRole.CinderPress);
            foreach (var x in a.World.Enemies.Where(x=>x!=e)) x.Health=0;
            a.World.Player.Position=e.Position+new V(-2,0);
            float health=e.Health;
            a.Until(()=>e.AttackState==1,4);
            a.World.DamageEnemy(e,5,source:e.Position+V.Perpendicular(e.Aim),projectile:true);
            Assert.AreEqual(3,e.AttackState);
            Assert.IsTrue(a.Facts.Any(f=>f.kind=="r04.warning.interrupted"));
            a.Until(()=>e.AttackState==2,6);
            a.World.DamageEnemy(e,5,source:e.Position+e.Aim,projectile:true);
            Assert.AreEqual(health-5,e.Health);
            a.World.DamageEnemy(e,5,source:e.Position-e.Aim,projectile:true);
            Assert.AreEqual(health-10,e.Health);
        }

        [Test]
        public void EffectiveHitCancelsASealBeforeItStamps()
        {
            using var a = new Arena(WorldGraph.Beds,new V(-3,0));
            var e=a.Single(EnemyRole.WaxSealer);
            foreach (var x in a.World.Enemies.Where(x=>x!=e)) x.Health=0;
            a.Until(()=>e.AttackState==1,4);
            a.World.DamageEnemy(e,5,projectile:true);
            a.Until(()=>e.AttackState==3,2);
            for (int i=0;i<70;i++) a.World.Step(Frame,default);
            Assert.IsFalse(a.Facts.Any(f=>f.kind=="r04.seal.stamp"));
            Assert.AreEqual(100,a.World.Integrity.Value);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LavaderoClearsByMovementAndAimedNeedle(bool equipped)
        {
            using var a = new Arena(StableIds.Encounter,new V(-7.6f,0),true);
            if (equipped) a.World.ConfigureExpedition(true,true,true,false,true,true);
            a.Until(()=>a.World.Completed,38,()=>
            {
                V player=a.World.Player.Position;
                var target=a.World.Enemies.Where(e=>e.Alive).OrderBy(e=>V.Distance(e.Position,player)).First();
                V delta=target.Position-player;
                V move=delta.magnitude>2.3f?delta.normalized:V.zero;
                if (target.AttackState is 1 or 2 && delta.magnitude<4.2f) move=V.Perpendicular(target.Aim);
                return new FrameInput{Aim=delta.normalized,Move=move,Fire=delta.magnitude<4.35f};
            });
            Assert.IsFalse(a.World.Defeated);
            Assert.IsTrue(a.Facts.Any(f=>f.kind=="needle.started"));
        }

        [Test]
        public void CampanaKeepsThreeClosuresAndPredictsOnlyBeforeLock()
        {
            using var a = new Arena(WorldGraph.FoundryMain,new V(0,0));
            var bell=a.World.RedesignedCampana;
            Assert.AreEqual(3,bell.Health);
            bell.AttackState=3;
            a.World.DamageEnemy(bell,20,1,source:new V(5,1),projectile:true);
            Assert.AreEqual(2,bell.Health);
            a.Until(()=>a.World.CampanaPrimaryWarning,4);
            a.Until(()=>a.World.CampanaSecondaryWarning,3,()=>new FrameInput{Move=new V(0,1)});
            V fixedSecond=a.World.CampanaSecondaryAim;
            Assert.Greater(fixedSecond.y,(a.World.Player.Position-bell.Position).normalized.y);
            a.Until(()=>a.Facts.Count(x=>x.kind=="campana.corridor.hit")==2,3,()=>new FrameInput{Move=new V(0,-1)});
            Assert.AreEqual(fixedSecond,a.World.CampanaSecondaryAim);
            var strikes=a.Facts.Where(x=>x.kind=="campana.corridor.hit").ToArray();
            Assert.That(strikes[1].time-strikes[0].time,Is.EqualTo(.88f).Within(.02f));
            a.Until(()=>bell.AttackState==3,1);
            Assert.That(bell.Recovery,Is.EqualTo(2.60f).Within(.025f));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ExpandedCampanaClearsInPhysicalRoomByMovementAndFire(bool equipped)
        {
            using var a = new Arena(WorldGraph.FoundryMain,new V(-10.94f,0),true);
            if (equipped) a.World.ConfigureExpedition(true,true,true,false,false,false);
            V? escape=null;
            a.Until(()=>a.World.Completed,75,()=>CampanaSceneTests.CombatInput(a.World,a.Physics,ref escape));
            Assert.IsFalse(a.World.Defeated);
            Assert.AreEqual(3,a.Facts.Count(f=>f.kind=="enemy.damage"&&f.actor==a.World.RedesignedCampana.Id));
        }

        [Test]
        public void CanalRetargetsAfterTheFirstClosureAndKeepsItsOpening()
        {
            using var a = new Arena(WorldGraph.Canal,new V(2,2.7f));
            var pump=a.Single(EnemyRole.WaterPump);
            pump.AttackState=3;
            a.World.DamageEnemy(pump,20,1,source:new V(2,2.7f),projectile:true);
            Assert.AreEqual(2,pump.Health);
            a.Until(()=>pump.AttackState==1,3);
            var aim=pump.Aim;
            Assert.That(V.Dot(aim,(a.World.Player.Position-pump.Position).normalized),Is.GreaterThan(.99));
            a.Until(()=>pump.AttackState==3,3,()=>new FrameInput{Move=V.Perpendicular(aim)});
            Assert.AreEqual(aim,pump.Aim);
            Assert.That(pump.Recovery,Is.EqualTo(2.9f).Within(.025f));
            Assert.AreEqual(100,a.World.Integrity.Value);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SortingDefensePersistsOneAttemptAndKeepsServiceAndRoutes(bool win)
        {
            string path=Path.Combine(FixtureRepository.AllowedRoot,"r04-mesa-"+Guid.NewGuid().ToString("N"));
            using (var repo=new FixtureRepository(path))
            {
                repo.Commit(SortingSeed(),0);
                using var session=Open(repo);
                var world=session.Combat;
                Assert.IsTrue(session.DefenseVisible);
                Assert.IsTrue(session.DistributionReady);
                Assert.AreEqual(3,world.DefenseWavesTotal);
                world.Player.Position=world.DefenseTarget;
                Assert.IsTrue(session.Interact());
                Assert.IsTrue(session.State.SortingDefenseAttemptUsed);
                Assert.IsFalse(session.State.DefenseAttemptUsed);
                if (win)
                {
                    for (int wave=1;wave<=3;wave++)
                    {
                        Assert.AreEqual(wave,world.DefenseWaveNumber);
                        foreach (var enemy in world.Enemies.Where(e=>e.Alive))
                        {
                            enemy.AttackState=3;
                            world.DamageEnemy(enemy,100,source:enemy.Position-enemy.Aim);
                        }
                        for (int tick=0;tick<160;tick++) session.Step(Frame,default);
                    }
                    Assert.AreEqual(DefensePhase.Won,world.Defense);
                }
                else
                {
                    for (int tick=0;tick<1100 && world.Defense!=DefensePhase.Lost;tick++)
                        session.Step(Frame,default);
                    Assert.AreEqual(DefensePhase.Lost,world.Defense);
                }
                Assert.AreEqual(win,session.State.SortingDefenseVictory);
                Assert.IsTrue(session.DistributionReady);
                Assert.AreEqual(2,session.State.Schema);
            }
            using var reopen=new FixtureRepository(path);
            using var continued=Open(reopen);
            Assert.IsTrue(continued.State.SortingDefenseAttemptUsed);
            Assert.AreEqual(win,continued.State.SortingDefenseVictory);
            Assert.IsFalse(continued.DefenseInteractionAvailable);
            Assert.IsTrue(continued.RouteOpen(continued.Connections.Single(e=>e.From==WorldGraph.DistributionRoom &&
                e.To==WorldGraph.DispatchDock)));
        }

        [Test]
        public void SortingDefenseCanBeWonWithInitialNeedleAndRoomColliders()
        {
            using var arena=new Arena(WorldGraph.DistributionRoom,new V(-6,-4.94f),true);
            string path=Path.Combine(FixtureRepository.AllowedRoot,"r04-mesa-control-"+Guid.NewGuid().ToString("N"));
            using var repo=new FixtureRepository(path);
            repo.Commit(SortingSeed(),0);
            using var session=Open(repo,arena.Physics);
            var c=session.Combat;
            V[] pathToControl={new V(-6,0),new V(-2.25f,0),new V(-2.25f,-1.22f),
                new V(3.1f,-1.22f),new V(4.5f,1.15f),new V(5.85f,1.15f)};
            foreach (V point in pathToControl)
            {
                for (int i=0;i<230 && V.Distance(c.Player.Position,point)>.14f;i++)
                    session.Step(Frame,new FrameInput{Move=(point-c.Player.Position).normalized});
                Assert.That(V.Distance(c.Player.Position,point),Is.LessThan(.15f));
            }
            Assert.IsTrue(session.Interact());
            session.Changed += fact =>
            {
                if (fact.Kind=="defense.wave" || fact.Kind=="defense.hit" || fact.Kind=="defense.victory")
                    TestContext.WriteLine($"{fact.Kind} wave={c.DefenseWaveNumber} mechanism={c.DefenseIntegrity} player={c.Integrity.Value}");
            };
            for (int i=0;i<3200 && c.DefenseActive && !c.Defeated;i++)
                session.Step(Frame,SortingInput(c,arena.Physics));
            Assert.IsTrue(session.State.SortingDefenseVictory,
                $"Wave {c.DefenseWaveNumber}, mechanism {c.DefenseIntegrity}, Miga {c.Integrity.Value} at {c.Player.Position.x},{c.Player.Position.y}; "+
                string.Join(", ",c.Enemies.Where(e=>e.Alive).Select(e=>$"{e.Id} {e.Health} / {e.AttackState}")));
            Assert.AreEqual(3,c.DefenseWaveNumber);
            Assert.Greater(c.DefenseIntegrity,0);
        }

        static FrameInput SortingInput(CombatWorld c,IWorldPhysics physics)
        {
            V player=c.Player.Position;
            if (c.Defense==DefensePhase.Rest)
            {
                V center=new V(6.5f,1.8f)-player;
                return new FrameInput{Move=center.magnitude>.14f?center.normalized:V.zero};
            }
            Combatant attacker=c.DefenseAttacker;
            var target=attacker.Alive?attacker:c.Enemies.Where(e=>e.Alive)
                .OrderBy(e=>V.Distance(e.Position,player)).FirstOrDefault();
            if (target==null) return default;
            V delta=target.Position-player;
            V move=delta.magnitude>2.85f?delta.normalized:V.zero;
            bool fire=delta.magnitude<4.30f && physics.Visible(player,target.Position);
            if ((target.Role==EnemyRole.Porter || target.Role==EnemyRole.CinderPress) &&
                target.AttackState!=3 && V.Dot(-delta.normalized,target.Aim)>.24f)
            {
                fire=false;
                move=V.Perpendicular(delta.normalized)*(player.y>2.4f?-1:1);
            }
            if (target.Role==EnemyRole.CrossShuttle && target.AttackState!=3) fire=false;
            if (!physics.Visible(player,target.Position) && move.sqrMagnitude<.01f)
                move=new V(0,player.y>2.2f?-1:1);
            if (move.sqrMagnitude>.01f &&
                V.Distance(physics.Move(player,c.Player.Radius,move*.20f),player)<.045f)
                move=V.Perpendicular(move)*(player.y>0?-1:1);
            return new FrameInput{Move=move,Aim=delta.normalized,Fire=fire};
        }

        static GameSession Open(FixtureRepository repo,IWorldPhysics physics=null) => new GameSession(physics??new TestPhysics(),repo,expedition:true,
            expeditionKey:"renacer-r04-test",tramaFoundry:true,downstream:true,archiveRun:true,
            surfaceRicochet:true,renacerCombat:true,randomPowerOffers:true,renacerExpansion:true);

        static SaveData SortingSeed()
        {
            var d=FoundryExpeditionReview.InitialSnapshot(airRestored:true);
            d.Content=WorldGraph.ArchiveRunContent;
            d.ExpeditionCount=d.Temporary.ExpeditionNumber=1;
            d.Temporary.Space=d.Checkpoint=WorldGraph.DistributionRoom;
            d.Temporary.EncounterCleared=true;
            d.FirstDeliveryStarted=d.FirstDeliveryClosed=true;
            d.ClearedSpaces=new[]{StableIds.Encounter,WorldGraph.FoundryStore,WorldGraph.FoundryPressure,
                WorldGraph.FoundryOvens,WorldGraph.FoundryRegulation,WorldGraph.FoundryMain,WorldGraph.Canal,
                WorldGraph.Beds,WorldGraph.Head,WorldGraph.EchoTurns,WorldGraph.EchoDepot,WorldGraph.FirstDeliveryHall,
                WorldGraph.FirstDeliveryAntechamber,WorldGraph.DistributionRoom};
            d.DiscoveredSpaces=d.DiscoveredSpaces.Concat(d.ClearedSpaces).Concat(new[]{WorldGraph.Delivery,
                WorldGraph.EchoWorkshop}).Distinct().ToArray();
            d.Restorations=d.Restorations.Concat(new[]{WorldGraph.Draft,WorldGraph.Circuit,WorldGraph.Heat,
                WorldGraph.ExpeditionCeramic,WorldGraph.TesaRepair,WorldGraph.CanalFlow,WorldGraph.Irrigation,
                WorldGraph.ArchiveDone,WorldGraph.DistributionRestored}).ToArray();
            d.UnlockedRoutes=d.UnlockedRoutes.Concat(new[]{WorldGraph.OvenRoute,WorldGraph.MainRoute,
                WorldGraph.InternalShortcut,WorldGraph.FoundryShortcut}).ToArray();
            return d;
        }

        [TestCase("r04_prensa")]
        [TestCase("r04_criba")]
        [TestCase("r04_lacrador")]
        public void OriginalAtlasImportsEveryFrame(string asset)
        {
            var texture=Resources.Load<Texture2D>("NoSpark/Renacimiento/Art/Enemies/"+asset);
            Assert.IsNotNull(texture);
            Assert.AreEqual(512,texture.width);
            Assert.AreEqual(256,texture.height);
        }
    }
}
