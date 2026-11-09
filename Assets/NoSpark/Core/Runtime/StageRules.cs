using System;
using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.StageA
{
    public enum TriggerKind { Manual = 0, Paso = 1, Aguja = 2, Ritmo = 3, Cercania = 4 }
    public enum ShapeKind { Dardo = 0, Halo = 1, Abanico = 2, Lanza = 3, Semilla = 4, Retorno = 5, Satelites = 6 }
    public enum EffectKind { Neutro = 0, Chispa = 1, Escarcha = 2, Resina = 3, Brasa = 4, Impulso = 5, Eco = 6 }
    public enum LayoutKind { Cruce, Borde }
    public enum Team { Player, Enemy, Environment }
    public enum HitSource { Needle, Channel, EnemyProjectile, EnemyMelee, SparkDischarge, Arc, EnvironmentPulse, ShapeDamage, EchoCopy }
    public enum EnemyKind { Podador, Artillero, Corredor, Sembrador, Nido, Jardinero, Brote, Remachador, Escudero, Prensa, Campana, BombaMadre, Centinela, Registrador, Archivista, Quietud }
    public enum TrialPhase { Entry, Combat, Workshop, Cleared, Defeated, Finished }

    public static class StageRules
    {
        public const float PixelsPerUnit = 32f;
        public static float U(float pixels) => pixels / PixelsPerUnit;
        public static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude < .00001f ? 0 : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }
    }

    public readonly struct HitInfo
    {
        public readonly long Execution;
        public readonly Team Faction;
        public readonly HitSource Source;
        public readonly EffectKind Effect;
        public readonly float Damage;
        public readonly int ChannelIndex; // -1 for basic attacks/environment; 0/1 for channel A/B.
        public readonly ShapeKind Shape;
        public readonly bool DonatedDevice;
        public readonly Vector2 Origin;public readonly bool HasOrigin;
        public HitInfo(long execution, Team team, HitSource source, float damage, EffectKind effect = EffectKind.Neutro,
            int channelIndex = -1, ShapeKind shape = ShapeKind.Dardo, bool donatedDevice = false, Vector2? origin = null)
        { Origin=origin??Vector2.zero;HasOrigin=origin.HasValue; DonatedDevice=donatedDevice; Execution = execution; Faction = team; Source = source; Damage = damage; Effect = effect; ChannelIndex = channelIndex; Shape = shape; }
        public bool DirectPlayer => Faction == Team.Player && (Source == HitSource.Needle || Source == HitSource.Channel);
        public bool CanCharge => (Faction == Team.Player && (Source == HitSource.Needle || Source == HitSource.Channel)) ||
            (Faction == Team.Enemy && Source == HitSource.EnemyProjectile);
    }

    // Pure rule objects: no frame clock, scene lookup, coroutines or global state.
    public sealed class ChannelState
    {
        public TriggerKind Trigger;
        public ShapeKind Shape;
        public EffectKind Effect;
        public bool Sealed { get; internal set; }
        public float Capacity { get; }
        public float Regen { get; }
        public float Charge { get; private set; }
        public float Remaining { get; private set; }
        public EffectKind EffectiveEffect => Sealed ? EffectKind.Neutro : Effect;
        public float Cost => AbilityCatalog.Shape(Shape).Cost + AbilityCatalog.Supplement(EffectiveEffect);
        public float Cooldown => Math.Max(AbilityCatalog.TriggerCooldown(Trigger), AbilityCatalog.Shape(Shape).Cooldown);
        public ChannelState(TriggerKind trigger, ShapeKind shape, EffectKind effect, float capacity = 50, float regen = 8)
        { Trigger = trigger; Shape = shape; Effect = effect; Capacity = capacity; Regen = regen; Restore(); }
        public void Tick(float dt)
        { Charge = Math.Min(Capacity, Charge + Regen * dt); Remaining = Math.Max(0, Remaining - dt); }
        public bool TrySpend()
        {
            if (Remaining > .00001f || Charge + .00001f < Cost) return false;
            Charge -= Cost; Remaining = Cooldown; return true;
        }
        public void Restore() { Charge = Capacity; Remaining = 0; }
        public void RestoreCharge(float charge,float remaining) { Charge=Math.Max(0,Math.Min(Capacity,charge));Remaining=Math.Max(0,remaining); }
    }

    public sealed class IntegrityState
    {
        public float Maximum { get; }
        public float Value { get; private set; }
        public float Protection { get; private set; }
        public IntegrityState(float maximum) { Maximum = maximum; Value = maximum; }
        public void Tick(float dt) { Protection = Math.Max(0, Protection - dt); }
        public void Heal(float amount) { if(Value>0 && amount>0 && !float.IsNaN(amount)) Value=Math.Min(Maximum,Value+amount); }
        public void RestoreValue(float value,float protection=0) { Value=Math.Max(0,Math.Min(Maximum,value));Protection=Math.Max(0,protection); }
        public bool TryDamage(float amount, bool dodgeInvulnerable = false)
        {
            if (dodgeInvulnerable || Protection > .00001f || Value <= 0 || amount <= 0 || float.IsNaN(amount)) return false;
            Value = Math.Max(0, Value - Math.Min(25, amount)); Protection = .65f; return true;
        }
    }

    public sealed class SparkMarkState
    {
        public float Remaining { get; private set; }
        public bool Active => Remaining > .00001f;
        public void Apply() { Remaining = 3; }
        internal void Restore(float remaining) => Remaining = remaining;
        public void Tick(float dt) { Remaining = Math.Max(0, Remaining - dt); }
        public bool TryConsume(bool secondaryAvailable)
        {
            if (!Active || !secondaryAvailable) return false;
            Remaining = 0; return true;
        }
    }

    public sealed class DonationState
    {
        public int SourceChannel { get; private set; } = -1;
        public bool Active => SourceChannel >= 0;
        public LayoutKind Layout { get; private set; }
        public bool RevisionUsed { get; private set; }

        public EffectKind Law { get; private set; } = EffectKind.Neutro;
        // Compatibility entry point: old A scene, editor and tests retain the same contract.
        public bool TryConfirm(bool donateSpark, LayoutKind layout, ChannelState[] channels, bool workshop, out string error)
            => TryConfirm(donateSpark ? EffectKind.Chispa : EffectKind.Neutro, layout, channels, workshop, out error);

        public bool TryConfirm(EffectKind law, LayoutKind layout, ChannelState[] channels, bool workshop, out string error)
        {
            error = null;
            if (channels == null || channels.Length == 0 ||
                (law != EffectKind.Neutro && law != EffectKind.Chispa && law != EffectKind.Resina && law != EffectKind.Brasa && law != EffectKind.Escarcha && law != EffectKind.Impulso && law != EffectKind.Eco) ||
                (layout != LayoutKind.Cruce && layout != LayoutKind.Borde))
            { error = "Cesión o trazado inválido."; return false; }
            int target = -1;
            if (law != EffectKind.Neutro)
            {
                // Keep the original slot when it still contains the reserved effect.
                if (SourceChannel >= 0 && SourceChannel < channels.Length && channels[SourceChannel].Effect == law)
                    target = SourceChannel;
                else for (int i = 0; i < channels.Length; i++)
                    if (channels[i].Effect == law && !channels[i].Sealed) { target = i; break; }
                if (target < 0) { error = "No hay " + law + " equipada. No se modificó la configuración."; return false; }
            }
            bool changed = law != Law || target != SourceChannel || (target >= 0 && layout != Layout);
            if (changed && workshop && RevisionUsed)
            { error = "La revisión del taller ya se utilizó."; return false; }
            // Atomic: do not mutate slots, law or revision before every validation passes.
            foreach (var channel in channels) channel.Sealed = false;
            SourceChannel = target; Law = law;
            if (target >= 0) channels[target].Sealed = true;
            if (changed) { Layout = layout; if (workshop) RevisionUsed = true; }
            return true;
        }
        public bool Restore(EffectKind law, LayoutKind layout, bool revision, ChannelState[] channels,int source=-1)
        {
            if(source>=0){if(channels==null || source>=channels.Length || channels[source].Effect!=law)return false;SourceChannel=source;}
            if(!TryConfirm(law,layout,channels,false,out _))return false;RevisionUsed=revision;return true;
        }
        public void Recover(ChannelState[] channels)
        { foreach (var channel in channels) channel.Sealed = false; SourceChannel = -1; Law = EffectKind.Neutro; }
    }

    public enum ConductorPhase { Off, Charging, Warning, Cooling }
    public sealed class ConductorCharge
    {
        readonly HashSet<long> executions = new HashSet<long>();
        public ConductorPhase Phase { get; private set; }
        public int Count { get; private set; }
        public float Remaining { get; private set; }
        internal long[] CaptureExecutions() => new List<long>(executions).ToArray();
        internal void RestoreArcState(ArcPairCheckpoint data)
        {
            Phase = (ConductorPhase)data.phase;
            Count = data.count;
            Remaining = data.remaining;
            executions.Clear();
            foreach (long id in data.executions) executions.Add(id);
        }
        public void Reset(bool enabled)
        { Phase = enabled ? ConductorPhase.Charging : ConductorPhase.Off; Count = 0; Remaining = 0; executions.Clear(); }
        public bool TryHit(HitInfo hit)
        {
            if (Phase != ConductorPhase.Charging || !hit.CanCharge || !executions.Add(hit.Execution)) return false;
            Count++;
            if (Count == 3) { Phase = ConductorPhase.Warning; Remaining = .8f; }
            return true;
        }
        public bool Tick(float dt)
        {
            if (Phase != ConductorPhase.Warning && Phase != ConductorPhase.Cooling) return false;
            Remaining -= dt;
            if (Remaining > .00001f) return false;
            if (Phase == ConductorPhase.Warning)
            { Phase = ConductorPhase.Cooling; Remaining = 2.5f; Count = 0; return true; }
            Phase = ConductorPhase.Charging; Remaining = 0; return false;
        }
    }
}
