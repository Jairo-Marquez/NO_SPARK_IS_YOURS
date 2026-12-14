using System;
using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        readonly List<SpriteRenderer> almaDepth = new List<SpriteRenderer>();
        readonly Vector3[] almaDepthOrigins = new Vector3[5];
        readonly List<SpriteRenderer> almaParticles = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> almaBursts = new List<SpriteRenderer>();
        readonly V[] almaParticleOrigins = new V[12];
        readonly V[] almaBurstOrigins = new V[8];
        readonly float[] almaBurstLife = new float[8];
        SpriteRenderer almaHalo;
        string almaDistrict = "lavadero";
        Color almaAccent = new Color(.34f, .78f, .78f);
        int almaBurstIndex;
        float almaElapsed;

        public bool AlmaFinishActive { get; private set; }
        public int AlmaBurstCount { get; private set; }

        static Color AlmaAccentFor(string district)
        {
            switch (district)
            {
                case "patio": return new Color(1f, .66f, .32f);
                case "vivero": return new Color(.44f, .86f, .55f);
                case "embalse": return new Color(.34f, .68f, .96f);
                case "fundicion": return new Color(1f, .47f, .27f);
                case "archivo": return new Color(.72f, .55f, .9f);
                case "corazon": return new Color(.38f, .93f, .86f);
                default: return new Color(.34f, .78f, .78f);
            }
        }

        string AlmaDistrictFor(string space)
        {
            if (space == StableIds.Bank) return "patio";
            if (FinalReview.Selected && WorldGraph.FinalSpace(space)) return "corazon";
            if (EcosReview.Selected && WorldGraph.EcosSpace(space)) return "archivo";
            if (WorldGraph.ExpansionSpace(space)) return WorldGraph.ViveroSpace(space) ? "vivero" : "embalse";
            if (WorldGraph.FoundryLayout(space) != null) return "fundicion";
            return "lavadero";
        }

        void BuildAlmaFinish()
        {
            almaDepth.Clear(); almaParticles.Clear(); almaBursts.Clear(); almaBurstIndex = 0; almaElapsed = 0;
            AlmaFinishActive = host.Session.Tesitura || IntegrationReview.Selected || FoundryExpeditionReview.Selected;
            if (!AlmaFinishActive) return;

            string room = host.Session.State.Temporary.Space;
            bool paintedRoom = HasPaintedExpeditionFurniture(room) || PaintedVentilation || PaintedDistribution;
            bool paintedReading = paintedRoom && room==WorldGraph.EchoDepot;
            almaDistrict = AlmaDistrictFor(room);
            almaAccent = AlmaAccentFor(almaDistrict);
            V area = host.Session.Combat.Room == null ? new V(19, 9) : new V(26, 14);

            almaHalo = Image("ALMA · halo de región", "NoSpark/Renacimiento/Art/Menu/spark_glow", V.zero,
                new V(area.x * .86f, area.y * .86f), -18);
            almaHalo.color = new Color(almaAccent.r, almaAccent.g, almaAccent.b, .035f);
            almaHalo.enabled = !paintedReading && !PaintedDistribution;

            bool regionalEdge=host.Session.InWindRegion||host.Session.InCisternRegion||host.Session.InPathsRegion||host.Session.InVigilia||host.Session.InAtrio||SewingPilotRoom;
            bool paintedFront = FoundryExpeditionReview.RenacerOrientationSelected &&
                WorldGraph.PaintedArchiveNorthBoundary(room) != null;
            for (int i = 0; !regionalEdge && !paintedRoom && !paintedFront && i < almaDepthOrigins.Length; i++)
            {
                float x = -area.x * .5f + (i + .5f) * area.x / 5f;
                var band = Image("ALMA · profundidad de muro " + i, null, new V(x, area.y * .46f),
                    new V(area.x / 5.8f, .18f), -17);
                band.color = new Color(almaAccent.r, almaAccent.g, almaAccent.b, .10f);
                almaDepthOrigins[i] = band.transform.localPosition;
                almaDepth.Add(band);
            }

            for (int i = 0; i < almaParticleOrigins.Length; i++)
            {
                float x = -area.x * .46f + (i % 6) * area.x * .18f;
                float y = (i < 6 ? .28f : -.34f) * area.y;
                var origin = new V(x, y);
                if ((paintedReading || PaintedDistribution) && !host.Session.Combat.Footprint.Contains(origin, .3f)) continue;
                almaParticleOrigins[almaParticles.Count] = origin;
                var particle = Image("ALMA · polvo suspendido " + i, "NoSpark/Renacimiento/Art/Menu/spark_glow",
                    origin, new V(.12f, .12f), 2);
                particle.color = new Color(almaAccent.r, almaAccent.g, almaAccent.b, .18f);
                almaParticles.Add(particle);
            }

            for (int i = 0; i < almaBurstOrigins.Length; i++)
            {
                var burst = Image("ALMA · respuesta sensorial " + i, "NoSpark/Renacimiento/Art/Menu/spark_glow",
                    V.zero, new V(.24f, .24f), 19);
                burst.color = almaAccent; burst.enabled = false;
                almaBurstLife[i] = 0; almaBursts.Add(burst);
            }
        }

        void AlmaBurst(V position, Color color, float duration = .24f)
        {
            if (!AlmaFinishActive || ReviewProfiles.ReducedMotion) return;
            int index = almaBurstIndex++ % almaBursts.Count;
            var burst = almaBursts[index];
            almaBurstOrigins[index] = position; almaBurstLife[index] = duration;
            burst.transform.position = UnityPhysics.ToUnity(position);
            burst.transform.localScale = Vector3.one * (.24f / burst.sprite.bounds.size.x);
            burst.color = new Color(color.r, color.g, color.b, .86f); burst.enabled = true;
            AlmaBurstCount++;
        }

        void AlmaFact(Fact fact)
        {
            if (!AlmaFinishActive) return;
            var c = host.Session.Combat;
            if (fact.Kind == "space.entered" || fact.Kind == "retry.nearby") return;
            if (fact.Kind == "needle.started") AlmaBurst(c.Player.Position + c.Player.Aim * .55f, Warm, .18f);
            else if (fact.Kind == "enemy.damage" || fact.Kind == "enemy.interrupted")
            {
                var enemy = c.Enemies.Find(e => e.Id == fact.Detail);
                if (enemy != null) AlmaBurst(enemy.Position, fact.Kind == "enemy.damage" ? Warm : Cyan, .20f);
            }
            else if (fact.Kind == "player.damage") AlmaBurst(c.Player.Position, new Color(1f, .36f, .30f), .32f);
            else if (fact.Kind == "dodge.accepted") AlmaBurst(c.Player.Position, Cyan, .16f);
            else if (fact.Kind == "pulse.accepted" && c.PulseVolume != null) AlmaBurst(c.PulseVolume.Origin, Cyan, .34f);
            else if (fact.Kind == "restoration.confirmed") AlmaBurst(c.BellowsPosition, almaAccent, .72f);
        }

        void TickAlma(float dt)
        {
            if (!AlmaFinishActive) return;
            var s = host.Session;
            almaElapsed += s.Paused ? 0 : Mathf.Max(0, dt);
            bool calm = s.Calm && !s.EnvironmentalWork;
            float energy = calm ? .55f : .95f;
            almaHalo.color = new Color(almaAccent.r, almaAccent.g, almaAccent.b,
                (ReviewProfiles.ReducedMotion ? .025f : .035f) * energy);
            for (int i = 0; i < almaDepth.Count; i++)
            {
                var band = almaDepth[i];
                float drift = ReviewProfiles.ReducedMotion ? 0 : Mathf.Sin(almaElapsed * (.35f + i * .04f) + i) * .035f;
                band.transform.localPosition = almaDepthOrigins[i] + Vector3.right * drift;
            }
            for (int i = 0; i < almaParticles.Count; i++)
            {
                var particle = almaParticles[i];
                float phase = almaElapsed * (.22f + i * .017f) + i * 1.7f;
                float drift = ReviewProfiles.ReducedMotion ? 0 : Mathf.Sin(phase) * .14f;
                particle.transform.position = UnityPhysics.ToUnity(almaParticleOrigins[i] + new V(drift, Mathf.Cos(phase * .7f) * .08f));
                particle.color = new Color(almaAccent.r, almaAccent.g, almaAccent.b,
                    (ReviewProfiles.ReducedMotion ? .08f : .13f + .05f * Mathf.Sin(phase)) * energy);
            }
            for (int i = 0; i < almaBursts.Count; i++)
            {
                almaBurstLife[i] = Mathf.Max(0, almaBurstLife[i] - Mathf.Max(0, dt));
                var burst = almaBursts[i];
                burst.enabled = almaBurstLife[i] > 0;
                if (!burst.enabled) continue;
                float t = 1f - almaBurstLife[i] / .72f;
                burst.transform.position = UnityPhysics.ToUnity(almaBurstOrigins[i] + new V(0, t * .18f));
                float scale = Mathf.Lerp(.24f, .65f, Mathf.Clamp01(t));
                burst.transform.localScale = Vector3.one * (scale / burst.sprite.bounds.size.x);
                Color color = burst.color; color.a = Mathf.Lerp(.86f, 0, Mathf.Clamp01(t)); burst.color = color;
            }
        }
    }
}
