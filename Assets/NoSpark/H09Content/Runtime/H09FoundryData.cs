using System;
using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.H09Content
{
    [Serializable] public sealed class FoundryPoint
    {
        public float x, y;
        public Vector2 Position => new Vector2(x, y);
    }
    [Serializable] public sealed class FoundryHotspot
    {
        public string id, title, requires;
        public float x, y;
        public string[] lines;
        public Vector2 Position => new Vector2(x, y);
    }
    [Serializable] public sealed class FoundryMechanism
    {
        public string id, kind, label;
        public float x, y;
        public Vector2 Position => new Vector2(x, y);
    }
    [Serializable] public sealed class FoundryCatalog
    {
        public int version;
        public FoundryHotspot[] hotspots;
        public FoundryMechanism[] mechanisms;
    }
    [Serializable] public sealed class FoundryItem
    {
        public string name, sprite, restored;
        public float x, y, w, h, solidW, solidH;
        public int order, rotation, state;
    }
    [Serializable] public sealed class FoundryLayout
    {
        public int version;
        public FoundryPoint entry, exit;
        public FoundryPoint[] mainRoute, branchRoute;
        public FoundryItem[] items;
    }
    public static class H09FoundryData
    {
        public static readonly Vector2 Entry = new Vector2(-9, -3);
        public static readonly Vector2 Exit = new Vector2(9, -3);
        public static FoundryCatalog ReadCatalog(string json)
        {
            var result = JsonUtility.FromJson<FoundryCatalog>(json);
            Validate(result);
            return result;
        }
        public static FoundryLayout ReadLayout(string json)
        {
            var result = JsonUtility.FromJson<FoundryLayout>(json);
            Validate(result);
            return result;
        }
        public static void Validate(FoundryCatalog data)
        {
            Require(data != null && data.version == 1 && data.hotspots != null && data.hotspots.Length >= 10,
                "Catálogo H09: versión o hotspots incompletos.");
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var h in data.hotspots)
            {
                Require(h != null && !string.IsNullOrWhiteSpace(h.id) && h.id.StartsWith("h09.fundicion.", StringComparison.Ordinal)
                    && ids.Add(h.id) && !string.IsNullOrWhiteSpace(h.title) && Allowed(h.requires) && Fits(h.x, h.y, 0, 0)
                    && h.lines != null && h.lines.Length > 0 && !Array.Exists(h.lines, string.IsNullOrWhiteSpace),
                    "Catálogo H09: hotspot inválido o duplicado.");
            }
            Require(data.mechanisms != null && data.mechanisms.Length == 3, "H09 requiere exactamente tres mecanismos.");
            var remaining = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                {"h09.fundicion.valvula", "valve"}, {"h09.fundicion.rele", "relay"}, {"h09.fundicion.compuerta", "gate"}
            };
            foreach (var m in data.mechanisms)
            {
                Require(m != null && m.id != null && remaining.TryGetValue(m.id, out var expected) && m.kind == expected
                    && !string.IsNullOrWhiteSpace(m.label) && Fits(m.x, m.y, 0, 0) && ids.Add(m.id),
                    "Catálogo H09: mecanismo inválido o duplicado.");
                remaining.Remove(m.id);
            }
        }
        public static void Validate(FoundryLayout data)
        {
            Require(data != null && data.version == 1 && data.items != null && data.items.Length > 0
                && data.entry != null && data.exit != null && data.entry.Position == Entry && data.exit.Position == Exit,
                "Plano H09 incompleto o accesos incompatibles.");
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in data.items)
            {
                Require(item != null && !string.IsNullOrWhiteSpace(item.name) && names.Add(item.name)
                    && Finite(item.w) && Finite(item.h) && Fits(item.x, item.y, item.solidW, item.solidH)
                    && (item.rotation == 0 || item.rotation == 90) && (item.state == 0 || item.state == 1), "Pieza H09 inválida.");
                bool solid = item.solidW > 0 && item.solidH > 0;
                Require(solid || item.solidW == 0 && item.solidH == 0, "Huella H09 incompleta.");
                Require(!solid || item.state == 0, "La restauración no puede cambiar las colisiones del escenario.");
                if (!string.IsNullOrEmpty(item.sprite))
                    Require(Key(item.sprite) && (string.IsNullOrEmpty(item.restored) || Key(item.restored))
                        && item.w > 0 && item.h > 0 && Fits(item.x, item.y, item.w, item.h), "Sprite H09 inválido o fuera de límites.");
                else Require(solid && string.IsNullOrEmpty(item.restored), "Pieza H09 sin recurso ni colisión.");
            }
            ValidateRoute(data.mainRoute); ValidateRoute(data.branchRoute);
        }
        static void ValidateRoute(FoundryPoint[] route)
        {
            Require(route != null && route.Length >= 2, "Ruta H09 incompleta.");
            foreach (var p in route) Require(p != null && Fits(p.x, p.y, 0, 0), "Ruta H09 fuera de límites.");
        }
        static bool Key(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return false;
            foreach (char c in value) if (!(c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '_')) return false;
            return true;
        }
        public static bool Allowed(string tag) => tag == "always" || tag == "firstRescue" || tag == "foundryRestored" || tag == "clue" || tag == "research";
        static bool Finite(float f) => !float.IsNaN(f) && !float.IsInfinity(f);
        static bool Fits(float x, float y, float w, float h) => Finite(x) && Finite(y) && Finite(w) && Finite(h)
            && w >= 0 && h >= 0 && Mathf.Abs(x) + w * .5f <= 10.0001f && Mathf.Abs(y) + h * .5f <= 5.0001f;
        static void Require(bool condition, string error) { if (!condition) throw new InvalidOperationException(error); }
    }
}
