using System;

namespace NoSpark.Renacimiento
{
    public enum TowerBeat { Quiet, Call, Shadow, Strike, SweepWarning, Sweep, Lift, Open, Fastened, Sealed }

    public sealed partial class CombatWorld
    {
        public TowerBeat TowerMoment { get; private set; }
        public int TowerLinks { get; private set; }
        public float TowerTime { get; private set; }
        public float TowerDuration { get; private set; }
        public float TowerFraction => TowerDuration > 0 ? N.Clamp01(TowerTime / TowerDuration) : 0;
        public V ClawPoint { get; private set; }
        public V SweepStart { get; private set; }
        public V SweepEnd { get; private set; }
        public V SweepPoint => TowerMoment==TowerBeat.Sweep ? V.Lerp(SweepStart,SweepEnd,TowerFraction) : SweepStart;
        public const float AnchorRadius = .82f;
        public const float SweepRadius = .82f;
        public float ClawRadius => TowerLinks==2 ? 1.88f : 1.58f;
        public bool TowerActive => TowerMoment!=TowerBeat.Quiet && TowerMoment!=TowerBeat.Sealed;
        public V TowerTarget => LinkPoint(TowerLinks);
        public static V LinkPoint(int link) => link switch
        {
            0 => new V(-3.8f,.72f),
            1 => new V(3.8f,.72f),
            _ => new V(0,-1.40f)
        };
        bool towerContact;
        int sweepNumber;
        long towerExecution;

        internal void StartTowers()
        {
            if (spaceId!=WorldGraph.AtrioSquare || Defeated || !ClocksReady ||
                TowerMoment!=TowerBeat.Quiet) throw new InvalidOperationException("Plaza no disponible.");
            TowerLinks=0;
            sweepNumber=0;
            BeginTowerBeat(TowerBeat.Call,2.6f);
        }

        void BeginTowerBeat(TowerBeat beat,float duration)
        {
            TowerMoment=beat;
            TowerTime=0;
            TowerDuration=duration;
            switch (beat)
            {
                case TowerBeat.Shadow:
                    towerExecution=++execution;
                    ClawPoint=Player.Position;
                    towerContact=false;
                    break;
                case TowerBeat.SweepWarning:
                    towerExecution=++execution;
                    towerContact=false;
                    float sign=(sweepNumber++&1)==0?1:-1;
                    float y=sign*1.55f;
                    SweepStart=new V(-11.84f*sign,y);
                    SweepEnd=new V(11.84f*sign,y);
                    float? stop=physics.SolidEntry(SweepStart,SweepEnd,SweepRadius);
                    if (stop.HasValue) SweepEnd=V.Lerp(SweepStart,SweepEnd,stop.Value);
                    break;
            }
            Emit("towers.beat",beat.ToString(),towerExecution,TowerLinks+1);
        }

        void TowerAttack()
        {
            if (TowerLinks==1) BeginTowerBeat(TowerBeat.SweepWarning,1.52f);
            else BeginTowerBeat(TowerBeat.Shadow, TowerLinks==0 ? 1.65f : 1.52f);
        }

        // The moving contact is the same world-space disk shown on the ground.
        // Relative sweeps include Miga's motion. A solid always wins a tie.
        void TowerContact(V origin,V end,V before,V after,float radius)
        {
            if (towerContact) return;
            float? t=Influence.CircleEntry(before-origin,after-end,V.zero,radius+Player.Radius);
            if (!t.HasValue) return;
            V hazard=V.Lerp(origin,end,t.Value), player=V.Lerp(before,after,t.Value);
            if (!physics.Visible(hazard,player)) return;
            towerContact=true;
            Emit("towers.contact",TowerMoment.ToString(),towerExecution);
            DamagePlayer(TowerLinks==2 ? 18 : 14);
        }

        void StepTowers(float dt,V playerBefore)
        {
            float left=dt;
            while (left>1e-6f && TowerActive && !Defeated)
            {
                float amount=N.Min(left,TowerDuration-TowerTime);
                V oldPoint=SweepPoint, before=V.Lerp(playerBefore,Player.Position,1-left/dt);
                left-=amount;
                TowerTime+=amount;
                V after=V.Lerp(playerBefore,Player.Position,1-left/dt);
                if (TowerMoment==TowerBeat.Strike)
                    TowerContact(ClawPoint,ClawPoint,before,after,ClawRadius);
                else if (TowerMoment==TowerBeat.Sweep)
                    TowerContact(oldPoint,SweepPoint,before,after,SweepRadius);
                if (Defeated)
                {
                    foreach (var shot in Projectiles) shot.Stop();
                    Emit("towers.defeat",TowerMoment.ToString(),towerExecution,TowerLinks+1);
                    return;
                }
                if (TowerTime+1e-5f<TowerDuration) continue;
                switch (TowerMoment)
                {
                    case TowerBeat.Shadow: BeginTowerBeat(TowerBeat.Strike,.36f); break;
                    case TowerBeat.Strike:
                        if (TowerLinks==2) BeginTowerBeat(TowerBeat.Lift,1.35f);
                        else BeginTowerBeat(TowerBeat.Open,4.65f);
                        break;
                    case TowerBeat.SweepWarning: BeginTowerBeat(TowerBeat.Sweep,1.78f); break;
                    case TowerBeat.Sweep: BeginTowerBeat(TowerBeat.Open,4.45f); break;
                    case TowerBeat.Lift: BeginTowerBeat(TowerBeat.Open,4.8f); break;
                    default: TowerAttack(); break;
                }
            }
        }

        bool TowerIntercept(Projectile shot,V from,V to,float best)
        {
            if (TowerMoment!=TowerBeat.Open || !shot.Own || shot.Team!=Team.Player) return false;
            float? hit=Influence.CircleEntry(from,to,TowerTarget,AnchorRadius+.055f);
            if (!hit.HasValue || hit.Value>=best-1e-6f) return false;
            shot.Advance(V.Distance(from,to)*hit.Value);
            shot.Stop();
            FastenTower(shot.Execution);
            return true;
        }

        void FastenTower(long hit)
        {
            if (TowerMoment!=TowerBeat.Open || Defeated) return;
            TowerLinks++;
            Emit("towers.link",TowerLinks==1?"telar":TowerLinks==2?"lector":"compuerta",hit,TowerLinks);
            BeginTowerBeat(TowerLinks==3?TowerBeat.Sealed:TowerBeat.Fastened,1.8f);
        }
    }
}
