using System;
using System.Collections.Generic;
using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.H09Content
{
    /// <summary>Presentation and immutable collision geometry. LAPTOP owns all interaction and state.</summary>
    public static class H09FoundryBuilder
    {
        public const string ResourcePath = "NoSpark/H09Foundry/";
        public static GameObject Build(Transform parent, bool foundryRestored)
        {
            var definition = Resources.Load<H09FoundryDefinition>(ResourcePath + "Foundry_Definition");
            if (!definition || !definition.layout || !definition.narrative || !definition.material)
                throw new InvalidOperationException("Faltan referencias de Foundry_Definition en H09Content.");
            var layout = H09FoundryData.ReadLayout(definition.layout.text);
            var catalog = H09FoundryData.ReadCatalog(definition.narrative.text);
            var sprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            Action<string> cache = key =>
            {
                if (string.IsNullOrEmpty(key) || sprites.ContainsKey(key)) return;
                var sprite = Resources.Load<Sprite>(ResourcePath + key);
                if (!sprite) throw new InvalidOperationException("Falta sprite H09: " + key);
                sprites.Add(key, sprite);
            };
            foreach (var item in layout.items) { cache(item.sprite); cache(item.restored); }
            foreach (string key in new[] { "valve", "relay", "relay_lit", "gate", "gate_lit" }) cache(key);

            // Complete validation and IO before modifying the caller's hierarchy.
            var root = new GameObject("H09 · Fundición de barro");
            root.SetActive(false); root.transform.SetParent(parent, false);
            try
            {
                Transform floor = Child(root.transform, "Floor", Vector2.zero).transform;
                Transform props = Child(root.transform, "Props", Vector2.zero).transform;
                Transform collisions = Child(root.transform, "Collisions", Vector2.zero).transform;
                Transform mechanisms = Child(root.transform, "Mechanisms", Vector2.zero).transform;
                foreach (var item in layout.items)
                {
                    var position = new Vector2(item.x, item.y);
                    if (!string.IsNullOrEmpty(item.sprite) && (item.state == 0 || foundryRestored))
                    {
                        string key = foundryRestored && !string.IsNullOrEmpty(item.restored) ? item.restored : item.sprite;
                        Draw(item.order < 0 ? floor : props, item.name, position, item.w, item.h, item.rotation,
                            item.order, sprites[key], definition.material);
                    }
                    if (item.solidW > 0)
                    {
                        var wall = Child(collisions, item.name, position);
                        wall.AddComponent<SolidWall>();
                        wall.AddComponent<BoxCollider2D>().size = new Vector2(item.solidW, item.solidH);
                    }
                }
                foreach (var mechanism in catalog.mechanisms)
                {
                    Transform anchor = Child(mechanisms, mechanism.id, mechanism.Position).transform;
                    // Anchor = exact JSON interaction point. Decorative body is deliberately offset.
                    if (mechanism.kind == "valve")
                        Draw(anchor, "Body", new Vector2(0, .65f), 1.5f, 1.5f, 0, 4, sprites["valve"], definition.material);
                    else if (mechanism.kind == "relay")
                        Draw(anchor, "Body", new Vector2(0, .75f), 1.1f, 1.45f, 0, 4,
                            sprites[foundryRestored ? "relay_lit" : "relay"], definition.material);
                    else
                        Draw(anchor, "Body", new Vector2(.6f, 0), 1.2f, 3.6f, 0, 4,
                            sprites[foundryRestored ? "gate_lit" : "gate"], definition.material);
                }
                root.SetActive(true);
                return root;
            }
            catch
            {
                root.SetActive(false);
                if (Application.isPlaying) UnityEngine.Object.Destroy(root); else UnityEngine.Object.DestroyImmediate(root);
                throw;
            }
        }
        static GameObject Child(Transform parent, string name, Vector2 position)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            child.transform.localPosition = position;
            return child;
        }
        static void Draw(Transform parent, string name, Vector2 position, float width, float height, int rotation,
            int order, Sprite sprite, Material material)
        {
            var child = Child(parent, name, position);
            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite; renderer.sharedMaterial = material; renderer.sortingOrder = order;
            child.transform.localRotation = Quaternion.Euler(0, 0, rotation);
            // Width/height describe final local bounds, independent of the texture's orientation.
            child.transform.localScale = new Vector3((rotation == 90 ? height : width) / sprite.bounds.size.x,
                (rotation == 90 ? width : height) / sprite.bounds.size.y, 1);
        }
    }
}
