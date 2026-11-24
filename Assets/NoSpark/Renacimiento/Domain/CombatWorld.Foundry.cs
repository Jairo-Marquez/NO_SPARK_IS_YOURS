namespace NoSpark.Renacimiento
{
    public sealed partial class CombatWorld
    {
        public FoundryRoom Room {get;}
        public bool TramaFoundry { get; }

        public const float EchoDelay=1.25f, EchoRadius=2.25f, EchoFlash=.32f;
        const float EchoDamage=12;
        readonly System.Collections.Generic.List<EchoMark> echoMarks=new System.Collections.Generic.List<EchoMark>();
        bool echoMarkedThisShot;
        public bool EchoNeedle {get;private set;}
        public System.Collections.Generic.IReadOnlyList<EchoMark> EchoMarks=>echoMarks;

        public sealed class EchoMark
        {
            public V Position {get;}
            public float PulseAt {get;}
            public bool Pulsed {get;internal set;}
            internal long Execution {get;}

            internal EchoMark(V position,float pulseAt,long execution)
            {Position=position;PulseAt=pulseAt;Execution=execution;}
        }

        void MarkEcho(V position,string target)
        {
            echoMarkedThisShot=true;
            var mark=new EchoMark(position,Elapsed+EchoDelay,++execution);
            echoMarks.Add(mark);
            Emit("echo.marked",target,mark.Execution,EchoDelay);
        }

        void StepEchoMarks()
        {
            for(int i=echoMarks.Count-1;i>=0;i--)
            {
                var mark=echoMarks[i];
                if(Elapsed<mark.PulseAt)continue;
                if(mark.Pulsed)
                {
                    if(Elapsed>=mark.PulseAt+EchoFlash)echoMarks.RemoveAt(i);
                    continue;
                }

                mark.Pulsed=true;
                Emit("echo.pulsed","",mark.Execution,EchoRadius);
                foreach(var enemy in Enemies)
                {
                    if(!enemy.Alive||V.Distance(mark.Position,enemy.Position)>EchoRadius||
                        !physics.Visible(mark.Position,enemy.Position))continue;
                    float health=enemy.Health;
                    DamageEnemy(enemy,EchoDamage,mark.Execution,mark.Position);
                    if(enemy.Health<health)Emit("echo.hit",enemy.Id,mark.Execution,health-enemy.Health);
                }
            }
        }
        void ComposeFoundryEnemies(string space,bool repeatPressure,bool repeatOvens)
        {
            Enemies.Clear();if(ArchiveRunEnabled&&WorldGraph.ArchiveRoom(space)){ComposeArchiveEnemies(space);return;}if(TramaFoundry&&WorldGraph.DownstreamSpace(space)){ComposeDownstreamEnemies(space);return;}if(WorldGraph.TesituraSpace(space)){ComposeCostura(space);if(space==WorldGraph.CosturaKiln)Enemies.Add(new Combatant("tesitura.portero",new V(6,0),role:EnemyRole.Porter){Recovery=1.2f});return;}if(WorldGraph.CosturaSpace(space)){ComposeCostura(space);return;}if(WorldGraph.EvolutionSpace(space)){ComposeEvolutionEnemies(space);return;}if(WorldGraph.FinalSpace(space)){ComposeFinalEnemies(space);return;}if(WorldGraph.EcosSpace(space)){ComposeEcosEnemies(space);return;}if(WorldGraph.ExpansionSpace(space)){ComposeExpansionEnemies(space);return;}
            if(space==WorldGraph.FoundryEntry)return;
            if(space==WorldGraph.Canal)
            {
                Enemies.Add(new Combatant("canal.bomba",new V(6,0),role:EnemyRole.WaterPump){Health=3,Radius=1,Recovery=1.3f});
                return;
            }
            if (TramaFoundry && space == WorldGraph.FoundryPressure)
            {
                Enemies.Add(new Combatant("foundry.portero",new V(-1.6f,-.45f),role:EnemyRole.Porter){Recovery=.85f});
                if (!repeatPressure) return;
                Enemies.Add(new Combatant("foundry.marcador",new V(4.65f,1),true,role:EnemyRole.Marker));
                Enemies.Add(new Combatant("foundry.lanzadera",new V(6.4f,1),true,role:EnemyRole.Shuttle));
                return;
            }
            if (TramaFoundry && space == WorldGraph.FoundryOvens)
            {
                Enemies.Add(new Combatant("foundry.fuelle.escoria",new V(1.1f,-.30f),role:EnemyRole.SlagBellows){Health=40,Radius=.72f,Recovery=.76f});
                if (repeatOvens)
                    Enemies.Add(new Combatant("foundry.lanzadera",new V(6.85f,.65f),true,role:EnemyRole.Shuttle){Recovery=1.25f});
                return;
            }
            if(repeatPressure)
            {
                Enemies.Add(new Combatant("foundry.marcador",new V(4.65f,1),true,role:EnemyRole.Marker));
                Enemies.Add(new Combatant("foundry.lanzadera",new V(6.4f,1),true,role:EnemyRole.Shuttle));
                return;
            }
            if(space==WorldGraph.FoundryMain){
                Enemies.Add(new Combatant("foundry.campana",new V(7,0),role:EnemyRole.FurnaceBell){Health=2,Radius=.9f,Recovery=1.8f});
                // Finite auxiliary prepared in the same encounter; activation does not mutate enumerated collections.
                Enemies.Add(new Combatant("foundry.campana.cerrador",new V(-1,-4),role:EnemyRole.Closer){Health=0,Recovery=1.4f});return;
            }
            if(repeatOvens)
            {
                Enemies.Add(new Combatant("foundry.cerrador",new V(2,-.55f),role:EnemyRole.Closer){Recovery=.95f});
                Enemies.Add(new Combatant("foundry.lanzadera",new V(6.85f,.65f),true,role:EnemyRole.Shuttle){Recovery=1.15f});
                return;
            }
            if(space==WorldGraph.FoundryOvens){Enemies.Add(new Combatant("foundry.portero",new V(3,0),role:EnemyRole.Porter){Recovery=1.2f});return;}
            if(space==WorldGraph.FoundryRegulation){
                Enemies.Add(new Combatant("foundry.marcador",new V(4,2),true,role:EnemyRole.Marker));
                Enemies.Add(new Combatant("foundry.lanzadera",new V(8,-1),true,role:EnemyRole.Shuttle));return;
            }
            Enemies.Add(new Combatant("foundry.cerrador",new V(1,-.5f),role:EnemyRole.Closer));
            if(space==WorldGraph.FoundryPressure)Enemies.Add(new Combatant("foundry.lanzadera",new V(8,0),true,role:EnemyRole.Shuttle));
        }
        bool FoundryDamageAllowed(Combatant e,V source,long id,bool projectile)
        {
            if(IsArchiveKeeper(e)&&(e.AttackState!=3||System.Math.Abs(V.Dot((source-e.Position).normalized,e.Aim))>.61f))
            {
                Emit("enemy.guard",e.Id);
                return false;
            }
            if((e.Role==EnemyRole.CableWinch||e.Role==EnemyRole.SlagBellows||(DistributionEncounter||spaceId==WorldGraph.ReturnWorkshop)&&e.Role==EnemyRole.CrossShuttle)&&e.AttackState!=3){Emit("enemy.guard",e.Id);return false;}
            if(e.Role==EnemyRole.Porter&&e.AttackState!=3&&((source-e.Position).magnitude<.1f||V.Dot((source-e.Position).normalized,e.Aim)>.25f)){Emit("enemy.guard",e.Id);return false;}
            if(e.Role!=EnemyRole.FurnaceBell&&e.Role!=EnemyRole.WaterPump&&e.Role!=EnemyRole.Quietud)return true;
            if(e.AttackState!=3||!projectile&&((source-e.Position).magnitude<e.Radius*.6f||System.Math.Abs(V.Dot((source-e.Position).normalized,e.Aim))>.65f)||id<=0||e.LastDamageExecution==id){Emit("guardian.guarded",e.Id);return false;}
            e.LastDamageExecution=id;return true;
        }
        void FoundryMove(Combatant e,V goal,float dt,float speed)
        {
            V delta=goal-e.Position;if(delta.magnitude<.1f)return;V step=delta.normalized*(speed*dt),before=e.Position;
            e.Position=physics.Move(before,e.Radius,step);
            if(V.Distance(before,e.Position)<step.magnitude*.3f)e.Position=physics.Move(before,e.Radius,V.Perpendicular(delta.normalized)*(speed*dt));
        }
        bool FoundryEnemyStep(Combatant e,float dt)
        {
            if(e.Role==EnemyRole.Standard||e.Role==EnemyRole.Rusher)return false;
            if(e.Role==EnemyRole.CableWinch){StepCableWinch(e,dt);return true;}
            if(e.Role==EnemyRole.SlagBellows){StepSlagBellows(e,dt);return true;}
            if(e.Role==EnemyRole.Quietud){StepQuietud(e,dt);return true;}
            if(e.Role==EnemyRole.WaterPump){StepWaterPump(e,dt);return true;}
            if(e.Role==EnemyRole.FurnaceBell){StepCampana(e,dt);return true;}
            var delta=Player.Position-e.Position;
            if(e.AttackState==3){e.Recovery=N.Max(0,e.Recovery-dt);if(e.Role==EnemyRole.Shuttle)FoundryMove(e,new V(8,e.PatternStep%2==0?3.5f:-3.5f),dt,1.25f);if(e.Recovery<=0)e.AttackState=0;return true;}
            if(e.AttackState==2){
                if(e.Role==EnemyRole.Closer){V before=e.Position;e.Position=physics.Move(before,e.Radius,e.Aim*(4*dt));var d=Player.Position-e.Position;if(d.magnitude<1.25f+Player.Radius&&V.Dot(d.normalized,e.Aim)>.4f&&physics.Visible(e.Position,Player.Position))DamagePlayer(10);}
                e.AttackRemaining=N.Max(0,e.AttackRemaining-dt);if(e.AttackRemaining<=0){e.AttackState=3;e.Recovery=e.Role==EnemyRole.Porter?1.8f:1.15f;}return true;
            }
            if(e.AttackState==1){
                e.AttackRemaining=N.Max(0,e.AttackRemaining-dt);if(e.AttackRemaining>0)return true;
                if(e.Role==EnemyRole.Shuttle){Spawn(e.Position,e.Aim,100f/32,18,10,Team.Enemy,false);e.PatternStep++;e.AttackState=3;e.Recovery=1.4f;}
                else if(e.Role==EnemyRole.Marker){if(V.Distance(Player.Position,e.AttackPoint)<1.15f+Player.Radius&&physics.Visible(e.Position,Player.Position))DamagePlayer(10);e.PatternStep++;e.AttackState=3;e.Recovery=e.PatternStep%2==1?.6f:2.4f;Emit("enemy.zone",e.Id);}
                else if(e.Role==EnemyRole.Porter){if(delta.magnitude<1.65f+Player.Radius&&(delta.magnitude<Player.Radius||V.Dot(delta.normalized,e.Aim)>.7f)&&physics.Visible(e.Position,Player.Position))DamagePlayer(10);e.AttackState=3;e.Recovery=1.8f;Emit("enemy.opening",e.Id);}
                else {e.AttackState=2;e.AttackRemaining=.25f;Emit("enemy.lunge",e.Id);}
                return true;
            }
            e.Recovery=N.Max(0,e.Recovery-dt);
            if(e.Role==EnemyRole.Closer||e.Role==EnemyRole.Porter){
                e.Aim=V.Lerp(e.Aim,delta.normalized,N.Min(1,dt*(e.Role==EnemyRole.Porter?1.1f:4))).normalized;
                if(delta.magnitude>(e.Role==EnemyRole.Porter?1.7f:1.45f))FoundryMove(e,Player.Position,dt,e.Role==EnemyRole.Porter&&!TramaFoundry?.85f:1.65f);
            }
            float range=e.Role==EnemyRole.Marker?10:e.Role==EnemyRole.Shuttle?13:e.Role==EnemyRole.Porter?1.9f:1.7f;
            if(e.Recovery<=0&&delta.magnitude<range&&physics.Visible(e.Position,Player.Position)){
                e.AttackState=1;e.Aim=delta.normalized;e.AttackPoint=Player.Position;e.AttackRemaining=e.Role==EnemyRole.Closer?.75f:e.Role==EnemyRole.Porter?.95f:.9f;Emit("enemy.warning",e.Id);
            }
            return true;
        }
        void StepCampana(Combatant e,float dt)
        {
            if(e.AttackState==4){
                e.AttackRemaining=N.Max(0,e.AttackRemaining-dt);if(e.AttackRemaining>0)return;
                var aux=Enemies.Find(a=>a.Id=="foundry.campana.cerrador");if(aux!=null&&e.PatternStep==1){aux.Health=56;aux.AttackState=0;aux.Recovery=1.4f;Emit("guardian.auxiliary","Un Cerrador entra por el corredor sur");}
                e.AttackState=0;e.Recovery=.8f;return;
            }
            if(e.AttackState==3){e.Recovery=N.Max(0,e.Recovery-dt);if(e.Recovery<=0){e.AttackState=0;e.Recovery=.6f;}return;}
            if(e.AttackState==2){e.AttackRemaining=N.Max(0,e.AttackRemaining-dt);if(e.AttackRemaining<=0){e.AttackState=3;e.Recovery=LatidoVivoEnabled&&!e.LiveContact?3.2f:2.6f;Emit("guardian.opening","Cierre lateral expuesto");}return;}
            if(e.AttackState==1){
                e.AttackRemaining=N.Max(0,e.AttackRemaining-dt);if(e.AttackRemaining>0)return;
                var lane=new Influence(e.Position,e.Aim,18,1.2f);
                if(lane.Contains(Player.Position,Player.Radius)&&physics.Visible(e.Position,Player.Position))DamagePlayer(10);
                e.LiveContact=lane.Contains(Player.Position,Player.Radius)&&physics.Visible(e.Position,Player.Position);e.AttackState=2;e.AttackRemaining=.3f;Emit("guardian.strike","Golpe de corredor");return;
            }
            e.Recovery=N.Max(0,e.Recovery-dt);if(e.Recovery>0)return;
            e.Aim=(Player.Position-e.Position).normalized;e.AttackPoint=Player.Position;e.AttackState=1;e.AttackRemaining=1.05f;Emit("enemy.warning",e.Id);
        }
    }
}
