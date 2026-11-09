using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.StageA
{
    public sealed partial class StageASession
    {
        struct EchoRepeat
        {
            public float Due, Damage;
        }
        struct EchoPulse
        {
            public Vector2 Origin;
            public float Due;
        }

        readonly Dictionary<EnemyActor, EchoRepeat> repeats = new Dictionary<EnemyActor, EchoRepeat>();
        readonly List<EchoPulse> echoPulses = new List<EchoPulse>();
        readonly List<ReactionShield> shields = new List<ReactionShield>();
        readonly Queue<float> absorptionTimes = new Queue<float>();

        void TickDelayedReactions()
        {
            // Enemy order is stable. A dead source cannot launch a delayed repeat.
            foreach (var enemy in enemies)
            {
                if (!repeats.TryGetValue(enemy, out var echo) || enemy.Alive && echo.Due > Elapsed + .00001f)
                    continue;
                repeats.Remove(enemy);
                if (enemy.Alive) enemy.Damage(echo.Damage);
            }
            for (int i = 0; i < echoPulses.Count;)
            {
                var pulse = echoPulses[i];
                if (pulse.Due > Elapsed + .00001f) { i++; continue; }
                echoPulses.RemoveAt(i);
                FlashRing(pulse.Origin, StageRules.U(30), StageVisuals.Cyan);
                foreach (var enemy in enemies)
                    if (enemy.Alive && Vector2.Distance(enemy.Position, pulse.Origin) <= StageRules.U(30) + enemy.Radius)
                        enemy.Damage(8);
            }
            for (int i = shields.Count - 1; i >= 0; i--)
            {
                if (shields[i] && shields[i].Remaining > 0 && shields[i].Expires > Elapsed) continue;
                if (shields[i]) Destroy(shields[i].gameObject);
                shields.RemoveAt(i);
            }
            while (absorptionTimes.Count > 0 && Elapsed - absorptionTimes.Peek() >= 1)
                absorptionTimes.Dequeue();
        }

        void ClearReactions()
        {
            repeats.Clear();
            echoPulses.Clear();
            foreach (var shield in shields) if (shield) Destroy(shield.gameObject);
            shields.Clear();
            absorptionTimes.Clear();
        }

        internal bool CanAbsorb(ReactionShield shield) =>
            shield && shield.Remaining > 0 && shield.Expires > Elapsed && absorptionTimes.Count < 2;

        internal bool TryAbsorb(ReactionShield shield)
        {
            if (!CanAbsorb(shield)) return false;
            absorptionTimes.Enqueue(Elapsed);
            shield.Consume();
            return true;
        }

        void MakeShield(Vector2 origin, int pixels, int capacity, string name)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(RoomRoot, false);
            obj.transform.position = origin;
            var shield = obj.AddComponent<ReactionShield>();
            shield.Initialize(StageRules.U(pixels), capacity, Elapsed + 1.5f);
            shields.Add(shield);
            Visuals.Ring(name, obj.transform, Vector2.zero, StageRules.U(pixels), .055f, StageVisuals.Cyan, 5, 8);
        }

        bool TryResolveReaction(EnemyActor target, HitInfo hit, Vector2 origin)
        {
            if (history.Reacted(hit.Execution, target.SpawnIndex)) return false;
            Vector2 attackOrigin = hit.HasOrigin ? hit.Origin : Player.Position;
            if (hit.Effect == EffectKind.Brasa && target.Status.FrostRemaining > 0 ||
                hit.Effect == EffectKind.Escarcha && target.Burning)
            {
                target.Status.ConsumeFrost();
                target.ConsumeBurn();
                MakeShield(origin, 35, 3, "Velo térmico");
            }
            else if (hit.Effect == EffectKind.Brasa && target.Status.ResinRemaining > 0)
            {
                target.Status.ConsumeResin();
                FlashRing(origin, StageRules.U(35), StageVisuals.Amber);
                foreach (var enemy in enemies)
                {
                    if (!enemy.Alive || Vector2.Distance(enemy.Position, origin) > StageRules.U(35) + enemy.Radius)
                        continue;
                    enemy.Damage(8);
                    ApplyImpulse(enemy, origin, 16, false, 0);
                }
            }
            else if (hit.Effect == EffectKind.Chispa && target.Status.ResinRemaining > 0)
            {
                var secondary = NearestEnemy(target, origin, StageRules.U(80));
                if (!target.Status.TryBridge(hit.Effect, secondary != null, false)) return false;
                bridges.Add(new BridgeLink(this, target, secondary, hit.Execution));
                Notify("Puente conductor · ralentización compartida.");
            }
            else if (hit.Effect == EffectKind.Impulso && target.Status.FrostRemaining > 0)
            {
                target.Status.ConsumeFrost();
                target.Damage(8);
                ApplyImpulse(target, attackOrigin, 48, true, 2);
            }
            else if (hit.Effect == EffectKind.Impulso && repeats.Remove(target))
            {
                ApplyImpulse(target, attackOrigin);
                echoPulses.Add(new EchoPulse { Origin = origin, Due = Elapsed + .6f });
            }
            else if (hit.Effect == EffectKind.Eco && target.Status.FrostRemaining > 0)
            {
                target.Status.ConsumeFrost();
                MakeShield(origin, 18, 1, "Cristal de eco");
            }
            else return false;

            history.RecordReaction(hit.Execution, target.SpawnIndex);
            return true;
        }

        void ScheduleEcho(EnemyActor target, float eligibleDamage)
        {
            repeats[target] = new EchoRepeat { Damage = .3f * eligibleDamage, Due = Elapsed + .6f };
        }
    }
}
