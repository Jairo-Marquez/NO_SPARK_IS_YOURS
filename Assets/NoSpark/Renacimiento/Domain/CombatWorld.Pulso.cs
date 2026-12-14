using System;
namespace NoSpark.Renacimiento
{
    public sealed partial class CombatWorld
    {
        public bool PulsoEnabled {get;set;}
        bool PulsoEnemyStep(Combatant e,float dt){
            if(!PulsoEnabled||(e.Role!=EnemyRole.Standard&&e.Role!=EnemyRole.Closer&&e.Role!=EnemyRole.Shuttle))return false;
            bool ranged=e.Shooter||e.Role==EnemyRole.Shuttle;V delta=Player.Position-e.Position;
            if(e.AttackState==1){
                e.AttackRemaining=N.Max(0,e.AttackRemaining-dt);if(e.AttackRemaining>0)return true;
                if(ranged){int count=e.Role==EnemyRole.Shuttle?2:3;for(int i=0;i<count;i++)Spawn(e.Position,V.Rotate(e.Aim,(i-(count-1)*.5f)*14),100f/32,18,10,Team.Enemy,false);e.PatternStep++;e.AttackState=3;e.Recovery=1.45f;Emit("enemy.shot",e.Id);}
                else{e.AttackState=2;e.AttackRemaining=.22f;Emit("enemy.lunge",e.Id);}return true;
            }
            if(e.AttackState==2){
                V before=e.Position;V next=physics.Move(before,e.Radius,e.Aim*(4*dt));e.Position=next;
                if(Influence.CircleEntry(before,next,Player.Position,e.Radius+Player.Radius+.18f).HasValue&&physics.Visible(before,Player.Position))DamagePlayer(10);
                e.AttackRemaining=N.Max(0,e.AttackRemaining-dt);if(e.AttackRemaining<=0){e.AttackState=3;e.Recovery=1.2f;Emit("enemy.opening",e.Id);}return true;
            }
            if(e.AttackState==3){
                e.Recovery=N.Max(0,e.Recovery-dt);
                // A readable opening: melee does not chase; ranged repositions slowly, never through solids.
                if(ranged)PulsoMove(e,V.Perpendicular(e.Aim)*(e.PatternStep%2==0?1:-1),dt,.65f);
                if(e.Recovery<=0){e.AttackState=0;e.Recovery=.3f;}return true;
            }
            e.Recovery=N.Max(0,e.Recovery-dt);bool visible=physics.Visible(e.Position,Player.Position);
            if(ranged){
                V direction=delta.magnitude<3.6f?-delta.normalized:delta.magnitude>6.5f?delta.normalized:!visible?V.Perpendicular(delta.normalized)*(e.PatternStep%2==0?1:-1):new V(0,0);
                PulsoMove(e,direction,dt,1.1f);
            }else{
                V direction=delta.normalized;
                foreach(var ally in Enemies)if(!ReferenceEquals(e,ally)&&ally.Alive&&V.Distance(e.Position,ally.Position)<1.8f){direction=(direction+V.Perpendicular(delta.normalized)*(string.CompareOrdinal(e.Id,ally.Id)<0?.65f:-.65f)).normalized;break;}
                if(delta.magnitude>1.25f)PulsoMove(e,direction,dt,1.65f);
            }
            int attacking=0;foreach(var ally in Enemies)if(ally.Alive&&(ally.AttackState==1||ally.AttackState==2))attacking++;
            if(e.Recovery<=0&&delta.magnitude<(ranged?9:1.65f)&&visible&&attacking<2){e.Aim=delta.normalized;e.AttackPoint=Player.Position;e.AttackState=1;e.AttackRemaining=ranged?.9f:.72f;Emit("enemy.warning",e.Id);}
            return true;
        }
        void PulsoMove(Combatant e,V direction,float dt,float speed){
            if(direction.sqrMagnitude<.001f)return;V before=e.Position,step=direction.normalized*(speed*dt);e.Position=physics.Move(before,e.Radius,step);
            if(V.Distance(before,e.Position)<step.magnitude*.25f)e.Position=physics.Move(before,e.Radius,V.Perpendicular(direction.normalized)*(speed*dt));
        }
        void PulsoImpact(Combatant e,V source){
            if(!PulsoEnabled||!e.Alive||IsExpansionEnemy(e.Role)||e.Role==EnemyRole.FurnaceBell||e.Role==EnemyRole.WaterPump||e.Role==EnemyRole.Quietud||e.Role==EnemyRole.Porter)return;
            V away=(e.Position-source).normalized;e.Position=physics.Move(e.Position,e.Radius,away*.16f);
            if(e.Interrupt())Emit("enemy.interrupted",e.Id);
            Emit("pulso.impact",e.Id);
        }
    }
}
