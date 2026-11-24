using System;

namespace NoSpark.Renacimiento
{
    public enum HeartLocation { Frame, ToReceiver, Receiver, ToFrame }
    public enum WorkPhase { Ready, Warning, Working, Blocked }

    public interface IHeartReceiver
    {
        string Id { get; }
        bool Available { get; }
        bool Busy { get; }
        bool Begin();
        void Cancel();
    }

    // New C-02 rule. No Unity clock, scene lookup, production session or save system.
    public sealed class HeartAuthority
    {
        public const float TransferTime = .25f, CooldownTime = 2f;
        public HeartLocation Location { get; private set; }
        public IHeartReceiver Host { get; private set; }
        public IHeartReceiver Reserved { get; private set; }
        public float Cooldown { get; private set; }
        public float TravelRemaining { get; private set; }
        public int Generation { get; private set; }
        public bool PulseAvailable => Location == HeartLocation.Frame;
        public bool PulseReady => PulseAvailable && Cooldown <= .00001f;
        public event Action<string, string> Changed;
        bool Reject(string action, string why) { Changed?.Invoke(action + ".rejected", why); return false; }

        public bool Transfer(IHeartReceiver target, bool validFromPlayer)
        {
            if (Location == HeartLocation.ToReceiver || Location == HeartLocation.ToFrame) return Reject("transfer", "en tránsito");
            if (!validFromPlayer || target == null || !target.Available || ReferenceEquals(target, Host)) return Reject("transfer", "destino inválido o ya anfitrión");
            Host?.Cancel(); Host = null; Reserved = target;
            Location = HeartLocation.ToReceiver; TravelRemaining = TransferTime;
            Changed?.Invoke("transfer.accepted", target.Id); return true;
        }
        public bool Recover()
        {
            if (Location == HeartLocation.Frame || Location == HeartLocation.ToFrame) return Reject("recover", "ya en bastidor o retorno");
            Host?.Cancel(); Host = null; Reserved = null;
            Location = HeartLocation.ToFrame; TravelRemaining = TransferTime;
            Changed?.Invoke("recover.accepted", "bastidor"); return true;
        }
        public bool Order(Action pulse)
        {
            if (Cooldown > .00001f) return Reject("order", "recarga compartida");
            if (Location == HeartLocation.Frame)
            {
                return TryPulse(pulse);
            }
            if (Location != HeartLocation.Receiver || Host == null || !Host.Available || Host.Busy || !Host.Begin()) return Reject("order", "tránsito, trabajo activo o receptor inválido");
            Cooldown = CooldownTime; Changed?.Invoke("order.accepted", Host.Id); return true;
        }
        // Diagnostic B changes only eligibility. It neither lends another heart nor cancels work.
        public bool TryPulse(Action pulse)
        {
            if (!PulseAvailable) return Reject("pulse", "pulso no disponible en esta ubicación/condición");
            if (Cooldown > .00001f) return Reject("pulse", "recarga compartida");
            Cooldown = CooldownTime;
            pulse?.Invoke();
            Changed?.Invoke("pulse.accepted", Location == HeartLocation.Frame ? "bastidor" : "prestado:" + Host.Id);
            return true;
        }
        public void Step(float dt, bool paused = false)
        {
            if (paused) return;
            if (dt < 0 || float.IsNaN(dt) || float.IsInfinity(dt)) throw new ArgumentOutOfRangeException(nameof(dt));
            Cooldown = Math.Max(0, Cooldown - dt);
            if ((Location == HeartLocation.Receiver && (Host == null || !Host.Available)) ||
                (Location == HeartLocation.ToReceiver && (Reserved == null || !Reserved.Available)))
            {
                Host?.Cancel(); Host = null; Reserved = null; Location = HeartLocation.ToFrame; TravelRemaining = TransferTime;
                Changed?.Invoke("receiver.invalid", "retorno seguro"); return;
            }
            if (Location != HeartLocation.ToReceiver && Location != HeartLocation.ToFrame) return;
            TravelRemaining = Math.Max(0, TravelRemaining - dt);
            if (TravelRemaining > .00001f) return;
            Host = Reserved; Reserved = null;
            Location = Host == null ? HeartLocation.Frame : HeartLocation.Receiver;
            Changed?.Invoke("arrival", Host == null ? "bastidor" : Host.Id);
        }
        // Called before teardown. No asynchronous arrival can survive a generation.
        public void Reset()
        {
            Host?.Cancel(); Reserved?.Cancel(); Host = Reserved = null;
            Location = HeartLocation.Frame; Cooldown = TravelRemaining = 0; Generation++;
            Changed?.Invoke("reset", Generation.ToString());
        }
    }
}
