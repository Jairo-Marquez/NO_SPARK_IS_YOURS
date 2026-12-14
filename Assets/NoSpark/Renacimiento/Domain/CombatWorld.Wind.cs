using System;

namespace NoSpark.Renacimiento
{
    public sealed partial class CombatWorld
    {
        public const float WindGuardianIntegrity=100;
        public const float WindShotRange=18;
        public const float WindShotSpeed=10.6f;
        readonly bool windUsesThreeLanes;
        static readonly float[] windSweepLanes={0,1.4f,-1.4f};
        public Combatant WindGuardian { get; private set; }
        public bool WindGuardianSecondPhase { get; private set; }
        public static bool IsWindEnemy(EnemyRole role)=>role is EnemyRole.Tirabrida or EnemyRole.Velero or EnemyRole.Desanudadora;

        void ComposeWindEncounter(string room)
        {
            Enemies.Clear();
            switch (room)
            {
                case WorldGraph.WindGallery:
                    Enemies.Add(new Combatant("wind.tirabrida",new V(3.65f,.18f),role:EnemyRole.Tirabrida)
                        { Health=40,Radius=.53f,Recovery=.75f,Aim=-V.right });
                    break;
                case WorldGraph.WindSails:
                    Enemies.Add(new Combatant("wind.velero",new V(2.6f,.08f),role:EnemyRole.Velero)
                        { Health=48,Radius=.62f,Recovery=.72f,Aim=-V.right });
                    Enemies.Add(new Combatant("wind.tirabrida",new V(7.1f,1.68f),role:EnemyRole.Tirabrida)
                        { Health=40,Radius=.53f,Recovery=1.85f,Aim=-V.right });
                    break;
                case WorldGraph.WindCounterweight:
                    WindGuardian=new Combatant("wind.desanudadora",new V(5.5f,0),role:EnemyRole.Desanudadora)
                        { Health=WindGuardianIntegrity,Radius=.94f,Recovery=1.1f,Aim=-V.right };
                    Enemies.Add(WindGuardian);
                    break;
            }
        }

        public int WindLaneCount(Combatant actor)=>actor.Role switch
        {
            EnemyRole.Tirabrida=>2, EnemyRole.Velero=>3,
            EnemyRole.Desanudadora=>actor.LiveFollowUp?2:1, _=>0
        };

        public int ActiveWindLane(Combatant actor)=>actor==WindGuardian ? actor.AttackState switch
        {
            2=>0, 4=>1, _=>-1
        } : -1;

        public (V origin,V direction) WindRay(Combatant actor,int index)
        {
            if (actor.Role==EnemyRole.Desanudadora)
            {
                float alternate=actor.PatternStep%2==0?1.4f:-1.4f;
                float y=windUsesThreeLanes?windSweepLanes[(actor.PatternStep+index)%windSweepLanes.Length]:
                    index==0?alternate:-alternate;
                return (new V(actor.Position.x-.38f,y),-V.right);
            }
            if (actor.Role==EnemyRole.Tirabrida)
            {
                V side=V.Perpendicular(actor.Aim)*.63f;
                return (actor.Position+(index==0?side:-side),actor.Aim);
            }
            return (actor.Position,V.Rotate(actor.Aim,(index-1)*22f));
        }

        public V WindRayEnd(Combatant actor,int index)
        {
            var (origin,direction)=WindRay(actor,index);
            V end=origin+direction*WindShotRange;
            float? blocked=physics.SolidEntry(origin,end,.06f);
            return blocked.HasValue?V.Lerp(origin,end,blocked.Value):end;
        }

