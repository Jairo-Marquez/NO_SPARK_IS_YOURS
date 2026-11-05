using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using NoSpark.StageA;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NoSpark.H09Content.Tests
{
    public sealed class H09FoundryTests
    {
        const string CatalogPath = "Assets/NoSpark/H09Content/Data/Fundicion_H09.json";
        static H09FoundryDefinition Definition => Resources.Load<H09FoundryDefinition>(H09FoundryBuilder.ResourcePath + "Foundry_Definition");
        static FoundryLayout Layout() => H09FoundryData.ReadLayout(Definition.layout.text);
        static FoundryCatalog Catalog() => H09FoundryData.ReadCatalog(Definition.narrative.text);
        static readonly float Radius = StageRules.U(10);

        [Test] public void PublicAbiAndMandatoryTextAssetResolve()
        {
            var method = typeof(H09FoundryBuilder).GetMethod("Build", new[] { typeof(Transform), typeof(bool) });
            Assert.IsNotNull(method); Assert.IsTrue(method.IsPublic && method.IsStatic); Assert.AreEqual(typeof(GameObject), method.ReturnType);
            Assert.AreEqual("NoSpark.H09Content", typeof(H09FoundryBuilder).Assembly.GetName().Name);
            Assert.IsNotNull(Definition); Assert.AreEqual(CatalogPath, AssetDatabase.GetAssetPath(Definition.narrative));
            Assert.IsNotNull(Definition.layout); Assert.IsNotNull(Definition.material); Assert.IsNotNull(Definition.material.shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(Definition.material.shader));
        }
        [Test] public void CatalogHasTenUnconditionalObservationsAndExactlyThreeNamedMechanisms()
        {
            var data = Catalog(); Assert.GreaterOrEqual(data.hotspots.Count(h => h.requires == "always"), 10);
            CollectionAssert.AreEquivalent(new[] { "h09.fundicion.valvula|valve", "h09.fundicion.rele|relay", "h09.fundicion.compuerta|gate" }, data.mechanisms.Select(m => m.id + "|" + m.kind));
            Assert.IsTrue(data.hotspots.Any(h => h.id == "h09.fundicion.molde_remendado" && h.requires == "always"));
        }
        [TestCase("always")] [TestCase("firstRescue")] [TestCase("foundryRestored")] [TestCase("clue")] [TestCase("research")]
        public void OnlyWorldConditionsArePermitted(string tag) { Assert.IsTrue(H09FoundryData.Allowed(tag)); }
        [Test] public void InvalidOrFutureCatalogIsRejectedWithoutGuessingItsMeaning()
        {
            var data = Catalog(); data.version = 2; Assert.Throws<InvalidOperationException>(() => H09FoundryData.Validate(data));
            data = Catalog(); data.hotspots[1].id = data.hotspots[0].id; Assert.Throws<InvalidOperationException>(() => H09FoundryData.Validate(data));
            data = Catalog(); data.hotspots[0].requires = "viveroRestored"; Assert.Throws<InvalidOperationException>(() => H09FoundryData.Validate(data));
            data = Catalog(); data.mechanisms[0].kind = "newMechanic"; Assert.Throws<InvalidOperationException>(() => H09FoundryData.Validate(data));
        }
        [Test] public void LayoutRejectsConditionalSolidsAndInvalidCoordinates()
        {
            var data = Layout(); data.items.First(i => i.solidW > 0).state = 1;
            Assert.Throws<InvalidOperationException>(() => H09FoundryData.Validate(data));
            data = Layout(); data.items[0].x = float.NaN; Assert.Throws<InvalidOperationException>(() => H09FoundryData.Validate(data));
            data = Layout(); data.exit.x = 8; Assert.Throws<InvalidOperationException>(() => H09FoundryData.Validate(data));
        }
        [Test] public void EveryReferencedSpriteIsAnIndependentImportableAsset()
        {
            string directory = "Assets/NoSpark/H09Content/Resources/NoSpark/H09Foundry/";
            var keys = Layout().items.SelectMany(i => new[] { i.sprite, i.restored }).Where(k => !string.IsNullOrEmpty(k))
                .Concat(new[] { "valve", "relay", "relay_lit", "gate", "gate_lit" }).Distinct();
            foreach (string key in keys)
            {
                var sprite = Resources.Load<Sprite>(H09FoundryBuilder.ResourcePath + key); Assert.IsNotNull(sprite, key);
                var importer = AssetImporter.GetAtPath(directory + key + ".png") as TextureImporter;
                Assert.IsNotNull(importer, key); Assert.AreEqual(TextureImporterType.Sprite, importer.textureType, key);
                Assert.IsFalse(importer.mipmapEnabled, key); Assert.AreEqual(FilterMode.Point, importer.filterMode, key);
                Assert.AreEqual(32, importer.spritePixelsPerUnit, key);
            }
        }
        [TestCase(false)] [TestCase(true)]
        public void BuilderCreatesOnlyContentUnderCallerAndExactInteractionAnchors(bool restored)
        {
            var host = new GameObject("H09 test host"); host.transform.position = new Vector3(3000, 3000);
            try
            {
                var root = H09FoundryBuilder.Build(host.transform, restored); Assert.AreSame(host.transform, root.transform.parent);
                Assert.AreEqual(Vector3.zero, root.transform.localPosition); Assert.AreEqual(Vector3.one, root.transform.localScale); Assert.IsTrue(root.activeSelf);
                foreach (var component in root.GetComponentsInChildren<Component>(true))
                    Assert.IsTrue(component is Transform || component is SpriteRenderer || component is BoxCollider2D || component is SolidWall,
                        "Unexpected service/component: " + component.GetType().FullName);
                foreach (var wall in root.GetComponentsInChildren<BoxCollider2D>())
                { Assert.IsFalse(wall.isTrigger); Assert.IsNotNull(wall.GetComponent<SolidWall>()); Assert.IsNull(wall.GetComponent<SpriteRenderer>()); }
                foreach (var renderer in root.GetComponentsInChildren<SpriteRenderer>())
                { Assert.IsNotNull(renderer.sprite); Assert.AreSame(Definition.material, renderer.sharedMaterial); Assert.IsNull(renderer.GetComponent<Collider2D>()); }
                foreach (var mechanism in Catalog().mechanisms)
                {
                    var anchor = root.transform.Find("Mechanisms/" + mechanism.id); Assert.IsNotNull(anchor, mechanism.id);
                    Assert.Less(Vector2.Distance(mechanism.Position, anchor.localPosition), .0001f); Assert.IsNotNull(anchor.Find("Body").GetComponent<SpriteRenderer>());
                }
            }
            finally { Object.DestroyImmediate(host); }
        }
        [Test] public void RepeatedBuildsHaveNoGlobalServicesAndDoNotChangeSourceData()
        {
            var host = new GameObject("H09 double build"); string before = Definition.narrative.text, layout = Definition.layout.text;
            try
            {
                var a = H09FoundryBuilder.Build(host.transform, false); var b = H09FoundryBuilder.Build(host.transform, false);
                Assert.AreNotSame(a, b); Assert.AreEqual(2, host.transform.childCount);
                CollectionAssert.AreEqual(Footprints(a), Footprints(b)); Assert.AreEqual(before, Definition.narrative.text); Assert.AreEqual(layout, Definition.layout.text);
            }
            finally { Object.DestroyImmediate(host); }
        }
        [Test] public void PermanentRestorationChangesPresentationButNotCollisionOrLocalEntrances()
        {
            var host = new GameObject("H09 variants");
            try
            {
                var cold = H09FoundryBuilder.Build(host.transform, false); var warm = H09FoundryBuilder.Build(host.transform, true);
                CollectionAssert.AreEqual(Footprints(cold), Footprints(warm));
                Assert.IsNull(cold.transform.Find("Props/Luz de boca recuperada"));
                Assert.IsNotNull(warm.transform.Find("Props/Luz de boca recuperada"));
                Assert.AreNotSame(cold.transform.Find("Mechanisms/h09.fundicion.rele/Body").GetComponent<SpriteRenderer>().sprite,
                    warm.transform.Find("Mechanisms/h09.fundicion.rele/Body").GetComponent<SpriteRenderer>().sprite);
                Assert.AreNotSame(cold.transform.Find("Props/Carro de espera").GetComponent<SpriteRenderer>().sprite,
                    warm.transform.Find("Props/Carro de espera").GetComponent<SpriteRenderer>().sprite);
            }
            finally { Object.DestroyImmediate(host); }
        }
        [TestCase(false)] [TestCase(true)]
        public void PlayerRadiusCanSweepTheMainRouteAndOptionalMoldArchive(bool restored)
        {
            var host = new GameObject("H09 sweep"); host.transform.position = new Vector3(4096, -4096);
            try
            {
                H09FoundryBuilder.Build(host.transform, restored); Physics2D.SyncTransforms();
                foreach (var route in new[] { Layout().mainRoute, Layout().branchRoute })
                    for (int i = 1; i < route.Length; i++)
                    {
                        Vector2 a = host.transform.TransformPoint(route[i - 1].Position), b = host.transform.TransformPoint(route[i].Position);
                        Vector2 end = StagePhysics.Move(a, Radius, b - a, new RaycastHit2D[64], false);
                        Assert.Less(Vector2.Distance(end, b), .025f, "Blocked route segment " + i);
                    }
            }
            finally { Object.DestroyImmediate(host); Physics2D.SyncTransforms(); }
        }
        [TestCase(false)] [TestCase(true)]
        public void EveryHotspotAndMechanismHasAReachableVisibleApproach(bool restored)
        {
            var host = new GameObject("H09 accessibility"); host.transform.position = new Vector3(-4096, 4096);
            try
            {
                var root = H09FoundryBuilder.Build(host.transform, restored); Physics2D.SyncTransforms();
                var walls = root.GetComponentsInChildren<BoxCollider2D>().Select(w => w.bounds).ToArray();
                Vector2 origin = host.transform.position; var reachable = Flood(origin, walls);
                var targets = Catalog().hotspots.Select(h => new KeyValuePair<string, Vector2>(h.id, h.Position))
                    .Concat(Catalog().mechanisms.Select(m => new KeyValuePair<string, Vector2>(m.id, m.Position)));
                foreach (var target in targets)
                {
                    var hits = new RaycastHit2D[64];
                    Assert.IsTrue(reachable.Any(p => Vector2.Distance((Vector2)p * .125f, target.Value) < 1.1f &&
                        StagePhysics.Visible(origin + (Vector2)p * .125f, origin + target.Value, hits)), target.Key);
                }
                Assert.IsTrue(reachable.Contains(new Vector2Int(72, -24)), "Exit");
            }
            finally { Object.DestroyImmediate(host); Physics2D.SyncTransforms(); }
        }
        static string[] Footprints(GameObject root) => root.GetComponentsInChildren<BoxCollider2D>()
            .Select(c => c.name + "|" + c.transform.localPosition.ToString("F4") + "|" + c.size.ToString("F4")).OrderBy(s => s).ToArray();
        static bool Clear(Vector2 position, Bounds[] walls)
        {
            foreach (var wall in walls)
                if (position.x > wall.min.x - Radius && position.x < wall.max.x + Radius &&
                    position.y > wall.min.y - Radius && position.y < wall.max.y + Radius) return false;
            return true;
        }
        static HashSet<Vector2Int> Flood(Vector2 origin, Bounds[] walls)
        {
            var start = new Vector2Int(-72, -24); var reached = new HashSet<Vector2Int>(); var queue = new Queue<Vector2Int>();
            Assert.IsTrue(Clear(origin + (Vector2)start * .125f, walls)); reached.Add(start); queue.Enqueue(start);
            var directions = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                foreach (var d in directions)
                {
                    var next = p + d; if (next.x < -80 || next.x > 80 || next.y < -40 || next.y > 40 || reached.Contains(next)) continue;
                    if (!Clear(origin + (Vector2)next * .125f, walls) || !Clear(origin + (Vector2)(p + next) * .0625f, walls)) continue;
                    reached.Add(next); queue.Enqueue(next);
                }
            }
            return reached;
        }
    }
}
