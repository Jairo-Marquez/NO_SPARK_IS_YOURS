using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        const string PatioArt = "NoSpark/Renacimiento/PatioP1c/";
        // Reference-to-world registration for the approved 1280 × 720 plates.
        // FrameFoundryRoom remains the authority for the actual camera.
        const float PatioReferencePixelsPerUnit = 720f / 16.4f;

        sealed class PatioVariant
        {
            public SpriteRenderer Layer;
            public Sprite Dry;
            public Sprite Wet;
            public string WetKey;
            public string DryKey;
        }

        readonly List<PatioVariant> patioVariants = new List<PatioVariant>();

        bool PatioP1cActive => host.Session.ArchiveRun && host.Session.ViveroEdition &&
            host.Session.DungeonAccessEdition && host.Session.State.Temporary.Space == WorldGraph.Delivery;

        void BuildPatioP1cArt(bool irrigated)
        {
            PatioLayer("Solera", "solera-seco", "solera-regado", new RectInt(0, 112, 1280, 491), -18, irrigated);
            PatioLayer("Muros y zócalo", "mamposteria-seco", "mamposteria-regado", new RectInt(0, 0, 1280, 720), -17, irrigated);
            PatioLayer("Conducción inferior", "conducto-inferior", null, new RectInt(111, 344, 1024, 116), -4, irrigated);
            PatioLayer("Ramal superior", "ramal-superior-seco", "ramal-superior-regado", new RectInt(207, 123, 761, 189), -4, irrigated);
            PatioLayer("Vegetación y espalderas", "vegetacion-seco", "vegetacion-regado", new RectInt(62, 0, 1172, 620), 3, irrigated);
            PatioLayer("Bancal sur", "bancal-seco", "bancal-regado", new RectInt(797, 456, 219, 80), 5, irrigated);
            PatioLayer("Puesto, toldo y sobres", "puesto-seco", "puesto-regado", new RectInt(291, 106, 284, 125), 5, irrigated);
            PatioLayer("Sombras de contacto", "contacto-seco", "contacto-regado", new RectInt(148, 186, 1083, 356), 6, irrigated);
            PatioLayer("Luz pintada", "luz-seco", "luz-regado", new RectInt(0, 0, 840, 705), 7, irrigated);
            PatioLayer("Arco de Bancales", "arco-este-seco", "arco-este-regado", new RectInt(1092, 276, 108, 143), 12, irrigated);
        }

        void PatioLayer(string label, string dry, string wet, RectInt bounds, int order, bool irrigated)
        {
            var center = new V((bounds.center.x - 640f) / PatioReferencePixelsPerUnit,
                (360f - bounds.center.y) / PatioReferencePixelsPerUnit);
            var size = new V(bounds.width / PatioReferencePixelsPerUnit, bounds.height / PatioReferencePixelsPerUnit);
            var renderer = Image("P1c · " + label, PatioArt + (irrigated && wet != null ? wet : dry),
                center, size, order);
            if (wet != null)
                patioVariants.Add(new PatioVariant
                {
                    Layer = renderer,
                    Dry = irrigated ? null : renderer.sprite,
                    Wet = irrigated ? renderer.sprite : null,
                    WetKey = PatioArt + wet,
                    DryKey = PatioArt + dry
                });
        }

        void TickPatioP1cArt(bool irrigated)
        {
            foreach (var variant in patioVariants)
            {
                // Renderer references are cached. The sole state remains State.Irrigated.
                var sprite = irrigated ? (variant.Wet ??= Asset(variant.WetKey)) :
                    (variant.Dry ??= Asset(variant.DryKey));
                if (variant.Layer.sprite != sprite)
                    variant.Layer.sprite = sprite;
            }
        }
    }
}
