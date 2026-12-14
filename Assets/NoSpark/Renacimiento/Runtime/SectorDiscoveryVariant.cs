using System;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    [Serializable]
    internal sealed class SectorDiscoveryVariant
    {
        internal const string ResourcePath = "NoSpark/Renacimiento/SectorDiscoveryR05/";
        const string CuePrefix = "r05_discovery_";
        public string sector, ornament, cue, accent;
        Texture2D texture;

        [Serializable] sealed class Catalog
        {
            public SectorDiscoveryVariant[] variants;
            public string introCue;
        }

        static Catalog catalog;
        static bool loaded;

        static Catalog Load()
        {
            if (!loaded)
            {
                loaded = true;
                var asset = Resources.Load<TextAsset>(ResourcePath+"variants");
                if (asset) catalog = JsonUtility.FromJson<Catalog>(asset.text);
            }
            return catalog;
        }

        internal static SectorDiscoveryVariant For(FoundrySector sector)
        {
            var entries = Load()?.variants;
            string key = sector.ToString();
            return entries == null ? null : Array.Find(entries,entry=>entry.sector==key);
        }

        internal static bool IsCue(string id) => id.StartsWith(CuePrefix,StringComparison.Ordinal);

        internal static string CueFor(FoundrySector sector, bool intro) =>
            (intro ? Load()?.introCue : For(sector)?.cue) ?? "sector_discovery";

        internal Color Tint => ColorUtility.TryParseHtmlString(accent,out Color tint) ? tint : Color.white;
        internal Texture2D Texture => texture ? texture : (texture=Resources.Load<Texture2D>(ResourcePath+ornament));
    }

    public sealed partial class R04Audio
    {
        bool discoveryCuePaused;

        internal void SetDiscoveryCueHidden(bool hidden)
        {
            if (discoveryCuePaused == hidden) return;
            discoveryCuePaused = hidden;
            foreach (var source in voices)
            {
                if (!source.clip || !SectorDiscoveryVariant.IsCue(source.clip.name)) continue;
                if (hidden) source.Pause();
                else if (!paused) source.UnPause();
            }
        }
    }
}
