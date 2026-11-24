using System;

namespace NoSpark.Renacimiento
{
    public sealed class BellowsWork : IHeartReceiver
    {
        public string Id => "Fuelle";
        public bool Available { get; set; } = true;
        public WorkPhase Phase { get; private set; }
        public bool Busy => Phase != WorkPhase.Ready;
        public float Remaining { get; private set; }
        public bool Begin() { if (!Available || Busy) return false; Phase = WorkPhase.Warning; Remaining = .35f; return true; }
        public void Cancel() { Phase = WorkPhase.Ready; Remaining = 0; }
        // Returns only actual working time, including a warning/working boundary inside dt.
        public float Step(float dt)
        {
            if (!Available) { Cancel(); return 0; }
            if (Phase == WorkPhase.Ready) return 0;
            if (Phase == WorkPhase.Warning)
            {
                float warning = N.Min(dt, Remaining); dt -= warning; Remaining -= warning;
                if (Remaining > .00001f) return 0;
                Phase = WorkPhase.Working; Remaining = 1.4f;
            }
            float active = N.Min(dt, Remaining); Remaining = N.Max(0, Remaining - active);
            if (Remaining <= .00001f) Phase = WorkPhase.Ready;
            return active;
        }
    }

    public sealed class CartWork : IHeartReceiver
    {
        public string Id => "Carro";
        public bool Available { get; set; } = true;
        public WorkPhase Phase { get; private set; }
        public bool Busy => Phase != WorkPhase.Ready;
        public float Position { get; private set; }
        public float Destination { get; private set; } = 1;
        public const float TravelTime = 2.5f;
        public bool Begin() { if (!Available || Busy) return false; Phase = WorkPhase.Working; return true; }
        public void Cancel() { Phase = WorkPhase.Ready; }
        public void Step(float dt, Func<float, float, bool> canMove)
        {
            if (!Available) { Cancel(); return; }
            if (!Busy) return;
            float next = N.MoveTowards(Position, Destination, dt / TravelTime);
            if (!canMove(Position, next)) { Phase = WorkPhase.Blocked; return; }
            Phase = WorkPhase.Working; Position = next;
            if (N.Abs(Position - Destination) > .00001f) return;
            Position = Destination; Destination = 1 - Destination; Phase = WorkPhase.Ready;
        }
        // Attributed copy of CoverMotion.Swept/Overlaps (H13), not its reversal policy.
        public static Box Swept(V from, V to, V size)
        {
            V min = V.Min(from, to) - size * .5f, max = V.Max(from, to) + size * .5f;
            return Box.MinMaxRect(min.x, min.y, max.x, max.y);
        }
        public static bool Overlaps(Box rect, V center, float radius)
        {
            V closest = new V(N.Clamp(center.x, rect.xMin, rect.xMax), N.Clamp(center.y, rect.yMin, rect.yMax));
            return (closest - center).sqrMagnitude <= radius * radius;
        }
    }
}
