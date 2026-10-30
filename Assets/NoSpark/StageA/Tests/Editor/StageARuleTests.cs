using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace NoSpark.StageA.Tests
{
    public sealed class StageARuleTests
    {
        static ChannelState[] Channels() => new[] {
            new ChannelState(TriggerKind.Manual, ShapeKind.Dardo, EffectKind.Chispa),
            new ChannelState(TriggerKind.Paso, ShapeKind.Halo, EffectKind.Escarcha) };
        static HitInfo Direct(long id) => new HitInfo(id, Team.Player, HitSource.Channel, 20, EffectKind.Chispa);

        [Test] public void IndependentChargeAndGddCosts()
        {
            var c = Channels(); Assert.IsTrue(c[0].TrySpend());
            Assert.That(c[0].Charge, Is.EqualTo(32)); Assert.That(c[1].Charge, Is.EqualTo(50));
            Assert.That(c[0].Cooldown, Is.EqualTo(.8f)); Assert.That(c[1].Cooldown, Is.EqualTo(2));
            c[0].Tick(1); Assert.That(c[0].Charge, Is.EqualTo(40));
        }
        [Test] public void InsufficientChargeDoesNotSpendOrStartCooldown()
        {
            var c = new ChannelState(TriggerKind.Manual, ShapeKind.Dardo, EffectKind.Chispa, 17);
            Assert.IsFalse(c.TrySpend()); Assert.That(c.Charge, Is.EqualTo(17)); Assert.That(c.Remaining, Is.Zero);
        }
        [Test] public void DonationSealsOnlyEffectAndRemovesSupplement()
        {
            var c = Channels(); var d = new DonationState();
            Assert.IsTrue(d.TryConfirm(true, LayoutKind.Cruce, c, false, out _));
            Assert.IsTrue(c[0].Sealed); Assert.IsFalse(c[1].Sealed);
            Assert.That(c[0].Trigger, Is.EqualTo(TriggerKind.Manual)); Assert.That(c[0].Shape, Is.EqualTo(ShapeKind.Dardo));
            Assert.That(c[0].EffectiveEffect, Is.EqualTo(EffectKind.Neutro)); Assert.That(c[0].Cost, Is.EqualTo(12));
            Assert.IsTrue(c[0].TrySpend());
            d.Recover(c); Assert.IsFalse(c[0].Sealed); Assert.That(c[0].Effect, Is.EqualTo(EffectKind.Chispa));
        }
        [Test] public void WorkshopReviewIsSingleAtomicTransaction()
        {
            var c = Channels(); var d = new DonationState();
            d.TryConfirm(true, LayoutKind.Cruce, c, false, out _);
            Assert.IsTrue(d.TryConfirm(false, LayoutKind.Borde, c, true, out _));
            Assert.IsTrue(d.RevisionUsed); Assert.IsFalse(d.Active); Assert.IsFalse(c[0].Sealed);
            Assert.IsFalse(d.TryConfirm(true, LayoutKind.Cruce, c, true, out _));
            Assert.IsFalse(d.Active); Assert.IsFalse(c[0].Sealed);
        }
        [Test] public void MaintainingDecisionDoesNotConsumeWorkshopReview()
        {
            var c = Channels(); var d = new DonationState(); d.TryConfirm(true, LayoutKind.Cruce, c, false, out _);
            Assert.IsTrue(d.TryConfirm(true, LayoutKind.Cruce, c, true, out _)); Assert.IsFalse(d.RevisionUsed);
        }
        [Test] public void InvalidDonationLeavesNetworkAndReviewUnchanged()
        {
            var c = new[] { new ChannelState(TriggerKind.Manual, ShapeKind.Halo, EffectKind.Escarcha) };
            var d = new DonationState(); Assert.IsFalse(d.TryConfirm(true, LayoutKind.Borde, c, true, out _));
            Assert.IsFalse(c[0].Sealed); Assert.IsFalse(d.Active); Assert.IsFalse(d.RevisionUsed);
        }
        [Test] public void SingleExecutionCannotChargeBothEndsOrFutureCycle()
        {
            var p = new ConductorCharge(); p.Reset(true);
            Assert.IsTrue(p.TryHit(Direct(1))); Assert.IsFalse(p.TryHit(Direct(1)));
            Assert.IsTrue(p.TryHit(Direct(2))); Assert.IsTrue(p.TryHit(Direct(3)));
            Assert.That(p.Count, Is.EqualTo(3)); Assert.That(p.Phase, Is.EqualTo(ConductorPhase.Warning));
            Assert.IsFalse(p.Tick(.79f)); Assert.IsTrue(p.Tick(.01f));
            Assert.That(p.Phase, Is.EqualTo(ConductorPhase.Cooling));
            p.Tick(2.5f); Assert.That(p.Phase, Is.EqualTo(ConductorPhase.Charging));
            Assert.IsFalse(p.TryHit(Direct(1))); Assert.That(p.Count, Is.Zero);
        }
        [Test] public void EnemyOriginalCanChargeButArcAndDischargeCannot()
        {
            var p = new ConductorCharge(); p.Reset(true);
            Assert.IsTrue(p.TryHit(new HitInfo(1, Team.Enemy, HitSource.EnemyProjectile, 10)));
            Assert.IsFalse(p.TryHit(new HitInfo(2, Team.Environment, HitSource.Arc, 18)));
            Assert.IsFalse(p.TryHit(new HitInfo(3, Team.Player, HitSource.SparkDischarge, 8)));
            Assert.That(p.Count, Is.EqualTo(1));
        }
        [Test] public void WarningAndCooldownDoNotQueueExtraHits()
        {
            var p = new ConductorCharge(); p.Reset(true);
            p.TryHit(Direct(1)); p.TryHit(Direct(2)); p.TryHit(Direct(3));
            Assert.IsFalse(p.TryHit(Direct(4))); Assert.IsTrue(p.Tick(.8f));
            Assert.IsFalse(p.TryHit(Direct(5))); p.Tick(2.5f); Assert.That(p.Count, Is.Zero);
        }
        [Test] public void OffNetworkCannotBeCharged()
        { var p = new ConductorCharge(); p.Reset(false); Assert.IsFalse(p.TryHit(Direct(1))); }
        [Test] public void DodgeAndDamageProtectionDoNotStackOrRefreshOnRejectedHit()
        {
            var h = new IntegrityState(100);
            Assert.IsFalse(h.TryDamage(18, true)); Assert.That(h.Value, Is.EqualTo(100)); Assert.That(h.Protection, Is.Zero);
            Assert.IsTrue(h.TryDamage(18)); h.Tick(.4f);
            Assert.IsFalse(h.TryDamage(10)); Assert.That(h.Protection, Is.EqualTo(.25f).Within(.00001f));
            h.Tick(.25f); Assert.IsTrue(h.TryDamage(10)); Assert.That(h.Value, Is.EqualTo(72));
        }
        [Test] public void ArcGeometryUsesSameBandIncludingEndpoints()
        {
            Vector2 a = new Vector2(-2, 0), b = new Vector2(2, 0);
            Assert.That(StageRules.SegmentDistance(new Vector2(0, .3f), a, b), Is.EqualTo(.3f).Within(.00001f));
            Assert.That(StageRules.SegmentDistance(new Vector2(3, 0), a, b), Is.EqualTo(1).Within(.00001f));
        }
        [Test] public void SparkWithoutSecondaryKeepsItsRemainingDuration()
        {
            var mark = new SparkMarkState(); mark.Apply(); mark.Tick(1);
            Assert.IsFalse(mark.TryConsume(false)); Assert.IsTrue(mark.Active); Assert.That(mark.Remaining, Is.EqualTo(2));
            Assert.IsTrue(mark.TryConsume(true)); Assert.IsFalse(mark.Active);
        }
        [Test] public void SparkExpiresAfterThreeSecondsAndDoesNotConsumeTwice()
        {
            var mark = new SparkMarkState(); mark.Apply(); mark.Tick(3);
            Assert.IsFalse(mark.TryConsume(true)); mark.Apply();
            Assert.IsTrue(mark.TryConsume(true)); Assert.IsFalse(mark.TryConsume(true));
        }
        [Test] public void AllTrialFixturesKeepEntranceAndExitOutsideArcsAndCover()
        {
            for (int room = 0; room < 3; room++) foreach (LayoutKind layout in new[] { LayoutKind.Cruce, LayoutKind.Borde })
            {
                Vector2[] nodes = RoomLayout.Nodes(room, layout);
                foreach (Vector2 safe in new[] { RoomLayout.Spawn, RoomLayout.Relay, RoomLayout.Exit })
                {
                    foreach (var r in RoomLayout.Cover(room)) Assert.IsFalse(r.Contains(safe));
                    for (int i = 0; i < nodes.Length; i += 2) Assert.Greater(StageRules.SegmentDistance(safe, nodes[i], nodes[i + 1]), StageRules.U(10) + ConductorPair.ArcHalfWidth);
                }
            }
        }
        [Test] public void ScenePrefabsInputAndArtAreImported()
        {
            const string root = "Assets/NoSpark/StageA/";
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(root + "Scenes/NoSpark_EtapaA.unity"));
            var input = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Settings/InputSystem_Actions.inputactions");
            Assert.IsNotNull(input); Assert.IsNotNull(input.FindAction("Player/Jump")); Assert.IsNotNull(input.FindAction("UI/Point"));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Sprite>(root + "Art/Cat_Provisional.png"));
            foreach (string name in new[] { "CatPlayer", "Podador", "Artillero", "Corredor", "Projectile", "ConductorPair" })
            {
                var p = AssetDatabase.LoadAssetAtPath<GameObject>(root + "Prefabs/" + name + ".prefab");
                Assert.IsNotNull(p); Assert.That(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(p), Is.Zero);
                if (name == "CatPlayer" || name == "Podador" || name == "Artillero" || name == "Corredor")
                { Assert.IsNotNull(p.GetComponent<Rigidbody2D>()); Assert.IsNotNull(p.GetComponent<CircleCollider2D>()); }
            }
        }
        [Test] public void SerializedSceneReferencesResolveWithoutManualAssignments()
        {
            const string path = "Assets/NoSpark/StageA/Scenes/NoSpark_EtapaA.unity";
            Scene scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                StageASession session = null;
                foreach (var root in scene.GetRootGameObjects()) if (root.TryGetComponent(out StageASession found)) session = found;
                Assert.IsNotNull(session);
                Assert.IsNotNull(session.config); Assert.IsNotNull(session.existingInput);
                Assert.IsNotNull(session.provisionalCat); Assert.IsNotNull(session.unlitMaterial);
                Assert.IsNotNull(session.playerPrefab); Assert.IsNotNull(session.podadorPrefab);
                Assert.IsNotNull(session.artilleroPrefab); Assert.IsNotNull(session.corredorPrefab);
                Assert.IsNotNull(session.projectilePrefab); Assert.IsNotNull(session.conductorPrefab);
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }
    }
}
