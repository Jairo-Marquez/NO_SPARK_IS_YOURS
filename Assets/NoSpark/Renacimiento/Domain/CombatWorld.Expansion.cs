namespace NoSpark.Renacimiento
{
    public sealed partial class CombatWorld
    {
        void ComposeExpansionEnemies(string s){
            Enemies.Clear();
            if(s==WorldGraph.Beds){Enemies.Add(new Combatant("trama.cerrador",new V(2,0),role:EnemyRole.Closer));Enemies.Add(new Combatant("trama.lanzadera",new V(8,0),true,role:EnemyRole.Shuttle));}
            if(s==WorldGraph.Head)Enemies.Add(new Combatant("trama.marcador",new V(4,1),true,role:EnemyRole.Marker));
            if(s==WorldGraph.Gates)Enemies.Add(new Combatant("trama.portero",new V(3,0),role:EnemyRole.Porter));
            if(s==WorldGraph.Spillway){Enemies.Add(new Combatant("trama.lanzadera",new V(7,0),true,role:EnemyRole.Shuttle));Enemies.Add(new Combatant("trama.cerrador",new V(-1,-2),role:EnemyRole.Closer));}
            if(s==WorldGraph.Gallery){Enemies.Add(new Combatant("trama.cerrador",new V(3,0),role:EnemyRole.Closer));Enemies.Add(new Combatant("trama.marcador",new V(7,2),true,role:EnemyRole.Marker));}
            if(s==WorldGraph.Bridge)Enemies.Add(new Combatant("trama.lanzadera",new V(6,1),true,role:EnemyRole.Shuttle));
            if(s==WorldGraph.Pump)Enemies.Add(new Combatant("trama.bomba",new V(6,0),role:EnemyRole.WaterPump){Health=3,Radius=1,Recovery=1.3f});
        }
        void StepWaterPump(Combatant e,float dt){
            if(e.AttackState==3){e.Recovery=N.Max(0,e.Recovery-dt);if(e.Recovery<=0){e.AttackState=0;e.Recovery=.7f;}return;}
            if(e.AttackState==2){e.AttackRemaining=N.Max(0,e.AttackRemaining-dt);if(e.AttackRemaining<=0){e.AttackState=3;e.Recovery=2.9f;Emit("guardian.opening","Cierre de Bomba expuesto: alcanza un lateral");}return;}
            if(e.AttackState==1){e.AttackRemaining=N.Max(0,e.AttackRemaining-dt);if(e.AttackRemaining>0)return;
                var lane=new Influence(e.Position,e.Aim,18,1.6f);
                if(lane.Contains(Player.Position,Player.Radius)&&physics.Visible(e.Position,Player.Position))DamagePlayer(10);
                if(LatidoVivoEnabled&&e.Health<3&&!e.LiveFollowUp){
                    e.LiveFollowUp=true;e.PatternStep++;e.Aim=new V(-1,e.PatternStep%2==0?.35f:-.35f).normalized;
                    e.AttackPoint=e.Position+e.Aim*10;e.AttackState=1;e.AttackRemaining=1.05f;Emit("enemy.warning",e.Id);return;
                }
                e.LiveFollowUp=false;e.AttackState=2;e.AttackRemaining=.35f;e.PatternStep++;Emit("guardian.strike","Descarga del canal "+(e.PatternStep%2==0?"alto":"bajo"));return;
            }
            e.Recovery=N.Max(0,e.Recovery-dt);if(e.Recovery>0)return;
            e.Aim=RenacerExpansion&&spaceId==WorldGraph.Canal?RenacerCanalAim(e):new V(-1,e.PatternStep%2==0?.35f:-.35f).normalized;e.AttackPoint=e.Position+e.Aim*10;e.AttackState=1;e.AttackRemaining=1.2f;Emit("enemy.warning",e.Id);
        }
    }
}
