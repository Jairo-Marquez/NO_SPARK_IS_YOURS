using System;
using UnityEngine;

namespace NoSpark.StageA
{
    // Versioned checkpoint for rooms composed only of the original actors, shots and conductors.
    [Serializable]
    public sealed class ArcCombatCheckpoint
    {
        public int version = 1;
        public long execution;
        public float roomStarted, enemyDamage, networkDamage, suppression;
        public int arcs, jumps, impacts, kills;
        public ArcPlayerCheckpoint player;
        public ArcEnemyCheckpoint[] enemies;
        public ArcShotCheckpoint[] shots;
        public ArcPairCheckpoint[] pairs;
        public long[] needleExecutions;

        public bool Valid(float elapsed)
        {
            if (version != 1 || execution < 0 || execution >= long.MaxValue - 1 ||
                !NonNegative(roomStarted) || roomStarted > elapsed || !NonNegative(enemyDamage) ||
                !NonNegative(networkDamage) || !NonNegative(suppression) ||
                arcs < 0 || jumps < 0 || impacts < 0 || kills < 0 || player == null || !player.Valid() ||
                enemies == null || enemies.Length != 3 || shots == null || shots.Length > 256 ||
                pairs == null || pairs.Length != 2 || !ExecutionsValid(needleExecutions, execution)) return false;
            foreach (var enemy in enemies) if (enemy == null || !enemy.Valid()) return false;
            foreach (var pair in pairs) if (pair == null || !pair.Valid(execution)) return false;
            foreach (var shot in shots) if (shot == null || !shot.Valid(execution)) return false;
            return true;
        }

        internal static bool NonNegative(float value) => value >= 0 && !float.IsInfinity(value);
        internal static bool Inside(Vector2 point) => Mathf.Abs(point.x) <= 10 && Mathf.Abs(point.y) <= 4;
        internal static bool Direction(Vector2 value) => value.sqrMagnitude > .9f && value.sqrMagnitude < 1.1f;
        internal static bool ExecutionsValid(long[] ids, long maximum)
        {
            if (ids == null || ids.Length > 100000) return false;
            foreach (long id in ids) if (id <= 0 || id > maximum) return false;
            return true;
        }
    }

    [Serializable] public sealed class ArcPlayerCheckpoint
    {
        public Vector2 position, aim, dashDirection;
        public float dash, needle;
        public int rhythmA, rhythmB;
        public string[] damageHistory;

        internal bool Valid() => ArcCombatCheckpoint.Inside(position) && ArcCombatCheckpoint.Direction(aim) &&
            ArcCombatCheckpoint.NonNegative(dash) && dash <= 1 &&
            (dash == 0 || ArcCombatCheckpoint.Direction(dashDirection)) &&
            ArcCombatCheckpoint.NonNegative(needle) && rhythmA >= 0 && rhythmA <= 4 && rhythmB >= 0 && rhythmB <= 4 &&
            damageHistory != null && damageHistory.Length <= 3;
    }

    [Serializable] public sealed class ArcEnemyCheckpoint
    {
        public Vector2 position, lockedDirection;
        public float health, timer, recovery, dashRemaining, clock, burn, burnTick, frost, resin, mark;
        public int kind, state;

        internal bool Valid() => ArcCombatCheckpoint.Inside(position) && ArcCombatCheckpoint.NonNegative(health) &&
            kind >= 0 && kind <= 2 && state >= 0 && state <= 2 &&
            (state == 0 || ArcCombatCheckpoint.Direction(lockedDirection)) &&
            !float.IsNaN(timer) && !float.IsInfinity(timer) && !float.IsNaN(recovery) && !float.IsInfinity(recovery) &&
            !float.IsNaN(dashRemaining) && !float.IsInfinity(dashRemaining) && ArcCombatCheckpoint.NonNegative(clock) &&
            ArcCombatCheckpoint.NonNegative(burn) && ArcCombatCheckpoint.NonNegative(burnTick) &&
            ArcCombatCheckpoint.NonNegative(frost) && ArcCombatCheckpoint.NonNegative(resin) && ArcCombatCheckpoint.NonNegative(mark);
    }

    [Serializable] public sealed class ArcPairCheckpoint
    {
        public int phase, count;
        public float remaining, flash;
        public bool warningStarted;
        public long[] executions;

        internal bool Valid(long maximum)
        {
            if (phase < (int)ConductorPhase.Charging || phase > (int)ConductorPhase.Cooling ||
                !ArcCombatCheckpoint.NonNegative(remaining) || !ArcCombatCheckpoint.NonNegative(flash) ||
                !ArcCombatCheckpoint.ExecutionsValid(executions, maximum)) return false;
            if (phase == (int)ConductorPhase.Warning) return count == 3 && remaining > 0 && remaining <= .8f;
            if (warningStarted) return false;
            return phase == (int)ConductorPhase.Cooling
                ? count == 0 && remaining > 0 && remaining <= 2.5f
                : count >= 0 && count < 3 && remaining == 0;
        }
    }

    [Serializable] public sealed class ArcShotCheckpoint
    {
        public Vector2 position, direction, origin;
        public float speed, remaining, damage;
        public long execution;
        public int team, source, effect, channel, shape;
        public bool donated, hasOrigin;

        internal bool Valid(long maximum) => ArcCombatCheckpoint.Inside(position) &&
            ArcCombatCheckpoint.Direction(direction) && ArcCombatCheckpoint.NonNegative(speed) && speed > 0 &&
            ArcCombatCheckpoint.NonNegative(remaining) && remaining > 0 && ArcCombatCheckpoint.NonNegative(damage) &&
            execution > 0 && execution <= maximum && (team == (int)Team.Player || team == (int)Team.Enemy) &&
            source >= 0 && source <= (int)HitSource.EchoCopy && effect >= 0 && effect <= (int)EffectKind.Eco &&
            channel >= -1 && channel < 2 && shape >= 0 && shape <= (int)ShapeKind.Satelites &&
            (!hasOrigin || ArcCombatCheckpoint.Inside(origin));

        internal HitInfo Hit() => new HitInfo(execution, (Team)team, (HitSource)source, damage, (EffectKind)effect,
            channel, (ShapeKind)shape, donated, hasOrigin ? origin : (Vector2?)null);
    }
}
