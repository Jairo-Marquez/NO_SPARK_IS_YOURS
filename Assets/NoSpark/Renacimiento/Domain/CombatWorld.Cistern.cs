using System;

namespace NoSpark.Renacimiento
{
    public sealed partial class CombatWorld
    {
        const float BivalvaWarning=1.24f, BivalvaWaveDuration=.92f, BivalvaWaveRange=11.5f;
        public const float BivalvaIntegrity=112;
        public Combatant Bivalva { get; private set; }
        public bool CisternHingeNorth { get; private set; }=true;
        public static bool IsCisternEnemy(EnemyRole role)=>role is EnemyRole.Cucharero or EnemyRole.Decantador or EnemyRole.Bivalva;
        public static bool HasRegionalProjection(EnemyRole role)=>IsWindEnemy(role)||IsCisternEnemy(role)||IsPathsEnemy(role)||IsVigiliaEnemy(role)||IsAtrioEnemy(role);

        void ComposeCisternEncounter(string room)
        {
            Enemies.Clear();
            switch(room)
            {
                case WorldGraph.CisternArch:
                    Enemies.Add(new Combatant("cistern.cucharero",new V(3.65f,.1f),true,role:EnemyRole.Cucharero)
                        {Health=42,Radius=.56f});
                    break;
                case WorldGraph.CisternVessels:
                    Enemies.Add(new Combatant("cistern.decantador",new V(3.9f,1.24f),role:EnemyRole.Decantador)
                        {Health=46,Radius=.59f});
                    Enemies.Add(new Combatant("cistern.cucharero",new V(7.25f,-2.18f),true,role:EnemyRole.Cucharero)
                        {Health=42,Radius=.56f,Recovery=1.4f});
                    break;
                case WorldGraph.CisternSpillway:
                    Bivalva=new Combatant("cistern.bivalva",new V(5.25f,0),role:EnemyRole.Bivalva)
                        {Health=BivalvaIntegrity,Radius=1.03f,Recovery=1.6f};
                    Enemies.Add(Bivalva);
                    break;
            }
        }

        public float CisternWaveRadius(Combatant actor)
        {
            float travelled=N.Clamp(1-actor.AttackRemaining/BivalvaWaveDuration,0,1)*BivalvaWaveRange;
            return actor.AttackState==4?BivalvaWaveRange-travelled:travelled;
        }

        public V CisternLineEnd(Combatant actor,float deflection)
        {
            var direction=V.Rotate(actor.Aim,deflection);
            V end=actor.Position+direction*12;
            float? hit=physics.SolidEntry(actor.Position,end,.055f);
            return hit.HasValue?V.Lerp(actor.Position,end,hit.Value):end;
        }

        public bool CisternVisible(V from,V to)=>physics.Visible(from,to);

        void StepCisternEnemy(Combatant actor,float dt)
        {
            actor.Clock+=dt;
            if (actor==Bivalva)
            {
                StepBivalva(actor,dt);
                return;
            }

            if (actor.AttackState==1)
            {
                actor.AttackRemaining-=dt;
                if (actor.AttackRemaining>0) return;
                if (actor.Role==EnemyRole.Cucharero)
                {
                    Spawn(actor.Position,actor.Aim,9.2f,12,12,Team.Enemy,false);
                    Spawn(actor.Position,V.Rotate(actor.Aim,17),7.1f,12,9,Team.Enemy,false);
                }
                else if (V.Distance(actor.AttackPoint,Player.Position)<1.45f+Player.Radius&&
                    physics.Visible(actor.Position,Player.Position))
                    DamagePlayer(16);
                actor.AttackState=3;
                actor.Recovery=1.47f;
                Emit("cistern.attack",actor.Id);
                return;
            }
            actor.Recovery-=dt;
            if (actor.Recovery>0) return;
            var delta=Player.Position-actor.Position;
            bool decanter=actor.Role==EnemyRole.Decantador;
            if (delta.magnitude<(decanter?3.8f:12f)&&physics.Visible(actor.Position,Player.Position))
            {
                actor.AttackPoint=Player.Position;
                actor.Aim=delta.sqrMagnitude>.001f?delta.normalized:-V.right;
                actor.AttackState=1;
                actor.AttackRemaining=decanter?1.12f:.96f;
                Emit("cistern.warning",actor.Id);
                return;
            }
            actor.AttackState=0;
            if (!decanter) return;
            V displacement=delta.normalized*(1.62f*dt);
            V before=actor.Position;
            actor.Position=physics.Move(before,actor.Radius,displacement);
            if (V.Distance(before,actor.Position)<displacement.magnitude*.2f)
            {
                V side=V.Perpendicular(delta.normalized);
                actor.Position=physics.Move(before,actor.Radius,side*(1.62f*dt));
            }
        }

        void StepBivalva(Combatant actor,float dt)
        {
            if (actor.AttackState==2||actor.AttackState==4)
            {
                float before=CisternWaveRadius(actor);
                actor.AttackRemaining-=dt;
                float after=CisternWaveRadius(actor);
                float gap=V.Distance(actor.Position,Player.Position);
                if (!actor.LiveContact&&gap>=Math.Min(before,after)-Player.Radius-.16f&&
                    gap<=Math.Max(before,after)+Player.Radius+.16f&&physics.Visible(actor.Position,Player.Position))
                {
                    actor.LiveContact=true;
                    DamagePlayer(actor.AttackState==2?16:12);
                }
                if (actor.AttackRemaining>0) return;
                if (actor.AttackState==2&&actor.LiveFollowUp)
                {
                    actor.AttackState=5;
                    actor.AttackRemaining=.66f;
                    Emit("cistern.ebb",actor.Id);
                    return;
                }
                actor.AttackState=3;
                actor.Recovery=2.7f;
                Emit("cistern.opening",actor.Id);
                return;
            }
            if (actor.AttackState==1||actor.AttackState==5)
            {
                actor.AttackRemaining-=dt;
                if (actor.AttackRemaining>0) return;
                actor.AttackState=actor.AttackState==1?2:4;
                actor.AttackRemaining=BivalvaWaveDuration;
                actor.LiveContact=false;
                Emit("cistern.attack",actor.Id);
                return;
            }

            actor.Recovery-=dt;
            if (actor.Recovery>0) return;
            actor.AttackState=0;
            if (V.Distance(actor.Position,Player.Position)>14f) return;
            bool nextNorth=!CisternHingeNorth;
            if (!WorldGraph.CisternHinge(nextNorth).Contains(Player.Position,Player.Radius+.10f))
            {
                CisternHingeNorth=nextNorth;
                Emit("cistern.baffle",actor.Id,amount:nextNorth?1:0);
            }
            actor.LiveFollowUp=actor.Health<=BivalvaIntegrity*.5f;
            actor.AttackState=1;
            actor.AttackRemaining=BivalvaWarning;
            Emit("cistern.warning",actor.Id);
        }

        bool CisternDamageAllowed(Combatant actor,long executionId)
        {
            if (actor!=Bivalva||actor.AttackState==3) return true;
            Emit("guardian.guarded",actor.Id,executionId);
            return false;
        }
    }
}
