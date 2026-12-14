using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using NoSpark.Renacimiento.Unity;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class EnemyExpansionTests
    {
        const float Tick = .01f;
        readonly List<(string Kind, string Id, float Time)> events = new List<(string, string, float)>();

        CombatWorld Create(PreparedEnemyComposition composition, V player, V[] positions,
            IWorldPhysics physics = null, NeedleKind needle = NeedleKind.Thrown, bool archiveRun = false)
        {
            events.Clear();
            CombatWorld world = null;
            world = new CombatWorld(physics ?? new TestPhysics(),
                (kind, id, _, __) => events.Add((kind, id, world.Elapsed)),
                false, needle, PulseForm.Original, player, archiveRun: archiveRun, expedition: true,
                preparedComposition: composition, preparedPositions: positions);
            return world;
        }

        CombatWorld Nest(V player, TestPhysics physics = null, NeedleKind needle = NeedleKind.Thrown)
        {
            var world = Create(PreparedEnemyComposition.LastMechanism, player,
                new[] { new V(25, 25), V.zero }, physics, needle);
            world.DamageEnemy(Enemy(world, EnemyRole.CrossShuttle), 20);
            return world;
        }

        static Combatant Enemy(CombatWorld world, EnemyRole role) =>
            world.Enemies.First(e => e.Role == role);

        static Combatant ActivePicket(CombatWorld world) =>
            world.Enemies.SingleOrDefault(e => e.Role == EnemyRole.Picket && e.Alive);

        static void Advance(CombatWorld world, int ticks, FrameInput input = default)
        {
            for (int i = 0; i < ticks; i++) world.Step(Tick, input);
        }

        static void Until(CombatWorld world, System.Func<bool> condition, int limit)
        {
            for (int i = 0; i < limit && !condition(); i++) world.Step(Tick, default);
            Assert.That(condition(), Is.True, "Phase was not reached within the tick budget.");
        }

        [Test]
        public void SootRondadorFlanksAtSpeedWithoutContactDamage()
        {
            var world = Create(PreparedEnemyComposition.Pincer, V.zero,
                new[] { new V(25, 25), new V(1, 0) });
            var soot = Enemy(world, EnemyRole.SootRondador);
            var start = soot.Position;
            Assert.That(soot.Health, Is.EqualTo(40));
            Assert.That(soot.Radius, Is.EqualTo(.52f));
            Advance(world, 1);
            Assert.That(V.Distance(start, soot.Position), Is.EqualTo(.032f).Within(.0001f));
            Advance(world, 15);
            Assert.That(N.Abs(soot.Position.y), Is.GreaterThan(.35f));
            Assert.That(V.Dot(soot.Aim, (world.Player.Position - soot.Position).normalized), Is.GreaterThan(.99f));
            Assert.That(world.Integrity.Value, Is.EqualTo(100));
        }

        [TestCase(54, 1.30f, false, true)]
        [TestCase(56, 1.30f, false, false)]
        [TestCase(0, 1.36f, false, false)]
        [TestCase(0, 1.30f, true, false)]
        public void SootStrikeLocksAimHonorsArcRangeAndOcclusion(int angle, float distance, bool blocked, bool hit)
        {
            var physics = new TestPhysics();
            var world = Create(PreparedEnemyComposition.Pincer, V.zero,
                new[] { new V(25, 25), new V(1, 0) }, physics);
            var soot = Enemy(world, EnemyRole.SootRondador);
            Until(world, () => soot.AttackState == 1, 140);
            var origin = soot.Position;
            var aim = soot.Aim;
            var direction = V.Rotate(aim, angle);
            world.Player.Position = origin + direction * distance;
            if (blocked) physics.Walls.Add(new Influence(origin + direction * .6f, direction, .1f, .8f));

            Assert.That(soot.AttackRemaining, Is.EqualTo(.75f));
            Advance(world, 74);
            Assert.That(soot.AttackState, Is.EqualTo(1));
            Assert.That(soot.Position, Is.EqualTo(origin));
            Assert.That(soot.Aim, Is.EqualTo(aim));
            Assert.That(world.Integrity.Value, Is.EqualTo(100));
            Advance(world, 1);
            Assert.That(world.Integrity.Value, Is.EqualTo(hit ? 90 : 100));
            Assert.That(soot.AttackState, Is.EqualTo(3));
            Assert.That(soot.Recovery, Is.EqualTo(1.1f));
            world.DamageEnemy(soot, NeedleTuning.Damage(NeedleKind.Thrown));
            Assert.That(soot.Health, Is.EqualTo(20));
            Advance(world, 109);
            Assert.That(soot.AttackState, Is.EqualTo(3));
            Advance(world, 1);
            Assert.That(soot.AttackState, Is.Zero);
        }

        [Test]
        public void NestCountsBirthsAndStartsItsSecondWaitOnRemoval()
        {
            var world = Nest(new V(8, 0));
            var nest = Enemy(world, EnemyRole.NestBuilder);
            var slots = world.Enemies.ToArray();
            Assert.That(nest.Health, Is.EqualTo(50));
            Assert.That(ActivePicket(world), Is.Null);
            Advance(world, 159);
            Assert.That(nest.AttackState, Is.Zero);
            Advance(world, 1);
            Assert.That(nest.AttackState, Is.EqualTo(1));
            Assert.That(nest.AttackRemaining, Is.EqualTo(1.2f));
            Advance(world, 119);
            Assert.That(ActivePicket(world), Is.Null);
            Advance(world, 1);
            var first = ActivePicket(world);
            Assert.That(first.Health, Is.EqualTo(14));
            Assert.That(V.Distance(first.Position, nest.Position), Is.GreaterThan(nest.Radius + first.Radius));
            Assert.That(nest.AttackState, Is.Zero);
            Advance(world, 250);
            Assert.That(ActivePicket(world), Is.SameAs(first));
            float killedAt = world.Elapsed;
            world.DamageEnemy(first, 14);
            Advance(world, 199);
            Assert.That(nest.AttackState, Is.Zero);
            Until(world, () => nest.AttackState == 1, 2);
            Assert.That(world.Elapsed - killedAt, Is.EqualTo(2f).Within(.011f));
            Advance(world, 120);
            var second = ActivePicket(world);
            Assert.That(second, Is.Not.Null.And.Not.SameAs(first));
            world.Player.Position = new V(8, -4);
            Until(world, () => !second.Alive, 320);
            Advance(world, 600);
            Assert.That(events.Count(e => e.Kind == "picket.spawned"), Is.EqualTo(2));
            Assert.That(events.Count(e => e.Kind == "nest.warning"), Is.EqualTo(2));
            Assert.That(world.Enemies, Is.EqualTo(slots));
            Assert.That(nest.Position, Is.EqualTo(V.zero));
            Assert.That(nest.AttackState, Is.Zero);
            Assert.That(world.Completed, Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DestroyingNestDuringEitherWarningCancelsThePendingBirth(bool secondWarning)
        {
            var world = Nest(new V(4, 0));
            var nest = Enemy(world, EnemyRole.NestBuilder);
            if (secondWarning)
            {
                Until(world, () => ActivePicket(world) != null, 290);
                world.DamageEnemy(ActivePicket(world), 14);
            }
            Until(world, () => nest.AttackState == 1, 210);
            world.DamageEnemy(nest, 20);
            world.DamageEnemy(nest, 20);
            Assert.That(nest.Health, Is.EqualTo(10));
            world.DamageEnemy(nest, 20);
            Assert.That(world.Completed, Is.True);
            Advance(world, 500);
            Assert.That(events.Count(e => e.Kind == "picket.spawned"), Is.EqualTo(secondWarning ? 1 : 0));
        }

        [Test]
        public void PicketKeepsItsCapturedTargetAndCompletesAfterNestDies()
        {
            var world = Nest(new V(3, 0));
            Until(world, () => ActivePicket(world) != null, 290);
            var picket = ActivePicket(world);
            Assert.That(picket.AttackPoint, Is.EqualTo(new V(3, 0)));
            // Walk away through ordinary input. The target stays at the spawn-time position.
            Advance(world, 60, new FrameInput { Move = new V(0, 1) });
            Assert.That(picket.AttackPoint, Is.EqualTo(new V(3, 0)));
            Assert.That(picket.Position.x, Is.EqualTo(2.845f).Within(.002f));
            world.DamageEnemy(Enemy(world, EnemyRole.NestBuilder), 50);
            Assert.That(world.Completed, Is.False);
            Until(world, () => picket.AttackState == 1, 40);
            Assert.That(picket.Position.x, Is.EqualTo(3f).Within(.001f));
            Assert.That(picket.AttackRemaining, Is.EqualTo(1.1f));
            Advance(world, 109);
            Assert.That(world.Completed, Is.False);
            Advance(world, 1);
            Assert.That(world.Completed, Is.True);
            Assert.That(world.Integrity.Value, Is.EqualTo(100));
            Assert.That(events.Count(e => e.Kind == "picket.detonated"), Is.EqualTo(1));
        }

        [Test]
        public void PicketStopsOnSolidOrAfterTwoSeconds()
        {
            var physics = new TestPhysics();
            physics.Walls.Add(new Influence(new V(1.5f, 0), V.right, .12f, 3f));
            var world = Nest(new V(4, 0), physics);
            Until(world, () => ActivePicket(world)?.AttackState == 1, 330);
            var picket = ActivePicket(world);
            Assert.That(picket.Position.x, Is.EqualTo(1.2f).Within(.002f));
            Assert.That(picket.Position.y, Is.Zero.Within(.001f));
            world.Close();

            world = Nest(new V(9, 0));
            Until(world, () => ActivePicket(world) != null, 290);
            picket = ActivePicket(world);
            Advance(world, 199);
            Assert.That(picket.AttackState, Is.EqualTo(2));
            Advance(world, 1);
            Assert.That(picket.AttackState, Is.EqualTo(1));
            Assert.That(picket.Position.x, Is.EqualTo(7.325f).Within(.002f));
        }

        [Test]
        public void PicketUsesUnitySolidSweepAndCannotBlastThroughThatCollider()
        {
            var wall = new UnityEngine.GameObject("P-05 · cobertura sintética");
            try
            {
                wall.transform.position = new UnityEngine.Vector3(41.5f, 40, 0);
                wall.AddComponent<SolidTag>();
                wall.AddComponent<UnityEngine.BoxCollider2D>().size = new UnityEngine.Vector2(.20f, 3);
                UnityEngine.Physics2D.SyncTransforms();
                var world = Create(PreparedEnemyComposition.LastMechanism, new V(42, 40),
                    new[] { new V(25, 25), new V(40, 40) }, new UnityPhysics(null, wall.transform));
                Until(world, () => ActivePicket(world)?.AttackState == 1, 320);
                var picket = ActivePicket(world);
                // Unity's native circle cast includes a small contact offset.
                Assert.That(picket.Position.x, Is.EqualTo(41.1f).Within(.01f));
                Assert.That(V.Distance(picket.Position, world.Player.Position), Is.LessThan(1.35f));
                Advance(world, 110);
                Assert.That(picket.Alive, Is.False);
                Assert.That(world.Integrity.Value, Is.EqualTo(100));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(wall);
            }
        }

        [Test]
        public void PicketCanBeInterceptedAtTheOutletWhileNestStaysAlive()
        {
            var world = Nest(new V(3, 0));
            Until(world, () => ActivePicket(world) != null, 290);
            var picket = ActivePicket(world);
            Advance(world, 32, new FrameInput { Fire = true, Aim = -V.right });
            Assert.That(picket.Alive, Is.False);
            Assert.That(Enemy(world, EnemyRole.NestBuilder).Health, Is.EqualTo(50));
            Assert.That(events.Any(e => e.Kind == "picket.warning"), Is.False);
        }

        [Test]
        public void PicketChoosesAFreeSideOutletWithoutChangingItsCapturedTarget()
        {
            var physics = new TestPhysics();
            physics.Walls.Add(new Influence(new V(.65f, 0), V.right, .12f, 1f));
            var target = new V(3, 0);
            var world = Nest(target, physics);
            Until(world, () => ActivePicket(world) != null, 290);
            var picket = ActivePicket(world);
            Assert.That(picket.Position.x, Is.Zero.Within(.001f));
            Assert.That(picket.Position.y, Is.EqualTo(.925f).Within(.001f));
            Assert.That(picket.AttackPoint, Is.EqualTo(target));
        }

        [TestCase(1.34f, false, 88)]
        [TestCase(1.36f, false, 100)]
        [TestCase(1.34f, true, 100)]
        public void PicketBlastAppliesDamageOnceWithinRadiusAndOnlyWithLineOfSight(float distance, bool blocked, int integrity)
        {
            var physics = new TestPhysics();
            var world = Nest(new V(1, 0), physics);
            Until(world, () => ActivePicket(world)?.AttackState == 1, 320);
            var picket = ActivePicket(world);
            Assert.That(world.Integrity.Value, Is.EqualTo(100), "Travel must cause no contact damage.");
            world.Player.Position = picket.Position + new V(0, distance);
            if (blocked) physics.Walls.Add(new Influence(picket.Position + new V(0, .55f), new V(0, 1), .12f, 1f));
            Advance(world, 109);
            Assert.That(world.Integrity.Value, Is.EqualTo(100));
            Advance(world, 30);
            Assert.That(world.Integrity.Value, Is.EqualTo(integrity));
            Assert.That(events.Count(e => e.Kind == "picket.detonated"), Is.EqualTo(1));
            float ended = events.Single(e => e.Kind == "picket.detonated").Time;
            Until(world, () => Enemy(world, EnemyRole.NestBuilder).AttackState == 1, 190);
            Assert.That(world.Elapsed - ended, Is.EqualTo(2f).Within(.011f));
        }

        [TestCase(NeedleKind.Thrown)]
        [TestCase(NeedleKind.Close)]
        public void InitialNeedleDestroysWarningPicketInOneStrike(NeedleKind kind)
        {
            var world = Nest(new V(1, 0), needle: kind);
            Until(world, () => ActivePicket(world)?.AttackState == 1, 320);
            var picket = ActivePicket(world);
            world.Player.Position += new V(0, .80f);
            world.DamageEnemy(Enemy(world, EnemyRole.NestBuilder), 50);
            Advance(world, 22, new FrameInput
            {
                Fire = true, Aim = (picket.Position - world.Player.Position).normalized
            });
            Assert.That(picket.Alive, Is.False);
            Advance(world, 130);
            Assert.That(world.Completed, Is.True);
            Assert.That(world.Integrity.Value, Is.EqualTo(100));
            Assert.That(events.Any(e => e.Kind == "picket.detonated"), Is.False);
        }

        [Test]
        public void ExpansionPreparationFollowsTheLiveAttackAndRestoresAfterDeath()
        {
            var world = Nest(new V(1, 0));
            var nest = Enemy(world, EnemyRole.NestBuilder);
            Assert.That(R04Presentation.ExpansionWarningVisible(nest), Is.False);
            Until(world, () => nest.AttackState == 1, 165);
            Assert.That(R04Presentation.ExpansionWarningVisible(nest), Is.True);
            world.DamageEnemy(nest, 50);
            Assert.That(R04Presentation.ExpansionWarningVisible(nest), Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LivingOvenSerializesWarningsAndSteamWithoutDroppingAnyAttackers(bool covered)
        {
            var physics = new TestPhysics();
            if (covered) physics.Walls.Add(new Influence(new V(1.8f, 0), V.right, .15f, 2f));
            var world = Create(PreparedEnemyComposition.LivingOven, V.zero,
                new[] { new V(2.8f, 0), new V(.95f, .30f), new V(1.05f, -.36f) }, physics, archiveRun: covered);
            for (int i = 0; i < 650; i++)
            {
                world.Step(Tick, default);
                Assert.That(world.Enemies.Count(e => e.Alive && (e.AttackState == 1 ||
                    e.Role == EnemyRole.SlagBellows && e.AttackState == 2)), Is.LessThanOrEqualTo(1));
            }
            Assert.That(events.Where(e => e.Kind == "soot.warning").Select(e => e.Id).Distinct().Count(), Is.EqualTo(2));
            Assert.That(events.Any(e => e.Kind == (covered ? "enemy.steam.floor" : "enemy.steam")), Is.True);
        }

        [Test]
        public void LegacyCampaignWithoutExpeditionKeepsItsOriginalActors()
        {
            var rooms = new[] { WorldGraph.FoundryPressure, WorldGraph.FoundryOvens,
                WorldGraph.EchoTurns, WorldGraph.ReturnWorkshop };
            var existing = new[] { EnemyRole.Porter, EnemyRole.SlagBellows, EnemyRole.RailKeeper, EnemyRole.CrossShuttle };
            for (int i = 0; i < rooms.Length; i++)
            {
                var world = new CombatWorld(new TestPhysics(), null, false, NeedleKind.Thrown, PulseForm.Original,
                    new V(-10, 0), space: rooms[i], foundry: true, tramaFoundry: true, archiveRun: true);
                Assert.That(world.PreparedComposition, Is.Null);
                Assert.That(world.Enemies.Select(e => e.Role), Is.EqualTo(new[] { existing[i] }));
            }
        }

        [TestCase(PreparedEnemyComposition.Pincer, EnemyRole.Porter, EnemyRole.SootRondador)]
        [TestCase(PreparedEnemyComposition.LivingOven, EnemyRole.SlagBellows, EnemyRole.SootRondador, EnemyRole.SootRondador)]
        [TestCase(PreparedEnemyComposition.CreatureFactory, EnemyRole.RailKeeper, EnemyRole.NestBuilder)]
        [TestCase(PreparedEnemyComposition.LastMechanism, EnemyRole.CrossShuttle, EnemyRole.NestBuilder)]
        public void PreparedCompositionClearsWithInitialNeedleAndOrdinaryMovement(
            PreparedEnemyComposition composition, params EnemyRole[] roles)
        {
            var positions = composition == PreparedEnemyComposition.LivingOven
                ? new[] { new V(2.8f, 0), new V(1.2f, 1.1f), new V(1.05f, -1.3f) }
                : new[] { new V(3, 0), new V(0, 3.4f) };
            var world = Create(composition, V.zero, positions);
            Assert.That(world.Enemies.Where(e => e.Alive).Select(e => e.Role), Is.EqualTo(roles));
            Assert.That(world.Enemies.Select(e => e.Id).Distinct().Count(), Is.EqualTo(world.Enemies.Count));
            for (int i = 0; i < 2600 && !world.Completed && !world.Defeated; i++)
                world.Step(Tick, InitialNeedleInput(world));
            Assert.That(world.Completed, Is.True,
                string.Join(", ", world.Enemies.Where(e => e.Alive).Select(e => e.Id + "=" + e.Health)));
            Assert.That(world.Integrity.Value, Is.GreaterThan(0));
            Assert.That(events.Any(e => e.Kind == "needle.started"), Is.True);
        }

        static FrameInput InitialNeedleInput(CombatWorld world)
        {
            var living = world.Enemies.Where(e => e.Alive);
            var target = living.FirstOrDefault(e => CombatWorld.IsExpansionEnemy(e.Role) && e.Role != EnemyRole.Picket)
                ?? living.First();
            V delta = target.Position - world.Player.Position;
            var input = new FrameInput { Aim = delta.normalized, Fire = delta.magnitude <= 4.1f };
            if (delta.magnitude > 3.7f) input.Move = delta.normalized;
            if (target.Role == EnemyRole.Porter || target.Role == EnemyRole.SlagBellows)
                input.Fire &= target.AttackState == 3;

            var bellows = living.FirstOrDefault(e => e.Role == EnemyRole.SlagBellows && (e.AttackState == 1 || e.AttackState == 2));
            if (bellows != null)
            {
                V lateral = V.Perpendicular(bellows.Aim);
                float offset = V.Dot(world.Player.Position - bellows.Position, lateral);
                if (N.Abs(offset) < 2.0f) input.Move = lateral * (offset < 0 ? -1 : 1);
            }
            var keeper = living.FirstOrDefault(e => e.Role == EnemyRole.RailKeeper);
            if (keeper != null)
            {
                V lateral = V.Perpendicular(keeper.Aim);
                float offset = V.Dot(world.Player.Position - keeper.Position, lateral);
                V side = lateral * (offset < 0 ? -1 : 1);
                if (keeper.AttackState == 1 || keeper.AttackState == 2)
                {
                    if (N.Abs(offset) < 1.25f) input.Move = side;
                    if (target == keeper) input.Fire = false;
                }
                if (keeper.AttackState == 3 && target == keeper)
                {
                    V toFlank = keeper.Position + side * 1.8f - world.Player.Position;
                    if (toFlank.magnitude > .2f) input.Move = toFlank.normalized;
                    input.Fire &= N.Abs(V.Dot(delta.normalized, keeper.Aim)) < .50f;
                }
            }
            return input;
        }
    }
}
