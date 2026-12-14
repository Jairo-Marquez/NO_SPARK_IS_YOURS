namespace NoSpark.Renacimiento
{
    public interface IAdvancedEcho
    {
        bool DoubleEchoEnabled { get; }
    }

    public sealed partial class CombatWorld
    {
        public FoundryRoom Room {get;}
        public bool TramaFoundry { get; }

        public const float EchoDelay=1.25f, EchoRadius=2.25f, EchoFlash=.32f;
        const float EchoDamage=12;
        readonly System.Collections.Generic.List<EchoMark> echoMarks=new System.Collections.Generic.List<EchoMark>();
        EchoMark echoMarkThisShot;
        public bool EchoNeedle {get;private set;}
        public System.Collections.Generic.IReadOnlyList<EchoMark> EchoMarks=>echoMarks;

        public sealed class EchoMark
        {
            public V Position {get;}
            public V? SecondaryPosition {get;internal set;}
            public float PulseAt {get;}
            public bool Pulsed {get;internal set;}
            internal long Execution {get;}
            internal long FirstNeedle {get;}
            internal long Volley {get;}
            internal string FirstTarget {get;}

            internal EchoMark(Projectile needle, string target, float pulseAt, long execution)
            {
                Position=needle.Position;
                FirstNeedle=needle.Execution;
                Volley=needle.EchoVolley;
                FirstTarget=target;
                PulseAt=pulseAt;
                Execution=execution;
            }
        }

        void MarkEcho(Projectile needle, string target)
        {
            if (echoMarkThisShot == null)
            {
                echoMarkThisShot=new EchoMark(needle,target,Elapsed+EchoDelay,++execution);
                echoMarks.Add(echoMarkThisShot);
                Emit("echo.marked",target,echoMarkThisShot.Execution,EchoDelay);
                return;
            }

            var mark=echoMarkThisShot;
            if (mark.Volley==0 || mark.Volley!=needle.EchoVolley || mark.FirstNeedle==needle.Execution ||
                mark.FirstTarget==target || mark.SecondaryPosition.HasValue || mark.Pulsed || Elapsed>=mark.PulseAt) return;
            mark.SecondaryPosition=needle.Position;
            Emit("echo.paired",target,mark.Execution,mark.PulseAt-Elapsed);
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
                if (mark.SecondaryPosition.HasValue) Emit("echo.double.pulsed","",mark.Execution,EchoRadius);
                foreach(var enemy in Enemies)
                {
                    if (!enemy.Alive) continue;
                    bool first=EchoReaches(mark.Position,enemy.Position);
                    var second=mark.SecondaryPosition;
                    if (second.HasValue && !EchoReaches(second.Value,enemy.Position)) second=null;
                    if (!first && !second.HasValue) continue;
                    float health=enemy.Health;
                    DamageEnemy(enemy,first&&second.HasValue?2*EchoDamage:EchoDamage,mark.Execution,
                        first ? mark.Position : second.Value);
                    if(enemy.Health<health)Emit("echo.hit",enemy.Id,mark.Execution,health-enemy.Health);
                }
            }
        }

        bool EchoReaches(V center, V target) => V.Distance(center,target)<=EchoRadius && physics.Visible(center,target);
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
                if (repeatPressure && UseCompas) ComposeCompas(pressure: true);
                else Enemies.Add(new Combatant("foundry.portero",new V(-1.6f,-.45f),role:EnemyRole.Porter){Recovery=.85f});
                if (!repeatPressure) return;
                var marker = new Combatant("foundry.marcador", new V(4.65f,1),true,role:EnemyRole.Marker);
                var shuttle = new Combatant("foundry.lanzadera", new V(6.4f,1),true,role:EnemyRole.Shuttle);
                if (Compas != null) PrepareCompasSupports(marker, shuttle);
                Enemies.Add(marker);
                Enemies.Add(shuttle);
                return;
            }
            if (TramaFoundry && space == WorldGraph.FoundryOvens)
            {
                Enemies.Add(new Combatant("foundry.fuelle.escoria",new V(1.1f,-.30f),role:EnemyRole.SlagBellows){Health=40,Radius=.72f,Recovery=.76f});
                if (repeatOvens && UseCompas) ComposeCompas(pressure: false);
                else if (repeatOvens)
                    Enemies.Add(new Combatant("foundry.lanzadera",new V(6.85f,.65f),true,role:EnemyRole.Shuttle){Recovery=1.25f});
                return;
            }
            if(repeatPressure)
            {
                Enemies.Add(new Combatant("foundry.marcador",new V(4.65f,1),true,role:EnemyRole.Marker));
                Enemies.Add(new Combatant("foundry.lanzadera",new V(6.4f,1),true,role:EnemyRole.Shuttle));
                return;
            }
            if(space==WorldGraph.FoundryMain){ComposeCampana();return;}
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
        bool FoundryDamageAllowed(Combatant e,V source,long id,bool projectile,V launchPosition)
        {
            if (!PilotDamageAllowed(e, source) || !RenacerExpansionDamageAllowed(e, source)) return false;
            if(IsArchiveKeeper(e)&&(e.AttackState!=3||System.Math.Abs(V.Dot((source-e.Position).normalized,e.Aim))>.61f))
            {
                Emit("enemy.guard",e.Id);
                return false;
            }
            if((e.Role==EnemyRole.CableWinch||e.Role==EnemyRole.SlagBellows||(DistributionEncounter||spaceId==WorldGraph.ReturnWorkshop)&&e.Role==EnemyRole.CrossShuttle)&&e.AttackState!=3){Emit("enemy.guard",e.Id);return false;}
            if(e.Role==EnemyRole.Porter&&e.AttackState!=3&&((source-e.Position).magnitude<.1f||V.Dot((source-e.Position).normalized,e.Aim)>.25f)){Emit("enemy.guard",e.Id);return false;}
            if(e.Role!=EnemyRole.FurnaceBell&&e.Role!=EnemyRole.WaterPump&&e.Role!=EnemyRole.Quietud)return true;
            if(e.AttackState!=3||!projectile&&((source-e.Position).magnitude<e.Radius*.6f||System.Math.Abs(V.Dot((source-e.Position).normalized,e.Aim))>.65f)||id<=0||e.LastDamageExecution==id){Emit("guardian.guarded",e.Id);return false;}
            if (!CampanaClosureAllows(e, launchPosition))
            {
                Emit("guardian.guarded", e.Id);
                return false;
            }
            e.LastDamageExecution=id;return true;
        }
        void FoundryMove(Combatant e,V goal,float dt,float speed)
        {
            speed*=StoryWalking(e);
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
            if(e.AttackState==3)
            {
                e.Recovery=N.Max(0,e.Recovery-dt);
                if(e.Role==EnemyRole.Shuttle&&!ReelGuides(e))
                {
                    // Leave the pillar between the two supports rather than anchoring the shuttle behind it.
                    V flank=regulationPressure
                        ? new V(1.28f,e.PatternStep%2==0 ? -3.05f : 1.80f)
                        : new V(8,e.PatternStep%2==0 ? 3.5f : -3.5f);
                    FoundryMove(e,flank,dt,1.25f);
                }
                if(e.Recovery<=0)e.AttackState=0;
                return true;
            }
            if(e.AttackState==2){
                if(e.Role==EnemyRole.Closer){V before=e.Position;e.Position=physics.Move(before,e.Radius,e.Aim*(4*dt));var d=Player.Position-e.Position;if(d.magnitude<1.25f+Player.Radius&&V.Dot(d.normalized,e.Aim)>.4f&&physics.Visible(e.Position,Player.Position))DamagePlayer(10);}
                e.AttackRemaining=N.Max(0,e.AttackRemaining-dt);if(e.AttackRemaining<=0){e.AttackState=3;e.Recovery=e.Role==EnemyRole.Porter?1.8f:1.15f;}return true;
            }
            if(e.AttackState==1){
                e.AttackRemaining=N.Max(0,e.AttackRemaining-dt);if(e.AttackRemaining>0)return true;
                if(e.Role==EnemyRole.Shuttle){Spawn(e.Position,e.Aim,100f/32,18,10,Team.Enemy,false);e.PatternStep++;e.AttackState=3;e.Recovery=1.4f;}
                else if(e.Role==EnemyRole.Marker)
                {
                    if(V.Distance(Player.Position,e.AttackPoint)<1.15f+Player.Radius&&physics.Visible(e.Position,Player.Position))DamagePlayer(10);
                    e.PatternStep++;
                    e.AttackState=3;
                    float longRecovery=regulationPressure ? 1.15f : 2.4f;
                    e.Recovery=e.PatternStep%2==1 ? .6f : longRecovery;
                    Emit("enemy.zone",e.Id);
                }
                else if(e.Role==EnemyRole.Porter){if(delta.magnitude<1.65f+Player.Radius&&(delta.magnitude<Player.Radius||V.Dot(delta.normalized,e.Aim)>.7f)&&physics.Visible(e.Position,Player.Position))DamagePlayer(10);e.AttackState=3;e.Recovery=1.8f;if(RenacerEncounter)RenacerAttackReleased();Emit("enemy.opening",e.Id);}
                else {e.AttackState=2;e.AttackRemaining=.25f;Emit("enemy.lunge",e.Id);}
                return true;
            }
            e.Recovery=N.Max(0,e.Recovery-dt);
            if(e.Role==EnemyRole.Closer||e.Role==EnemyRole.Porter){
                e.Aim=V.Lerp(e.Aim,delta.normalized,N.Min(1,dt*(e.Role==EnemyRole.Porter?1.1f:4))).normalized;
                if(delta.magnitude>(e.Role==EnemyRole.Porter?1.7f:1.45f))FoundryMove(e,Player.Position,dt,e.Role==EnemyRole.Porter&&!TramaFoundry?.85f:1.65f);
            }
            float range=e.Role==EnemyRole.Marker?10:e.Role==EnemyRole.Shuttle?13:e.Role==EnemyRole.Porter?1.9f:1.7f;
            if(e.Recovery<=0&&delta.magnitude<range&&(!RenacerEncounter||RenacerCanWarn(e))&&physics.Visible(e.Position,Player.Position)){
                if (QueuePilotWarning(e)) return true;
                e.AttackState=1;e.Aim=delta.normalized;e.AttackPoint=Player.Position;e.AttackRemaining=e.Role==EnemyRole.Closer?.75f:e.Role==EnemyRole.Porter?.95f:.9f;if(RenacerEncounter)RenacerWarned(e);Emit("enemy.warning",e.Id);
            }
            return true;
        }
        void StepCampana(Combatant e,float dt)
        {
            if (e == RedesignedCampana) { StepRedesignedCampana(e, dt); return; }
            if(e.AttackState==4){
                e.AttackRemaining=N.Max(0,e.AttackRemaining-dt);if(e.AttackRemaining>0)return;
                FinishCampanaTransition(e);return;
            }
            if(e.AttackState==3){e.Recovery=N.Max(0,e.Recovery-dt);if(e.Recovery<=0){e.AttackState=0;e.Recovery=.6f;}return;}
            if(e.AttackState==2){e.AttackRemaining=N.Max(0,e.AttackRemaining-dt);if(e.AttackRemaining<=0){OpenCampana(e);}return;}
            if(e.AttackState==1){
                e.AttackRemaining=N.Max(0,e.AttackRemaining-dt);if(e.AttackRemaining>0)return;
                e.LiveContact=CampanaCorridorTouches(e,e.Aim);
                if(e.LiveContact)DamagePlayer(10);
                e.AttackState=2;e.AttackRemaining=.3f;Emit("guardian.strike","Golpe de corredor");return;
            }
            e.Recovery=N.Max(0,e.Recovery-dt);if(e.Recovery>0)return;
            e.Aim=(Player.Position-e.Position).normalized;e.AttackPoint=Player.Position;e.AttackState=1;e.AttackRemaining=1.05f;Emit("enemy.warning",e.Id);
        }
    }
}
