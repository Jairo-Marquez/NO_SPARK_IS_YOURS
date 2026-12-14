using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        const float RicochetTrailLife = .12f;
        const float RicochetSparkLife = .22f;
        readonly Dictionary<long, V> ricochetSamples = new Dictionary<long, V>();
        readonly SpriteRenderer[] ricochetMarks = new SpriteRenderer[32];
        readonly float[] ricochetExpiry = new float[32];
        readonly bool[] ricochetExtraSpark = new bool[32];
        int nextRicochetMark;

        void BuildRicochetView()
        {
            ricochetSamples.Clear();
            nextRicochetMark = 0;
            if (!host.Session.Combat.SurfaceRicochetEnabled) return;
            for (int i = 0; i < ricochetMarks.Length; i++)
            {
                ricochetMarks[i] = Image("Rebote · señal confirmada", null, V.zero, new V(.1f,.05f), 17);
                ricochetMarks[i].enabled = false;
                ricochetExpiry[i] = 0;
            }
        }

        void RicochetFact(Fact fact)
        {
            switch (fact.Kind)
            {
                case "projectile.emitted":
                case "projectile.bounce":
                case "projectile.deflected":
                case "projectile.pierce":
                case "projectile.contact":
                case "projectile.cover":
                    break;
                default: return;
            }
            if (!host.Session.Combat.SurfaceRicochetEnabled || !ricochetMarks[0]) return;
            var shot = host.Session.Combat.Projectiles.Find(p => p.Execution == fact.Execution);
            if (shot == null || !shot.SurfaceRicochet) return;
            SampleRicochetTrail(shot);
            if (fact.Kind != "projectile.bounce") return;
            V point = shot.Position;
            for (int i = -1; i <= 1; i++)
            {
                V ray = V.Rotate(shot.Direction, i * 47);
                PutRicochetMark("Rebote · chispa", point + ray * .065f, point + ray * (i == 0 ? .26f : .20f),
                    new Color(1,.91f,.62f,.95f), .055f, RicochetSparkLife, i == 0);
            }
        }

        void TickRicochetView()
        {
            if (!host.Session.Combat.SurfaceRicochetEnabled || !ricochetMarks[0]) return;
            var shots = host.Session.Combat.Projectiles;
            foreach (var shot in shots)
                if (shot.Active && shot.SurfaceRicochet) SampleRicochetTrail(shot);
            // A range-expired shot has no impact fact. The sample cache only holds active volleys.
            if (!host.Session.Combat.OwnProjectileActive) ricochetSamples.Clear();
            for (int i = 0; i < ricochetMarks.Length; i++)
                ricochetMarks[i].enabled = ricochetExpiry[i] > clock &&
                    (!ReviewProfiles.ReducedMotion || !ricochetExtraSpark[i]);
        }

        void SampleRicochetTrail(Projectile shot)
        {
            V point = shot.Position;
            if (ricochetSamples.TryGetValue(shot.Execution, out V previous))
            {
                V delta = point - previous;
                if (delta.sqrMagnitude < .000025f) return;
                V start = point - delta.normalized * N.Min(.62f, delta.magnitude);
                PutRicochetMark("Rebote · estela", start, point, new Color(1,.68f,.31f,.76f),
                    .038f, RicochetTrailLife);
            }
            ricochetSamples[shot.Execution] = point;
        }

        void PutRicochetMark(string label, V from, V to, Color color, float width, float life, bool extraSpark = false)
        {
            int i = nextRicochetMark++ % ricochetMarks.Length;
            var renderer = ricochetMarks[i];
            renderer.name = label;
            PlaceSignalLine(renderer, from, to, width);
            renderer.color = color;
            ricochetExpiry[i] = clock + life;
            ricochetExtraSpark[i] = extraSpark;
            renderer.enabled = !ReviewProfiles.ReducedMotion || !extraSpark;
        }
    }
}
