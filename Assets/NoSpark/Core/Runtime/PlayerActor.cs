using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.StageA
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public sealed class PlayerActor : MonoBehaviour
    {
        StageASession session;
        Rigidbody2D body;
        SpriteRenderer cat, aim, eyeLeft, eyeRight;
        readonly RaycastHit2D[] hits = new RaycastHit2D[64];
        readonly Queue<string> damageHistory = new Queue<string>();
        Vector2 dashDirection;
        float dashTime, needleCooldown;
        public IntegrityState Integrity { get; private set; }
        public Vector2 Position => body.position;
        public Vector2 Aim { get; private set; } = Vector2.right;
        public float Radius => StageRules.U(10);
        public float DodgeRemaining { get; private set; }
        public bool Dodging => dashTime > 0;
        public bool Invulnerable => Dodging && session.Config.dodgeDuration - dashTime < session.Config.dodgeInvulnerability - .00001f;
        public string DamageHistory => string.Join("\n", damageHistory);

        public void Initialize(StageASession owner, Vector2 position)
        {
            session = owner; body = GetComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0; body.constraints = RigidbodyConstraints2D.FreezeRotation;
            var circle = GetComponent<CircleCollider2D>(); circle.radius = Radius; circle.isTrigger = true;
            body.position = position; Integrity = new IntegrityState(owner.Config.integrity);
            var visual = session.Visuals;
            visual.MakeSprite("Sombra", transform, new Vector2(0, -.16f), new Vector2(.8f, .26f), new Color(0, 0, 0, .35f), 5, true);
            cat = visual.CatSprite(transform);
            eyeLeft = visual.MakeSprite("Ojo ámbar", transform, new Vector2(-.19f, .72f), new Vector2(.11f, .07f), StageVisuals.Amber, 11);
            eyeRight = visual.MakeSprite("Ojo ámbar", transform, new Vector2(.19f, .72f), new Vector2(.11f, .07f), StageVisuals.Amber, 11);
            aim = visual.MakeSprite("Aguja / apuntado", transform, Vector2.right * .6f, new Vector2(.48f, .07f), StageVisuals.Copper, 12);
        }
        public void Tick(float dt, bool combat)
        {
            Integrity.Tick(dt); DodgeRemaining = Mathf.Max(0, DodgeRemaining - dt); needleCooldown = Mathf.Max(0, needleCooldown - dt);
            Vector3 point = session.GameCamera.ScreenToWorldPoint(new Vector3(session.Input.Pointer.x, session.Input.Pointer.y, 10));
            Vector2 aimDelta = (Vector2)point - Position;
            if (aimDelta.sqrMagnitude > .001f) Aim = aimDelta.normalized;
            if (session.Input.TakeDodge() && DodgeRemaining <= .00001f && !Dodging)
            {
                dashDirection = session.Input.Move.sqrMagnitude > .01f ? session.Input.Move.normalized : Aim;
                dashTime = session.Config.dodgeDuration; DodgeRemaining = session.Config.dodgeCooldown;
            }
            if (Dodging)
            {
                float step = Mathf.Min(dt, dashTime);
                body.position = StagePhysics.Move(Position, Radius, dashDirection * StageRules.U(session.Config.dodgeDistance) * step / session.Config.dodgeDuration, hits);
                dashTime = Mathf.Max(0, dashTime - step);
                if (dashTime <= .00001f && combat) session.TriggerPaso();
            }
            else body.position = StagePhysics.Move(Position, Radius, session.Input.Move * StageRules.U(session.Config.moveSpeed) * session.PlayerSpeedMultiplier * dt, hits);
            // A blocked muzzle is checked by the projectile sweep from the body, rather than spawning across a wall.
            if (combat && session.Input.Fire && needleCooldown <= .00001f)
            {
                needleCooldown = session.Config.needleInterval;
                session.SpawnShot(Position, Aim, StageRules.U(session.Config.needleSpeed), StageRules.U(session.Config.needleRange),
                    new HitInfo(session.NextExecution(), Team.Player, HitSource.Needle, session.Config.needleDamage));
            }
            cat.color = Invulnerable ? new Color(.45f, 1, 1, .6f) : Integrity.Protection > 0 ? new Color(1, .65f, .6f, .7f) : Color.white;
            eyeLeft.enabled = eyeRight.enabled = Aim.y < -.1f;
            aim.transform.localPosition = Aim * .6f;
            aim.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(Aim.y, Aim.x) * Mathf.Rad2Deg);
        }
        public void Hit(HitInfo hit)
        {
            if (hit.Faction == Team.Player || !session.InCombat) return;
            float before = Integrity.Value;
            if (!Integrity.TryDamage(hit.Damage * (session.IsJourney ? session.journey.PlayerDamageScale(hit) : 1), Invulnerable)) return;
            session.PlayerDamage(before - Integrity.Value, hit.Source);
            string source = hit.Source == HitSource.Arc ? "Arco de la red" : hit.Source == HitSource.EnemyMelee ? "Ataque enemigo" : "Proyectil enemigo";
            damageHistory.Enqueue($"{session.Elapsed:0.0}s · {source} · {before - Integrity.Value:0}");
            while (damageHistory.Count > 3) damageHistory.Dequeue();
            if (Integrity.Value <= 0) session.Defeat();
        }
        public void FinishRoom()
        { dashTime = DodgeRemaining = needleCooldown = 0; }
        public void Teleport(Vector2 position) { body.position = position; }
    }
}
