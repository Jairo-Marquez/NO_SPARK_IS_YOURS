using System;
using System.Collections.Generic;
using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.H08Content
{
    /// <summary>Creates only the local environment. World owns traversal and interaction.</summary>
    public static class H08ViveroBuilder
    {
        private const string ResourcePath = "NoSpark/H08Vivero/";

        public static GameObject Build(Transform parent, bool foundryRestored)
        {
            var source = Load<TextAsset>("Vivero_Layout");
            var layout = JsonUtility.FromJson<Layout>(source.text);
            if (layout == null || layout.version != 1 || layout.items == null || layout.items.Length == 0)
                throw new InvalidOperationException("H08: plano de Vivero inválido.");

            var material = Load<Material>("Vivero_Unlit");
            var sprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            var names = new HashSet<string>(StringComparer.Ordinal);

            // Validate and load before touching the caller's hierarchy.
            foreach (var item in layout.items)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.name) || !names.Add(item.name) ||
                    !Finite(item.x) || !Finite(item.y) || !Finite(item.w) || !Finite(item.h) ||
                    !Finite(item.solidW) || !Finite(item.solidH) ||
                    (item.rotation != 0 && item.rotation != 90) ||
                    !Fits(item.x, item.y, item.solidW, item.solidH))
                    throw new InvalidOperationException("H08: pieza local inválida o duplicada.");

                bool hasSprite = !string.IsNullOrEmpty(item.sprite);
                bool hasWall = item.solidW > 0 && item.solidH > 0;
                if ((!hasWall && (item.solidW != 0 || item.solidH != 0)) ||
                    (!hasSprite && (!hasWall || !string.IsNullOrEmpty(item.restored))))
                    throw new InvalidOperationException("H08: huella o sprite inválido: " + item.name);
                if (!hasSprite)
                    continue;

                if (item.w <= 0 || item.h <= 0 ||
                    !Fits(item.x, item.y, item.rotation == 90 ? item.h : item.w,
                        item.rotation == 90 ? item.w : item.h))
                    throw new InvalidOperationException("H08: sprite fuera de límites: " + item.name);

                CacheSprite(sprites, item.sprite);
                if (!string.IsNullOrEmpty(item.restored))
                    CacheSprite(sprites, item.restored);
            }

            var root = new GameObject("H08 · Vivero de Cobre");
            root.SetActive(false);
            root.transform.SetParent(parent, false);
            var surfaces = Group(root.transform, "Suelo y caminos");
            var detail = Group(root.transform, "Conductos y mobiliario");
            var markings = Group(root.transform, "Marcas ambientales");
            var walls = Group(root.transform, "Huellas sólidas");

            foreach (var item in layout.items)
            {
                if (!string.IsNullOrEmpty(item.sprite))
                {
                    var layer = item.order <= -90 ? surfaces : item.order == -12 ? markings : detail;
                    var visual = Child(layer, item.name, item.x, item.y);
                    string key = foundryRestored && !string.IsNullOrEmpty(item.restored)
                        ? item.restored : item.sprite;
                    Sprite sprite = sprites[key];
                    var renderer = visual.AddComponent<SpriteRenderer>();
                    renderer.sprite = sprite;
                    renderer.sharedMaterial = material;
                    renderer.sortingOrder = item.order;
                    visual.transform.localRotation = Quaternion.Euler(0, 0, item.rotation);
                    visual.transform.localScale = new Vector3(item.w / sprite.bounds.size.x,
                        item.h / sprite.bounds.size.y, 1);
                }

                if (item.solidW > 0)
                {
                    var wall = Child(walls, item.name, item.x, item.y);
                    wall.AddComponent<SolidWall>();
                    wall.AddComponent<BoxCollider2D>().size = new Vector2(item.solidW, item.solidH);
                }
            }

            root.SetActive(true);
            return root;
        }

        private static Transform Group(Transform parent, string name) => Child(parent, name, 0, 0).transform;

        private static GameObject Child(Transform parent, string name, float x, float y)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            child.transform.localPosition = new Vector3(x, y, 0);
            return child;
        }

        private static T Load<T>(string key) where T : UnityEngine.Object
        {
            var asset = Resources.Load<T>(ResourcePath + key);
            if (!asset)
                throw new InvalidOperationException("H08: falta el recurso " + ResourcePath + key);
            return asset;
        }

        private static void CacheSprite(Dictionary<string, Sprite> sprites, string key)
        {
            if (!sprites.ContainsKey(key))
                sprites.Add(key, Load<Sprite>(key));
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private static bool Fits(float x, float y, float w, float h) =>
            w >= 0 && h >= 0 && Mathf.Abs(x) + w * .5f <= 10.0001f &&
            Mathf.Abs(y) + h * .5f <= 5.0001f;

        [Serializable]
        private sealed class Layout
        {
            public int version;
            public Item[] items;
        }

        [Serializable]
        private sealed class Item
        {
            public string name, sprite, restored;
            public float x, y, w, h, solidW, solidH;
            public int rotation, order;
        }
    }
}
