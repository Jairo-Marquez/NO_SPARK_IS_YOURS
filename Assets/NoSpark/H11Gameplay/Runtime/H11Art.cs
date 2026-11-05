using System.Collections.Generic;
using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.H11Gameplay
{
    internal sealed class H11Art
    {
        private const string Root = "NoSpark/H11Presentation/";
        private readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        public static readonly Color DarkWater = new Color(.032f, .095f, .155f);
        public static readonly Color Flow = new Color(.23f, .76f, .87f);
        public static readonly Color Stone = new Color(.32f, .42f, .47f);

        public void Prepare(Object context)
        {
            var missing = new List<string>();
            foreach (var name in new[] { "reservoir_dark_water", "reservoir_flowing_water",
                "service_bridge_broken", "service_bridge_active", "mother_pump_idle", "mother_pump_active",
                "channel_dry", "channel_flowing", "gate_closed", "gate_open", "return_marker",
                "refuge_gutter_dry", "refuge_gutter_flowing" })
            {
                var sprite = Resources.Load<Sprite>(Root + name);
                sprites[name] = sprite;
                if (!sprite) missing.Add(name);
            }
            if (missing.Count > 0)
                Debug.LogWarning("H11 · presentación provisional para " + string.Join(", ", missing), context);
        }

        public SpriteRenderer Draw(StageVisuals visuals, Transform parent, string key, Vector2 p, Vector2 size,
            Color fallback, int order, bool round = false)
        {
            var renderer = visuals.MakeSprite(key, parent, p, size, fallback, order, round);
            if (!sprites.TryGetValue(key, out var sprite) || !sprite) return renderer;
            renderer.sprite = sprite;
            renderer.color = Color.white;
            renderer.transform.localScale = new Vector3(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y, 1);
            return renderer;
        }
    }
}
