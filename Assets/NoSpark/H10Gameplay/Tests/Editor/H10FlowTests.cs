using System;
using System.Collections;
using System.IO;
using System.Linq;
using NoSpark.Core;
using NoSpark.H08Expedition;
using NoSpark.H09Integration;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.World;
using NoSpark.ViveroBeta;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace NoSpark.H10Gameplay.Tests
{
    public sealed class H10FlowTests
    {
        private const string H10 = "Assets/NoSpark/H10Gameplay/Scenes/NoSpark_H10_El_Precio_De_Encender_Trama.unity";
        private const string H09 = "Assets/NoSpark/H09Integration/Scenes/NoSpark_H09_Trama_Despierta.unity";

        [UnityTest] public IEnumerator PersonalRouteKeepsChispaAndCanRestoreFundicion() => Complete(FoundryApproach.Personal);
        [UnityTest] public IEnumerator CessionRouteSealsChispaAndCanRestoreFundicion() => Complete(FoundryApproach.Ceded);

        private static IEnumerator Complete(FoundryApproach choice)
        {
            bool cede = choice == FoundryApproach.Ceded;
            yield return new EnterPlayMode();
            yield return Load(H10);
            var s = Object.FindAnyObjectByType<StageASession>();
            var d = s.GetComponent<OperationDirector>();
            var refuge = s.GetComponent<TramaRefuge>();
            var travel = s.GetComponent<H08ExpeditionController>();
            var h09 = s.GetComponent<H09FoundryLink>();
            string dir = Path.Combine(Path.GetTempPath(), "NoSpark-H10-" + Guid.NewGuid().ToString("N"));
            string path = Path.Combine(dir, "save.json");
            var store = new OperationSaveStore(path);
            Keyboard keyboard = null;
            try
            {
                Assert.IsTrue(d.UseStore(store));
                Assert.IsTrue(refuge.RequestNewAttempt(), travel.Status);
                Assert.IsFalse(d.TryChooseFoundryApproach(choice, out _), "Vivero no admite esta decisión.");
                string id = d.Save.run.id;
                At(s, travel, H08Navigation.Exit);
                Assert.IsTrue(travel.ContinueOperation());
                Assert.IsTrue(d.State.ResolveOffer(false));
                BeginDistrict(s, d);

                for (int room = 0; room <= 7; room++)
                {
                    yield return Clear(s, d, room);
                    Advance(s, d, room);
                }

                Assert.AreEqual(8, s.RoomIndex);
                Assert.IsTrue(store.Read(out _).run.h08Exploration);
                yield return null;
                yield return null;
                Assert.IsTrue(travel.Active, travel.Status);
                Assert.IsTrue(d.FoundryApproachEnabled);
                Assert.AreEqual(1, Object.FindObjectsByType<PlayerActor>(FindObjectsSortMode.None).Length);
                Assert.AreEqual(FoundryApproach.Unset, d.Approach);
                var catalog = FoundryCatalog.Parse(h09.foundryAsset.text);
                Vector2 valve = catalog.mechanisms.Single(m => m.kind == "valve").Position;
                Vector2 relay = catalog.mechanisms.Single(m => m.kind == "relay").Position;
                Vector2 gate = catalog.mechanisms.Single(m => m.kind == "gate").Position;
                Assert.IsFalse(d.Continue());
                Assert.IsFalse(travel.ContinueOperation());
                AssertClosed(travel, s.Player.Radius, FoundryCrossing.PersonalPass);
                AssertClosed(travel, s.Player.Radius, FoundryCrossing.CessionPass);
                At(s, travel, gate); // Deliberate wrong order probe.
                Assert.IsTrue(travel.TryInteract());
                Assert.AreEqual(FoundryStep.Pressure, h09.Step);

                var station = cede ? FoundryCrossing.CessionStation : FoundryCrossing.PersonalStation;
                At(s, travel, station);
                int money = d.State.Money;
                float integrity = s.Player.Integrity.Value;
                float cost = s.Channels[0].Cost;
                if (cede)
                {
                    // A failed store transaction cannot leave the spark sealed or open a route.
                    byte[] valid = File.ReadAllBytes(path);
                    string backup = path + ".bak";
                    byte[] previous = File.Exists(backup) ? File.ReadAllBytes(backup) : null;
                    File.Delete(backup);
                    File.WriteAllText(path, "{prueba");
                    Assert.IsTrue(travel.TryInteract());
                    Assert.AreEqual(FoundryApproach.Unset, d.Approach);
                    Assert.IsFalse(s.Channels[0].Sealed);
                    AssertClosed(travel, s.Player.Radius, FoundryCrossing.CessionPass);
                    File.WriteAllBytes(path, valid);
                    if (previous != null) File.WriteAllBytes(backup, previous);
                }

                keyboard = InputSystem.AddDevice<Keyboard>();
                yield return new WaitForSecondsRealtime(.3f);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                Assert.AreEqual(choice, d.Approach);
                Assert.AreEqual(choice, store.Read(out _).run.foundryApproach);
                Assert.AreEqual(cede, s.Channels[0].Sealed);
                Assert.AreEqual(EffectKind.Chispa, s.Channels[0].Effect);
                Assert.AreEqual(cede ? cost - 6 : cost, s.Channels[0].Cost);
                var selectedPass = cede ? FoundryCrossing.CessionPass : FoundryCrossing.PersonalPass;
                var otherPass = cede ? FoundryCrossing.PersonalPass : FoundryCrossing.CessionPass;
                AssertClosed(travel, s.Player.Radius, otherPass);
                AssertOpen(travel, s.Player.Radius, selectedPass);
                var pipe = Find(travel, "Conducto derivado");
                Assert.AreEqual(cede, pipe.color == StageVisuals.Cyan);

                var choiceBytes = File.ReadAllBytes(path);
                At(s, travel, cede ? FoundryCrossing.PersonalStation : FoundryCrossing.CessionStation);
                Assert.IsTrue(travel.TryInteract());
                CollectionAssert.AreEqual(choiceBytes, File.ReadAllBytes(path));
                Assert.AreEqual(choice, d.Approach);
                Assert.AreEqual(money, d.State.Money);
                Assert.AreEqual(integrity, s.Player.Integrity.Value);
                Assert.IsFalse(d.CompleteOperation());
                Assert.IsFalse(d.Save.profile.foundryRestored);

                At(s, travel, valve);
                Assert.IsTrue(travel.TryInteract());
                Assert.AreEqual(FoundryStep.Relay, h09.Step);
                Assert.IsTrue(travel.ReturnToRefuge());
                yield return null;
                Assert.IsTrue(refuge.Active);
                Assert.IsFalse(store.Read(out _).profile.foundryRestored);
                AssertCold(s);
                Assert.IsTrue(d.UseStore(store));
                Assert.IsTrue(refuge.RequestResume(), travel.Status);
                Assert.AreEqual(id, d.Save.run.id);
                Assert.AreEqual(choice, d.Approach);
                Assert.AreEqual(cede, s.Channels[0].Sealed);
                Assert.AreEqual(FoundryStep.Pressure, h09.Step);
                Assert.That(Vector2.Distance(H08Navigation.Entry, s.Player.Position), Is.LessThan(.01f));
                AssertOpen(travel, s.Player.Radius, selectedPass);

                At(s, travel, valve);
                Assert.IsTrue(travel.TryInteract());
                if (cede) Walk(s, travel, new Vector2(-3.65f, -1.9f), new Vector2(-2.2f, -2.52f), new Vector2(-.5f, -2.52f), relay);
                else Walk(s, travel, new Vector2(-4.6f, -1.7f), new Vector2(-4.6f, 1.5f), new Vector2(-1.7f, 1.55f),
                    new Vector2(.7f, 1.55f), new Vector2(.7f, -.6f), relay);
                Assert.IsTrue(travel.TryInteract());
                Assert.AreEqual(FoundryStep.Gate, h09.Step);
                Walk(s, travel, new Vector2(5.7f, -1), gate);
                Assert.IsTrue(travel.TryInteract());
                Assert.IsTrue(h09.AccessOpen);
                Walk(s, travel, H08Navigation.Exit);
                Assert.IsTrue(travel.TryInteract());
                Assert.IsFalse(travel.Active);
                Assert.IsFalse(store.Read(out _).run.h08Exploration);
                Assert.AreEqual(choice, store.Read(out _).run.foundryApproach);
                Assert.IsFalse(store.Read(out _).profile.foundryRestored);

                Assert.IsTrue(d.State.ChooseRoute(0, 0));
                Assert.IsTrue(d.Continue());
                s.SelectLaw(cede ? EffectKind.Neutro : EffectKind.Chispa, LayoutKind.Cruce);
                Assert.AreEqual(cede ? EffectKind.Chispa : EffectKind.Neutro, s.PreviewLaw);
                s.SelectLaw(s.PreviewLaw, LayoutKind.Borde);
                s.ConfirmAndStart();
                if (cede) Assert.AreEqual(LayoutKind.Borde, s.Donation.Layout);
                Assert.AreEqual(cede, s.Donation.Active);
                for (int room = 8; room <= 15; room++)
                {
                    yield return Clear(s, d, room);
                    if (room < 15) Advance(s, d, room, revise: room == 11);
                }
                Assert.AreEqual(200, d.State.Earned);
                Assert.IsFalse(d.CompleteOperation());
                Assert.IsTrue(d.OpenRestoration(0));
                Assert.IsTrue(d.OpenRestoration(1));
                Assert.IsFalse(d.CompleteOperation());
                Assert.IsTrue(d.OpenRestoration(2));
                Assert.IsFalse(store.Read(out _).profile.foundryRestored);
                Assert.IsTrue(d.CompleteOperation());
                Assert.IsFalse(d.CompleteOperation());
                Assert.IsTrue(store.Read(out _).profile.foundryRestored);
                Assert.IsNull(store.Read(out _).run);
                yield return null;
                Assert.IsTrue(refuge.Active);
                AssertWarm(s);

                yield return Load(H10);
                s = Object.FindAnyObjectByType<StageASession>();
                d = s.GetComponent<OperationDirector>();
                Assert.IsTrue(d.UseStore(store));
                // The newly opened scene draws the saved profile on its next refuge entry.
                refuge = s.GetComponent<TramaRefuge>();
                refuge.SuspendPresentation();
                refuge.RestorePresentation();
                yield return null;
                Assert.IsTrue(refuge.Active);
                AssertWarm(s);
                Assert.IsTrue(d.Save.profile.CanUse(2));
                Assert.IsNull(d.Save.run);
            }
            finally
            {
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                if (s) Object.DestroyImmediate(s.gameObject);
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
            LogAssert.NoUnexpectedReceived();
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator H09SceneStillResumesLegacyFoundryEntryAndDoesNotSilentlyDropH10Choice()
        {
            yield return new EnterPlayMode();
            yield return Load(H09);
            var s = Object.FindAnyObjectByType<StageASession>();
            var d = s.GetComponent<OperationDirector>();
            var travel = s.GetComponent<H08ExpeditionController>();
            string dir = Path.Combine(Path.GetTempPath(), "NoSpark-H10-H09-" + Guid.NewGuid().ToString("N"));
            var store = new OperationSaveStore(Path.Combine(dir, "save.json"));
            try
            {
                Assert.IsTrue(d.UseStore(store));
                Assert.IsTrue(d.TryStartOperation(true));
                Assert.IsTrue(d.ReturnToRefuge());
                var old = store.Read(out _);
                old.run.session.room = 8;
                old.run.foundryApproach = FoundryApproach.Personal;
                store.Write(old);
                Assert.IsTrue(d.UseStore(store));
                yield return null;
                Assert.IsFalse(travel.RequestResume());
                StringAssert.Contains("H10", d.Message);
                Assert.AreEqual(FoundryApproach.Personal, store.Read(out _).run.foundryApproach);
                old.run.foundryApproach = FoundryApproach.Unset;
                store.Write(old);
                Assert.IsTrue(d.UseStore(store));
                Assert.IsTrue(travel.RequestResume(), travel.Status);
                Assert.IsFalse(d.FoundryApproachEnabled);
                Assert.IsNull(travel.ContentRoot.transform.Find("H10 · Cruce de alimentación"));
                Assert.AreEqual(FoundryStep.Pressure, s.GetComponent<H09FoundryLink>().Step);
            }
            finally
            {
                if (s) Object.DestroyImmediate(s.gameObject);
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
            LogAssert.NoUnexpectedReceived();
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator NoEquippedSparkLeavesBothSaveAndChannelsUntouchedAndAllowsConserving()
        {
            yield return new EnterPlayMode();
            yield return Load(H10);
            var s = Object.FindAnyObjectByType<StageASession>();
            var d = s.GetComponent<OperationDirector>();
            var travel = s.GetComponent<H08ExpeditionController>();
            string dir = Path.Combine(Path.GetTempPath(), "NoSpark-H10-no-spark-" + Guid.NewGuid().ToString("N"));
            string path = Path.Combine(dir, "save.json");
            var store = new OperationSaveStore(path);
            try
            {
                Assert.IsTrue(d.UseStore(store));
                Assert.IsTrue(d.TryStartOperation(true));
                Assert.IsTrue(d.ReturnToRefuge());
                var old = store.Read(out _);
                old.run.session.room = 8;
                old.run.session.channels[0].effect = (int)EffectKind.Neutro;
                Assert.IsTrue(BetaState.TryRestore(old.run.economy, out var state));
                Assert.IsTrue(state.RecycleEquipped(2, false));
                old.run.economy = state.Capture();
                store.Write(old);
                Assert.IsTrue(d.UseStore(store));
                yield return null;
                Assert.IsTrue(travel.RequestResume(), travel.Status);
                byte[] before = File.ReadAllBytes(path);
                At(s, travel, FoundryCrossing.CessionStation);
                Assert.IsTrue(travel.TryInteract());
                StringAssert.Contains("Chispa", travel.Status);
                CollectionAssert.AreEqual(before, File.ReadAllBytes(path));
                Assert.AreEqual(FoundryApproach.Unset, d.Approach);
                Assert.IsFalse(s.Donation.Active);
                At(s, travel, FoundryCrossing.PersonalStation);
                Assert.IsTrue(travel.TryInteract());
                Assert.AreEqual(FoundryApproach.Personal, store.Read(out _).run.foundryApproach);
                AssertOpen(travel, s.Player.Radius, FoundryCrossing.PersonalPass);
            }
            finally
            {
                if (s) Object.DestroyImmediate(s.gameObject);
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
            LogAssert.NoUnexpectedReceived();
            yield return new ExitPlayMode();
        }

        private static IEnumerator Load(string path)
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
        }

        private static void At(StageASession s, H08ExpeditionController travel, Vector2 point)
        {
            s.Player.Teleport(travel.ContentRoot.transform.TransformPoint(point));
            Physics2D.SyncTransforms();
        }

        private static void Walk(StageASession s, H08ExpeditionController travel, params Vector2[] points)
        {
            var hits = new RaycastHit2D[64];
            foreach (Vector2 point in points)
            {
                Vector2 target = travel.ContentRoot.transform.TransformPoint(point);
                for (int i = 0; i < 100 && Vector2.Distance(s.Player.Position, target) > .02f; i++)
                {
                    var delta = Vector2.ClampMagnitude(target - s.Player.Position, .18f);
                    s.Player.Teleport(StagePhysics.Move(s.Player.Position, s.Player.Radius, delta, hits));
                }
                Assert.That(Vector2.Distance(s.Player.Position, target), Is.LessThan(.03f), "No se pudo caminar a " + point);
            }
        }

        private static SpriteRenderer Find(H08ExpeditionController travel, string name) =>
            travel.ContentRoot.GetComponentsInChildren<SpriteRenderer>().Single(sprite => sprite.name == name);

        private static void AssertClosed(H08ExpeditionController travel, float radius, Vector2 pass) =>
            Assert.That(Sweep(travel, radius, pass), Is.LessThan(.58f));
        private static void AssertOpen(H08ExpeditionController travel, float radius, Vector2 pass) =>
            Assert.That(Sweep(travel, radius, pass), Is.GreaterThan(1.15f));

        private static float Sweep(H08ExpeditionController travel, float radius, Vector2 pass)
        {
            var root = travel.ContentRoot.transform;
            Vector2 from = root.TransformPoint(pass - Vector2.right * .6f);
            Vector2 to = root.TransformPoint(pass + Vector2.right * .6f);
            return Vector2.Distance(from, StagePhysics.Move(from, radius, to - from, new RaycastHit2D[64], false));
        }

        private static Color Furnace(StageASession s) => s.GetComponentsInChildren<SpriteRenderer>()
            .Single(sprite => sprite.name == "Horno: encendido / apagado").color;
        private static void AssertCold(StageASession s) => Assert.That(Furnace(s).r, Is.LessThan(.15f));
        private static void AssertWarm(StageASession s) => Assert.That(Furnace(s).r, Is.GreaterThan(.8f));

        private static void BeginDistrict(StageASession s, OperationDirector d)
        {
            Assert.IsTrue(d.State.ChooseRoute(0, 0));
            Assert.IsTrue(d.Continue());
            s.ConfirmAndStart();
        }

        private static IEnumerator Clear(StageASession s, OperationDirector d, int room)
        {
            Assert.AreEqual(room, s.RoomIndex);
            Assert.IsTrue(s.InCombat);
            if (s.Objective.Kind == EncounterKind.Combat)
            {
                s.TogglePause();
                foreach (var enemy in s.Enemies.ToArray()) enemy.Damage(10000);
                s.TogglePause();
                for (int frame = 0; frame < 120 && s.InCombat; frame++) yield return null;
            }
            else
            {
                for (int i = 0; i < 3; i++)
                {
                    s.Player.Teleport(s.ObjectiveDefinition.interactions[i]);
                    Physics2D.SyncTransforms();
                    Assert.IsTrue(s.TryInteractObjective());
                }
                s.Player.Teleport(RoomLayout.Exit);
                s.TryAdvanceAtExit();
            }
            Assert.AreEqual(TrialPhase.Cleared, s.Phase);
            Assert.IsTrue(d.State.ResolveOffer(false));
            if (room % 8 < 6) Assert.IsTrue(d.State.ChooseRoute(room % 8 + 1, 0));
        }

        private static void Advance(StageASession s, OperationDirector d, int room, bool revise = false)
        {
            Assert.IsTrue(d.Continue());
            s.Player.Teleport(RoomLayout.Exit);
            Assert.IsTrue(s.TryAdvanceAtExit());
            if (room % 8 != 3) return;
            Assert.IsTrue(d.Continue());
            if (revise)
                s.SelectLaw(s.Donation.Active ? EffectKind.Neutro : EffectKind.Chispa, s.PreviewLayout);
            s.ConfirmAndStart();
            if (revise)
            {
                Assert.IsTrue(s.Donation.RevisionUsed);
                Assert.AreNotEqual(FoundryApproach.Unset, d.Approach);
            }
        }
    }
}
