using System;

namespace NoSpark.Renacimiento
{
    public interface IVigiliaMirrorPhysics
    {
        bool IsVigiliaMirror(object surface);
    }

    public sealed partial class CombatWorld
    {
        public const float VigiliaBossIntegrity=118, VigiliaDiscRange=20, VigiliaWireHalfWidth=.36f;
        readonly bool[] vigiliaMirrors={false,false};
        public Combatant VigiliaHinge {get;private set;}
        public int VigiliaAnchorMask {get;private set;}
        public int VigiliaWire {get;private set;}=-1;
        public int VigiliaDiscIndex {get;private set;}
        public bool VigiliaMirrorAimed(int index)=>vigiliaMirrors[index];
        public bool VigiliaAnchorIntact(int index)=>(VigiliaAnchorMask&(1<<index))==0;

        public static bool IsVigiliaEnemy(EnemyRole role)=>
            role is EnemyRole.Rasante or EnemyRole.Broncista or EnemyRole.Cimbra or EnemyRole.BlindHinge;

        void ComposeVigiliaEncounter(string room)
        {
            Enemies.Clear();
            switch(room)
            {
                case WorldGraph.VigiliaPlatform:
                    Enemies.Add(new Combatant("vigilia.rasante",new V(3.35f,.05f),true,role:EnemyRole.Rasante)
                        {Health=38,Radius=.46f,Recovery=1.5f});
                    break;
                case WorldGraph.VigiliaMarkers:
                    Enemies.Add(new Combatant("vigilia.broncista",new V(5.1f,.15f),true,role:EnemyRole.Broncista)
                        {Health=46,Radius=.55f,Recovery=1.2f});
                    Enemies.Add(new Combatant("vigilia.cimbra",new V(.65f,.58f),role:EnemyRole.Cimbra)
                        {Health=36,Radius=.52f,Recovery=.9f});
                    break;
                case WorldGraph.VigiliaSide:
                    Enemies.Add(new Combatant("vigilia.rasante",new V(3.75f,-.15f),true,role:EnemyRole.Rasante)
                        {Health=33,Radius=.46f,Recovery=1.18f});
                    Enemies.Add(new Combatant("vigilia.cimbra",new V(-.2f,1.2f),role:EnemyRole.Cimbra)
                        {Health=31,Radius=.50f,Recovery=1.25f});
                    break;
                case WorldGraph.VigiliaBoss:
                    VigiliaHinge=new Combatant("vigilia.bisagra",WorldGraph.VigiliaBossOrigin,role:EnemyRole.BlindHinge)
                        {Health=VigiliaBossIntegrity,Radius=.91f,Recovery=1.45f,Aim=-V.right};
                    Enemies.Add(VigiliaHinge);
                    break;
            }
        }

        public void ToggleVigiliaMirror(int index)
        {
            if(!WorldGraph.VigiliaHasMirrors(spaceId)||index<0||index>=vigiliaMirrors.Length)return;
            vigiliaMirrors[index]=!vigiliaMirrors[index];
            Emit("vigilia.lamp",index==0?"norte":"sur",amount:vigiliaMirrors[index]?1:0);
        }

        Projectile SpawnVigiliaDisc(V from,V aim,float damage)
        {
            var shot=Spawn(from,aim,9.8f,VigiliaDiscRange,damage,Team.Enemy,false);
            shot.VigiliaDisc=true;
            shot.BouncesRemaining=1;
            return shot;
        }

        bool TryVigiliaReflection(Projectile shot,SolidSurfaceContact? surface)
        {
            if(!shot.VigiliaDisc||shot.BouncesRemaining<=0||shot.Remaining<=1e-6f||
                !surface.HasValue||!(physics is IVigiliaMirrorPhysics regional)||
                !regional.IsVigiliaMirror(surface.Value.Surface)||!shot.ReflectSurface(surface.Value))return false;
            shot.ReturnVigiliaDisc();
            Emit("vigilia.reflect","disco de cobre",shot.Execution);
            return true;
        }

        int VigiliaAnchorContact(Projectile shot,V from,V to,ref float best)
        {
            if(!shot.VigiliaDisc||!shot.Deflected||VigiliaHinge?.Alive!=true)return -1;
            int selected=-1;
            for(int i=0;i<2;i++)
            {
                if(!VigiliaAnchorIntact(i))continue;
                var hit=Influence.CircleEntry(from,to,WorldGraph.VigiliaAnchor(i),.62f);
                if(!hit.HasValue||hit.Value>=best-1e-6f)continue;
                selected=i;
                best=hit.Value;
            }
            return selected;
        }

        void CutVigiliaAnchor(int index,Projectile shot)
        {
            VigiliaAnchorMask|=1<<index;
            if(VigiliaWire==index)
            {
                VigiliaWire=-1;
                VigiliaHinge.AttackState=0;
                VigiliaHinge.Recovery=1.3f;
            }
            Emit("vigilia.anchor",index==0?"norte":"sur",shot.Execution);
        }

        public V VigiliaRayEnd(V from,V direction,float distance)
        {
            V to=from+direction*distance;
            return V.Lerp(from,to,physics.SolidEntry(from,to,.055f)??1);
        }

        public V VigiliaWireOrigin(int index)=>new(-8.65f,index==0?-2.68f:2.68f);
        public V VigiliaWireEnd(V origin,int index)
        {
            V target=WorldGraph.VigiliaAnchor(index),direction=target-origin;
            return VigiliaRayEnd(origin,direction.normalized,direction.magnitude);
        }