        void StepWindEnemy(Combatant actor,float dt)
        {
            actor.Clock+=dt;
            bool guardian=actor.Role==EnemyRole.Desanudadora;
            if (actor.AttackState==1)
            {
                actor.AttackRemaining-=dt;
                if (actor.AttackRemaining>0) return;
                if (guardian)
                {
                    LaunchWindGuardian(actor,0);
                    actor.AttackState=2;
                    actor.AttackRemaining=.54f;
                    return;
                }
                else
                {
                    for (int i=0;i<WindLaneCount(actor);i++)
                    {
                        var (origin,direction)=WindRay(actor,i);
                        Spawn(origin,direction,WindShotSpeed,WindShotRange,actor.Role==EnemyRole.Velero?11:10,Team.Enemy,false);
                    }
                    Emit("wind.attack",actor.Id);
                }
                OpenWindEnemy(actor,guardian);
                return;
            }
            if (guardian && (actor.AttackState==2||actor.AttackState==4))
            {
                MoveWithWind(actor,ActiveWindLane(actor),dt);
                actor.AttackRemaining-=dt;
                if (actor.AttackRemaining>0) return;
                if (actor.AttackState==2 && actor.LiveFollowUp)
                {
                    LaunchWindGuardian(actor,1);
                    actor.AttackState=4;
                    actor.AttackRemaining=.44f;
                    return;
                }
                OpenWindEnemy(actor,true);
                return;
            }
            if (actor.AttackState==3)
            {
                actor.Recovery-=dt;
                if (actor.Recovery>0) return;
                actor.PatternStep++;
                actor.AttackState=0;
                actor.Recovery=.53f;
                return;
            }

            actor.Recovery-=dt;
            if (guardian)
            {
                var perch=new V(5.5f,actor.PatternStep%2==0 ? 1.15f : -1.15f);
                V toPerch=perch-actor.Position;
                if (toPerch.magnitude>.04f)
                {
                    actor.Position=physics.Move(actor.Position,actor.Radius,
                        toPerch.normalized*N.Min(toPerch.magnitude,2.05f*dt));
                    return;
                }
            }
            V delta=Player.Position-actor.Position;
            if (actor.Recovery>0||delta.magnitude>15f ||
                !guardian && !physics.Visible(actor.Position,Player.Position)) return;
            if (!guardian && Enemies.Exists(other=>other!=actor&&other.Alive&&other.AttackState==1))
                return;
            if (delta.sqrMagnitude>.001f) actor.Aim=delta.normalized;
            actor.LiveFollowUp=guardian&&actor.Health<=WindGuardianIntegrity*.5f;
            if (actor.LiveFollowUp&&!WindGuardianSecondPhase)
            {
                WindGuardianSecondPhase=true;
                Emit("wind.phase",actor.Id);
            }
            actor.AttackState=1;
            actor.AttackRemaining=guardian ? 1.18f : actor.Role==EnemyRole.Velero ? 1.02f : .96f;
            Emit("wind.warning",actor.Id);
        }

        void OpenWindEnemy(Combatant actor,bool guardian)
        {
            actor.AttackState=3;
            actor.Recovery=guardian?2.2f:1.58f;
            Emit("wind.opening",actor.Id);
        }

        void LaunchWindGuardian(Combatant actor,int index)
        {
            var (origin,direction)=WindRay(actor,index);
            // Three adjacent threads define a corridor with separate physical projectiles.
            for (int i=-1;i<=1;i++)
                Spawn(origin+new V(0,i*.28f),direction,WindShotSpeed,WindShotRange,13,Team.Enemy,false);
            Emit("wind.attack",actor.Id,amount:index);
        }

        void MoveWithWind(Combatant actor,int lane,float dt)
        {
            var (origin,direction)=WindRay(actor,lane);
            var current=new Influence(origin,direction,V.Distance(origin,WindRayEnd(actor,lane)),.86f);
            if (current.Contains(Player.Position,Player.Radius) && physics.Visible(origin,Player.Position))
                Player.Position=physics.Move(Player.Position,Player.Radius,direction*(2.7f*dt));
        }

        bool WindDamageAllowed(Combatant actor,long executionId)
        {
            if (actor!=WindGuardian||actor.AttackState==3) return true;
            Emit("wind.guard",actor.Id,executionId);
            return false;
        }
    }
}
