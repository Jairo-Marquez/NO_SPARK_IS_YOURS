using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class P09TesaArtTests : ReviewTestScope
    {
        const string Preview = "NoSpark.Fundicion.Expedition.C08Atlas";
        const string Workshop = "NoSpark/Renacimiento/PatioTesaC05/";
        const string AtlasPath = "Assets/NoSpark/Renacimiento/Resources/" + Workshop + "tesa-p09.png";
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        const float Step = .02f;

        [Test]
        public void AtlasPreservesGridAndReducesVisibleSilhouette()
        {
            var prior = Resources.Load<Texture2D>(Workshop + "tesa");
            var atlas = Resources.Load<Texture2D>(Workshop + "tesa-p09");
            Assert.That(prior && atlas && prior != atlas, Is.True);
            Assert.That(AssetDatabase.GetAssetPath(atlas), Is.EqualTo(AtlasPath));
            Assert.That(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(prior)),
                Is.EqualTo("1fc3f6e89fe04b446a26160f9ad224d3"));
            Assert.That(new Vector2Int(atlas.width, atlas.height), Is.EqualTo(new Vector2Int(576, 64)));
            Assert.That(atlas.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(atlas.wrapMode, Is.EqualTo(TextureWrapMode.Clamp));
            Assert.That(atlas.mipmapCount, Is.EqualTo(1));
            Assert.That(((TextureImporter)AssetImporter.GetAtPath(AtlasPath)).textureCompression,
                Is.EqualTo(TextureImporterCompression.Uncompressed));

            var oldPixels = ReadSourcePixels(AssetDatabase.GetAssetPath(prior));
            var newPixels = ReadSourcePixels(AtlasPath);
            for (int i = 0; i < 9; i++)
            {
                var before = Silhouette(oldPixels, i);
                var after = Silhouette(newPixels, i);
                Assert.That((float)after.width / before.width, Is.EqualTo(.8f).Within(.02f), "width " + i);
                Assert.That((float)after.height / before.height, Is.EqualTo(.8f).Within(.025f), "height " + i);
                Assert.That(after, Is.EqualTo(i < 6 ? new RectInt(10, 14, 41, 42) : new RectInt(18, 4, 41, 42)));
                for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                    if (x < 3 || x >= 61 || y < 3 || y >= 61)
                        Assert.That(newPixels[(63-y)*576 + i*64+x].a, Is.Zero, $"margin {i}:{x},{y}");
                TestContext.WriteLine($"P09_BOUNDS {i} {before} -> {after}");
            }
        }

        [UnityTest] public IEnumerator NewPatioPlaysFragileCycleAndKeepsInteraction() => Patio(false);
        [UnityTest] public IEnumerator AirRestoredBeforeSupportHasOwnCycle() => Patio(true);
        [UnityTest] public IEnumerator ReturnPlaysSupportSequenceAndPersistsIt() => Return(false);
        [UnityTest] public IEnumerator ReducedReturnSettlesWithoutTesaMotionAndPersistsIt() => Return(true);

        static IEnumerator Patio(bool air)
        {
            var seed = FoundryExpeditionReview.InitialSnapshot(trama: true, airRestored: air);
            string tag = air ? "aire" : "humeda";
            string fixture = Seed(seed, tag);
            bool oldPreview = SessionState.GetBool(Preview, false), oldReduced = ReviewProfiles.ReducedMotion;
            R01Host host = null;
            try
            {
                Open(fixture);
                yield return new EnterPlayMode(false);
                yield return Ready(h => host = h);
                var session = host.Session;
                var presentation = host.Presentation;
                Assert.That(session.Safe && session.State.AirRestored == air && !session.State.TesaSupportRestored, Is.True);
                Assert.That(session.RouteOpen(Canal(session)), Is.False);
                ReviewProfiles.ReducedMotion = false;
                ProbeConversation(host, air);
                float beat = (float)Field(presentation, "clock") % 2f;
                yield return Advance(presentation, beat < .2f ? .2f-beat : 2.2f-beat);
                int first = air ? 3 : 0;
                AssertTesa(host, first, false);
                Pair(host, tag);
                string state = JsonUtility.ToJson(session.State);
                long tick = session.Tick;
                var frames = new HashSet<int>();
                for (int i = 0; i < 102; i++)
                {
                    yield return Advance(presentation, Step);
                    int frame = presentation.ActorTesaFrame;
                    Assert.That(frame, Is.InRange(first, first+2));
                    AssertTesa(host, frame, false);
                    if (frames.Add(frame)) Capture(host, $"{tag}-ciclo-{frame-first}");
                }
                Assert.That(frames, Is.EquivalentTo(new[] {first, first+1, first+2}));
                ReviewProfiles.ReducedMotion = true;
                yield return Advance(presentation, .4f);
                Sprite steady = Actor(host).sprite;
                Capture(host, tag + "-reducido");
                foreach (float delta in new[] {.48f, .76f, 1.6f, 2.4f})
                {
                    yield return Advance(presentation, delta);
                    AssertTesa(host, first, false);
                    Assert.That(Actor(host).sprite, Is.SameAs(steady));
                }
                Capture(host, tag + "-reducido-tarde");
                Assert.That(JsonUtility.ToJson(session.State), Is.EqualTo(state));
                Assert.That(session.Tick, Is.EqualTo(tick));
                TestContext.WriteLine($"P09_CYCLE {tag} normales={string.Join(",", frames.OrderBy(f=>f))} reducido={first} revision={session.State.Revision}");
            }
            finally { Release(host, oldPreview, oldReduced); }
            yield return new ExitPlayMode();
            AssertReopen(fixture, false, seed.Revision + 1);
        }

        static IEnumerator Return(bool reduced)
        {
            var seed = ReturnSeed();
            string tag = reduced ? "regreso-reducido" : "regreso-normal";
            string fixture = Seed(seed, tag);
            bool oldPreview = SessionState.GetBool(Preview, false), oldReduced = ReviewProfiles.ReducedMotion;
            R01Host host = null;
            long revision = -1;
            try
            {
                Open(fixture);
                yield return new EnterPlayMode(false);
                yield return Ready(h => host = h);
                ReviewProfiles.ReducedMotion = reduced;
                var s = host.Session;
                var presentation = host.Presentation;
                var facts = new List<Fact>();
                s.Changed += facts.Add;
                Assert.That(s.State.HeatRestored && !s.State.TesaSupportRestored && s.Combat.Completed, Is.True);
                Assert.That(s.RouteOpen(Canal(s)), Is.False);
                var exit = s.Connections.Single(c => c.From == WorldGraph.FoundryMain && c.To == StableIds.Bank);
                Walk(s, new V(s.Combat.Player.Position.x, 0));
                Walk(s, V.zero);
                Walk(s, WorldGraph.DoorArrival(exit));
                long beforeReturn = s.State.Revision;
                Assert.That(s.Interact(), Is.True);
                Rebuild(host);
                Assert.That(s.Safe && s.State.TesaSupportRestored && s.RouteOpen(Canal(s)), Is.True);
                Assert.That(facts.Count(f => f.Kind == "expedition.support.delivered" && f.Detail == WorldGraph.TesaRepair), Is.EqualTo(1));
                revision = s.State.Revision;
                Assert.That(revision, Is.EqualTo(beforeReturn+1));
                var vent = (SpriteRenderer)Field(presentation, "patioVent");

                var sequence = new List<int>();
                int cues = presentation.Audio.AcceptedCues;
                foreach (float elapsed in new[] {.15f, .46f, .76f, 1.21f})
                {
                    float start = (float)Field(presentation, "patioSupportAt");
                    float clock = (float)Field(presentation, "clock");
                    Assert.That(start, Is.GreaterThanOrEqualTo(0));
                    Assert.That(start+elapsed-clock, Is.GreaterThanOrEqualTo(0));
                    yield return Advance(presentation, start+elapsed-clock);
                    sequence.Add(presentation.ActorTesaFrame);
                    AssertTesa(host, presentation.ActorTesaFrame, true);
                    Capture(host, $"{tag}-secuencia-{sequence.Count}");
                    if (sequence.Count == 1) Assert.That(vent.sprite.rect.x, Is.EqualTo(0));
                    if (sequence.Count == 3) Assert.That(vent.sprite.rect.x, Is.EqualTo(reduced ? 128 : 64));
                    if (sequence.Count == 4) Assert.That(vent.sprite.rect.x, Is.EqualTo(128));
                }
                Assert.That(sequence, Is.EqualTo(reduced ? new[] {8, 8, 8, 8} : new[] {6, 7, 7, 8}));
                Assert.That(presentation.Audio.AcceptedCues, Is.EqualTo(cues+1));

                ProbeConversation(host, true);
                Assert.That(s.FoundryTesaText, Does.Contain("El apoyo sostiene mi mano"));
                Assert.That(s.ExpeditionNextDoor, Is.SameAs(Canal(s)));
                Assert.That(s.ExpeditionObjective, Is.EqualTo(s.ExpeditionDoorLabel(Canal(s))));
                Pair(host, reduced ? "apoyo-reducido" : "apoyo-normal");

                int cuesAfterConversation = presentation.Audio.AcceptedCues;
                var idle = new HashSet<int>();
                for (int i = 0; i < 185; i++)
                {
                    yield return Advance(presentation, Step);
                    int frame = presentation.ActorTesaFrame;
                    AssertTesa(host, frame, true);
                    if (idle.Add(frame)) Capture(host, $"{tag}-reposo-{frame}");
                }
                Assert.That(idle, Is.EquivalentTo(reduced ? new[] {8} : new[] {7, 8}));
                Assert.That(presentation.Audio.AcceptedCues, Is.EqualTo(cuesAfterConversation));
                Assert.That(s.State.Revision, Is.EqualTo(revision));
                Assert.That(facts.Count(f => f.Kind == "expedition.support.delivered"), Is.EqualTo(1));
                TestContext.WriteLine($"P09_RETURN {tag} secuencia={string.Join(",", sequence)} rejilla={vent.sprite.rect.x} revision={revision}");
            }
            finally { Release(host, oldPreview, oldReduced); }
            yield return new ExitPlayMode();
            AssertReopen(fixture, true, revision);
        }

        static object Field(R04Presentation presentation, string name) =>
            typeof(R04Presentation).GetField(name, Private).GetValue(presentation);

        static SpriteRenderer Actor(R01Host host) => (SpriteRenderer)Field(host.Presentation, "tesa");

        static string Seed(SaveData seed, string tag)
        {
            Assert.That(seed.Valid(), Is.True);
            string fixture = Path.Combine(FixtureRepository.AllowedRoot, "p09-" + tag);
            using var repo = new FixtureRepository(fixture);
            repo.Commit(seed, 0);
            return fixture;
        }

        static SaveData ReturnSeed()
        {
            var seed = FoundryExpeditionReview.InitialSnapshot(trama: true, airRestored: true);
            seed.ExpeditionCount = 1;
            seed.Checkpoint = seed.Temporary.Space = WorldGraph.FoundryMain;
            seed.Temporary.EncounterCleared = true;
            foreach (string room in new[] { StableIds.Encounter, WorldGraph.FoundryStore, WorldGraph.FoundryPressure,
                WorldGraph.FoundryOvens, WorldGraph.FoundryRegulation, WorldGraph.FoundryMain })
            {
                seed.DiscoveredSpaces = WorldGraph.Add(seed.DiscoveredSpaces, room);
                seed.ClearedSpaces = WorldGraph.Add(seed.ClearedSpaces, room);
            }
            foreach (string id in new[] { WorldGraph.Draft, WorldGraph.Circuit, WorldGraph.Heat, WorldGraph.ExpeditionCeramic })
                seed.Restorations = WorldGraph.Add(seed.Restorations, id);
            foreach (string id in new[] { WorldGraph.OvenRoute, WorldGraph.MainRoute, WorldGraph.InternalShortcut, WorldGraph.FoundryShortcut })
                seed.UnlockedRoutes = WorldGraph.Add(seed.UnlockedRoutes, id);
            return seed;
        }

        static Connection Canal(GameSession session) =>
            session.Connections.Single(c => c.From == StableIds.Bank && c.To == WorldGraph.Canal);

        static void Open(string fixture)
        {
            SessionState.SetBool(Preview, true);
            R01Host.FixtureOverride = fixture;
            EditorSceneManager.OpenScene(R01Host.ScenePath, OpenSceneMode.Single);
        }

        static IEnumerator Ready(Action<R01Host> accept)
        {
            R01Host host;
            double deadline = EditorApplication.timeSinceStartup + 40;
            while (((host = Object.FindAnyObjectByType<R01Host>()) == null || !host.Ready) &&
                EditorApplication.timeSinceStartup < deadline) yield return null;
            Assert.That(host && host.Ready, Is.True, host ? host.Error : "R01Host");
            host.enabled = false;
            host.ResumeFromUI();
            Assert.That(host.Session.ArchiveRun && host.Presentation.ActorsActive, Is.True);
            accept(host);
        }

        static void Release(R01Host host, bool preview, bool reduced)
        {
            if (host) host.ReleaseForReview();
            SessionState.SetBool(Preview, preview);
            ReviewProfiles.ReducedMotion = reduced;
            R01Host.FixtureOverride = null;
        }

        static void AssertReopen(string fixture, bool repaired, long revision)
        {
            ReopenEnvironmentAfterPlay();
            using var repo = new FixtureRepository(fixture);
            var state = repo.Load();
            Assert.That(repo.Recovered, Is.False);
            Assert.That(state.Valid() && state.TesaSupportRestored == repaired, Is.True);
            Assert.That(state.Schema, Is.EqualTo(2));
            Assert.That(state.Revision, Is.EqualTo(revision));
            Assert.That(state.Temporary.Space, Is.EqualTo(StableIds.Bank));
            TestContext.WriteLine($"P09_REOPEN {fixture} schema={state.Schema} revision={state.Revision} apoyo={repaired}");
        }

        static void ProbeConversation(R01Host host, bool air)
        {
            var s = host.Session;
            var target = GameSession.TesaPosition;
            Walk(s, new V(s.Combat.Player.Position.x, 0));
            Walk(s, target + new V(0, -1.16f));
            Assert.That(s.NearTesa, Is.False);
            Assert.That(s.Interact(), Is.False);
            Walk(s, target + new V(0, -.84f));
            Assert.That(s.NearTesa, Is.True);
            var facts = new List<Fact>();
            s.Changed += facts.Add;
            long revision = s.State.Revision;
            try
            {
                Assert.That(s.Interact() && s.TesaReading, Is.True);
                for (int i = 0; i < 60; i++) s.Step(Step, default);
                Assert.That(facts.Count(f => f.Kind == "tesa.attention"), Is.EqualTo(1));
                Assert.That(facts.Where(f => f.Kind == "tesa.bowl").Select(f => f.Detail),
                    Is.EqualTo(air ? new[] {"first", "imperfect-answer"} : new[] {"first"}));
                Assert.That(s.State.Revision, Is.EqualTo(revision));
            }
            finally { s.Changed -= facts.Add; }
        }

        static IEnumerator Advance(R04Presentation presentation, float dt)
        {
            yield return null;
            presentation.Tick(dt);
        }

        static void Walk(GameSession session, V destination)
        {
            var combat = session.Combat;
            for (int i = 0; i < 380 && V.Distance(combat.Player.Position, destination) > .06f; i++)
                session.Step(Step, new FrameInput { Move = (destination-combat.Player.Position).normalized });
            Assert.That(V.Distance(combat.Player.Position, destination), Is.LessThanOrEqualTo(.075f),
                $"Ruta física a {destination.x},{destination.y} desde {combat.Player.Position.x},{combat.Player.Position.y}");
        }

        static void AssertTesa(R01Host host, int frame, bool repaired)
        {
            var tesa = Actor(host);
            Assert.That(tesa && tesa.enabled, Is.True);
            Assert.That(tesa.transform.position, Is.EqualTo((Vector3)UnityPhysics.ToUnity(GameSession.TesaPosition)));
            Assert.That(tesa.transform.localScale, Is.EqualTo(Vector3.one));
            Assert.That(tesa.transform.rotation, Is.EqualTo(Quaternion.identity));
            Assert.That(tesa.sprite.texture.name, Is.EqualTo("tesa-p09"));
            Assert.That(tesa.sprite.pixelsPerUnit, Is.EqualTo(32));
            Assert.That(tesa.sprite.pivot, Is.EqualTo(repaired ? new Vector2(32, 32) : new Vector2(24, 22.4f)));
            Assert.That(tesa.sprite.rect, Is.EqualTo(new Rect(frame*64, 0, 64, 64)));
            Assert.That(((SpriteRenderer)Field(host.Presentation, "bowl")).enabled, Is.False);
        }

        static void Rebuild(R01Host host) =>
            typeof(R01Host).GetMethod("Rebuild", Private).Invoke(host, new object[] { true });

        static void Pair(R01Host host, string name)
        {
            Paint(host);
            var tesa = Actor(host);
            var p09 = tesa.sprite;
            var prior = Sprite.Create(Resources.Load<Texture2D>(Workshop + "tesa"), p09.rect,
                p09.pivot / 64, p09.pixelsPerUnit);
            try
            {
                tesa.sprite = prior;
                Render(host, name + "-anterior");
                tesa.sprite = p09;
                Render(host, name + "-p09");
            }
            finally
            {
                tesa.sprite = p09;
                Object.DestroyImmediate(prior);
            }
        }

        static void Paint(R01Host host) => host.Presentation.Tick(0);

        static void Capture(R01Host host, string name)
        {
            Paint(host);
            Render(host, name);
        }

        static void Render(R01Host host, string name)
        {
            const int width = 1280, height = 720;
            var view = host.View;
            var target = RenderTexture.GetTemporary(width, height, 24);
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            var priorActive = RenderTexture.active;
            var priorTarget = view.targetTexture;
            float priorAspect = view.aspect;
            try
            {
                view.targetTexture = target;
                view.aspect = (float)width / height;
                foreach (string actor in new[] {"tesa", "body"})
                {
                    var renderer = (SpriteRenderer)Field(host.Presentation, actor);
                    Assert.That(renderer && renderer.enabled, Is.True, actor);
                    var point = view.WorldToViewportPoint(renderer.transform.position);
                    Assert.That(point.x, Is.InRange(.05f, .95f));
                    Assert.That(point.y, Is.InRange(.05f, .95f));
                    TestContext.WriteLine($"P09_CAMERA {name} {actor} x={point.x*width:F2} y={(1-point.y)*height:F2} ortho={view.orthographicSize:F3}");
                }
                view.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                Assert.That(image.GetPixels32().Where((_, i) => i % 911 == 0).Distinct().Count(), Is.GreaterThan(30));
                string path = EvidenceFile("P09-" + name + ".png");
                File.WriteAllBytes(path, image.EncodeToPNG());
                TestContext.WriteLine("P09_CAPTURE " + path);
            }
            finally
            {
                view.targetTexture = priorTarget;
                view.aspect = priorAspect;
                RenderTexture.active = priorActive;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(image);
            }
        }

        static Color32[] ReadSourcePixels(string path)
        {
            var image = new Texture2D(2, 2);
            try
            {
                Assert.That(ImageConversion.LoadImage(image, File.ReadAllBytes(path)), Is.True);
                Assert.That(new Vector2Int(image.width, image.height), Is.EqualTo(new Vector2Int(576, 64)));
                return image.GetPixels32();
            }
            finally { Object.DestroyImmediate(image); }
        }

        static RectInt Silhouette(Color32[] pixels, int frame)
        {
            int left = 64, right = -1, top = 64, bottom = -1;
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                if (pixels[(63-y)*576 + frame*64+x].a < 200) continue;
                left = Math.Min(left, x);
                right = Math.Max(right, x);
                top = Math.Min(top, y);
                bottom = Math.Max(bottom, y);
            }
            return new RectInt(left, top, right-left+1, bottom-top+1);
        }
    }
}

