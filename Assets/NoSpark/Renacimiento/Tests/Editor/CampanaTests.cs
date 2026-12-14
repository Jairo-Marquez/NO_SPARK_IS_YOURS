using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class CampanaTests
    {
        const float Tick = .01f;
        static readonly V West = new V(3.4f, 0);

        readonly List<(string kind, float time, float amount)> trace = new List<(string, float, float)>();

        CombatWorld Create(bool latidoVivo = false, TestPhysics physics = null, bool alternateFlank = false)
        {
            trace.Clear();
            CombatWorld c = null;
            c = new CombatWorld(physics ?? new TestPhysics(), (kind, _, __, amount) =>
                trace.Add((kind, c.Elapsed, amount)), false, NeedleKind.Thrown, PulseForm.Original,
                West, space: WorldGraph.FoundryMain, foundry: true, tramaFoundry: true, expedition: true,
                alternateCampanaFlank: alternateFlank);
            c.LatidoVivoEnabled = latidoVivo;
            return c;
        }

        static void Advance(CombatWorld c, int ticks, FrameInput input = default)
        {
            for (int i = 0; i < ticks; i++) c.Step(Tick, input);
        }

        static void Until(CombatWorld c, Func<bool> finished, int budget = 1000)
        {
            for (int i = 0; i < budget && !finished(); i++) c.Step(Tick, default);
            Assert.That(finished(), Is.True, "Fase esperada en " + c.Elapsed);
        }

        static void Cut(CombatWorld c, long execution)
        {
            var b = c.RedesignedCampana;
            Assert.That(b.AttackState, Is.EqualTo(3));
            c.DamageEnemy(b, 20, execution, West, projectile: true);
        }

        static void AdvanceToSecond(CombatWorld c)
        {
            Until(c, () => c.RedesignedCampana.AttackState == 3);
            Cut(c, 1);
            Until(c, () => c.CampanaPrimaryWarning);
        }

        static void AdvanceToThirdSteam(CombatWorld c)
        {
            AdvanceToSecond(c);
            Until(c, () => c.RedesignedCampana.AttackState == 3);
            Cut(c, 2);
            c.Player.Position = new V(2, 0);
            Until(c, () => c.CampanaSteamWarning);
            c.DamageEnemy(c.Enemies.Single(e => e.Role == EnemyRole.Closer), 100);
            c.Integrity.Restore(100);
        }

        [TestCase(-1)]
        [TestCase(1)]
        public void SecondOpeningRejectsTheFirstFiringPositionAndAcceptsTheOtherFlank(int firstSide)
        {
            var c = Create(alternateFlank: true);
            var bell = c.RedesignedCampana;
            var first = West + new V(0, firstSide * 1.5f);
            var second = West - new V(0, firstSide * 1.5f);
            c.Player.Position = first;
            Until(c, () => bell.AttackState == 3);
            var shot = new FrameInput { Aim = (bell.Position - first).normalized, Fire = true };
            for (int i = 0; i < 95 && bell.Health == 3; i++) c.Step(Tick, shot);
            Assert.That(bell.Health, Is.EqualTo(2));
            Assert.That(c.CampanaOpenFlank, Is.EqualTo(-firstSide));
            Until(c, () => bell.AttackState == 3);
            Assert.That(bell.Recovery, Is.EqualTo(2.6f));
            Assert.That(c.Enemies.Count(e => e.Alive), Is.EqualTo(2));
            int guards = trace.Count(e => e.kind == "guardian.guarded");
            for (int i = 0; i < 120 && trace.Count(e => e.kind == "guardian.guarded") == guards; i++)
                c.Step(Tick, shot);
            Assert.That(trace.Count(e => e.kind == "guardian.guarded"), Is.GreaterThan(guards));
            Assert.That(bell.Health, Is.EqualTo(2));
            var walk = new FrameInput { Move = (second - first).normalized };
            for (int i = 0; i < 200 && V.Distance(c.Player.Position, second) > .12f; i++) c.Step(Tick, walk);
            Assert.That(c.CampanaFlankAllows(c.Player.Position), Is.True);
            Until(c, () => bell.AttackState == 3);
            shot.Aim = (bell.Position - c.Player.Position).normalized;
            for (int i = 0; i < 120 && bell.Health == 2; i++) c.Step(Tick, shot);
            Assert.That(bell.Health, Is.EqualTo(1));
            Assert.That(c.CampanaOpenFlank, Is.Zero);
        }

        [Test]
        public void FirstPhaseKeepsTheLockedCorridorTenDamageAndOrdinaryOpening()
        {
            var c = Create();
            var b = c.RedesignedCampana;
            Assert.That(b.Health, Is.EqualTo(3));
            Assert.That(c.Enemies.Count(e => e.Alive), Is.EqualTo(1));
            Until(c, () => c.CampanaPrimaryWarning);
            V aim = b.Aim;
            Assert.That(b.AttackRemaining, Is.EqualTo(1.05f));
            c.Player.Position = new V(5, 3);
            Advance(c, 50);
            Assert.That(b.Aim, Is.EqualTo(aim));
            c.Player.Position = West;
            Advance(c, 54);
            Assert.That(c.Integrity.Value, Is.EqualTo(100));
            Until(c, () => !c.CampanaPrimaryWarning, 2);
            Assert.That(c.Integrity.Value, Is.EqualTo(90));
            Until(c, () => b.AttackState == 3, 32);
            Assert.That(b.Recovery, Is.EqualTo(2.6f));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SecondPhaseLocksTwoIndependentDirectionsAndRespectsGlobalProtection(bool standInBoth)
        {
            var c = Create();
            AdvanceToSecond(c);
            c.Integrity.Restore(100);
            trace.RemoveAll(e => e.kind != "campana.corridor.warning" || e.time < c.Elapsed - .0001f);
            var b = c.RedesignedCampana;
            V first = b.Aim;
            V north = b.Position + new V(0, 2.8f);
            if (!standInBoth) c.Player.Position = north;
            Until(c, () => c.CampanaSecondaryWarning, 62);
            V second = c.CampanaSecondaryAim;
            Assert.That(c.CampanaPrimaryWarning, Is.True);
            Assert.That(b.Aim, Is.EqualTo(first));
            if (standInBoth) Assert.That(V.Dot(first, second), Is.GreaterThan(.99f));
            else Assert.That(V.Dot(first, second), Is.LessThan(.01f));
            if (!standInBoth)
            {
                c.Player.Position = new V(5, -2);
                Advance(c, 10);
                Assert.That(c.CampanaSecondaryAim, Is.EqualTo(second));
                c.Player.Position = north;
            }
            Until(c, () => !c.CampanaPrimaryWarning, 54);
            Assert.That(c.CampanaSecondaryWarning, Is.True);
            Assert.That(c.Integrity.Value, Is.EqualTo(standInBoth ? 90 : 100));
            Assert.That(b.AttackState, Is.EqualTo(1));
            Until(c, () => !c.CampanaSecondaryWarning, 63);
            Assert.That(c.Integrity.Value, Is.EqualTo(90));
            var warnings = trace.Where(e => e.kind == "campana.corridor.warning").ToArray();
            var hits = trace.Where(e => e.kind == "campana.corridor.hit").ToArray();
            Assert.That(hits.Select(e => e.amount), Is.EqualTo(new[] { 1f, 2f }));
            Assert.That(hits[1].time - hits[0].time, Is.EqualTo(.6f).Within(.011f));
            for (int i = 0; i < 2; i++) Assert.That(hits[i].time - warnings[i].time, Is.EqualTo(1.05f).Within(.011f));
        }

        [TestCase(false, 3.2f)]
        [TestCase(true, 2.6f)]
        public void LatidoVivoExtendsOnlyWhenTheWholeSecondSequenceMisses(bool hitFirst, float duration)
        {
            var c = Create(latidoVivo: true);
            AdvanceToSecond(c);
            var b = c.RedesignedCampana;
            c.Player.Position = b.Position + new V(0, 2.8f);
            Until(c, () => c.CampanaSecondaryWarning);
            c.Player.Position = hitFirst ? West : new V(3.4f, -2.5f);
            Until(c, () => b.AttackState == 3);
            Assert.That(b.Recovery, Is.EqualTo(duration));
        }

        [Test]
        public void ThirdPhaseLocksTwoSteamCirclesWithOneHitEachAndOpensAfterTheSteam()
        {
            var c = Create();
            AdvanceToThirdSteam(c);
            var b = c.RedesignedCampana;
            Assert.That(b.AttackRemaining, Is.EqualTo(1.2f));
            var first = c.CampanaSteamFirst;
            var second = c.CampanaSteamSecond;
            Assert.That(V.Distance(first, second), Is.EqualTo(3.25f).Within(.001f));
            var outside = first + new V(0, 1.51f);
            c.Player.Position = outside;
            Advance(c, 119);
            Assert.That(c.CampanaSteamWarning, Is.True);
            Assert.That(c.CampanaSteamFirst, Is.EqualTo(first));
            Assert.That(c.CampanaSteamSecond, Is.EqualTo(second));
            Assert.That(c.Integrity.Value, Is.EqualTo(100));
            Until(c, () => c.CampanaSteamActive, 2);
            Assert.That(b.AttackRemaining, Is.EqualTo(1.5f));
            Assert.That(c.Integrity.Value, Is.EqualTo(100));
            Assert.That(c.CampanaPrimaryWarning || c.CampanaSecondaryWarning, Is.False);
            c.Player.Position = first + new V(0, 1.49f);
            Advance(c, 2);
            Assert.That(c.Integrity.Value, Is.EqualTo(92));
            Advance(c, 68);
            Assert.That(c.Integrity.Value, Is.EqualTo(92));
            c.Player.Position = second;
            Advance(c, 2);
            Assert.That(c.Integrity.Value, Is.EqualTo(84));
            Until(c, () => b.AttackState == 3, 80);
            Assert.That(c.Integrity.Value, Is.EqualTo(84));
            Assert.That(b.Recovery, Is.EqualTo(2.6f));
            Assert.That(trace.Where(e => e.kind == "campana.steam.hit").Select(e => e.amount), Is.EqualTo(new[] { 1f, 2f }));
            var corridor = trace.Last(e => e.kind == "campana.corridor.hit").time;
            var warning = trace.Single(e => e.kind == "campana.steam.warning").time;
            var start = trace.Single(e => e.kind == "campana.steam.active").time;
            Assert.That(warning - corridor, Is.EqualTo(.3f).Within(.011f));
            Assert.That(start - warning, Is.EqualTo(1.2f).Within(.011f));
            Assert.That(c.Elapsed - start, Is.EqualTo(1.5f).Within(.011f));
        }

        [Test]
        public void DirectionalGuardAndMultiPowerVolleyAllowOnlyOneClosurePerOpening()
        {
            var c = Create();
            var b = c.RedesignedCampana;
            c.DamageEnemy(b, 100, 1, West, projectile: true);
            Assert.That(b.Health, Is.EqualTo(3));
            Until(c, () => b.AttackState == 3);
            c.DamageEnemy(b, 100, 0, West, projectile: true);
            c.DamageEnemy(b, 100, 20, b.Position + b.Aim * 2);
            Assert.That(b.Health, Is.EqualTo(3));
            c.ConfigureExpedition(twin: true, bounce: true, piercing: true, cursed: false,
                splinterSpool: true, echoNeedle: true);
            var input = new FrameInput { Fire = true, Aim = (b.Position - c.Player.Position).normalized };
            Advance(c, 95, input);
            Assert.That(b.Health, Is.EqualTo(2));
            Assert.That(b.AttackState, Is.EqualTo(4));
            long execution = b.LastDamageExecution;
            Until(c, () => b.AttackState == 3);
            c.DamageEnemy(b, 100, execution, West, projectile: true);
            Assert.That(b.Health, Is.EqualTo(2));
            Cut(c, 125);
            Assert.That(b.Health, Is.EqualTo(1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TheReservedCerradorIsAdmittedOnlyOnceAndAnySurvivorStillCounts(bool killEarly)
        {
            var c = Create();
            AdvanceToSecond(c);
            var reserve = c.Enemies.Single(e => e.Id == "foundry.campana.cerrador");
            Assert.That(reserve.Alive, Is.True);
            if (killEarly) c.DamageEnemy(reserve, 100);
            Until(c, () => c.RedesignedCampana.AttackState == 3);
            Cut(c, 23);
            Until(c, () => c.RedesignedCampana.AttackState == 3);
            Cut(c, 24);
            Assert.That(c.RedesignedCampana.Health, Is.Zero);
            Assert.That(trace.Count(e => e.kind == "guardian.auxiliary"), Is.EqualTo(1));
            Assert.That(c.Enemies.Count, Is.EqualTo(2));
            Assert.That(reserve.Alive, Is.EqualTo(!killEarly));
            Assert.That(c.Completed, Is.EqualTo(killEarly));
            if (reserve.Alive) c.DamageEnemy(reserve, 100);
            Assert.That(c.Completed, Is.True);
        }
    }
}
