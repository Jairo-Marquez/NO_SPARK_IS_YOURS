using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NoSpark.H08Content.Tests
{
    public sealed class H08ViveroTests
    {
        private const string DataPath = "Assets/NoSpark/H08Content/Data/Vivero_H08.json";
        private const float Step = .125f;
        private const float Radius = .3375f; // PlayerActor.Radius (10/32) plus .025 clearance.
        private static readonly Vector2 Entry = new Vector2(-9, -3);
        private static readonly Vector2 Exit = new Vector2(9, -3);

        [Test]
        public void PublicContractExposesOnlyTheRequestedBuilder()
        {
            Type type = typeof(H08ViveroBuilder);
            Assert.That(type.Assembly.GetName().Name, Is.EqualTo("NoSpark.H08Content"));
            CollectionAssert.AreEqual(new[] { type }, type.Assembly.GetExportedTypes());
            MethodInfo[] methods = type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);
            Assert.That(methods, Has.Length.EqualTo(1));
            Assert.That(methods[0].Name, Is.EqualTo("Build"));
            Assert.That(methods[0].ReturnType, Is.EqualTo(typeof(GameObject)));
            CollectionAssert.AreEqual(new[] { typeof(Transform), typeof(bool) },
                methods[0].GetParameters().Select(p => p.ParameterType).ToArray());
        }

        [Test]
        public void HotspotTextAssetConformsToWorldConditions()
        {
            Hotspot[] spots = ReadHotspots();
            Assert.That(spots.Length, Is.GreaterThanOrEqualTo(8));
            Assert.That(spots.Count(s => s.requires == "always"), Is.GreaterThanOrEqualTo(8));
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (Hotspot spot in spots)
            {
                Assert.That(spot, Is.Not.Null);
                Assert.That(spot.id, Does.Match(@"^h08\.vivero\.[a-z0-9_]+$"));
                Assert.That(ids.Add(spot.id), Is.True, spot.id);
                Assert.That(WorldFacts.Known(spot.requires), Is.True, spot.id);
                Assert.That(spot.x, Is.InRange(-10f, 10f), spot.id);
                Assert.That(spot.y, Is.InRange(-5f, 5f), spot.id);
                Assert.That(string.IsNullOrWhiteSpace(spot.title), Is.False, spot.id);
                Assert.That(spot.lines, Is.Not.Empty, spot.id);
                Assert.That(spot.lines.All(line => !string.IsNullOrWhiteSpace(line)), Is.True, spot.id);
            }
        }

        [Test]
        public void BuildUsesParentLocalSpaceAndDoesNotCreateHostSystems()
        {
            var host = new GameObject("Host H08");
            try
            {
                host.transform.SetPositionAndRotation(new Vector3(37, -12, 2), Quaternion.Euler(0, 0, 23));
                host.transform.localScale = new Vector3(1.3f, .85f, 1);
                GameObject root = H08ViveroBuilder.Build(host.transform, false);
                Assert.That(root.transform.parent, Is.SameAs(host.transform));
                Assert.That(root.transform.localPosition, Is.EqualTo(Vector3.zero));
                Assert.That(root.transform.localRotation, Is.EqualTo(Quaternion.identity));
                Assert.That(root.transform.localScale, Is.EqualTo(Vector3.one));
                Assert.That(root.GetComponentsInChildren<SpriteRenderer>().Length, Is.GreaterThan(100));
                Assert.That(root.GetComponentsInChildren<Camera>(true), Is.Empty);
                Assert.That(root.GetComponentsInChildren<PlayerActor>(true), Is.Empty);
                Assert.That(root.GetComponentsInChildren<OperationDirector>(true), Is.Empty);
                Assert.That(root.GetComponentsInChildren<AudioListener>(true), Is.Empty);
                Assert.That(root.GetComponentsInChildren<Canvas>(true), Is.Empty);
                Assert.That(root.GetComponentsInChildren<BoxCollider2D>()
                    .All(c => !c.isTrigger && c.GetComponent<SolidWall>() != null), Is.True);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void FoundryChangesOnlyTheLinkAndLeavesIrrigationAndSolidsIntact()
        {
            var a = new GameObject("Frío");
            var b = new GameObject("Templado");
            var c = new GameObject("Frío repetido");
            try
            {
                GameObject cold = H08ViveroBuilder.Build(a.transform, false);
                GameObject warm = H08ViveroBuilder.Build(b.transform, true);
                GameObject repeat = H08ViveroBuilder.Build(c.transform, false);
                var coldArt = Sprites(cold);
                var warmArt = Sprites(warm);
                var repeatArt = Sprites(repeat);
                CollectionAssert.AreEquivalent(coldArt.Keys, warmArt.Keys);
                CollectionAssert.AreEquivalent(coldArt.Keys, repeatArt.Keys);
                var changed = new List<string>();
                foreach (string name in coldArt.Keys)
                {
                    var x = coldArt[name];
                    var y = warmArt[name];
                    Assert.That(x.sprite, Is.SameAs(repeatArt[name].sprite), name);
                    Assert.That(x.transform.localPosition, Is.EqualTo(y.transform.localPosition), name);
                    Assert.That(x.transform.localScale, Is.EqualTo(y.transform.localScale), name);
                    Assert.That(x.sortingOrder, Is.EqualTo(y.sortingOrder), name);
                    if (x.sprite != y.sprite) changed.Add(name);
                }
                CollectionAssert.AreEquivalent(new[]
                {
                    "Enlace Fundición 3", "Enlace Fundición 5", "Enlace Fundición 7",
                    "Enlace Fundición 9", "Panel aislado"
                }, changed);
                CollectionAssert.AreEqual(Footprints(cold), Footprints(warm));
            }
            finally { Object.DestroyImmediate(a); Object.DestroyImmediate(b); Object.DestroyImmediate(c); }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EntryExitAndEveryHotspotHaveClearance(bool foundryRestored)
        {
            var host = new GameObject("Ruta H08");
            // Isolate actual casts from any scene currently open in the editor.
            host.transform.position = new Vector3(2048, -2048, 0);
            try
            {
                var root = H08ViveroBuilder.Build(host.transform, foundryRestored);
                Physics2D.SyncTransforms();
                Bounds[] walls = root.GetComponentsInChildren<BoxCollider2D>().Select(c => c.bounds).ToArray();
                Vector2 origin = host.transform.position;
                for (int i = 0; i <= 144; i++)
                    Assert.That(Clear(origin + Entry + Vector2.right * (Step * i), walls), Is.True, "Eje sur: " + i);

                var moved = StagePhysics.Move(origin + Entry, Radius, Exit - Entry, new RaycastHit2D[64], false);
                Assert.That(Vector2.Distance(origin + Exit, moved), Is.LessThan(.025f));

                HashSet<Vector2Int> reachable = Flood(origin, walls);
                foreach (Hotspot spot in ReadHotspots())
                {
                    var target = new Vector2(spot.x, spot.y);
                    var hits = new RaycastHit2D[64];
                    Assert.That(reachable.Any(n =>
                    {
                        var approach = (Vector2)n * Step;
                        float distance = Vector2.Distance(approach, target);
                        return distance >= .125f && WorldFacts.Near(approach, target) &&
                            StagePhysics.Visible(origin + approach, origin + target, hits);
                    }), Is.True, spot.id);
                }
            }
            finally { Object.DestroyImmediate(host); }
        }

        private static bool Clear(Vector2 p, Bounds[] walls)
        {
            foreach (Bounds wall in walls)
                if (p.x > wall.min.x - Radius && p.x < wall.max.x + Radius &&
                    p.y > wall.min.y - Radius && p.y < wall.max.y + Radius)
                    return false;
            return true;
        }

        private static HashSet<Vector2Int> Flood(Vector2 origin, Bounds[] walls)
        {
            var start = new Vector2Int(-72, -24);
            var found = new HashSet<Vector2Int> { start };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            var directions = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            while (queue.Count > 0)
            {
                var node = queue.Dequeue();
                foreach (var direction in directions)
                {
                    var next = node + direction;
                    Vector2 p = (Vector2)next * Step;
                    Vector2 midpoint = ((Vector2)node + (Vector2)next) * (Step * .5f);
                    if (Mathf.Abs(p.x) > 10 || Mathf.Abs(p.y) > 5 || found.Contains(next) ||
                        !Clear(origin + p, walls) || !Clear(origin + midpoint, walls)) continue;
                    found.Add(next);
                    queue.Enqueue(next);
                }
            }
            return found;
        }

        private static Dictionary<string, SpriteRenderer> Sprites(GameObject root) =>
            root.GetComponentsInChildren<SpriteRenderer>().ToDictionary(r => r.name, StringComparer.Ordinal);

        private static string[] Footprints(GameObject root) => root.GetComponentsInChildren<BoxCollider2D>()
            .Select(c => c.name + "|" + c.transform.localPosition.ToString("F4") + "|" + c.size.ToString("F4")).ToArray();

        private static Hotspot[] ReadHotspots()
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(DataPath);
            Assert.That(asset, Is.Not.Null, DataPath);
            var data = JsonUtility.FromJson<HotspotData>(asset.text);
            Assert.That(data, Is.Not.Null);
            Assert.That(data.version, Is.EqualTo(1));
            Assert.That(data.hotspots, Is.Not.Null);
            return data.hotspots;
        }

        [Serializable] private sealed class HotspotData { public int version; public Hotspot[] hotspots; }
        [Serializable] private sealed class Hotspot
        {
            public string id, title, requires;
            public float x, y;
            public string[] lines;
        }
    }
}
