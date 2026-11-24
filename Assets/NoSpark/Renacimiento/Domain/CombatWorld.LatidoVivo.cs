namespace NoSpark.Renacimiento
{
    public sealed partial class CombatWorld
    {
        // Session-local selection, never campaign data. Existing simulation owns every timer and hit.
        public bool LatidoVivoEnabled {get;set;}
        public bool LiveAttackSlot(Combatant actor){
            int active=0;
            foreach(var other in Enemies)if(other!=actor&&other.Alive&&(other.AttackState==1||other.AttackState==2))active++;
            return active<2;
        }
        bool LiveEnemyStep(Combatant e,float dt){
            if(!LatidoVivoEnabled||(e.Role!=EnemyRole.Standard&&e.Role!=EnemyRole.Closer&&e.Role!=EnemyRole.Shuttle&&e.Role!=EnemyRole.Marker))return false;
            bool ranged=e.Shooter||e.Role==EnemyRole.Shuttle,marker=e.Role==EnemyRole.Marker;
            V delta=Player.Position-e.Position;
            if(e.AttackState==1){
                e.AttackRemaining=N.Max(0,e.AttackRemaining-dt);if(e.AttackRemaining>0)return true;
                if(marker){
                    if(V.Distance(Player.Position,e.AttackPoint)<1.15f+Player.Radius&&physics.Visible(e.Position,Player.Position))DamagePlayer(10);
                    e.PatternStep++;e.AttackState=3;e.Recovery=2.2f;Emit("enemy.zone",e.Id);
                }else if(ranged){
                    // One committed shot: crossing its line, cover and redirection are different answers.
                    Spawn(e.Position,e.Aim,100f/32,18,10,Team.Enemy,false);e.PatternStep++;e.AttackState=3;e.Recovery=1.65f;Emit("enemy.shot",e.Id);
                }else{e.AttackState=2;e.AttackRemaining=.22f;e.LiveContact=false;Emit("enemy.lunge",e.Id);}
                return true;
            }
            if(e.AttackState==2){
                V before=e.Position;float travel=4*N.Min(dt,e.AttackRemaining);e.Position=physics.Move(before,e.Radius,e.Aim*travel);
                if(!e.LiveContact&&Influence.CircleEntry(before,e.Position,Player.Position,e.Radius+Player.Radius+.18f).HasValue&&physics.Visible(before,Player.Position)){float integrity=Integrity.Value;DamagePlayer(10);e.LiveContact=Integrity.Value<integrity;}
                e.AttackRemaining=N.Max(0,e.AttackRemaining-dt);
                if(e.AttackRemaining<=0||V.Distance(before,e.Position)<travel*.25f){e.AttackState=3;e.Recovery=e.LiveContact?1.2f:1.85f;Emit("enemy.opening",e.Id);}
                return true;
            }
            if(e.AttackState==3){
                e.Recovery=N.Max(0,e.Recovery-dt);
                // The shooter exposes itself laterally after firing; it cannot fire while relocating.
                if(ranged&&!marker)PulsoMove(e,V.Perpendicular(e.Aim)*(e.PatternStep%2==0?1:-1),dt,.85f);
                if(e.Recovery<=0){e.AttackState=0;e.Recovery=.35f;}return true;
            }
            e.Recovery=N.Max(0,e.Recovery-dt);bool visible=physics.Visible(e.Position,Player.Position);
            if(marker){if(!visible)PulsoMove(e,V.Perpendicular(delta.normalized)*(e.PatternStep%2==0?1:-1),dt,.9f);}
            else if(ranged){
                V move=delta.magnitude<3.4f?-delta.normalized:delta.magnitude>6.5f?delta.normalized:!visible?V.Perpendicular(delta.normalized)*(e.PatternStep%2==0?1:-1):V.zero;
                PulsoMove(e,move,dt,1.1f);
            }else{
                V direction=delta.normalized;
                foreach(var ally in Enemies)if(ally!=e&&ally.Alive&&V.Distance(e.Position,ally.Position)<1.8f){direction=(direction+V.Perpendicular(delta.normalized)*(string.CompareOrdinal(e.Id,ally.Id)<0?.8f:-.8f)).normalized;break;}
                if(delta.magnitude>1.25f)PulsoMove(e,direction,dt,1.65f);
            }
            if(e.Recovery<=0&&delta.magnitude<(marker?10:ranged?9:1.65f)&&visible&&LiveAttackSlot(e)){
                e.Aim=delta.sqrMagnitude>.001f?delta.normalized:V.right;e.AttackPoint=Player.Position;
                e.AttackState=1;e.AttackRemaining=marker?1.05f:ranged?.9f:.78f;Emit("enemy.warning",e.Id);
            }
            return true;
        }
    }
}
