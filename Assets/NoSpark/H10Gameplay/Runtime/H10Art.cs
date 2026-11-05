using System.Collections.Generic;
using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.H10Gameplay
{
    [DisallowMultipleComponent]
    public sealed class H10Art : MonoBehaviour
    {
        private const string Root = "NoSpark/H10Presentation/";
        private readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        private static Sprite Resolve(Transform owner, string key)
        {
            var cache = owner.GetComponentInParent<H10Art>();
            if (!cache) return null;
            if (cache.sprites.TryGetValue(key, out var sprite)) return sprite;
            var texture = Resources.Load<Texture2D>(Root + key);
            sprite = texture ? Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(.5f, .5f), texture.width) : null;
            cache.sprites.Add(key, sprite);
            return sprite;
        }

        internal static SpriteRenderer TryDraw(Transform parent, StageVisuals visuals, string key,
            Vector2 point, Vector2 size, int order)
        {
            var sprite = Resolve(parent, key);
            if (!sprite) return null;
            var renderer = visuals.MakeSprite(key, parent, point, Vector2.one, Color.white, order);
            renderer.sprite = sprite;
            renderer.transform.localScale = new Vector3(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y, 1);
            return renderer;
        }

        private void OnDestroy()
        {
            foreach (var sprite in sprites.Values)
                if (sprite) Destroy(sprite);
        }
    }
}
