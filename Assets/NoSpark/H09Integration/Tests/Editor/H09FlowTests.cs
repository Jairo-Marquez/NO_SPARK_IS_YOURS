using System;
using System.Collections;
using System.IO;
using System.Linq;
using NoSpark.Core;
using NoSpark.H08Expedition;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEditor;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace NoSpark.H09Integration.Tests
{
    public sealed class H09FlowTests
    {
        private const string ScenePath = "Assets/NoSpark/H09Integration/Scenes/NoSpark_H09_Trama_Despierta.unity";
        private sealed class ViveroFixture : IH08ContentSource
        {
            public H08Catalog Read() => new H08Catalog
            {
                version = 1, hotspots = new[] { new H08Hotspot
                {
                    id = "test.vivero", title = "Ensayo", requires = "always", lines = new[] { "Ensayo" }
                } }
            };
            public GameObject Build(Transform parent, bool restored) => FixtureRoot(parent);
        }

        private static GameObject FixtureRoot(Transform parent)
        {
            var root = new GameObject("Geometría solo para pruebas H09");
            root.transform.SetParent(parent, false);
            return root;
        }

        private static IEnumerator Load()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
        }

        private static void At(StageASession session, H08ExpeditionController travel, Vector2 local)
        {
            session.Player.Teleport(travel.ContentRoot.transform.TransformPoint(local));
            Physics2D.SyncTransforms();
        }

        private static void EnterFirstEncounter(StageASession s, OperationDirector d, H08ExpeditionController travel)
        {
            At(s, travel, H08Navigation.Exit);
            Assert.IsTrue(travel.ContinueOperation());
            Assert.IsTrue(d.State.ResolveOffer(false));
            Assert.IsTrue(d.State.ChooseRoute(0, 0));
            Assert.IsTrue(d.Continue());
            s.ConfirmAndStart();
        }

        private static IEnumerator ClearEncounter(StageASession s, OperationDirector d, int room)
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

        private static void Advance(StageASession s, OperationDirector d, int room)
        {
            Assert.IsTrue(d.Continue());
            s.Player.Teleport(RoomLayout.Exit);
            Assert.IsTrue(s.TryAdvanceAtExit());
            if (room % 8 == 3)
            {
                Assert.IsTrue(d.Continue());
                s.ConfirmAndStart();
            }
        }

        [UnityTest]
        public IEnumerator FoundryBoundaryDoesNotSkipMissingContentAndPersistsOnlyRealRestoration()
        {
            yield return new EnterPlayMode();
            yield return Load();
            var s = Object.FindAnyObjectByType<StageASession>();
            var d = s.GetComponent<OperationDirector>();
            var travel = s.GetComponent<H08ExpeditionController>();
            var link = s.GetComponent<H09FoundryLink>();
            string dir = Path.Combine(Path.GetTempPath(), "NoSpark-H09-" + Guid.NewGuid().ToString("N"));
            string path = Path.Combine(dir, "save.json");
            var store = new OperationSaveStore(path);
            var json = new TextAsset(H09ContractTests.FixtureJson);
            var broken = new TextAsset("{}");
            Keyboard keyboard = null;
            try
            {
                Assert.IsTrue(d.UseStore(store));
                travel.ContentOverride = new ViveroFixture();
                link.foundryAsset = broken;
                var builderStates = new System.Collections.Generic.List<bool>();
                link.BuilderOverride = (parent, restored) =>
                {
                    builderStates.Add(restored);
                    return FixtureRoot(parent);
                };
                Assert.IsTrue(travel.RequestNew());
                string id = d.Save.run.id;
                EnterFirstEncounter(s, d, travel);
                for (int room = 0; room <= 7; room++)
                {
                    yield return ClearEncounter(s, d, room);
                    Advance(s, d, room);
                }

                // Before the connector's next Update, the durable entry already requires exploration.
                Assert.AreEqual(8, s.RoomIndex);
                Assert.IsTrue(store.Read(out _).run.h08Exploration);
                Assert.AreEqual(0, builderStates.Count);
                yield return null;
                yield return null;
                Assert.IsFalse(travel.Active);
                Assert.IsFalse(d.Continue());
                Assert.IsNotEmpty(travel.Status);
                Assert.AreEqual(id, store.Read(out _).run.id);
                Assert.IsTrue(d.ReturnToRefuge());
                yield return null;
                yield return null;
                Assert.IsTrue(d.UseStore(store));
                Assert.IsFalse(travel.RequestResume(), "Invalid CELULAR must not fall back to Vivero.");
                Assert.AreEqual(id, store.Read(out _).run.id);

                link.foundryAsset = json;
                Assert.IsTrue(travel.RequestResume(), travel.Status);
                Assert.AreEqual(1, Object.FindObjectsByType<PlayerActor>(FindObjectsSortMode.None).Length);
                CollectionAssert.AreEqual(new[] { false }, builderStates);
                int money = d.State.Money;
                var durable = File.ReadAllBytes(path);
                var data = FoundryCatalog.Parse(json.text);
                At(s, travel, H08Navigation.Exit);
                Assert.IsFalse(travel.ContinueOperation());
                At(s, travel, data.mechanisms[2].Position);
                Assert.IsTrue(travel.TryInteract());
                Assert.AreEqual(FoundryStep.Pressure, link.Step);
                At(s, travel, data.mechanisms[0].Position);
                keyboard = InputSystem.AddDevice<Keyboard>();
                yield return new WaitForSecondsRealtime(.3f);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                Assert.AreEqual(FoundryStep.Relay, link.Step, "La tecla E debe actuar sobre la válvula cercana.");
                Assert.IsTrue(travel.TryInteract());
                Assert.AreEqual(FoundryStep.Relay, link.Step);
                At(s, travel, data.hotspots[0].Position);
                Assert.IsTrue(travel.TryInteract());
                Assert.IsTrue(travel.AdvanceStory());
                CollectionAssert.AreEqual(durable, File.ReadAllBytes(path));
                Assert.AreEqual(money, d.State.Money);
                Assert.IsFalse(d.Save.profile.foundryRestored);

                Assert.IsTrue(travel.ReturnToRefuge());
                yield return null;
                Assert.IsTrue(d.UseStore(store));
                Assert.IsTrue(travel.RequestResume(), travel.Status);
                Assert.AreEqual(FoundryStep.Pressure, link.Step);
                Assert.That(Vector2.Distance(s.Player.Position, H08Navigation.Entry), Is.LessThan(.01f));
                Assert.AreEqual(id, d.Save.run.id);
                foreach (var mechanism in data.mechanisms)
                {
                    At(s, travel, mechanism.Position);
                    Assert.IsTrue(travel.TryInteract());
                }
                Assert.IsTrue(link.AccessOpen);
                Assert.IsFalse(d.Save.profile.foundryRestored);
                At(s, travel, H08Navigation.Exit);
                Assert.IsTrue(travel.TryInteract());
                Assert.IsFalse(travel.Active);
                Assert.IsFalse(store.Read(out _).run.h08Exploration);
                Assert.IsFalse(travel.ContinueOperation());
                Assert.AreEqual(money, d.State.Money);
                Assert.IsTrue(d.State.ChooseRoute(0, 0));
                Assert.IsTrue(d.Continue());
                s.ConfirmAndStart();
                for (int room = 8; room < 16; room++)
                {
                    yield return ClearEncounter(s, d, room);
                    if (room < 15) Advance(s, d, room);
                }
                Assert.AreEqual(200, d.State.Earned);
                Assert.IsFalse(d.CompleteOperation());
                for (int i = 0; i < 3; i++) Assert.IsTrue(d.OpenRestoration(i));
                Assert.IsFalse(store.Read(out _).profile.foundryRestored);
                Assert.IsTrue(d.CompleteOperation());
                var completed = File.ReadAllBytes(path);
                Assert.IsFalse(d.CompleteOperation());
                CollectionAssert.AreEqual(completed, File.ReadAllBytes(path));
                Assert.IsNull(store.Read(out _).run);
                Assert.IsTrue(store.Read(out _).profile.foundryRestored);
                yield return null;
                Assert.IsTrue(s.GetComponent<TramaRefuge>().Active);

                // Exercise the already-restored profile at the next actual district transition.
                Assert.IsTrue(d.UseStore(store));
                Assert.IsTrue(travel.RequestNew());
                EnterFirstEncounter(s, d, travel);
                for (int room = 0; room <= 7; room++)
                {
                    yield return ClearEncounter(s, d, room);
                    Advance(s, d, room);
                }
                yield return null;
                yield return null;
                Assert.IsTrue(travel.Active, travel.Status);
                Assert.AreEqual(true, builderStates.Last());
                Assert.AreEqual(FoundryStep.Pressure, link.Step);
                Assert.IsTrue(d.Save.profile.foundryRestored);
                Assert.IsTrue(travel.ReturnToRefuge());
            }
            finally
            {
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                Object.DestroyImmediate(json);
                Object.DestroyImmediate(broken);
                if (s) Object.DestroyImmediate(s.gameObject);
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
            LogAssert.NoUnexpectedReceived();
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator RealCellGeometryWhenAvailableUsesTheActualPlayerRadius()
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(H09FoundryLink.AssetPath);
            bool hasBuilder = Type.GetType(H09FoundryLink.BuilderType, false) != null;
            if (!json && !hasBuilder) Assert.Ignore("Instalar CELULAR para validar su geometría real.");
            Assert.That(json, Is.Not.Null);
            Assert.IsTrue(hasBuilder);
            yield return new EnterPlayMode();
            yield return Load();
            var s = Object.FindAnyObjectByType<StageASession>();
            var link = s.GetComponent<H09FoundryLink>();
            var anchor = new GameObject("Ancla de ensayo CELULAR");
            anchor.transform.position = new Vector3(1000, -1000, 0);
            try
            {
                link.foundryAsset = json;
                foreach (bool restored in new[] { false, true })
                {
                    var story = link.Read();
                    GameObject root = link.Build(anchor.transform, restored);
                    H08Navigation.AdaptAndCheckRoot(root, anchor.transform);
                    Physics2D.SyncTransforms();
                    Assert.DoesNotThrow(() => link.Prepare(root, story, s));
                    Assert.AreEqual(FoundryStep.Pressure, link.Step);
                    Object.DestroyImmediate(root);
                }
            }
            finally
            {
                Object.DestroyImmediate(anchor);
                if (s) Object.DestroyImmediate(s.gameObject);
            }
            LogAssert.NoUnexpectedReceived();
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator LegacyRunResumesAndDefeatKeepsRestorationButClearsTheRun()
        {
            yield return new EnterPlayMode();
            yield return Load();
            var s = Object.FindAnyObjectByType<StageASession>();
            var d = s.GetComponent<OperationDirector>();
            var travel = s.GetComponent<H08ExpeditionController>();
            var link = s.GetComponent<H09FoundryLink>();
            string dir = Path.Combine(Path.GetTempPath(), "NoSpark-H09-legacy-" + Guid.NewGuid().ToString("N"));
            var store = new OperationSaveStore(Path.Combine(dir, "save.json"));
            try
            {
                var profile = new OperationSave();
                profile.profile.foundryRestored = true;
                store.Write(profile);
                Assert.IsTrue(d.UseStore(store));
                Assert.IsTrue(d.TryStartOperation());
                Assert.IsFalse(d.Save.run.h08Exploration);
                string id = d.Save.run.id;
                Assert.IsTrue(d.ReturnToRefuge());
                yield return null;
                Assert.IsTrue(d.UseStore(store));
                link.BuilderOverride = (_, __) => throw new InvalidOperationException("Legacy must not build Fundición.");
                Assert.IsTrue(travel.RequestResume());
                Assert.IsFalse(travel.Active);
                Assert.AreEqual(id, d.Save.run.id);
                Assert.IsTrue(d.State.ResolveOffer(false));
                Assert.IsTrue(d.State.ChooseRoute(0, 0));
                Assert.IsTrue(d.Continue());
                s.ConfirmAndStart();
                s.Defeat();
                Assert.IsTrue(d.ReturnToRefuge());
                var persisted = store.Read(out _);
                Assert.IsNull(persisted.run);
                Assert.IsTrue(persisted.profile.foundryRestored);
            }
            finally
            {
                if (s) Object.DestroyImmediate(s.gameObject);
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
            LogAssert.NoUnexpectedReceived();
            yield return new ExitPlayMode();
        }
    }
}
