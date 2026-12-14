using System;
namespace NoSpark.Renacimiento
{
    public enum EnemyRole { Standard, Rusher, Marker, Closer, Shuttle, Porter, FurnaceBell, WaterPump, Quietud, CrossShuttle, RailKeeper, Stapler, LoadDistributor, SlagBellows, CableWinch, DispatchProwler, SootRondador, NestBuilder, Picket, RollingScreen, RopeRegulator, CinderPress, RotarySieve, WaxSealer, BrassIndex, Compas, Horquilla, Condensador, Bobinador, Custodio, Sembradora, Tirabrida, Velero, Desanudadora, Cucharero, Decantador, Bivalva, Tizador, Pesero, Caballete, SeedComb, Rasante, Broncista, Cimbra, BlindHinge, AtrioCable, AtrioTender, AtrioSetter, AtrioHoist }

    // Same CombatWorld and clock. Authored review composition; never campaign state.
    public sealed partial class CombatWorld
    {
        void ComposeDespertar(string space)
        {
            Enemies.Clear();
            if(space==WorldGraph.Regulator){
                Enemies.Add(new Combatant("marcador",new V(1.8f,1.25f),true,role:EnemyRole.Marker));
                Enemies.Add(new Combatant("embestidor",new V(-.8f,-2.7f),role:EnemyRole.Rusher));
                Enemies.Add(new Combatant("lanzadera.aire",new V(6,1.25f),true));
            }else{
                Enemies.Add(new Combatant("cerrador",new V(-2.7f,-.1f)));
                Enemies.Add(new Combatant("lanzadera.baja",new V(5.2f,-1.9f),true));
                Enemies.Add(new Combatant("lanzadera.alta",new V(5.2f,1.5f),true));
            }
        }
        bool SpecialEnemyStep(Combatant e,float dt)
        {
            if(e.Role==EnemyRole.DispatchProwler){StepDispatchProwler(e,dt);return true;}
            if(EvolutionEnemyStep(e,dt))return true;
            if(Room!=null&&FoundryEnemyStep(e,dt))return true;
            if(e.Role==EnemyRole.Standard)return false;
            if(e.AttackState==1){
                e.AttackRemaining=N.Max(0,e.AttackRemaining-dt);
                if(e.AttackRemaining>1e-5f)return true;
                if(e.Role==EnemyRole.Marker){
                    Emit("enemy.zone",e.Id);
                    if(V.Distance(Player.Position,e.AttackPoint)<=1.15f+Player.Radius&&physics.Visible(e.Position,Player.Position))DamagePlayer(10);
                    e.AttackState=0;e.Recovery=2.4f;
                }else{e.AttackState=2;e.AttackRemaining=.55f;Emit("enemy.charge",e.Id);}
                return true;
            }
            if(e.AttackState==2){
                V before=e.Position;float travel=8*N.Min(dt,e.AttackRemaining);
                V next=physics.Move(before,e.Radius,e.Aim*travel);
                // Swept actor test; the wall-clipped endpoint limits contact, preventing damage through cover.
                var contact=Influence.CircleEntry(before,next,Player.Position,e.Radius+Player.Radius);
                e.Position=next;e.AttackRemaining=N.Max(0,e.AttackRemaining-dt);
                if(contact.HasValue&&physics.Visible(before,Player.Position)){DamagePlayer(10);e.AttackRemaining=0;}
                if(e.AttackRemaining<=1e-5f||V.Distance(before,next)<travel*.5f){e.AttackState=0;e.Recovery=1.6f;Emit("enemy.opening",e.Id);}
                return true;
            }
            e.Recovery=N.Max(0,e.Recovery-dt);V delta=Player.Position-e.Position;
            if(e.Recovery<=1e-5f&&delta.magnitude<(e.Role==EnemyRole.Marker?8:6)&&physics.Visible(e.Position,Player.Position)){
                e.Aim=delta.sqrMagnitude>.001f?delta.normalized:V.right;e.AttackPoint=Player.Position;
                e.AttackState=1;e.AttackRemaining=e.Role==EnemyRole.Marker?.95f:.85f;Emit("enemy.warning",e.Id);
            }
            return true;
        }
    }
}
