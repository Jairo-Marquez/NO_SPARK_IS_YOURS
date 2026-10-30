using System;
using NUnit.Framework;
using NoSpark.StageA;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NoSpark.StageB.Tests
{
    public sealed class StageB1RuleTests
    {
        static ChannelState[] Channels() => new[] {
            new ChannelState(TriggerKind.Aguja, ShapeKind.Abanico, EffectKind.Chispa),
            new ChannelState(TriggerKind.Paso, ShapeKind.Lanza, EffectKind.Resina) };
        static HitInfo Hit(long id, HitSource source = HitSource.Channel, EffectKind effect = EffectKind.Chispa)
            => new HitInfo(id, Team.Player, source, 10, effect);

        [Test] public void SerializedEnumValuesAreBackwardCompatible()
        {
            Assert.That((int)TriggerKind.Manual, Is.Zero); Assert.That((int)TriggerKind.Paso, Is.EqualTo(1));
            Assert.That((int)ShapeKind.Dardo, Is.Zero); Assert.That((int)ShapeKind.Halo, Is.EqualTo(1));
            Assert.That((int)EffectKind.Neutro, Is.Zero); Assert.That((int)EffectKind.Chispa, Is.EqualTo(1));
            Assert.That((int)EffectKind.Escarcha, Is.EqualTo(2));
        }
        [TestCase(ShapeKind.Dardo, 20, 12, .8f, 300, 320)]
        [TestCase(ShapeKind.Halo, 16, 20, 2, 60, 0)]
        [TestCase(ShapeKind.Abanico, 10, 18, 1, 220, 320)]
        [TestCase(ShapeKind.Lanza, 18, 20, 1.5f, 260, 0)]
        public void ShapeCatalogMatchesGdd(ShapeKind kind, float damage, float cost, float cd, float range, float speed)
        {
            var spec = AbilityCatalog.Shape(kind);
            Assert.That(spec.Damage, Is.EqualTo(damage)); Assert.That(spec.Cost, Is.EqualTo(cost));
            Assert.That(spec.Cooldown, Is.EqualTo(cd)); Assert.That(spec.Range, Is.EqualTo(range)); Assert.That(spec.Speed, Is.EqualTo(speed));
        }
        [Test] public void AllCombinationsUseExplicitCostAndMaximumCooldown()
        {
            foreach (var trigger in AbilityCatalog.Triggers) foreach (var shape in AbilityCatalog.Shapes) foreach (var effect in AbilityCatalog.Effects)
            {
                var c = new ChannelState(trigger, shape, effect);
                Assert.That(c.Cost, Is.EqualTo(AbilityCatalog.Shape(shape).Cost + AbilityCatalog.Supplement(effect)));
                Assert.That(c.Cooldown, Is.EqualTo(Math.Max(AbilityCatalog.Shape(shape).Cooldown, AbilityCatalog.TriggerCooldown(trigger))));
                Assert.IsTrue(c.TrySpend()); Assert.That(c.Charge, Is.EqualTo(50 - c.Cost));
                float charge = c.Charge; Assert.IsFalse(c.TrySpend()); Assert.That(c.Charge, Is.EqualTo(charge));
            }
        }
        [Test] public void UnknownShapeAndTriggerNeverFallBackToHaloOrPaso()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => AbilityCatalog.Shape((ShapeKind)99));
            Assert.Throws<ArgumentOutOfRangeException>(() => AbilityCatalog.TriggerCooldown((TriggerKind)99));
        }
        [Test] public void ResinDonationOnlyRemovesThreeChargeAndSealsItsSlot()
        {
            var c = Channels(); var d = new DonationState();
            Assert.IsTrue(d.TryConfirm(EffectKind.Resina, LayoutKind.Borde, c, false, out _));
            Assert.That(d.Law, Is.EqualTo(EffectKind.Resina)); Assert.That(d.SourceChannel, Is.EqualTo(1));
            Assert.That(c[1].Cost, Is.EqualTo(20)); Assert.IsTrue(c[1].Sealed); Assert.IsFalse(c[0].Sealed);
            Assert.That(c[1].Trigger, Is.EqualTo(TriggerKind.Paso)); Assert.That(c[1].Shape, Is.EqualTo(ShapeKind.Lanza));
            d.Recover(c); Assert.That(c[1].Cost, Is.EqualTo(23)); Assert.That(d.Law, Is.EqualTo(EffectKind.Neutro));
        }
        [Test] public void SwitchingEffectAndLayoutUsesOneAtomicRevision()
        {
            var c = Channels(); var d = new DonationState();
            d.TryConfirm(EffectKind.Chispa, LayoutKind.Cruce, c, false, out _);
            Assert.IsTrue(d.TryConfirm(EffectKind.Resina, LayoutKind.Borde, c, true, out _));
            Assert.IsFalse(c[0].Sealed); Assert.IsTrue(c[1].Sealed); Assert.IsTrue(d.RevisionUsed);
            Assert.IsFalse(d.TryConfirm(EffectKind.Neutro, LayoutKind.Cruce, c, true, out _));
            Assert.That(d.Law, Is.EqualTo(EffectKind.Resina)); Assert.That(d.Layout, Is.EqualTo(LayoutKind.Borde));
        }
        [Test] public void InvalidLawOrAbsentEffectDoesNotUnsealPreviousSlot()
        {
            var c = Channels(); var d = new DonationState(); d.TryConfirm(true, LayoutKind.Cruce, c, false, out _);
            Assert.IsFalse(d.TryConfirm(EffectKind.Escarcha, LayoutKind.Borde, c, true, out _));
            c[1].Effect = EffectKind.Neutro;
            Assert.IsFalse(d.TryConfirm(EffectKind.Resina, LayoutKind.Borde, c, true, out _));
            Assert.IsTrue(c[0].Sealed); Assert.IsFalse(d.RevisionUsed); Assert.That(d.Law, Is.EqualTo(EffectKind.Chispa));
        }
        [Test] public void DuplicateEquippedEffectsStillSealOnlyOneSlot()
        {
            var c = Channels(); c[1].Effect = EffectKind.Chispa; var d = new DonationState();
            d.TryConfirm(true, LayoutKind.Cruce, c, false, out _);
            Assert.That(d.SourceChannel, Is.Zero); Assert.IsTrue(c[0].Sealed); Assert.IsFalse(c[1].Sealed);
        }
        [Test] public void OnlyFirstOriginalNeedleContactCanActivateChannels()
        {
            var history = new ExecutionHistory();
            Assert.IsTrue(history.FirstNeedleContact(Hit(10, HitSource.Needle)));
            Assert.IsFalse(history.FirstNeedleContact(Hit(10, HitSource.Needle)));
            foreach (var source in new[] { HitSource.Channel, HitSource.SparkDischarge, HitSource.Arc, HitSource.EnemyProjectile })
                Assert.IsFalse(history.FirstNeedleContact(Hit(11, source)));
            Assert.IsTrue(history.FirstNeedleContact(Hit(12, HitSource.Needle)));
        }
        [Test] public void MultiProjectileExecutionChargesPairOnceAndReactionOncePerTarget()
        {
            var conductor = new ConductorCharge(); conductor.Reset(true); var history = new ExecutionHistory();
            for (int dart = 0; dart < 3; dart++) conductor.TryHit(Hit(4));
            Assert.That(conductor.Count, Is.EqualTo(1));
            history.RecordReaction(4, 0); Assert.IsTrue(history.Reacted(4, 0)); Assert.IsFalse(history.Reacted(4, 1));
            Assert.IsFalse(history.Reacted(5, 0));
        }
        [Test] public void SlowUsesMaximumAndRemainingStatesResumeAfterBridge()
        {
            var s = new StatusEffects(); s.Resin(); Assert.That(s.Slow, Is.EqualTo(.15f));
            s.Frost(); Assert.That(s.Slow, Is.EqualTo(.25f));
            s.BridgeActive = true; Assert.That(s.Slow, Is.EqualTo(.30f));
            s.Tick(1.5f); s.BridgeActive = false; Assert.That(s.Slow, Is.EqualTo(.25f));
            s.Tick(.5f); Assert.That(s.Slow, Is.EqualTo(.15f)); s.Tick(2); Assert.That(s.Slow, Is.Zero);
        }
        [Test] public void BridgeConsumesResinOnlyWhenValidAndKeepsFrost()
        {
            var s = new StatusEffects(); s.Resin(); s.Frost();
            Assert.IsFalse(s.TryBridge(EffectKind.Chispa, false, false)); Assert.That(s.ResinRemaining, Is.EqualTo(4));
            Assert.IsFalse(s.TryBridge(EffectKind.Escarcha, true, false));
            Assert.IsTrue(s.TryBridge(EffectKind.Chispa, true, false));
            Assert.That(s.ResinRemaining, Is.Zero); Assert.That(s.FrostRemaining, Is.EqualTo(2));
            s.Resin(); Assert.IsFalse(s.TryBridge(EffectKind.Chispa, true, true));
        }
        [Test] public void ValveIsTerminalHasFourSecondPuddleAndFourSecondRecovery()
        {
            var v = new ResinValveState(); v.Reset(true);
            Assert.IsFalse(v.TryHit(Hit(1, HitSource.SparkDischarge)));
            Assert.IsFalse(v.TryHit(new HitInfo(2, Team.Environment, HitSource.Arc, 18)));
            Assert.IsTrue(v.TryHit(Hit(3))); Assert.That(v.Remaining, Is.EqualTo(4));
            Assert.IsFalse(v.TryHit(Hit(4))); v.Tick(4); Assert.That(v.Phase, Is.EqualTo(ValvePhase.Cooling));
            Assert.IsFalse(v.TryHit(Hit(5))); v.Tick(4); Assert.That(v.Phase, Is.EqualTo(ValvePhase.Ready));
            Assert.IsFalse(v.TryHit(Hit(3))); Assert.IsTrue(v.TryHit(new HitInfo(6, Team.Enemy, HitSource.EnemyProjectile, 10)));
        }
        [Test] public void AInitialConfigAndSceneRemainOriginalWhileBUsesOptionalProfile()
        {
            var a = AssetDatabase.LoadAssetAtPath<StageAConfig>("Assets/NoSpark/StageA/Data/StageA_Default.asset");
            var b = AssetDatabase.LoadAssetAtPath<StageAConfig>("Assets/NoSpark/StageB/Data/StageB1_Default.asset");
            Assert.IsNull(a.comparison); Assert.AreEqual(TriggerKind.Manual, a.triggerA); Assert.AreEqual(TriggerKind.Paso, a.triggerB);
            Assert.AreEqual(ShapeKind.Dardo, a.shapeA); Assert.AreEqual(ShapeKind.Halo, a.shapeB);
            Assert.AreEqual(EffectKind.Chispa, a.effectA); Assert.AreEqual(EffectKind.Escarcha, a.effectB);
            Assert.IsNotNull(b.comparison); Assert.IsTrue(b.comparison.Validate(out _));
            foreach (string path in new[] { "Assets/NoSpark/StageA/Scenes/NoSpark_EtapaA.unity", "Assets/NoSpark/StageB/Scenes/NoSpark_EtapaB1.unity" })
            {
                var scene = EditorSceneManager.OpenPreviewScene(path);
                try
                {
                    StageASession session = null;
                    foreach (var root in scene.GetRootGameObjects()) if (root.TryGetComponent(out StageASession found)) session = found;
                    Assert.IsNotNull(session); Assert.IsNotNull(session.config); Assert.IsNotNull(session.existingInput);
                    Assert.IsNotNull(session.provisionalCat); Assert.IsNotNull(session.unlitMaterial); Assert.IsNotNull(session.playerPrefab);
                    Assert.IsNotNull(session.podadorPrefab); Assert.IsNotNull(session.artilleroPrefab); Assert.IsNotNull(session.corredorPrefab);
                    Assert.IsNotNull(session.projectilePrefab); Assert.IsNotNull(session.conductorPrefab);
                }
                finally { EditorSceneManager.ClosePreviewScene(scene); }
            }
        }
        [Test] public void BSupportsKeepAllSafePointsAccessibleWithOnlyTwoVolumes()
        {
            var config = AssetDatabase.LoadAssetAtPath<TrialScenario>("Assets/NoSpark/StageB/Data/B1_Comparison.asset");
            Assert.That(config.enemies.Length, Is.EqualTo(3));
            foreach (var layout in new[] { LayoutKind.Cruce, LayoutKind.Borde })
            {
                Assert.That(config.Valves(layout).Length, Is.EqualTo(2)); Assert.That(config.Conductors(layout).Length, Is.EqualTo(4));
                foreach (var safe in new[] { RoomLayout.Spawn, RoomLayout.Relay, RoomLayout.Exit })
                {
                    foreach (var valve in config.Valves(layout)) Assert.Greater(Vector2.Distance(safe, valve), ResinValve.Radius + StageRules.U(10));
                    var nodes = config.Conductors(layout);
                    for (int i = 0; i < nodes.Length; i += 2)
                        Assert.Greater(StageRules.SegmentDistance(safe, nodes[i], nodes[i + 1]), ConductorPair.ArcHalfWidth + StageRules.U(10));
                    foreach (var cover in config.cover) Assert.IsFalse(cover.Contains(safe));
                }
            }
        }
    }
}
