using System;
using UnityEngine;

namespace NoSpark.StageA
{
    // Shared catalog. Explicit cases: unknown pieces fail rather than becoming Halo or Paso.
    public readonly struct ShapeSpec
    {
        public readonly float Damage, Cost, Cooldown, Range, Speed;
        public ShapeSpec(float damage, float cost, float cooldown, float range, float speed = 0)
        { Damage = damage; Cost = cost; Cooldown = cooldown; Range = range; Speed = speed; }
    }
    public static class AbilityCatalog
    {
        public static readonly TriggerKind[] Triggers = { TriggerKind.Manual, TriggerKind.Paso, TriggerKind.Aguja };
        public static readonly ShapeKind[] Shapes = { ShapeKind.Dardo, ShapeKind.Halo, ShapeKind.Abanico, ShapeKind.Lanza };
        public static readonly EffectKind[] Effects = { EffectKind.Chispa, EffectKind.Escarcha, EffectKind.Resina, EffectKind.Neutro };
        public static bool IsLivingShape(int value) => value==(int)ShapeKind.Semilla || value==(int)ShapeKind.Retorno;
        public static ShapeSpec Shape(ShapeKind shape)
        {
            switch (shape)
            {
                case ShapeKind.Dardo: return new ShapeSpec(20, 12, .8f, 300, 320);
                case ShapeKind.Halo: return new ShapeSpec(16, 20, 2, 60);
                case ShapeKind.Abanico: return new ShapeSpec(10, 18, 1, 220, 320);
                case ShapeKind.Lanza: return new ShapeSpec(18, 20, 1.5f, 260);
                case ShapeKind.Semilla: return new ShapeSpec(6, 22, 3, 240, 320);
                case ShapeKind.Retorno: return new ShapeSpec(12, 18, 1.5f, 180, 260);
                case ShapeKind.Satelites: return new ShapeSpec(8,24,3,40);
                default: throw new ArgumentOutOfRangeException(nameof(shape));
            }
        }
        public static float TriggerCooldown(TriggerKind trigger)
        {
            switch (trigger)
            {
                case TriggerKind.Manual: return .8f;
                case TriggerKind.Paso: return 1.5f;
                case TriggerKind.Aguja: return 1.2f;
                case TriggerKind.Ritmo: return 1.5f;
                case TriggerKind.Cercania: return 2.5f;
                default: throw new ArgumentOutOfRangeException(nameof(trigger));
            }
        }
        public static float Supplement(EffectKind effect)
        {
            switch (effect)
            {
                case EffectKind.Neutro: return 0;
                case EffectKind.Chispa: return 6;
                case EffectKind.Escarcha: return 4;
                case EffectKind.Resina: return 3;
                case EffectKind.Brasa: return 4;
                case EffectKind.Impulso: return 4;
                case EffectKind.Eco: return 6;
                default: throw new ArgumentOutOfRangeException(nameof(effect));
            }
        }
        // Stable save/catalog IDs are independent of localized labels and enum ordering.
        public static string TriggerId(TriggerKind kind)
        {
            switch (kind)
            {
                case TriggerKind.Manual: return "trigger.manual";
                case TriggerKind.Paso: return "trigger.paso";
                case TriggerKind.Aguja: return "trigger.aguja";
                case TriggerKind.Ritmo: return "trigger.ritmo";
                case TriggerKind.Cercania: return "trigger.cercania";
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }
        public static string ShapeId(ShapeKind kind)
        {
            switch (kind)
            {
                case ShapeKind.Dardo: return "shape.dardo";
                case ShapeKind.Halo: return "shape.halo";
                case ShapeKind.Abanico: return "shape.abanico";
                case ShapeKind.Lanza: return "shape.lanza";
                case ShapeKind.Semilla: return "shape.semilla";
                case ShapeKind.Retorno: return "shape.retorno";
                case ShapeKind.Satelites: return "shape.satelites";
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }
        public static string EffectId(EffectKind kind)
        {
            switch (kind)
            {
                case EffectKind.Neutro: return "effect.neutral";
                case EffectKind.Chispa: return "effect.chispa";
                case EffectKind.Escarcha: return "effect.escarcha";
                case EffectKind.Resina: return "effect.resina";
                case EffectKind.Brasa: return "effect.brasa";
                case EffectKind.Impulso: return "effect.impulso";
                case EffectKind.Eco: return "effect.eco";
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }
        public static Color ColorFor(EffectKind effect)
        {
            switch (effect)
            {
                case EffectKind.Chispa: return StageVisuals.Cyan;
                case EffectKind.Escarcha: return StageVisuals.Frost;
                case EffectKind.Brasa: return new Color(1,.42f,.16f);
                case EffectKind.Resina: return new Color(.64f, .86f, .32f);
                case EffectKind.Impulso: return new Color(.9f,.78f,.5f);
                default: return StageVisuals.Amber;
            }
        }
    }
}
