using UnityEngine;

namespace NoSpark.StageA
{
    [CreateAssetMenu(menuName = "NO SPARK IS YOURS/Etapa A/Parámetros")]
    public sealed class StageAConfig : ScriptableObject
    {
        [Header("GDD 1.1, apartado 4.1. Unidades de diseño en píxeles")]
        public float integrity = 100;
        public float moveSpeed = 150;
        public float needleDamage = 8;
        public float needleInterval = .25f;
        public float needleSpeed = 420;
        public float needleRange = 330;
        public float dodgeDuration = .18f;
        public float dodgeDistance = 48;
        public float dodgeInvulnerability = .12f;
        public float dodgeCooldown = 1.1f;
        public float channelCapacity = 50;
        public float channelRegen = 8;
        [Header("Parámetros iniciales de enemigos de ensayo; balance pendiente")]
        public float podadorHealth = 56;
        public float artilleroHealth = 48;
        public float corredorHealth = 64;
        public float enemyDamage = 10;
        public float enemyShotSpeed = 100;
        [Header("Canales iniciales; configurables en la entrada segura")]
        public TriggerKind triggerA = TriggerKind.Manual;
        public ShapeKind shapeA = ShapeKind.Dardo;
        public TriggerKind triggerB = TriggerKind.Paso;
        public ShapeKind shapeB = ShapeKind.Halo;
        [Header("Extensión opcional B1; null conserva el ensayo A")]
        public ComparisonScenario comparison;
        public EffectKind effectA = EffectKind.Chispa;
        public EffectKind effectB = EffectKind.Escarcha;
    }
}
