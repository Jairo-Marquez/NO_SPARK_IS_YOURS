namespace NoSpark.Renacimiento
{
    public sealed partial class CombatWorld
    {
        void ComposeFinalEnemies(string s){Enemies.Clear();if(s==WorldGraph.FinalQuiet)Enemies.Add(new Combatant("final.quietud",new V(6,0),role:EnemyRole.Quietud){Health=3,Radius=1.1f,Recovery=1.5f});}
        void StepQuietud(Combatant e,float dt){
            if(e.AttackState==4){e.AttackRemaining=N.Max(0,e.AttackRemaining-dt);if(e.AttackRemaining<=0){e.AttackState=0;e.Recovery=.8f;}return;}
            if(e.AttackState==3){e.Recovery=N.Max(0,e.Recovery-dt);if(e.Recovery<=0){e.AttackState=0;e.Recovery=.65f;}return;}
            if(e.AttackState==2){e.AttackRemaining=N.Max(0,e.AttackRemaining-dt);if(e.AttackRemaining<=0){e.AttackState=3;e.Recovery=LatidoVivoEnabled&&!e.LiveContact?3.3f:2.8f;Emit("guardian.opening","Quietud: cierre lateral expuesto");}return;}
            if(e.AttackState==1){
                e.AttackRemaining=N.Max(0,e.AttackRemaining-dt);if(e.AttackRemaining>0)return;
                var lane=new Influence(e.Position,e.Aim,18,1.2f);e.LiveContact=lane.Contains(Player.Position,Player.Radius)||e.Health<3&&V.Distance(Player.Position,e.AttackPoint)<1.1f+Player.Radius;
                if(lane.Contains(Player.Position,Player.Radius)&&physics.Visible(e.Position,Player.Position))DamagePlayer(10);
                if(e.Health<3&&V.Distance(Player.Position,e.AttackPoint)<1.1f+Player.Radius&&physics.Visible(e.Position,Player.Position))DamagePlayer(10);
                e.AttackState=2;e.AttackRemaining=.3f;Emit("guardian.strike","Quietud: contención del corredor y verificación del suelo");return;
            }
            e.Recovery=N.Max(0,e.Recovery-dt);if(e.Recovery>0)return;
            e.Aim=(Player.Position-e.Position).normalized;e.AttackPoint=Player.Position;e.AttackState=1;e.AttackRemaining=1.1f;Emit("enemy.warning",e.Id);
        }
        void QuietudHit(Combatant e){
            e.PatternStep++;foreach(var p in Projectiles)p.Stop();PulseRemaining=0;PulseVolume=null;
            if(e.Alive){e.AttackState=4;e.AttackRemaining=1.1f;Emit("guardian.phase","Quietud repliega un cierre; la protección de sobrecarga permanece");}
        }
    }
}