        void StepVigiliaEnemy(Combatant actor,float dt)
        {
            actor.Clock+=dt;
            if(actor==VigiliaHinge)
            {
                StepVigiliaHinge(actor,dt);
                return;
            }
            if(actor.AttackState==1)
            {
                actor.AttackRemaining-=dt;
                if(actor.AttackRemaining>0)return;
                if(actor.Role==EnemyRole.Cimbra)
                {
                    var offset=Player.Position-actor.Position;
                    if(offset.magnitude<2.74f&&V.Dot(offset.normalized,actor.Aim)>.57f&&physics.Visible(actor.Position,Player.Position))
                        DamagePlayer(15);
                }
                else
                {
                    SpawnVigiliaDisc(actor.Position,actor.Aim,actor.Role==EnemyRole.Rasante?11:13);
                    if(actor.Role==EnemyRole.Broncista)
                        Spawn(actor.Position,V.Rotate(actor.Aim,-16),7.6f,14,9,Team.Enemy,false);
                }
                actor.AttackState=3;
                actor.Recovery=actor.Role==EnemyRole.Broncista?1.9f:1.55f;
                Emit("vigilia.launch",actor.Id);
                return;
            }
            actor.Recovery-=dt;
            if(actor.Recovery>0)return;
            actor.AttackState=0;
            V delta=Player.Position-actor.Position;
            float distance=actor.Role==EnemyRole.Cimbra?2.72f:13.7f;
            if(delta.magnitude<distance&&physics.Visible(actor.Position,Player.Position))
            {
                actor.Aim=actor.Role==EnemyRole.Broncista?
                    (WorldGraph.VigiliaMirrorCenter((actor.PatternStep++)%2)-actor.Position).normalized:
                    delta.sqrMagnitude>.001f?delta.normalized:-V.right;
                actor.AttackState=1;
                actor.AttackRemaining=actor.Role==EnemyRole.Cimbra?.96f:1.13f;
                Emit("vigilia.warn",actor.Id);
            }
            else if(actor.Role==EnemyRole.Cimbra)
                actor.Position=physics.Move(actor.Position,actor.Radius,delta.normalized*(1.64f*AtrioWalking(actor)*dt));
        }

        void StepVigiliaHinge(Combatant actor,float dt)
        {
            if(actor.AttackState==1)
            {
                actor.AttackRemaining-=dt;
                if(actor.AttackRemaining>0)return;
                SpawnVigiliaDisc(actor.Position,actor.Aim,14);
                actor.AttackState=2;
                actor.AttackRemaining=1.59f;
                Emit("vigilia.launch",actor.Id);
                return;
            }
            if(actor.AttackState==2)
            {
                actor.AttackRemaining-=dt;
                if(actor.AttackRemaining>0)return;
                VigiliaWire=VigiliaAnchorIntact(VigiliaDiscIndex)?VigiliaDiscIndex:
                    VigiliaAnchorIntact(1-VigiliaDiscIndex)?1-VigiliaDiscIndex:-1;
                if(VigiliaWire<0)
                {
                    actor.AttackState=0;
                    actor.Recovery=.75f;
                    return;
                }
                actor.AttackState=4;
                actor.AttackRemaining=.98f;
                Emit("vigilia.wire.cue",actor.Id,amount:VigiliaWire);
                return;
            }
            if(actor.AttackState==4||actor.AttackState==5)
            {
                actor.AttackRemaining-=dt;
                if(actor.AttackState==5&&!actor.LiveContact)
                {
                    V origin=VigiliaWireOrigin(VigiliaWire);
                    V end=VigiliaWireEnd(origin,VigiliaWire);
                    V direction=end-origin;
                    if(direction.sqrMagnitude>.00001f)
                    {
                        var wire=new Influence(origin,direction,direction.magnitude,VigiliaWireHalfWidth*2);
                        if(wire.Contains(Player.Position,Player.Radius)&&physics.Visible(origin,Player.Position))
                        {
                            actor.LiveContact=true;
                            DamagePlayer(18);
                        }
                    }
                }
                if(actor.AttackRemaining>0)return;
                if(actor.AttackState==4)
                {
                    actor.LiveContact=false;
                    actor.AttackState=5;
                    actor.AttackRemaining=.43f;
                    Emit("vigilia.wire",actor.Id,amount:VigiliaWire);
                    return;
                }
                VigiliaWire=-1;
                actor.AttackState=0;
                actor.Recovery=actor.Health<=VigiliaBossIntegrity*.51f?.56f:1.18f;
                return;
            }
            actor.Recovery-=dt;
            if(actor.Recovery>0||V.Distance(actor.Position,Player.Position)>14.0f)return;
            int pattern=(actor.PatternStep++)%3;
            VigiliaDiscIndex=pattern==1?1:0;
            actor.AttackState=1;
            actor.AttackRemaining=1.15f;
            V goal=pattern==2?Player.Position:WorldGraph.VigiliaMirrorCenter(VigiliaDiscIndex);
            V directionToGoal=goal-actor.Position;
            actor.Aim=directionToGoal.sqrMagnitude>.0001f?directionToGoal.normalized:-V.right;
            Emit("vigilia.warn",actor.Id,amount:VigiliaDiscIndex);
        }
    }
}
