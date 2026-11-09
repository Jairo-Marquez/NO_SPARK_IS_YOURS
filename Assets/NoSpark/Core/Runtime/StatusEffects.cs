using System;
using System.Collections.Generic;

namespace NoSpark.StageA
{
    // Timers advance only on simulation steps; stronger slows replace, never add.
    public sealed class StatusEffects
    {
        public float FrostRemaining { get; private set; }
        public float ResinRemaining { get; private set; }
        public bool EnvironmentalFrost;
        public bool BridgeActive { get; set; }
        public float Slow => BridgeActive ? .30f : (FrostRemaining > 0 || EnvironmentalFrost) ? .25f : ResinRemaining > 0 ? .15f : 0;
        internal void RestoreTimers(float frost, float resin) { FrostRemaining = frost; ResinRemaining = resin; }
        public void ConsumeFrost() => FrostRemaining = 0;
        public void ConsumeResin() => ResinRemaining = 0;
        public void Frost() { FrostRemaining = 2; }
        public void Resin() { ResinRemaining = 4; }
        public void Tick(float dt)
        { FrostRemaining = Math.Max(0, FrostRemaining - dt); ResinRemaining = Math.Max(0, ResinRemaining - dt); }
        public bool TryBridge(EffectKind incoming, bool secondaryAlive, bool alreadyReacted)
        {
            if (incoming != EffectKind.Chispa || ResinRemaining <= 0 || !secondaryAlive || alreadyReacted) return false;
            ResinRemaining = 0; return true;
        }
    }

    public sealed class ExecutionHistory
    {
        readonly HashSet<long> needles = new HashSet<long>();
        readonly Dictionary<long, HashSet<int>> reactions = new Dictionary<long, HashSet<int>>();
        public bool FirstNeedleContact(HitInfo hit) => hit.DirectPlayer && hit.Source == HitSource.Needle && needles.Add(hit.Execution);
        public bool Reacted(long execution, int target) => reactions.TryGetValue(execution, out var set) && set.Contains(target);
        public void RecordReaction(long execution, int target)
        {
            if (!reactions.TryGetValue(execution, out var set)) { set = new HashSet<int>(); reactions.Add(execution, set); }
            set.Add(target);
        }
        internal long[] CaptureNeedles() => new List<long>(needles).ToArray();
        internal void RestoreNeedles(long[] executionIds)
        {
            Clear();
            foreach (long id in executionIds) needles.Add(id);
        }
        public void Clear() { needles.Clear(); reactions.Clear(); }
    }

    public enum ValvePhase { Off, Ready, Active, Cooling }
    public sealed class ResinValveState
    {
        readonly HashSet<long> executions = new HashSet<long>();
        public ValvePhase Phase { get; private set; }
        public float Remaining { get; private set; }
        public void Reset(bool enabled) { Phase = enabled ? ValvePhase.Ready : ValvePhase.Off; Remaining = 0; executions.Clear(); }
        public bool TryHit(HitInfo hit)
        {
            if (Phase != ValvePhase.Ready || !hit.CanCharge || !executions.Add(hit.Execution)) return false;
            Phase = ValvePhase.Active; Remaining = 4; return true;
        }
        public void Tick(float dt)
        {
            if (Phase != ValvePhase.Active && Phase != ValvePhase.Cooling) return;
            Remaining = Math.Max(0, Remaining - dt);
            if (Remaining > .00001f) return;
            if (Phase == ValvePhase.Active) { Phase = ValvePhase.Cooling; Remaining = 4; }
            else Phase = ValvePhase.Ready;
        }
    }
}
