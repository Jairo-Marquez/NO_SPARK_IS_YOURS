using UnityEngine;

namespace NoSpark.StageA
{
    public sealed class ProjectileActor : MonoBehaviour
    {
        StageASession session;
        SpriteRenderer sprite;
        readonly RaycastHit2D[] hits = new RaycastHit2D[64];
        Vector2 direction;
        float speed, remaining;
        HitInfo hit;
        public bool Active { get; private set; }
        public long Execution => hit.Execution;

        public void Launch(StageASession owner, Vector2 position, Vector2 aim, float velocity, float range, HitInfo info)
        {
            session = owner; transform.position = position; direction = aim.normalized; speed = velocity; remaining = range; hit = info;
            if (!sprite) sprite = session.Visuals.MakeSprite("Proyectil", transform, Vector2.zero, Vector2.one, Color.white, 20, true);
            sprite.color = info.Faction == Team.Enemy ? StageVisuals.Danger : AbilityCatalog.ColorFor(info.Effect);
            sprite.transform.localScale = info.Source == HitSource.Needle ? new Vector3(.22f, .08f, 1) : new Vector3(.23f, .23f, 1);
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg);
            Active = true; gameObject.SetActive(true);
        }
        public bool PredictContact(float dt, out Collider2D collision, out float time)
        {
            collision = null; time = float.PositiveInfinity;
            if (!Active) return false;
            float distance = Mathf.Min(speed * dt, remaining);
            Vector2 from = transform.position;
            int count = StagePhysics.Cast(from, .055f, direction, distance, hits, true);
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                Collider2D c = hits[i].collider;
                bool valid = c.GetComponent<SolidWall>() || session.CanAbsorb(c.GetComponent<ReactionShield>());
                var device=c.GetComponent<EnvironmentalDevice>();if(device && device.Enabled && hit.CanCharge)valid=true;
                var node = c.GetComponent<ConductorNode>();
                if (node && node.Pair.Enabled && hit.CanCharge) valid = true;
                var valve = c.GetComponent<ResinValve>();
                if (valve && valve.Enabled && hit.CanCharge) valid = true;
                var enemy = c.GetComponent<EnemyActor>();
                if (enemy && enemy.Alive && hit.Faction == Team.Player) valid = true;
                if (c.GetComponent<PlayerActor>() && hit.Faction == Team.Enemy) valid = true;
                if (valid && hits[i].distance < nearest) { nearest = hits[i].distance; collision = c; }
            }
            if (!collision) return false;
            time = nearest / speed; return true;
        }
        public void Advance(float dt)
        {
            if (!Active) return;
            float distance = Mathf.Min(speed * dt, remaining);
            Vector2 from=transform.position,to=from+direction*distance;
            foreach(var plate in session.EchoPlates)plate.Observe(from,to,direction,speed,remaining,hit);
            transform.position=to;remaining-=distance;
            if (remaining <= .00001f) Despawn();
        }
        public void ResolveContact(Collider2D collision)
        {
            if (session.TryAbsorb(collision.GetComponent<ReactionShield>())) { Despawn(); return; }
            var device=collision.GetComponent<EnvironmentalDevice>();if(device)device.Receive(hit);
            var enemy = collision.GetComponent<EnemyActor>();
            if (enemy) session.ResolveHit(enemy,new HitInfo(hit.Execution,hit.Faction,hit.Source,hit.Damage,hit.Effect,hit.ChannelIndex,hit.Shape,hit.DonatedDevice,(Vector2)transform.position-direction*.1f));
            var player = collision.GetComponent<PlayerActor>();
            if (player) player.Hit(hit);
            var node = collision.GetComponent<ConductorNode>();
            if (node) node.Pair.Receive(hit);
            var valve = collision.GetComponent<ResinValve>();
            if (valve) valve.Receive(hit);
            // Save provenance before returning this projectile to the pool; a triggered cast may reuse it.
            HitInfo original = hit;
            Despawn();
            session.OriginalNeedleContact(original);
        }
        internal ArcShotCheckpoint CaptureArcState() => new ArcShotCheckpoint
        {
            position = transform.position, direction = direction, origin = hit.Origin, speed = speed,
            remaining = remaining, damage = hit.Damage, execution = hit.Execution, team = (int)hit.Faction,
            source = (int)hit.Source, effect = (int)hit.Effect, channel = hit.ChannelIndex, shape = (int)hit.Shape,
            donated = hit.DonatedDevice, hasOrigin = hit.HasOrigin
        };

        public void Despawn() { Active = false; gameObject.SetActive(false); }
    }
}
