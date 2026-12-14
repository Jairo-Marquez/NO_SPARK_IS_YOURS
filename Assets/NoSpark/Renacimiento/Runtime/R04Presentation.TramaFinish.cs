using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        const string TramaArt = "NoSpark/Renacimiento/TramaC03/";
        readonly List<SpriteRenderer> decorativeKilns = new List<SpriteRenderer>();
        SpriteRenderer canalWheel;

        internal Sprite TramaNeedle => host.Session.TramaFoundry ? Asset(TramaArt + "aguja") : null;

        string TramaThreshold(string kit, string fallback) =>
            host.Session.TramaFoundry && kit!="vivero" ? TramaArt + "umbral-" + kit : fallback;

        void BuildTramaFinish()
        {
            decorativeKilns.Clear();
            if (!host.Session.TramaFoundry) return;
            string space = host.Session.State.Temporary.Space;
            string resource = DistrictReview.Resource(space);
            if (resource != null && resource.StartsWith("lav-") && !PaintedLaundryEntry && !PaintedVentilation)
            {
                for (int i = 0; i < 4; i++)
                    Image("Junta de los conductos del Lavadero", TramaArt + "conducto",
                        new V(-6.6f + i * 4.3f, 4.10f), new V(3.8f, .62f), 2);
            }
            else if (resource != null && resource.StartsWith("fun-"))
            {
                for (int i = 0; i < 3; i++)
                    decorativeKilns.Add(Image("Boca de horno con cerámica", TramaArt + "horno",
                        new V(-7.8f + i * 7.8f, 6.48f), new V(2.85f, 1.22f), 2));
            }

            needle.sprite = Asset(TramaArt + "aguja");
            Fit(needle, new V(.77f, .29f));
            StyleFind(expeditionTwin, "gemela", new V(.88f,.44f));
            StyleFind(expeditionBounce, "rebote", new V(.80f,.40f));
            StyleFind(expeditionPerforating, "perforante", new V(.88f,.44f));
            StyleFind(expeditionEmber, "brasa", new V(.78f,.39f));
        }

        void StyleFind(SpriteRenderer renderer, string id, V size)
        {
            if (!renderer) return;
            renderer.sprite = Asset(TramaArt + id);
            Fit(renderer, size);
            renderer.color = Color.white;
        }

        void TickTramaFinish()
        {
            if (!host.Session.TramaFoundry) return;
            var combat = host.Session.Combat;
            bool preparing = combat.Needle.Phase == NeedlePhase.Preparation;
            needle.enabled = preparing || combat.Needle.Phase == NeedlePhase.Ready;
            if (needle.enabled)
            {
                V aim = preparing ? combat.NeedleDirection : combat.Player.Aim;
                needle.transform.position = UnityPhysics.ToUnity(combat.Player.Position + aim * (preparing ? .42f : .51f));
                needle.transform.rotation = Quaternion.Euler(0,0,Mathf.Atan2(aim.y,aim.x)*Mathf.Rad2Deg);
                needle.color = preparing ? Color.white : new Color(.86f,.90f,.84f,.85f);
            }
            Color heat = host.Session.State.HeatRestored ? new Color(1,.86f,.65f) : new Color(.73f,.69f,.64f);
            foreach (var kiln in decorativeKilns) kiln.color = heat;
        }
    }
}
