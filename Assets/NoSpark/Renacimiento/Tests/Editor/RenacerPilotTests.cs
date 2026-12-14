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
    public sealed class RenacerPilotTests : ReviewTestScope
    {
        const string Store = WorldGraph.FoundryStore;
        const string Ante = WorldGraph.FirstDeliveryAntechamber;
        const float Frame = .02f;

        sealed class Arena : IDisposable
        {
            public readonly CombatWorld World;
            public readonly List<(string kind, string actor, float time)> Trace = new();
            public readonly TestPhysics Test;
            readonly GameObject root;

            public Arena(string room, V start, bool inScene = false)
            {
                root = inScene ? new GameObject("Sólidos del piloto QA") : null;
                Test = inScene ? null : new TestPhysics();
                IWorldPhysics physics = inScene ? new UnityPhysics(null, root.transform) : Test;
                World = new CombatWorld(physics, (k, a, _, amount) => Trace.Add((k,a,World.Elapsed)),
                    false, NeedleKind.Thrown, PulseForm.Original, start, space: room, foundry: true,
                    tramaFoundry: true, archiveRun: true, expedition: true, surfaceRicochet: true);
                if (root)
                {
                    foreach (var box in RoomFootprints.Perimeter(true).Concat(World.Room.Solids)
                        .Append(World.ExpeditionCover.footprint))
                    {
                        var solid = new GameObject("Sólido de la planta actual");
                        solid.transform.SetParent(root.transform);
                        solid.transform.position = UnityPhysics.ToUnity(RoomFootprints.Center(box));
                        solid.AddComponent<BoxCollider2D>().size = UnityPhysics.ToUnity(RoomFootprints.Size(box));
                        solid.AddComponent<SolidTag>();
                    }
                    Physics2D.SyncTransforms();
                }
            }

            public Combatant Actor(EnemyRole role) => World.Enemies.Single(e => e.Role == role);
            public void Step(FrameInput input = default)
            {
                World.Step(Frame, input);
                Assert.LessOrEqual(World.Enemies.Count(e => e.Alive && (e.AttackState == 1 || e.AttackState == 2)), 1);
            }
            public void Until(Func<bool> predicate, float seconds, Func<FrameInput> input = null)
            {
                for (int i = 0; i < Mathf.CeilToInt(seconds / Frame) && !predicate(); i++)
                    Step(input == null ? default : input());
                Assert.IsTrue(predicate(), string.Join(" | ", Trace.TakeLast(13)));
            }
            public void VerifyTurns()
            {
                bool occupied = false;
                float released = -1;
                int count = 0;
                foreach (var item in Trace.Where(e => e.kind == "r03a.turn" || e.kind == "r03a.released"))
                {
                    if (item.kind == "r03a.turn")
                    {
                        Assert.IsFalse(occupied);
                        if (released >= 0) Assert.GreaterOrEqual(item.time - released, CombatWorld.PilotTurnGap - .0001f);
                        occupied = true;
                        count++;
                    }
                    else
                    {
                        Assert.IsTrue(occupied);
                        occupied = false;
                        released = item.time;
                    }
                }
                Assert.Positive(count);
            }
            public void Dispose()
            {
                World.Close();
                if (root) Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void ScreenWaitsWestAndCanWakeFromDamage()
        {
            using var a = new Arena(Store, GameSession.TwinPosition, true);
            var screen = a.Actor(EnemyRole.RollingScreen);
            for (int i = 0; i < 30; i++) a.Step();
            Assert.AreEqual(CombatWorld.ScreenWaiting, screen.AttackState);
            Assert.AreEqual(new V(.45f,1.1f), screen.Position);
            Assert.AreEqual(.55f, screen.Radius);
            a.World.DamageEnemy(screen, 2, source: new V(-4,1.1f));
            Assert.AreEqual(38, screen.Health);
            Assert.AreNotEqual(CombatWorld.ScreenWaiting, screen.AttackState);
            a.Until(() => a.Trace.Any(x => x.kind == "r03a.screen.activated"), 1);
            for (int i = 0; i < 100; i++)
            {
                a.Step();
                Assert.That(screen.Position.x, Is.GreaterThanOrEqualTo(-3.5f));
                Assert.That(V.Distance(screen.Position, GameSession.TwinPosition), Is.GreaterThan(1.65f));
            }
            Assert.IsFalse(a.Trace.Any(x => x.actor == screen.Id && x.kind == "r03a.turn"));
        }

        [Test]
        public void FrontRejectsDamageAndSideAndRearStayExposed()
        {
            using var a = new Arena(Store, new V(-1,1));
            var screen = a.Actor(EnemyRole.RollingScreen);
            for (int i = 0; i < 300 && screen.AttackState != CombatWorld.ScreenGuard; i++)
                a.World.Step(.01f, default);
            Assert.AreEqual(CombatWorld.ScreenGuard, screen.AttackState);
            V front = screen.Aim;
            V pos = screen.Position;
            a.World.DamageEnemy(screen, 20, source: pos + front * 3, projectile: true);
            Assert.AreEqual(40, screen.Health);
            a.World.DamageEnemy(screen, 20, source: pos + V.Perpendicular(front) * 3, projectile: true);
            Assert.AreEqual(20, screen.Health);
            a.World.DamageEnemy(screen, 20, source: pos - front * 3, projectile: true);
            Assert.IsFalse(screen.Alive);
        }

        [Test]
        public void ScreenLocksPushAndLosingCloserOpensThenAllowsSoloPush()
        {
            using var a = new Arena(Store, new V(-.8f,.1f));
            var closer = a.Actor(EnemyRole.Closer);
            var screen = a.Actor(EnemyRole.RollingScreen);
            a.Until(() => screen.AttackState == 1, 8);
            V aim = screen.Aim;
            V pos = screen.Position;
            a.Step(new FrameInput { Move = V.Perpendicular(aim) });
            Assert.AreEqual(aim,screen.Aim);
            Assert.AreEqual(pos,screen.Position);
            a.World.DamageEnemy(closer, 56);
            Assert.AreEqual(3,screen.AttackState);
            Assert.AreEqual(CombatWorld.ScreenOpening,screen.Recovery);
            a.Until(() => screen.AttackState == 1, 8);
            Assert.AreEqual(pos,screen.Position);
            a.World.DamageEnemy(screen, 5, source: pos + screen.Aim);
            Assert.AreEqual(35,screen.Health);
            a.Until(() => a.Trace.Any(e => e.kind == "r03a.screen.push"), 1);
            Assert.AreEqual(3,screen.AttackState);
            a.VerifyTurns();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RegulatorCancelsOnlyItsGestureAndNeverRetriesThatOpening(bool damage)
        {
            using var a = new Arena(Ante, new V(.35f,-.95f));
            var regulator = a.Actor(EnemyRole.RopeRegulator);
            var tensor = a.Actor(EnemyRole.CableWinch);
            a.Until(() => regulator.AttackState == 1, 8);
            float prior = tensor.Recovery;
            if (damage) a.World.DamageEnemy(regulator, 20);
            else
            {
                a.Test.Walls.Add(new Influence(new V(3.75f,.5f), V.right, .55f, .12f));
                a.Step();
                a.Test.Walls.Clear();
            }
            Assert.AreEqual(3,regulator.AttackState);
            Assert.That(tensor.Recovery, Is.EqualTo(prior).Within(Frame + .001f));
            Assert.IsFalse(a.World.PilotTensorHasPriority);
            a.Until(() => tensor.PatternStep == 1, 3);
            Assert.AreEqual(1,a.Trace.Count(e => e.kind == "r03a.regulator.warning"));
            a.VerifyTurns();
        }

        [Test]
        public void PriorityWaitsForTensorAndRetainsItsTiming()
        {
            using var a = new Arena(Ante, new V(.35f,-.95f));
            var tensor = a.Actor(EnemyRole.CableWinch);
            var soot = a.Actor(EnemyRole.SootRondador);
            a.Until(() => tensor.AttackState == 1, 4);
            var line = tensor.AttackPoint;
            a.Step(new FrameInput { Move = new V(0, 1) });
            Assert.AreEqual(line,tensor.AttackPoint);
            a.Until(() => a.World.PilotTensorHasPriority, 7);
            var first = a.Trace.First(e => e.kind == "enemy.warning" && e.actor == tensor.Id).time;
            var taut = a.Trace.First(e => e.kind == "enemy.cable.taut").time;
            var opening = a.Trace.First(e => e.kind == "enemy.opening" && e.actor == tensor.Id).time;
            Assert.That(taut-first, Is.EqualTo(CombatWorld.CableWarning).Within(.012f));
            Assert.That(opening-taut, Is.EqualTo(CombatWorld.CableTaut).Within(.012f));
            // Stage both contenders on the same eligibility tick. Only this test sets timers.
            tensor.AttackState = 0;
            tensor.Recovery = 0;
            soot.AttackState = 0;
            soot.Recovery = 0;
            soot.Position = a.World.Player.Position + new V(-1,0);
            a.Until(() => tensor.AttackState == 1,2);
            Assert.AreEqual(tensor.Id,a.Trace.Last(e => e.kind == "r03a.turn").actor);
            Assert.IsFalse(a.World.PilotTensorHasPriority);
            a.Until(() => soot.AttackState == 1, 4);
            a.VerifyTurns();
        }

        [TestCase(-1)]
        [TestCase(1)]
        public void SootNavigatesEitherShoulderWithTheActualColliders(int flank)
        {
            using var a = new Arena(Ante, new V(4.9f, .6f), true);
            var soot = a.Actor(EnemyRole.SootRondador);
            soot.PatternStep = flank;
            a.Until(() => soot.Position.x > 2.77f, 7);
            Assert.That(soot.Position.y, flank > 0 ? Is.GreaterThan(1.9f) : Is.LessThan(-.76f));
            a.Until(() => a.Trace.Any(e => e.kind == "soot.warning"), 6);
            a.VerifyTurns();
        }

        [Test]
        public void TensorDefersWithNoWalkingEscapeAndDoesNotAddSideCable()
        {
            using var a = new Arena(Ante, new V(0,-.9f));
            var tensor = a.Actor(EnemyRole.CableWinch);
            a.Test.Walls.Add(new Influence(new V(-8,-.45f), V.right, 16, .22f));
            a.Test.Walls.Add(new Influence(new V(-8,-1.35f), V.right, 16, .22f));
            for (int i = 0; i < 65; i++) a.Step();
            Assert.AreEqual(0,tensor.AttackState);
            a.Test.Walls.Clear();
            a.Until(() => tensor.AttackState == 1, 4);
            Assert.IsFalse(tensor.LiveFollowUp);
        }

        [Test]
        public void TensorCanWarnBesidePillarWhenMigaCanWalkAway()
        {
            using var a = new Arena(Ante, new V(.8325f,-.01f), true);
            var tensor = a.Actor(EnemyRole.CableWinch);
            a.Until(() => tensor.AttackState == 1, 4);
            float fixedY = tensor.AttackPoint.y;
            for (int i = 0; i < 9; i++) a.Step(new FrameInput { Move = new V(-.7071f,-.7071f) });
            Assert.Less(a.World.Player.Position.y, fixedY - .55f);
            Assert.AreEqual(fixedY,tensor.AttackPoint.y);
            Assert.AreEqual(100,a.World.Integrity.Value);
            a.VerifyTurns();
        }

        [TestCase(Store, false)]
        [TestCase(Ante, false)]
        [TestCase(Ante, true)]
        public void ClearsViaMovementAndFireUsingRoomColliders(string room, bool accumulated)
        {
            using var a = new Arena(room, new V(-10.94f, 0), true);
            if (accumulated) a.World.ConfigureExpedition(true, true, true, false, true, true);
            a.Until(() => a.World.Completed, 55, () => ChooseInput(a.World, room));
            Assert.IsFalse(a.World.Defeated);
            Assert.IsTrue(a.Trace.Any(e => e.kind == "needle.started"));
            if (room == Ante) Assert.IsTrue(a.Trace.Any(e => e.kind == "enemy.cable.taut"));
            a.VerifyTurns();
        }

        static FrameInput ChooseInput(CombatWorld world, string room)
        {
            V player = world.Player.Position;
            var target = world.Enemies.Where(e => e.Alive).OrderBy(e => e.Role == EnemyRole.SootRondador ||
                e.Role == EnemyRole.Closer ? 0 : e.Role == EnemyRole.CableWinch ? 1 : 2).First();
            V delta = target.Position - player;
            V movement = delta.magnitude > 3.30f ? delta.normalized : V.zero;
            if (room == Ante && target.Role != EnemyRole.SootRondador)
            {
                if (player.x < .28f && target.Role == EnemyRole.CableWinch)
                    movement = (new V(.35f,-.95f) - player).normalized;
                if (target.Role == EnemyRole.RopeRegulator && player.x < 3.20f)
                    movement = (new V(3.35f,-1.06f) - player).normalized;
            }
            var live = world.Enemies.FirstOrDefault(e => e.Alive && (e.AttackState == 1 || e.AttackState == 2));
            if (live != null && live.Role == EnemyRole.CableWinch &&
                Mathf.Abs(live.AttackPoint.y - player.y) < .62f)
                movement = new V(0,player.y < live.AttackPoint.y ? -1 : 1);
            else if (live != null && live.Role != EnemyRole.CableWinch &&
                live.Role != EnemyRole.RopeRegulator && V.Distance(live.Position,player) < 2.65f)
                movement = (player - live.Position + V.Perpendicular(live.Aim) * .4f).normalized;
            return new FrameInput
            {
                Move = movement, Aim = delta.normalized, Fire = delta.magnitude <= (world.BounceNeedle ? 9 : 4.50f) &&
                    (target.Role != EnemyRole.CableWinch || target.AttackState == 3)
            };
        }

        [Test]
        public void GuidedGemelaRetryAndReopenUseTheSameSchemaAndRoute()
        {
            string path = Path.Combine(FixtureRepository.AllowedRoot, "r03a-" + Guid.NewGuid().ToString("N"));
            using (var repo = new FixtureRepository(path))
            {
                var seed = FoundryExpeditionReview.InitialSnapshot(airRestored: true);
                seed.ExpeditionCount = seed.Temporary.ExpeditionNumber = 1;
                seed.Temporary.Space = seed.Checkpoint = Store;
                seed.DiscoveredSpaces = WorldGraph.Add(seed.DiscoveredSpaces, Store);
                repo.Commit(seed,0);
                using var s = Open(repo);
                Assert.IsTrue(s.GuidedTwinOfferAvailable);
                Assert.IsFalse(s.Travel(WorldGraph.FoundryPressure));
                s.Combat.Player.Position = GameSession.TwinPosition;
                s.Step(Frame,default);
                Assert.AreEqual(CombatWorld.ScreenWaiting,s.Combat.Enemies.Single(e => e.Role == EnemyRole.RollingScreen).AttackState);
                Assert.IsFalse(s.Combat.TwinNeedle);
                Assert.IsTrue(s.Interact());
                Assert.IsTrue(s.Combat.TwinNeedle);
                for (int i = 0; i < 4; i++)
                {
                    s.Combat.Integrity.Step(.66f);
                    s.Combat.DamagePlayer(25);
                }
                Assert.IsTrue(s.Defeated);
                Assert.IsTrue(s.Retry());
                Assert.IsFalse(s.Combat.TwinNeedle);
                Assert.AreEqual(2,s.State.Schema);
            }
            using var reopened = new FixtureRepository(path);
            using var continued = Open(reopened);
            Assert.AreEqual(Store,continued.State.Temporary.Space);
            Assert.AreEqual(2,continued.State.Schema);
            foreach (var enemy in continued.Combat.Enemies) continued.Combat.DamageEnemy(enemy,100);
            continued.Step(Frame,default);
            Assert.IsTrue(continued.Travel(WorldGraph.FoundryPressure));
        }

        static GameSession Open(FixtureRepository repo) => new GameSession(new TestPhysics(),repo,expedition:true,
            expeditionKey:"renacer-r03a",tramaFoundry:true,downstream:true,archiveRun:true,
            surfaceRicochet:true,renacerCombat:true,randomPowerOffers:true);

        [TestCase("r03a_biombo",1088,256)]
        [TestCase("r03a_regulador",960,64)]
        public void ImportedArtRetainsAtlasDimensions(string name, int width, int height)
        {
            var texture = Resources.Load<Texture2D>("NoSpark/Renacimiento/Art/Enemies/"+name);
            Assert.IsNotNull(texture);
            Assert.AreEqual(width,texture.width);
            Assert.AreEqual(height,texture.height);
        }
    }
}
