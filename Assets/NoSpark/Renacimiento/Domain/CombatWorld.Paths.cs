using System;

namespace NoSpark.Renacimiento
{
    public sealed partial class CombatWorld
    {
        public const float PathsBossIntegrity=126;
        const float QuarrySpeed=9.8f, QuarryTravel=9.6f;
        public Combatant PathsCaballete { get; private set; }
        public bool SeedNorthClosed { get; private set; }=true;

        public static bool IsPathsEnemy(EnemyRole role)=>
            role is EnemyRole.Tizador or EnemyRole.Pesero or EnemyRole.Caballete or EnemyRole.SeedComb;

        void ComposePathsCombat(string room)
        {
            Enemies.Clear();
            switch(room)
            {
                case WorldGraph.PathsEntry:
                    Enemies.Add(new Combatant("paths.tizador",new V(3.3f,-.2f),shooter:true,role:EnemyRole.Tizador)
                        { Health=38,Radius=.48f,Recovery=1.1f });
                    break;
                case WorldGraph.PathsRun:
                    Enemies.Add(new Combatant("paths.pesero",new V(1.4f,.68f),role:EnemyRole.Pesero)
                        { Health=42,Radius=.56f,Recovery=.68f });
                    Enemies.Add(new Combatant("paths.tizador",new V(6.3f,-1.53f),shooter:true,role:EnemyRole.Tizador)
                        { Health=38,Radius=.48f,Recovery=2.1f });
                    break;
                case WorldGraph.PathsBoss:
                    PathsCaballete=new Combatant("paths.caballete",new V(5.4f,0),role:EnemyRole.Caballete)
                        { Health=PathsBossIntegrity,Radius=.84f,Recovery=1.75f,Aim=-V.right };
                    Enemies.Add(PathsCaballete);
                    break;
                case WorldGraph.PathsSeedroom:
                    Enemies.Add(new Combatant("paths.peine",new V(4.6f,0),shooter:true,role:EnemyRole.SeedComb)
                        { Health=58,Radius=.76f,Recovery=1.25f });
                    break;
            }
        }

        public void ToggleSeedShutter()
        {
            if(spaceId!=WorldGraph.PathsSeedroom) return;
            SeedNorthClosed=!SeedNorthClosed;
            Emit("paths.shutter","paths.peine",amount:SeedNorthClosed?1:0);
        }

        public V PathsRayEnd(V from,V direction,float range,float radius=.055f)
        {
            V end=from+direction*range;
            float? blocked=physics.SolidEntry(from,end,radius);
            return blocked.HasValue?V.Lerp(from,end,blocked.Value):end;
        }

        public V QuarryChargeEnd(Combatant actor,float angle=0)=>
            PathsRayEnd(actor.Position,V.Rotate(actor.Aim,angle),QuarryTravel,actor.Radius+.05f);

        void StepPathsEnemy(Combatant actor,float dt)
        {
            actor.Clock+=dt;
            if(actor==PathsCaballete)
            {
                StepCaballete(actor,dt);
                return;
            }
            if(actor.AttackState==1)
            {
                actor.AttackRemaining-=dt;
                if(actor.AttackRemaining>0) return;
                switch(actor.Role)
                {
                    case EnemyRole.Tizador:
                        Spawn(actor.Position,actor.Aim,10.4f,14,12,Team.Enemy,false);
                        Spawn(actor.Position+V.Perpendicular(actor.Aim)*.31f,actor.Aim,8.2f,14,9,Team.Enemy,false);
                        break;
                    case EnemyRole.Pesero:
                        V offset=Player.Position-actor.Position;
                        if(offset.magnitude<2.8f+Player.Radius&&V.Dot(offset.normalized,actor.Aim)>.36f&&
                            physics.Visible(actor.Position,Player.Position)) DamagePlayer(17);
                        break;
                    case EnemyRole.SeedComb:
                        for(int i=-2;i<=2;i++)
                            Spawn(actor.Position,V.Rotate(actor.Aim,i*13),8.35f,14,10,Team.Enemy,false);
                        break;
                }
                actor.AttackState=3;
                actor.Recovery=actor.Role==EnemyRole.SeedComb?1.65f:1.25f;
                Emit("paths.attack",actor.Id);
                return;
            }
            actor.Recovery-=dt;
            if(actor.Recovery>0) return;
            actor.AttackState=0;
            V delta=Player.Position-actor.Position;
            float range=actor.Role==EnemyRole.Pesero?2.62f:13f;
            if(delta.magnitude<range&&physics.Visible(actor.Position,Player.Position))
            {
                actor.Aim=delta.sqrMagnitude>.001f?delta.normalized:-V.right;
                actor.AttackState=1;
                actor.AttackRemaining=actor.Role==EnemyRole.SeedComb?1.38f:1.05f;
                Emit("paths.shown",actor.Id);
                return;
            }
            if(actor.Role==EnemyRole.Pesero)
                actor.Position=physics.Move(actor.Position,actor.Radius,delta.normalized*(1.5f*AtrioWalking(actor)*dt));
        }

