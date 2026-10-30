using UnityEngine;

namespace NoSpark.StageA
{
    // Terminal reaction: visual link plus movement penalty, no damage/event producer.
    public sealed class BridgeLink
    {
        readonly EnemyActor a, b;
        readonly SpriteRenderer line;
        public float Remaining { get; private set; } = 1.5f;
        public long Execution { get; }
        public int FirstTarget => a.SpawnIndex;
        public int SecondTarget => b.SpawnIndex;
        public BridgeLink(StageASession session, EnemyActor first, EnemyActor second, long execution)
        {
            a = first; b = second; Execution = execution;
            line = session.Visuals.Line("Puente conductor · 30% · 1,5 s", session.RoomRoot, a.Position, b.Position, .07f,
                AbilityCatalog.ColorFor(EffectKind.Resina), 14);
            Apply();
        }
        public bool Tick(float dt)
        {
            Remaining = Mathf.Max(0, Remaining - dt);
            if (Remaining <= .00001f || !a.Alive || !b.Alive) { Stop(); return false; }
            Apply(); return true;
        }
        void Apply()
        {
            a.Status.BridgeActive = b.Status.BridgeActive = true;
            Vector2 delta = b.Position - a.Position;
            line.transform.position = (a.Position + b.Position) * .5f;
            line.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            line.transform.localScale = new Vector3(delta.magnitude, .07f, 1);
        }
        public void Stop() { if (line) { line.gameObject.SetActive(false); Object.Destroy(line.gameObject); } }
    }
}
