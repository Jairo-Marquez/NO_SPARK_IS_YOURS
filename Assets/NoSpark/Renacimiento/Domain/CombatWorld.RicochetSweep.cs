using System;
using System.Collections.Generic;

namespace NoSpark.Renacimiento
{
    public interface IAdvancedRicochet
    {
        bool RicochetSweepEnabled { get; }
    }

    internal sealed class RicochetSweepVolley
    {
        internal bool Spent;
    }

    public sealed partial class CombatWorld
    {
        public const float SweepReach = 2.5f, SweepHalfAngle = 35f, SweepFlash = .46f;
        public const int SweepDamage = 16, SweepLimit = 3;
        static readonly float SweepCosine = N.Cos(SweepHalfAngle*N.Deg2Rad);
        bool ricochetAcquired;

        public sealed class SweepEffect
        {
            public V Origin { get; }
            public V Direction { get; }
            public float Until { get; }
            public IReadOnlyList<V> Hits { get; }

            internal SweepEffect(V origin,V direction,float until,List<V> hits)
            {
                Origin=origin;
                Direction=direction;
                Until=until;
                Hits=hits.AsReadOnly();
            }
        }

        public SweepEffect LastRicochetSweep { get; private set; }

        RicochetSweepVolley PrepareSweepVolley(bool surfaceRicochet) =>
            surfaceRicochet && PiercingNeedle && ricochetAcquired &&
            physics is IAdvancedRicochet advanced && advanced.RicochetSweepEnabled ? new RicochetSweepVolley() : null;

        void TryRicochetSweep(Projectile needle, Combatant second)
        {
            var volley=needle.SweepVolley;
            if (volley==null || volley.Spent || !needle.ReflectedAfterPierce ||
                needle.PiercedForSweep==second.Id || needle.Deflected) return;

            volley.Spent=true;
            V origin=needle.Position;
            V direction=needle.Direction;
            var candidates=new List<Combatant>();
            foreach(var target in Enemies)
            {
                if(!target.Alive || target==defenseMechanism || needle.HitTargets.Contains(target.Id) ||
                    target.Role is EnemyRole.FurnaceBell or EnemyRole.WaterPump or EnemyRole.Quietud or
                        EnemyRole.LoadDistributor or EnemyRole.BrassIndex) continue;
                V offset=target.Position-origin;
                if(offset.sqrMagnitude>SweepReach*SweepReach || V.Dot(offset,direction)<offset.magnitude*SweepCosine ||
                    !physics.Visible(origin,target.Position)) continue;
                candidates.Add(target);
            }

            candidates.Sort((a,b)=>
            {
                int distance=(a.Position-origin).sqrMagnitude.CompareTo((b.Position-origin).sqrMagnitude);
                return distance!=0 ? distance : StringComparer.Ordinal.Compare(a.Id,b.Id);
            });
            long id=++execution;
            var hits=new List<V>(SweepLimit);
            Emit("ricochet.sweep",second.Id,id,SweepReach);
            foreach(var target in candidates)
            {
                float before=target.Health;
                DamageEnemy(target,SweepDamage,id,origin);
                if(target.Health>=before) continue;
                hits.Add(target.Position);
                Emit("ricochet.sweep.hit",target.Id,id,before-target.Health);
                if(hits.Count==SweepLimit) break;
            }
            LastRicochetSweep=new SweepEffect(origin,direction,Elapsed+SweepFlash,hits);
        }
    }
}