        void StepCaballete(Combatant actor,float dt)
        {
            if(actor.AttackState==1)
            {
                actor.AttackRemaining-=dt;
                if(actor.AttackRemaining>0) return;
                actor.AttackState=2;
                actor.AttackRemaining=QuarryTravel/QuarrySpeed;
                actor.LiveContact=false;
                Emit("paths.charge",actor.Id);
                return;
            }
            if(actor.AttackState==2)
            {
                V start=actor.Position, movement=actor.Aim*(QuarrySpeed*dt);
                float? stop=physics.SolidEntry(start,start+movement,actor.Radius);
                actor.Position=stop.HasValue?V.Lerp(start,start+movement,N.Max(0,stop.Value-.035f)):start+movement;
                if(!actor.LiveContact&&V.Distance(actor.Position,Player.Position)<actor.Radius+Player.Radius+.12f&&
                    physics.Visible(actor.Position,Player.Position))
                {
                    actor.LiveContact=true;
                    DamagePlayer(21);
                }
                actor.AttackRemaining-=dt;
                if(!stop.HasValue&&actor.AttackRemaining>0) return;
                bool againstMarker=stop.HasValue&&QuarryMarkerNear(actor.Position);
                if(againstMarker&&actor.LiveFollowUp)
                {
                    actor.LiveFollowUp=false;
                    Emit("paths.marker",actor.Id);
                }
                if(!stop.HasValue&&actor.LiveFollowUp)
                {
                    actor.LiveFollowUp=false;
                    LockCaballete(actor,.82f);
                    return;
                }
                actor.AttackState=3;
                actor.Recovery=againstMarker?1.58f:1.03f;
                return;
            }

            actor.Recovery-=dt;
            if(actor.Recovery>0) return;
            actor.AttackState=0;
            V delta=Player.Position-actor.Position;
            if(delta.magnitude>6.8f)
            {
                actor.Position=physics.Move(actor.Position,actor.Radius,delta.normalized*(2.3f*dt));
                return;
            }
            if(!physics.Visible(actor.Position,Player.Position))
            {
                V side=V.Perpendicular(delta.normalized)*(actor.Position.y>=0?1:-1);
                actor.Position=physics.Move(actor.Position,actor.Radius,side*(1.9f*dt));
                return;
            }
            actor.LiveFollowUp=actor.Health<=PathsBossIntegrity*.5f;
            LockCaballete(actor,1.22f);
        }

        void LockCaballete(Combatant actor,float warning)
        {
            V delta=Player.Position-actor.Position;
            actor.Aim=delta.sqrMagnitude>.001f?delta.normalized:-V.right;
            actor.AttackState=1;
            actor.AttackRemaining=warning;
            Emit("paths.shown",actor.Id);
        }

        static bool QuarryMarkerNear(V p)
        {
            foreach(var box in WorldGraph.PathsObstacles(WorldGraph.PathsBoss))
                if(box.Contains(p,1.1f)) return true;
            return false;
        }
    }
}
