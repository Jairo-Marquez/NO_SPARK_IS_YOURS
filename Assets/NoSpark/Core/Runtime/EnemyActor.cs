using UnityEngine;

namespace NoSpark.StageA
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public sealed class EnemyActor : MonoBehaviour
    {
        public EnemyKind kind;
        StageASession session;
        EnemyBehaviour behaviour;
        Rigidbody2D body;
        SpriteRenderer core, healthFill;
        GameObject telegraph;
        GameObject sparkMarker, frostMarker, resinMarker;
        readonly RaycastHit2D[] hits = new RaycastHit2D[64];
        Vector2 lockedDirection;
        float timer, recovery, dashRemaining, clock;
        public StatusEffects Status { get; } = new StatusEffects();
        readonly SparkMarkState sparkMark = new SparkMarkState();
        float burn, burnTick;
        public bool Burning => burn > 0;
        public void ConsumeBurn() { burn = 0; burnTick = 0; }
        public void ApplyBurn() { if(Alive){burn=3;if(burnTick<=0)burnTick=1;} }
        float maximum;
        int state;
        public float Health { get; private set; }
        public bool Alive => Health > 0;
        public Vector2 Position => body.position;
        public float Radius => behaviour ? behaviour.Radius : StageRules.U(11);
        public bool Marked => sparkMark.Active;
        public bool Frosted => Status.FrostRemaining > 0;
        public int SpawnIndex { get; private set; }
        // H20 presentation reads the existing telegraph, never a range/timer prediction.
        public bool WarningActive => Alive && state == 1 && telegraph && telegraph.activeInHierarchy;

        public void Initialize(StageASession owner, Vector2 position, int index)
        {
            session = owner; SpawnIndex = index; behaviour = GetComponent<EnemyBehaviour>();
            body = GetComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Kinematic; body.gravityScale = 0;
            body.constraints = RigidbodyConstraints2D.FreezeRotation; body.position = position;
            var circle = GetComponent<CircleCollider2D>(); circle.radius = Radius; circle.isTrigger = true;
            maximum = kind == EnemyKind.Podador ? owner.Config.podadorHealth : kind == EnemyKind.Artillero ? owner.Config.artilleroHealth : owner.Config.corredorHealth;
            if (behaviour) maximum = behaviour.MaximumHealth(owner.Config);
            Health = maximum; recovery = .7f + index * .22f;
            var v = session.Visuals;
            v.MakeSprite("Sombra", transform, new Vector2(0, -.12f), new Vector2(.8f, .3f), new Color(0, 0, 0, .35f), 4, true);
            v.MakeSprite("Carcasa", transform, Vector2.zero, new Vector2(.78f, .78f), StageVisuals.Copper * .65f, 8, kind != EnemyKind.Podador);
            core = v.MakeSprite("Núcleo", transform, Vector2.zero, new Vector2(.35f, .35f), StageVisuals.Amber, 9, true);
            if (kind == EnemyKind.Podador)
                v.Line("Cuchilla", transform, new Vector2(-.5f, .2f), new Vector2(.5f, .2f), .1f, new Color(.76f, .8f, .74f), 10);
            if (kind == EnemyKind.Corredor)
            {
                var a = v.MakeSprite("Indicador corredor", transform, Vector2.zero, new Vector2(.5f, .1f), Color.white, 10);
                a.transform.localRotation = Quaternion.Euler(0, 0, 45);
            }
            if (kind == EnemyKind.Artillero)
                v.Ring("Anillo artillero", transform, Vector2.zero, .46f, .06f, StageVisuals.Copper, 10, 12);
            v.MakeSprite("Vida fondo", transform, new Vector2(0, .65f), new Vector2(.8f, .07f), new Color(.08f, .1f, .12f), 11);
            healthFill = v.MakeSprite("Vida", transform, new Vector2(0, .65f), new Vector2(.8f, .07f), StageVisuals.Cyan, 12);
            sparkMarker = new GameObject("Chispa - zigzag"); sparkMarker.transform.SetParent(transform, false);
            v.Line("Zigzag", sparkMarker.transform, new Vector2(.5f, .48f), new Vector2(.36f, .28f), .06f, StageVisuals.Cyan, 13);
            v.Line("Zigzag", sparkMarker.transform, new Vector2(.36f, .28f), new Vector2(.54f, .28f), .06f, StageVisuals.Cyan, 13);
            v.Line("Zigzag", sparkMarker.transform, new Vector2(.54f, .28f), new Vector2(.4f, .05f), .06f, StageVisuals.Cyan, 13);
            frostMarker = new GameObject("Escarcha - hexágono"); frostMarker.transform.SetParent(transform, false);
            v.Ring("Hexágono", frostMarker.transform, new Vector2(-.48f, .3f), .18f, .05f, StageVisuals.Frost, 13, 6);
            resinMarker = new GameObject("Resina - gota"); resinMarker.transform.SetParent(transform, false);
            v.MakeSprite("Gota", resinMarker.transform, new Vector2(-.5f, -.2f), new Vector2(.19f, .3f), AbilityCatalog.ColorFor(EffectKind.Resina), 13, true);
            sparkMarker.SetActive(false); frostMarker.SetActive(false); resinMarker.SetActive(false);
            if (behaviour) behaviour.Initialize(owner, this);
        }
        public void Tick(float dt)
        {
            if (!Alive || !session.InCombat) return;
            clock += dt;
            if(burn>0){float active=Mathf.Min(dt,burn);burn-=active;burnTick-=active;while(burnTick<=.0001f && Alive){burnTick+=1;Damage(3);}if(!Alive)return;}
            Status.Tick(dt); sparkMark.Tick(dt);
            core.color = Marked ? StageVisuals.Cyan : Frosted ? StageVisuals.Frost : StageVisuals.Amber;
            sparkMarker.SetActive(Marked); frostMarker.SetActive(Frosted);
            resinMarker.SetActive(Status.ResinRemaining > 0);
            if(session.IsPostureInterrupted(this))return; // Status/burn/marks already advanced; only behavior pauses.
            float speedFactor = behaviour && behaviour.IsGuardian ? Mathf.Max(.9f,1-Status.Slow) : 1 - Status.Slow;
            if (behaviour) { behaviour.Tick(dt * (session.IsJourney ? session.journey.EnemyTempo : 1),speedFactor); return; }
            Vector2 toPlayer = session.Player.Position - Position;
            if (state == 1)
            {
                timer -= dt;
                if (timer <= .00001f) Execute();
                return;
            }
            if (state == 2)
            {
                float step = Mathf.Min(dt, dashRemaining);
                body.position = StagePhysics.Move(Position, Radius, lockedDirection * StageRules.U(260) * speedFactor * step, hits, false);
                dashRemaining -= step;
                if (StageRules.SegmentDistance(session.Player.Position, Position, Position + lockedDirection * .15f) <= Radius + session.Player.Radius)
                    session.Player.Hit(new HitInfo(session.NextExecution(), Team.Enemy, HitSource.EnemyMelee, session.Config.enemyDamage));
                if (dashRemaining <= .00001f) { state = 0; recovery = 1.2f; ClearTelegraph(); }
                return;
            }
            recovery -= dt;
            float distance = toPlayer.magnitude;
            if (recovery <= 0 && distance < (kind == EnemyKind.Podador ? 1.45f : 8.5f) && StagePhysics.Visible(Position, session.Player.Position, hits))
            { BeginAttack(toPlayer.normalized); return; }
            Vector2 direction = toPlayer.normalized;
            float speed = kind == EnemyKind.Podador ? 58 : kind == EnemyKind.Artillero ? 36 : 44;
            if (kind == EnemyKind.Artillero && distance < 4) direction = -direction;
            else if (kind == EnemyKind.Artillero && distance < 5.5f) direction = Vector2.Perpendicular(direction) * (SpawnIndex % 2 == 0 ? 1 : -1);
            // Local steering; authored cover layouts keep a route on both sides.
            Vector2 stepMove = direction * StageRules.U(speed) * speedFactor * dt;
            Vector2 before = Position;
            Move(stepMove);
            if (Vector2.Distance(before, Position) < stepMove.magnitude * .25f)
                Move(Vector2.Perpendicular(direction) * Mathf.Sign(Mathf.Sin(clock * .35f) + .1f) * StageRules.U(speed) * speedFactor * dt);
        }
        void Move(Vector2 delta) { body.position = StagePhysics.Move(Position, Radius, delta, hits); }
        void BeginAttack(Vector2 direction)
        {
            state = 1; lockedDirection = direction.sqrMagnitude > .001f ? direction : Vector2.right;
            direction = lockedDirection; timer = kind == EnemyKind.Podador ? .6f : .8f;
            telegraph = new GameObject("Aviso " + kind); telegraph.transform.SetParent(session.RoomRoot, false);
            if (kind == EnemyKind.Podador)
            {
                float halfAngle = Mathf.Acos(.25f) * Mathf.Rad2Deg;
                Vector2 previous = Position + (Vector2)(Quaternion.Euler(0, 0, -halfAngle) * direction) * 1.4f;
                session.Visuals.Line("Límite corte", telegraph.transform, Position, previous, .055f, StageVisuals.Danger, 2);
                for (int i = 1; i <= 16; i++)
                {
                    Vector2 next = Position + (Vector2)(Quaternion.Euler(0, 0, Mathf.Lerp(-halfAngle, halfAngle, i / 16f)) * direction) * 1.4f;
                    session.Visuals.Line("Arco anunciado", telegraph.transform, previous, next, .065f, StageVisuals.Danger, 2); previous = next;
                }
                session.Visuals.Line("Límite corte", telegraph.transform, previous, Position, .055f, StageVisuals.Danger, 2);
            }
            else if (kind == EnemyKind.Corredor)
                session.Visuals.Line("Aviso carga fija", telegraph.transform, Position, Position + direction * 5f, Radius * 2, new Color(1, .34f, .29f, .3f), 2);
            else for (int i = -1; i <= 1; i++)
            {
                Vector2 d = Quaternion.Euler(0, 0, i * 15) * direction;
                session.Visuals.Line("Trayectoria anunciada", telegraph.transform, Position, Position + d * 3f, .035f, StageVisuals.Danger, 2);
            }
        }
        void Execute()
        {
            ClearTelegraph();
            if (kind == EnemyKind.Corredor) { state = 2; dashRemaining = .62f; return; }
            if (kind == EnemyKind.Podador)
            {
                Vector2 delta = session.Player.Position - Position;
                if (delta.magnitude <= 1.4f + session.Player.Radius &&
                    (delta.magnitude <= session.Player.Radius || Vector2.Dot(delta.normalized, lockedDirection) >= .25f) &&
                    StagePhysics.Visible(Position, session.Player.Position, hits))
                    session.Player.Hit(new HitInfo(session.NextExecution(), Team.Enemy, HitSource.EnemyMelee, session.Config.enemyDamage));
                session.FlashRing(Position, 1.4f, StageVisuals.Danger);
            }
            else for (int i = -1; i <= 1; i++)
            {
                Vector2 direction = Quaternion.Euler(0, 0, i * 15) * lockedDirection;
                session.SpawnShot(Position, direction, StageRules.U(session.Config.enemyShotSpeed), 14,
                    new HitInfo(session.NextExecution(), Team.Enemy, HitSource.EnemyProjectile, session.Config.enemyDamage));
            }
            state = 0; recovery = kind == EnemyKind.Podador ? 1.1f : 1.8f;
        }
        public void ApplyFrost() { if (Alive) { Status.Frost(); frostMarker.SetActive(true); } }
        public void ApplyResin() { if (Alive) { Status.Resin(); resinMarker.SetActive(true); } }
        public void Mark() { if (Alive) { sparkMark.Apply(); sparkMarker.SetActive(true); } }
        public bool TryConsumeMark(bool secondaryAvailable)
        {
            bool consumed = sparkMark.TryConsume(secondaryAvailable);
            if (consumed) sparkMarker.SetActive(false);
            return consumed;
        }
        public void Damage(float amount)
        {
            if (!Alive) return;
            Health = Mathf.Max(0, Health - amount);
            healthFill.transform.localScale = new Vector3(.8f * Health / maximum, .07f, 1);
            if (Alive) return;
            ClearTelegraph(); GetComponent<Collider2D>().enabled = false;
            session.EnemyKilled(this); gameObject.SetActive(false);
        }
        internal ArcEnemyCheckpoint CaptureArcState() => behaviour ? null : new ArcEnemyCheckpoint
        {
            kind = (int)kind, position = Position, lockedDirection = lockedDirection, health = Health, state = state,
            timer = timer, recovery = recovery, dashRemaining = dashRemaining, clock = clock, burn = burn,
            burnTick = burnTick, frost = Status.FrostRemaining, resin = Status.ResinRemaining, mark = sparkMark.Remaining
        };

        internal void RestoreArcState(ArcEnemyCheckpoint data)
        {
            body.position = data.position;
            Damage(maximum - Mathf.Clamp(data.health, 0, maximum));
            if (!Alive) return;
            lockedDirection = data.lockedDirection;
            state = data.state;
            if (state == 1) BeginAttack(lockedDirection);
            timer = data.timer;
            recovery = data.recovery;
            dashRemaining = data.dashRemaining;
            clock = data.clock;
            burn = data.burn;
            burnTick = data.burnTick;
            Status.RestoreTimers(data.frost, data.resin);
            sparkMark.Restore(data.mark);
            sparkMarker.SetActive(Marked);
            frostMarker.SetActive(Frosted);
            resinMarker.SetActive(Status.ResinRemaining > 0);
        }

        public void ClearTelegraph() { if (telegraph) { Destroy(telegraph); telegraph = null; } }
    }
}
