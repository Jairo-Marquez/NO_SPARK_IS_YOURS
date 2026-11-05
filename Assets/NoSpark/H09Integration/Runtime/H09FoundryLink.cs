using System;
using System.Collections.Generic;
using System.Reflection;
using NoSpark.H08Expedition;
using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.H09Integration
{
    public enum FoundryStep { Pressure, Relay, Gate, Open }

    public sealed class FoundryMechanisms
    {
        public FoundryStep Step { get; private set; }
        public bool Open => Step == FoundryStep.Open;

        public bool TryPrepare(string kind)
        {
            switch (Step)
            {
                case FoundryStep.Pressure when kind == "valve": Step = FoundryStep.Relay; return true;
                case FoundryStep.Relay when kind == "relay": Step = FoundryStep.Gate; return true;
                case FoundryStep.Gate when kind == "gate": Step = FoundryStep.Open; return true;
                default: return false;
            }
        }

        public bool Prepared(string kind) =>
            kind == "valve" && (int)Step >= (int)FoundryStep.Relay ||
            kind == "relay" && (int)Step >= (int)FoundryStep.Gate ||
            kind == "gate" && Open;
    }

    [Serializable]
    public sealed class FoundryMechanismData
    {
        public string id, kind, label;
        public float x, y;
        public Vector2 Position => new Vector2(x, y);
    }

    [Serializable]
    public sealed class FoundryCatalog
    {
        public int version;
        public H08Hotspot[] hotspots;
        public FoundryMechanismData[] mechanisms;

        public static FoundryCatalog Parse(string json)
        {
            FoundryCatalog catalog;
            try { catalog = JsonUtility.FromJson<FoundryCatalog>(json); }
            catch (ArgumentException ex) { throw new InvalidOperationException("JSON de Fundición inválido.", ex); }

            if (catalog == null || catalog.version != 1)
                throw new InvalidOperationException("Fundicion_H09.json requiere version 1.");
            var story = new H08Catalog { version = catalog.version, hotspots = catalog.hotspots };
            if (!story.Validate(out string error))
                throw new InvalidOperationException("Hotspots de Fundición: " + error);
            if (catalog.mechanisms == null || catalog.mechanisms.Length != 3)
                throw new InvalidOperationException("Fundición requiere exactamente tres mecanismos.");

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var hotspot in catalog.hotspots)
                if (!Inside(hotspot.x, hotspot.y) || !ids.Add(hotspot.id))
                    throw new InvalidOperationException("Hotspot fuera del área o ID repetido: " + hotspot.id);

            var remaining = new HashSet<string>(StringComparer.Ordinal) { "valve", "relay", "gate" };
            foreach (var mechanism in catalog.mechanisms)
            {
                if (mechanism == null || string.IsNullOrWhiteSpace(mechanism.id) ||
                    !ids.Add(mechanism.id) || !remaining.Remove(mechanism.kind) ||
                    string.IsNullOrWhiteSpace(mechanism.label) || !Inside(mechanism.x, mechanism.y))
                    throw new InvalidOperationException("Mecanismo inválido, ID repetido o kind duplicado. Se esperan valve, relay y gate.");
            }
            return catalog;
        }

        private static bool Inside(float x, float y) => Mathf.Abs(x) <= 10 && Mathf.Abs(y) <= 5;
    }

    [DisallowMultipleComponent]
    public sealed class H09FoundryLink : MonoBehaviour, IH08DistrictLink
    {
        public const string AssetPath = "Assets/NoSpark/H09Content/Data/Fundicion_H09.json";
        public const string BuilderType = "NoSpark.H09Content.H09FoundryBuilder, NoSpark.H09Content";
        public TextAsset foundryAsset;
        public Func<Transform, bool, GameObject> BuilderOverride { get; set; }

        private FoundryCatalog catalog;
        private Transform zone;
        private FoundryMechanisms state = new FoundryMechanisms();
        private readonly RaycastHit2D[] hits = new RaycastHit2D[64];
        private readonly Dictionary<string, List<SpriteRenderer>> rings = new Dictionary<string, List<SpriteRenderer>>();
        public bool AccessOpen => state.Open;
        public FoundryStep Step => state.Step;

        public string Objective
        {
            get
            {
                switch (state.Step)
                {
                    case FoundryStep.Pressure: return "1/3 · Libera la presión en la válvula de alivio.";
                    case FoundryStep.Relay: return "2/3 · Redirige la energía en el relé.";
                    case FoundryStep.Gate: return "3/3 · Abre la compuerta de acceso.";
                    default: return "Acceso abierto · Camina hasta la salida este.";
                }
            }
        }

        public static MethodInfo ResolveBuilder()
        {
            var type = Type.GetType(BuilderType, false);
            var method = type?.GetMethod("Build", BindingFlags.Public | BindingFlags.Static, null,
                new[] { typeof(Transform), typeof(bool) }, null);
            if (method == null || method.ReturnType != typeof(GameObject) || method.ContainsGenericParameters)
                throw new InvalidOperationException("Falta el builder de Fundición CELULAR: instala NoSpark.H09Content.");
            return method;
        }

        public H08Catalog Read()
        {
#if UNITY_EDITOR
            if (!foundryAsset) foundryAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(AssetPath);
#endif
            if (BuilderOverride == null) ResolveBuilder();
            if (!foundryAsset) throw new InvalidOperationException("Falta el catálogo CELULAR " + AssetPath);
            catalog = FoundryCatalog.Parse(foundryAsset.text);
            return new H08Catalog { version = catalog.version, hotspots = catalog.hotspots };
        }

        public GameObject Build(Transform parent, bool foundryRestored)
        {
            if (BuilderOverride != null) return BuilderOverride(parent, foundryRestored);
            try { return (GameObject)ResolveBuilder().Invoke(null, new object[] { parent, foundryRestored }); }
            catch (TargetInvocationException ex)
            {
                var cause = ex.InnerException ?? ex;
                throw new InvalidOperationException("Falló el escenario de Fundición CELULAR: " + cause.Message, cause);
            }
        }

        public void Prepare(GameObject root, H08Catalog story, StageASession session)
        {
            zone = root.transform;
            state = new FoundryMechanisms();
            rings.Clear();
            var points = new List<H08Hotspot>(story.hotspots);
            foreach (var mechanism in catalog.mechanisms)
                points.Add(new H08Hotspot { id = mechanism.id, title = mechanism.label, requires = "always",
                    x = mechanism.x, y = mechanism.y });

            Vector2 best = default;
            float bestScore = 0;
            H08Navigation.ValidatePath(zone,
                new H08Catalog { version = 1, hotspots = points.ToArray() }, session.Player.Radius,
                requireVisibility: true, visit: point =>
                {
                    // Reserve a quiet optional stop away from interactions and the shortest required route.
                    foreach (var p in points)
                        if (Vector2.Distance(p.Position, point) < 1.45f) return;
                    float score = DistanceFromRoute(point);
                    if (score > bestScore) { bestScore = score; best = point; }
                });
            if (bestScore >= .75f)
            {
                string id = "h09.laptop.registro_de_turno";
                while (points.Exists(h => h.id == id)) id += "_";
                var extra = new H08Hotspot
                {
                    id = id, x = best.x, y = best.y, requires = "always", title = "Registro de turno",
                    lines = new[] { "El orden está grabado en la placa: purgar la presión, conducir energía, abrir el acceso.",
                        "Al pie alguien anotó: «Abrir el paso no pone en marcha la Fundición»." }
                };
                points = new List<H08Hotspot>(story.hotspots) { extra };
                story.hotspots = points.ToArray();
            }
            // A narrow valid sector still keeps every optional observation supplied by CELULAR.
        }

        private float DistanceFromRoute(Vector2 point)
        {
            Vector2 from = H08Navigation.Entry;
            float min = float.PositiveInfinity;
            foreach (var kind in new[] { "valve", "relay", "gate" })
            {
                Vector2 to = Array.Find(catalog.mechanisms, m => m.kind == kind).Position;
                min = Mathf.Min(min, SegmentDistance(point, from, to));
                from = to;
            }
            return Mathf.Min(min, SegmentDistance(point, from, H08Navigation.Exit));
        }

        private static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 delta = b - a;
            float t = delta.sqrMagnitude > .000001f ? Mathf.Clamp01(Vector2.Dot(p - a, delta) / delta.sqrMagnitude) : 0;
            return Vector2.Distance(p, a + t * delta);
        }

        public void Show(Transform markersRoot, StageASession session)
        {
            foreach (var mechanism in catalog.mechanisms)
                rings[mechanism.kind] = session.Visuals.Ring(mechanism.label, markersRoot,
                    mechanism.Position, mechanism.kind == "gate" ? .56f : .47f, .07f,
                    StageVisuals.Copper, 26, mechanism.kind == "valve" ? 6 : mechanism.kind == "relay" ? 4 : 8);
            Repaint();
        }

        public bool Target(Vector2 player, out float distance, out string hint)
        {
            var target = FindTarget(player, out distance);
            hint = target == null ? "" : "E — " + target.label +
                (state.Prepared(target.kind) ? " · preparado" : "");
            return target != null;
        }

        public string Interact(Vector2 player)
        {
            var target = FindTarget(player, out _);
            if (target == null) return "Acércate a un mecanismo visible.";
            if (state.Prepared(target.kind)) return target.label + " ya está preparado.";
            if (!state.TryPrepare(target.kind)) return "Aún no disponible. " + Objective;
            Repaint();
            switch (target.kind)
            {
                case "valve": return "Presión liberada. El relé ya puede recibir energía.";
                case "relay": return "Energía conducida al acceso. La compuerta ya responde.";
                default: return "Compuerta abierta. Usa E en la salida este. La restauración se confirma en la operación.";
            }
        }

        private FoundryMechanismData FindTarget(Vector2 player, out float distance)
        {
            FoundryMechanismData result = null;
            distance = 1.15f;
            if (!zone || catalog == null) return result;
            foreach (var mechanism in catalog.mechanisms)
            {
                Vector2 target = zone.TransformPoint(mechanism.Position);
                float next = Vector2.Distance(player, target);
                if (next >= distance || next > .0001f && !StagePhysics.Visible(player, target, hits)) continue;
                distance = next;
                result = mechanism;
            }
            return result;
        }

        private void Repaint()
        {
            string next = state.Step == FoundryStep.Pressure ? "valve" :
                state.Step == FoundryStep.Relay ? "relay" : state.Step == FoundryStep.Gate ? "gate" : "";
            foreach (var entry in rings)
            {
                Color color = state.Prepared(entry.Key) ? StageVisuals.Cyan :
                    entry.Key == next ? StageVisuals.Amber : StageVisuals.Copper;
                foreach (var sprite in entry.Value)
                    if (sprite) sprite.color = color;
            }
        }
    }
}
