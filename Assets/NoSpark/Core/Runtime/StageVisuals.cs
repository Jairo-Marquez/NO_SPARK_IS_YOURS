using System;
using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.StageA
{
    public sealed class StageVisuals : IDisposable
    {
        public static readonly Color Cyan = new Color(.18f, .91f, .86f);
        public static readonly Color Copper = new Color(.78f, .43f, .25f);
        public static readonly Color Amber = new Color(1, .72f, .28f);
        public static readonly Color Danger = new Color(1, .34f, .29f);
        public static readonly Color Frost = new Color(.61f, .79f, 1);
        readonly Texture2D squareTexture, discTexture;
        readonly Sprite square, disc;
        readonly Material material;
        public Sprite Cat { get; }
        public Sprite Disc => disc;

        public StageVisuals(Material material, Sprite cat)
        {
            this.material = material; Cat = cat;
            squareTexture = new Texture2D(1, 1); squareTexture.SetPixel(0, 0, Color.white); squareTexture.Apply();
            square = Sprite.Create(squareTexture, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), 1);
            discTexture = new Texture2D(64, 64) { filterMode = FilterMode.Point };
            var colors = new Color[4096];
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
                colors[y * 64 + x] = (new Vector2(x - 31.5f, y - 31.5f)).sqrMagnitude <= 31 * 31 ? Color.white : Color.clear;
            discTexture.SetPixels(colors); discTexture.Apply();
            disc = Sprite.Create(discTexture, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f), 64);
        }
        public SpriteRenderer MakeSprite(string name, Transform parent, Vector2 pos, Vector2 size, Color color, int order, bool round = false)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = size;
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = round ? disc : square;
            sr.sharedMaterial = material; sr.color = color; sr.sortingOrder = order; return sr;
        }
        public SpriteRenderer CatSprite(Transform parent)
        {
            if (!Cat) return MakeSprite("Gato provisional", parent, new Vector2(0, .35f), new Vector2(.9f, 1.4f), new Color(.15f, .17f, .21f), 10, true);
            var sr = MakeSprite("Referencia provisional", parent, new Vector2(0, .35f), Vector2.one, Color.white, 10);
            sr.sprite = Cat;
            sr.transform.localScale = Vector3.one * (1.5f / Cat.bounds.size.y);
            return sr;
        }
        public SpriteRenderer Line(string name, Transform parent, Vector2 a, Vector2 b, float width, Color color, int order)
        {
            var sr = MakeSprite(name, parent, (a + b) * .5f, new Vector2((b - a).magnitude, width), color, order);
            sr.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
            return sr;
        }
        public List<SpriteRenderer> Ring(string name, Transform parent, Vector2 center, float radius, float width, Color color, int order, int count = 32)
        {
            var lines = new List<SpriteRenderer>(count);
            for (int i = 0; i < count; i++)
            {
                float a = i * Mathf.PI * 2 / count, b = (i + 1) * Mathf.PI * 2 / count;
                lines.Add(Line(name, parent, center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius,
                    center + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * radius, width, color, order));
            }
            return lines;
        }
        public void Dispose()
        {
            UnityEngine.Object.Destroy(square); UnityEngine.Object.Destroy(disc);
            UnityEngine.Object.Destroy(squareTexture); UnityEngine.Object.Destroy(discTexture);
        }
    }
}
