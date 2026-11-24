namespace NoSpark.Renacimiento
{
    public sealed partial class CombatWorld
    {
        void ComposeEvolutionEnemies(string space){
            if(space==WorldGraph.Tendal||space==WorldGraph.Weights)Enemies.Add(new Combatant("evolution.cruceta",new V(6,1),true,role:EnemyRole.CrossShuttle){Health=48,Recovery=1.5f});
            if(space==WorldGraph.Molds||space==WorldGraph.Weights)Enemies.Add(new Combatant("evolution.guardavia",new V(4,-.5f),role:EnemyRole.RailKeeper){Health=56,Recovery=1.3f});
        }
        // Uses the same physical movement, projectiles, interruption and damage authorities.
        bool EvolutionEnemyStep(Combatant e,float dt){
            if(e.Role!=EnemyRole.CrossShuttle&&e.Role!=EnemyRole.RailKeeper)return false;
            bool archiveKeeper=IsArchiveKeeper(e);
            if(e.AttackState==3){e.Recovery=N.Max(0,e.Recovery-dt);if(e.Recovery<=0){e.AttackState=0;e.Recovery=.6f;}return true;}
            if(e.AttackState==2){
                V before=e.Position;float distance=(archiveKeeper?ArchiveChargeSpeed:6)*N.Min(dt,e.AttackRemaining);V next=physics.Move(before,e.Radius,e.Aim*distance);
                if(Influence.CircleEntry(before,next,Player.Position,e.Radius+Player.Radius).HasValue&&physics.Visible(before,Player.Position))DamagePlayer(10);
                e.Position=next;e.AttackRemaining=N.Max(0,e.AttackRemaining-dt);
                if(e.AttackRemaining<=0||V.Distance(before,next)<distance*.5f){e.AttackState=3;e.Recovery=archiveKeeper?2.2f:1.9f;Emit("enemy.opening",e.Id);}return true;
            }
            if(e.AttackState==1){
                e.AttackRemaining=N.Max(0,e.AttackRemaining-dt);if(e.AttackRemaining>0)return true;
                if(e.Role==EnemyRole.CrossShuttle){for(int i=0;i<4;i++)Spawn(e.Position,V.Rotate(e.Aim,90*i),3.3f,DistributionEncounter?12:16,10,Team.Enemy,false);e.AttackState=3;e.Recovery=DistributionEncounter?2.45f:1.7f;Emit("enemy.cross",e.Id);}
                else {e.AttackState=2;e.AttackRemaining=archiveKeeper?ArchiveChargeRange(e)/ArchiveChargeSpeed:.8f;Emit("enemy.charge",e.Id);}return true;
            }
            e.Recovery=N.Max(0,e.Recovery-dt);V delta=Player.Position-e.Position;
            if(e.Role==EnemyRole.RailKeeper&&delta.magnitude>(archiveKeeper?5.8f:7))FoundryMove(e,Player.Position,dt,archiveKeeper?2.3f:1.2f);
            if(e.Recovery<=0&&DistributionCanWarn(e)&&(DistributionEncounter||
                delta.magnitude<(archiveKeeper?7.8f:12)&&physics.Visible(e.Position,Player.Position))){
                // The authored cross and the rail keeper lock their aim when their warnings appear.
                bool precise = archiveKeeper || DistributionEncounter || ArchiveRunEnabled&&(spaceId==WorldGraph.Head||spaceId==WorldGraph.FirstDeliveryAntechamber)&&e.Role==EnemyRole.CrossShuttle;
                e.Aim=precise&&delta.sqrMagnitude>.01f?delta.normalized:
                    System.Math.Abs(delta.x)>System.Math.Abs(delta.y)?new V(delta.x>=0?1:-1,0):new V(0,delta.y>=0?1:-1);
                e.AttackPoint=e.Position+e.Aim*(archiveKeeper?N.Min(ArchiveChargeReach,delta.magnitude+1.7f):12);
                e.AttackState=1;e.AttackRemaining=e.Role==EnemyRole.RailKeeper?1.05f:1.1f;DistributionWarned(e);Emit("enemy.warning",e.Id);
            }
            return true;
        }
    }
}
