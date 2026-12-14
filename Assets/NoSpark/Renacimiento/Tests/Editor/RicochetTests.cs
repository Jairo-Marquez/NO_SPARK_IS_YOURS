using System.Collections.Generic;
using System.Linq;
using NoSpark.Renacimiento.Unity;
using NUnit.Framework;
using UnityEngine;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class RicochetTests
    {
        GameObject geometry;
        UnityPhysics physics;
        CombatWorld world;
        readonly List<(string kind, string detail, long execution, float amount, float time)> trace =
            new List<(string, string, long, float, float)>();

        [SetUp]
        public void Setup()
        {
            geometry = new GameObject("P08 · geometría de prueba");
            physics = new UnityPhysics(null, geometry.transform);
            trace.Clear();
        }

        [TearDown]
        public void Release()
        {
            world?.Close();
            world = null;
            Object.DestroyImmediate(geometry);
            Physics2D.SyncTransforms();
        }

        void Wall(V center, V size, float rotation = 0)
        {
            var wall = new GameObject("Sólido de prueba");
            wall.transform.SetParent(geometry.transform);
            wall.transform.position = UnityPhysics.ToUnity(center);
            wall.transform.rotation = Quaternion.Euler(0,0,rotation);
            wall.AddComponent<SolidTag>();
            wall.AddComponent<BoxCollider2D>().size = UnityPhysics.ToUnity(size);
            Physics2D.SyncTransforms();
        }

        CombatWorld World(V start, bool bounce = true, bool campaign = true)
        {
            world = new CombatWorld(physics, (k, d, e, a) => trace.Add((k, d, e, a, world.Elapsed)),
                false, NeedleKind.Thrown, PulseForm.Original, start, tramaFoundry: true, expedition: true,
                surfaceRicochet: campaign);
            world.Enemies.Clear();
            world.ConfigureExpedition(false, bounce, false, false);
            return world;
        }

        Projectile Fire(V aim)
        {
            world.Step(.14f, new FrameInput { Fire = true, Aim = aim });
            return world.Projectiles.First(p => p.Own);
        }

        float[] Ricochets() => trace.Where(f => f.kind == "projectile.bounce").Select(f => f.amount).ToArray();

        [TestCase(.02f)]
        [TestCase(1f)]
        public void FourReflectionsThenTheFifthSolidTerminatesTheShot(float frame)
        {
            Wall(new V(.85f,0), new V(.2f,4));
            Wall(new V(-.85f,0), new V(.2f,4));
            World(V.zero);
            float contact = physics.ProjectileSolidEntry(V.zero,V.right,.055f).Value.Fraction;
            Assert.That(contact,Is.EqualTo(.695f).Within(.007f));
            var shot = Fire(V.right);
            for (int i = 0; i < 80 && shot.Active; i++) world.TickProjectile(shot, frame);
            Assert.That(shot.Active, Is.False);
            Assert.That(shot.BouncesRemaining, Is.Zero);
            Assert.That(shot.Position.x, Is.EqualTo(contact).Within(.001f));
            Assert.That(12-shot.Remaining, Is.EqualTo(contact*9).Within(.002f));
            Assert.That(Ricochets(), Is.EqualTo(new[] {1f,2f,3f,4f}));
            Assert.That(trace.Count(f => f.kind=="projectile.cover"), Is.EqualTo(1));
        }

        [TestCase(0f)]
        [TestCase(31f)]
        [TestCase(-43f)]
        public void ObliqueReflectionUsesColliderNormalAndKeepsDamage(float rotation)
        {
            Wall(V.zero, new V(.2f,8), rotation);
            V start = V.Rotate(new V(-2,-.4f), rotation);
            World(start);
            V incoming = V.Rotate(new V(1,.25f).normalized, rotation);
            V expected = V.Rotate(new V(-1,.25f).normalized, rotation);
            var shot = Fire(incoming);
            world.TickProjectile(shot, .17f);
            Assert.That(V.Distance(shot.Direction, expected), Is.LessThan(.001f));
            Assert.That(shot.Speed, Is.EqualTo(13.125f));
            Assert.That(shot.Damage, Is.EqualTo(20));
            Assert.That(shot.Remaining, Is.EqualTo(12-13.125f*.17f).Within(.001f));
            var target = new Combatant("objetivo", shot.Position + expected * 2);
            world.Enemies.Add(target);
            float before = target.Health;
            world.TickProjectile(shot, .2f);
            Assert.That(before-target.Health, Is.EqualTo(20));
            Assert.That(Ricochets(), Is.EqualTo(new[] {1f}));
            Assert.That(trace.Single(f => f.kind=="enemy.damage").execution, Is.EqualTo(shot.Execution));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CornerReflectsOnceAndLeavesBothFaces(bool insideCorner)
        {
            if (insideCorner)
            {
                Wall(new V(1.1f,0), new V(.2f,5));
                Wall(new V(0,1.1f), new V(5,.2f));
            }
            else Wall(new V(2,2), new V(2,2));
            World(V.zero);
            V incoming = new V(1,1).normalized;
            var shot = Fire(incoming);
            world.TickProjectile(shot, .24f);
            Assert.That(shot.Active, Is.True);
            Assert.That(V.Distance(shot.Direction,-incoming), Is.LessThan(.002f));
            Assert.That(shot.Position.x, Is.LessThan(.1f));
            Assert.That(Ricochets(), Is.EqualTo(new[] {1f}));
        }

        [Test]
        public void InitialOverlapIsSolidAndCannotCreateAReflection()
        {
            Wall(V.zero, new V(1,3));
            World(V.zero);
            var shot = Fire(V.right);
            world.TickProjectile(shot,.15f);
            Assert.That(shot.Active, Is.False);
            Assert.That(shot.Position, Is.EqualTo(V.zero));
            Assert.That(Ricochets(), Is.Empty);
        }

        [TestCase(1f, 1)]
        [TestCase(-1f, 0)]
        public void ExactTouchReflectsOnlyWhenApproachingTheFace(float direction, int count)
        {
            Wall(new V(.6f,0),new V(.2f,4));
            World(new V(.445f,0));
            var shot = Fire(V.right*direction);
            world.TickProjectile(shot,.08f);
            Assert.That(shot.Active,Is.True);
            Assert.That(shot.Position.x,Is.EqualTo(.445f-13.125f*.08f).Within(.012f));
            Assert.That(Ricochets().Length,Is.EqualTo(count));
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        public void SolidWinsAtEqualContactAndEarlierActorsStillTakeDamage(bool damage, bool endsFrame)
        {
            Wall(new V(.6f,0), new V(.2f,5));
            World(V.zero);
            float contact=physics.ProjectileSolidEntry(V.zero,V.right,.055f).Value.Fraction;
            float targetX=damage ? .82f : contact+.45f;
            var target = new Combatant("objetivo", new V(targetX,0)) { Radius = .395f };
            world.Enemies.Add(target);
            float before = target.Health;
            var shot = Fire(V.right);
            if (endsFrame)
            {
                world.TickProjectile(shot,contact/13.125f+.0000005f);
                Assert.That(Ricochets(),Is.EqualTo(new[] {1f}));
            }
            world.TickProjectile(shot,.12f);
            Assert.That(before-target.Health, Is.EqualTo(damage ? 20 : 0));
            Assert.That(Ricochets().Length, Is.EqualTo(damage ? 0 : 1));
        }

        [Test]
        public void MaximumRouteIncludesBothLegsAndTerminatesAtTwelve()
        {
            Wall(new V(2.1f,0), new V(.2f,5));
            World(V.zero);
            var shot = Fire(V.right);
            world.TickProjectile(shot, .4f);
            Assert.That(shot.Remaining, Is.EqualTo(6.75f).Within(.001f));
            world.TickProjectile(shot, 1);
            Assert.That(shot.Active, Is.False);
            Assert.That(shot.Remaining, Is.Zero);
            Assert.That(shot.Position.x, Is.EqualTo(-8.11f).Within(.012f));
            Assert.That(Ricochets(), Is.EqualTo(new[] {1f}));
        }

        [TestCase(false, 2, 20)]
        [TestCase(true, 3, 14)]
        public void GemelaPerforanteCarreteEcoAndBrasaKeepTheirDistinctEffects(bool brasa, int volley, int damage)
        {
            World(V.zero);
            world.ConfigureExpedition(true,true,true,brasa,splinterSpool:true,echoNeedle:true);
            var first = new Combatant("primero", new V(1.4f,0)) { Recovery = 10 };
            var second = new Combatant("segundo", new V(2.7f,0)) { Recovery = 10 };
            var initial = new[] { first.Health,second.Health };
            world.Enemies.Add(first);
            world.Enemies.Add(second);
            var shot = Fire(V.right);
            var shots = world.Projectiles.Where(p=>p.Own).ToArray();
            Assert.That(shots.Length, Is.EqualTo(volley));
            Assert.That(shots.Take(2).Select(p=>p.Damage), Is.All.EqualTo(damage));
            if (brasa) Assert.That(shots[2].Damage, Is.EqualTo(12));
            Assert.That(shots.Select(p=>p.BouncesRemaining), Is.All.EqualTo(4));
            Assert.That(shots.Select(p=>p.PiercesRemaining), Is.All.EqualTo(1));
            for (int i = 0; i < 14; i++) world.Step(.02f, default);
            Assert.That(trace.Count(f=>f.kind=="echo.marked"), Is.EqualTo(1));
            Assert.That(trace.Any(f=>f.kind=="projectile.pierce"&&f.execution==shot.Execution), Is.True);
            Assert.That(first.Health, Is.LessThan(initial[0]));
            Assert.That(second.Health, Is.LessThan(initial[1]));
            var shards = world.Projectiles.Where(p=>p.IsSplinter).ToArray();
            Assert.That(shards, Is.Not.Empty);
            Assert.That(shards.All(p=>p.BouncesRemaining==0&&!p.SurfaceRicochet&&!p.Own), Is.True);
        }

        [TestCase(false,true,.70f,4.5f,0)]
        [TestCase(true,false,.70f,4.5f,1)]
        [TestCase(true,true,1.06f,12f,4)]
        public void HoldingFireWaitsForTheOnlyAdmittedVolley(bool bounce, bool campaign, float cadence, float range, int turns)
        {
            World(V.zero,bounce,campaign);
            var input = new FrameInput { Fire = true, Aim = V.right };
            world.Step(.14f,input);
            var shot = world.Projectiles.Single();
            Assert.That(shot.Remaining, Is.EqualTo(range).Within(.001f));
            Assert.That(shot.BouncesRemaining, Is.EqualTo(turns));
            for (int i = 0; i < 140; i++)
            {
                world.Step(.01f,input);
                Assert.That(world.Projectiles.Count(p=>p.Own&&p.Active), Is.LessThanOrEqualTo(1));
            }
            var starts = trace.Where(f=>f.kind=="needle.started").Select(f=>f.time).ToArray();
            Assert.That(starts.Length, Is.GreaterThanOrEqualTo(2));
            // The first call holds the complete .14 s preparation. Undo that sampling difference.
            float interval = starts[1]-starts[0]+.13f;
            Assert.That(interval, Is.EqualTo(cadence).Within(.015f));
            TestContext.WriteLine($"P08_CADENCE campaign={campaign} bounce={bounce} interval={interval:F3}s");
        }
    }
}
