using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.H11Gameplay
{
    public sealed class MotherPump : EnemyBehaviour
    {
        public const float Integrity = 4000;
        public const float ConeLength = 3.8f;
        public const float ConeHalfAngle = 43f;
        public const float RingHalfGap = 30f;
        private enum Beat { Recovery, Warning, Current, Moving }
        private StageASession session;
        private EnemyActor actor;
        private Rigidbody2D body;
        private SpriteRenderer idle, active;
        private GameObject warning;
        private Beat beat;
        private float remaining = 1.4f;
        private int pattern, dock;
        private Vector2 locked;
        private Rect strip;
        private readonly RaycastHit2D[] hits = new RaycastHit2D[64];

        public override bool IsGuardian => true;
        public override float Radius => .7f;
        public override float MaximumHealth(StageAConfig config) => Integrity;

        internal void SetArt(H11Art art) => presentation = art;
        private H11Art presentation;

        public override void Initialize(StageASession owner, EnemyActor pump)
        {
            session = owner;
            actor = pump;
            body = GetComponent<Rigidbody2D>();
            idle = presentation.Draw(owner.Visuals, transform, "mother_pump_idle", Vector2.zero,
                new Vector2(1.55f, 1.45f), H11Art.Stone, 10, true);
            active = presentation.Draw(owner.Visuals, transform, "mother_pump_active", Vector2.zero,
                new Vector2(1.55f, 1.45f), H11Art.Flow, 10, true);
            active.enabled = false;
            owner.Visuals.Ring("Bomba madre · núcleo", transform, Vector2.zero, .5f, .055f, StageVisuals.Amber, 11, 8);
        }

        public override void Tick(float dt, float speed)
        {
            remaining -= dt;
            if (beat == Beat.Moving)
            {
                var target = H11ReservoirArena.Docks[dock];
                var delta = Vector2.ClampMagnitude(target - actor.Position, 2.5f * speed * dt);
                body.position = StagePhysics.Move(actor.Position, Radius, delta, hits, false);
                if (Vector2.Distance(actor.Position, target) < .05f || remaining <= 0) Recover();
                return;
            }
            if (beat == Beat.Current && remaining > 0 && strip.Contains(session.Player.Position))
                session.Player.ApplyCurrent(Vector2.left * StageRules.U(Hydraulics.FlowSpeedPixels) * dt);
            if (remaining > 0) return;

            switch (beat)
            {
                case Beat.Recovery: Telegraph(); break;
                case Beat.Warning: Execute(); break;
                case Beat.Current: NextPattern(); break;
            }
        }

        private void Telegraph()
        {
            ClearWarning();
            locked = (session.Player.Position - actor.Position).normalized;
            if (locked == Vector2.zero) locked = Vector2.left;
            warning = new GameObject("Bomba madre · aviso fijo");
            warning.transform.SetParent(session.RoomRoot, false);
            idle.enabled = false;
            active.enabled = true;
            beat = Beat.Warning;
            remaining = 1.05f;
            switch (pattern)
            {
                case 0:
                    session.Notify("Bomba madre · Atracción. Sal del cono ámbar.");
                    foreach (float angle in new[] { -ConeHalfAngle, 0, ConeHalfAngle })
                        Line("Cono", actor.Position, actor.Position + Turn(locked, angle) * ConeLength, .065f);
                    break;
                case 1:
                    session.Notify("Bomba madre · Anillo. Deja pasar la oleada por la abertura.");
                    for (int angle = -180; angle < 180; angle += 15)
                        if (FiresAt(angle)) Line("Dirección del anillo", actor.Position + Turn(locked, angle) * .8f,
                            actor.Position + Turn(locked, angle) * 1.45f, .06f);
                    Line("Abertura", actor.Position + locked * .8f, actor.Position + locked * 2, .07f, H11Art.Flow);
                    break;
                default:
                    session.Notify("Bomba madre · Corriente transversal. Sal de la franja o espera su pausa.");
                    float y = Mathf.Clamp(session.Player.Position.y, -2.75f, 2.75f);
                    strip = new Rect(-8.8f, y - .5f, 17.6f, 1f);
                    session.Visuals.MakeSprite("Franja anunciada", warning.transform, strip.center, strip.size,
                        new Color(1f, .64f, .22f, .55f), 3);
                    break;
            }
        }

        private void Execute()
        {
            ClearWarning();
            switch (pattern)
            {
                case 0:
                    var delta = session.Player.Position - actor.Position;
                    session.FlashBeam(actor.Position, actor.Position + locked * ConeLength, .3f, StageVisuals.Amber);
                    if (InCone(delta, locked, session.Player.Radius) &&
                        StagePhysics.Visible(actor.Position, session.Player.Position, hits))
                    {
                        bool dodge = session.Player.Invulnerable;
                        session.Player.Hit(new HitInfo(session.NextExecution(), Team.Enemy, HitSource.EnemyMelee,
                            session.Config.enemyDamage));
                        if (!dodge && session.InCombat)
                            session.Player.ApplyCurrent(-delta.normalized * Mathf.Min(.85f, Mathf.Max(0, delta.magnitude - 1f)));
                    }
                    NextPattern();
                    break;
                case 1:
                    for (int angle = -180; angle < 180; angle += 15)
                    {
                        if (!FiresAt(angle)) continue;
                        var direction = Turn(locked, angle);
                        session.SpawnShot(actor.Position, direction, StageRules.U(150), 12,
                            new HitInfo(session.NextExecution(), Team.Enemy, HitSource.EnemyProjectile, session.Config.enemyDamage));
                    }
                    NextPattern();
                    break;
                default:
                    warning = new GameObject("Bomba madre · corriente activa");
                    warning.transform.SetParent(session.RoomRoot, false);
                    presentation.Draw(session.Visuals, warning.transform, "reservoir_flowing_water", strip.center,
                        strip.size, new Color(.3f, .83f, .98f, .63f), 3);
                    for (int x = -7; x <= 7; x += 2)
                    {
                        Vector2 tip = new Vector2(x - .24f, strip.center.y);
                        Line("Corriente ←", tip, tip + new Vector2(.4f, .17f), .05f, Color.white);
                        Line("Corriente ←", tip, tip + new Vector2(.4f, -.17f), .05f, Color.white);
                    }
                    beat = Beat.Current;
                    remaining = Hydraulics.ActiveTime;
                    break;
            }
        }

        public static bool InCone(Vector2 delta, Vector2 axis, float playerRadius) =>
            delta.sqrMagnitude < .0001f || delta.magnitude <= ConeLength + playerRadius &&
            Vector2.Dot(delta.normalized, axis) >= Mathf.Cos(ConeHalfAngle * Mathf.Deg2Rad);
        public static bool FiresAt(int angle) => Mathf.Abs(angle) > RingHalfGap;

        private void NextPattern()
        {
            ClearWarning();
            pattern = (pattern + 1) % 3;
            if (pattern == 0)
            {
                dock = (dock + 1) % H11ReservoirArena.Docks.Length;
                beat = Beat.Moving;
                remaining = 3.5f;
                session.Notify("Bomba madre · Cambia de atraque. Ventana para disparar.");
            }
            else Recover();
        }

        private void Recover()
        {
            if (!idle || !active) return;
            idle.enabled = true;
            active.enabled = false;
            beat = Beat.Recovery;
            remaining = 1.55f;
        }

        private static Vector2 Turn(Vector2 direction, float angle) =>
            Quaternion.Euler(0, 0, angle) * direction;

        private void Line(string name, Vector2 a, Vector2 b, float width, Color? color = null) =>
            session.Visuals.Line(name, warning.transform, a, b, width, color ?? StageVisuals.Amber, 3);

        private void ClearWarning()
        {
            if (!warning) return;
            warning.SetActive(false);
            Destroy(warning);
            warning = null;
        }
        private void LateUpdate() { if (session && !session.InCombat) ClearWarning(); }
        private void OnDisable() => ClearWarning();
    }
}
