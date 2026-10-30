using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.StageA
{
    [RequireComponent(typeof(CircleCollider2D))]
    public sealed class ResinValve : MonoBehaviour
    {
        public static float Radius => StageRules.U(45);
        public readonly ResinValveState State = new ResinValveState();
        StageASession session;
        SpriteRenderer fill, indicator;
        readonly List<SpriteRenderer> edge = new List<SpriteRenderer>();
        bool justActivated;
        public Vector2 Position => transform.position;
        public string StableId { get; private set; }
        public bool Enabled => State.Phase != ValvePhase.Off;
        public void Initialize(StageASession owner, Vector2 position, string id, bool enabled)
        {
            session = owner; transform.position = position; StableId = id;
            var collider = GetComponent<CircleCollider2D>(); collider.isTrigger = true; collider.radius = .32f;
            var v = session.Visuals; var color = AbilityCatalog.ColorFor(EffectKind.Resina);
            fill = v.MakeSprite("Área real · radio 45 px", transform, Vector2.zero, Vector2.one * Radius * 2, Color.clear, -2, true);
            edge.AddRange(v.Ring("Límite del charco", transform, Vector2.zero, Radius, .045f, color, 1, 48));
            v.MakeSprite("Válvula", transform, Vector2.zero, Vector2.one * .64f, StageVisuals.Copper, 6, true);
            indicator = v.MakeSprite("Gota · estado", transform, Vector2.zero, new Vector2(.23f, .35f), color, 7, true);
            v.Line("Manivela", transform, new Vector2(-.35f, .35f), new Vector2(.35f, .35f), .08f, StageVisuals.Copper, 8);
            State.Reset(enabled); Paint();
        }
        public bool Contains(Vector2 position, float actorRadius) => Vector2.Distance(position, Position) <= Radius + actorRadius;
        public void Receive(HitInfo hit)
        {
            if (!session.InCombat || !State.TryHit(hit)) return;
            justActivated = true; session.NodeImpact(); Apply(); Paint();
        }
        public void Tick(float dt)
        {
            if (justActivated) justActivated = false; else State.Tick(dt);
            if (State.Phase == ValvePhase.Active) Apply();
            Paint();
        }
        void Apply()
        {
            foreach (var enemy in session.Enemies)
                if (enemy.Alive && Contains(enemy.Position, enemy.Radius)) enemy.ApplyResin();
        }
        public void Stop() { State.Reset(false); justActivated = false; Paint(); }
        void Paint()
        {
            bool active = State.Phase == ValvePhase.Active;
            Color color = AbilityCatalog.ColorFor(EffectKind.Resina);
            fill.color = active ? new Color(color.r, color.g, color.b, .28f) : Color.clear;
            for (int i = 0; i < edge.Count; i++)
            {
                edge[i].enabled = active || i % 2 == 0;
                edge[i].color = active ? color : new Color(.3f, .38f, .3f, .45f);
            }
            indicator.color = active ? color : State.Phase == ValvePhase.Ready ? StageVisuals.Amber : Color.gray;
        }
    }
}
