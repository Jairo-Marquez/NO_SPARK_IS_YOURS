using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.StageA
{
    public sealed class ConductorPair : MonoBehaviour
    {
        public const float ArcHalfWidth = .09375f; // 6 px total. Same band for warning, flash and collision.
        StageASession session;
        Vector2 a, b;
        SpriteRenderer band, arc;
        readonly List<SpriteRenderer> dashes = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> leds = new List<SpriteRenderer>();
        float flash;
        bool warningStarted;
        public readonly ConductorCharge Charge = new ConductorCharge();
        public Vector2 A => a;
        public Vector2 B => b;
        public bool Enabled => Charge.Phase != ConductorPhase.Off;

        public void Initialize(StageASession owner, Vector2 from, Vector2 to, bool enabled)
        {
            session = owner; a = from; b = to;
            var v = session.Visuals;
            band = v.Line("Banda de colisión del arco", transform, a, b, ArcHalfWidth * 2, Color.clear, 1);
            arc = v.Line("Arco continuo", transform, a, b, ArcHalfWidth * 2, Color.white, 3);
            float length = Vector2.Distance(a, b);
            int segments = Mathf.CeilToInt(length / .45f);
            for (int i = 0; i < segments; i++)
            {
                float start = (float)i / segments, end = Mathf.Min(1, start + .58f / segments);
                dashes.Add(v.Line("Aviso discontinuo", transform, Vector2.Lerp(a, b, start), Vector2.Lerp(a, b, end), ArcHalfWidth * 2, StageVisuals.Cyan, 2));
            }
            foreach (Vector2 position in new[] { a, b })
            {
                var node = new GameObject("Conductor"); node.transform.SetParent(transform, false); node.transform.localPosition = position;
                node.AddComponent<ConductorNode>().Initialize(this);
                v.MakeSprite("Base de cobre", node.transform, Vector2.zero, new Vector2(.64f, .64f), StageVisuals.Copper, 6, true);
                v.MakeSprite("Aislante", node.transform, Vector2.zero, new Vector2(.44f, .44f), new Color(.09f, .14f, .17f), 7, true);
                for (int i = 0; i < 3; i++) leds.Add(v.MakeSprite("Carga " + (i + 1), node.transform, new Vector2((i - 1) * .15f, 0), new Vector2(.09f, .19f), Color.gray, 8));
            }
            Charge.Reset(enabled); Paint();
        }
        public void Receive(HitInfo hit)
        {
            if (!session.InCombat) return;
            var before = Charge.Phase;
            if (Charge.TryHit(hit))
            {
                if (before != ConductorPhase.Warning && Charge.Phase == ConductorPhase.Warning) warningStarted = true;
                session.NodeImpact(); Paint();
            }
        }
        public void Tick(float dt)
        {
            flash = Mathf.Max(0, flash - dt);
            // The contact step does not consume the first 20 ms of the advertised 0.8 s warning.
            if (warningStarted) { warningStarted = false; Paint(); return; }
            if (Charge.Tick(dt))
            {
                flash = .13f; session.ArcFired();
                var hit = new HitInfo(session.NextExecution(), Team.Environment, HitSource.Arc, 18, donatedDevice: session.IsDonatedPair(this));
                // Terminal damage: it never enters ResolveHit, so it cannot mark or charge another pair.
                var victims=new List<int>();
                foreach (var enemy in session.Enemies)
                    if (enemy.Alive && StageRules.SegmentDistance(enemy.Position, a, b) <= enemy.Radius + ArcHalfWidth)
                    {float before=enemy.Health;enemy.Damage(18);if(enemy.Health<before && !victims.Contains(enemy.SpawnIndex))victims.Add(enemy.SpawnIndex);}
                int pairId=0;for(int i=0;i<session.Pairs.Count;i++)if(session.Pairs[i]==this){pairId=i;break;}
                session.Facts.Arc(new ArcResolvedFact(hit.Execution,session.RoomIndex,pairId,hit.DonatedDevice,victims));
                if (StageRules.SegmentDistance(session.Player.Position, a, b) <= session.Player.Radius + ArcHalfWidth) session.Player.Hit(hit);
            }
            Paint();
        }
        internal ArcPairCheckpoint CaptureArcState() => new ArcPairCheckpoint
        {
            phase = (int)Charge.Phase, count = Charge.Count, remaining = Charge.Remaining,
            flash = flash, warningStarted = warningStarted, executions = Charge.CaptureExecutions()
        };

        internal void RestoreArcState(ArcPairCheckpoint data)
        {
            Charge.RestoreArcState(data);
            flash = data.flash;
            warningStarted = data.warningStarted;
            Paint();
        }

        public void Stop() { Charge.Reset(false); warningStarted = false; flash = 0; Paint(); }
        void Paint()
        {
            bool warning = Charge.Phase == ConductorPhase.Warning;
            band.color = warning ? new Color(.18f, .91f, .86f, .16f) : new Color(.25f, .35f, .37f, .15f);
            arc.enabled = flash > 0;
            foreach (var dash in dashes) { dash.enabled = flash <= 0; dash.color = warning ? StageVisuals.Cyan : new Color(.26f, .34f, .35f, .4f); }
            for (int i = 0; i < leds.Count; i++)
                leds[i].color = warning ? StageVisuals.Cyan : Charge.Count > i % 3 ? StageVisuals.Cyan : new Color(.24f, .29f, .29f);
        }
    }
}
