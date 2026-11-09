using NoSpark.StageA;
using UnityEngine;
namespace NoSpark.Operation
{
    // All timing advances through the session's simulation tick, including warnings and recovery.
    public sealed class FoundryEnemy : EnemyBehaviour
    {
        StageASession s;EnemyActor actor;Rigidbody2D body;GameObject warning;Transform shieldVisual;
        Vector2 facing=Vector2.left,locked,mark;float timer=1.2f;int phase,pattern,sequence;
        readonly RaycastHit2D[] hits=new RaycastHit2D[64];
        public Vector2 Facing=>facing;
        public bool Armored {get;private set;}
        public void EnableArmor(){if(!IsGuardian)Armored=true;}
        public override bool IsGuardian=>GetComponent<EnemyActor>().kind==EnemyKind.Campana;
        public override float Radius=>IsGuardian?.7f:StageRules.U(11);
        public override float MaximumHealth(StageAConfig c)=>IsGuardian?3500:c.podadorHealth;
        public override float IncomingDamageScale(Vector2 origin)
        {
            // The shield is a block while closed, not an unannounced permanent resistance.
            float armor=Armored && Vector2.Dot((origin-actor.Position).normalized,facing)>.5f?.75f:1;
            if(actor.kind!=EnemyKind.Escudero || phase==1 || phase==2)return armor;
            return Vector2.Dot((origin-actor.Position).normalized,facing)>.5f?0:armor;
        }
        public override void Initialize(StageASession session,EnemyActor owner)
        {
            s=session;actor=owner;body=GetComponent<Rigidbody2D>();
            s.Visuals.Ring(owner.kind.ToString(),transform,Vector2.zero,IsGuardian?.95f:.5f,.08f,StageVisuals.Copper,12,actor.kind==EnemyKind.Prensa?4:actor.kind==EnemyKind.Escudero?3:8);
            if(actor.kind==EnemyKind.Escudero || Armored)
            {shieldVisual=new GameObject("Orientación del escudo").transform;shieldVisual.SetParent(transform,false);s.Visuals.Line("Escudo frontal · esperar apertura",shieldVisual,new Vector2(.45f,-.35f),new Vector2(.45f,.35f),.12f,StageVisuals.Cyan,13);}
        }
        public override void Tick(float dt,float speed)
        {
            if(!s.InCombat){Clear();return;}
            if(shieldVisual){shieldVisual.gameObject.SetActive(Armored || phase==0);shieldVisual.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(facing.y,facing.x)*Mathf.Rad2Deg);}
            timer-=dt;
            if(phase==0 && !IsGuardian && actor.kind!=EnemyKind.Prensa && actor.kind!=EnemyKind.Artillero)
            {
                Vector2 delta=s.Player.Position-actor.Position;if(delta.sqrMagnitude>.01f)facing=delta.normalized;
                if(delta.magnitude>1.4f)body.position=StagePhysics.Move(actor.Position,Radius,facing*StageRules.U(58)*speed*dt,hits,false);
                if(delta.magnitude>1.9f)return;
            }
            if(timer>0)return;
            if(phase==0){Announce();return;}
            if(phase==1)
            {
                Clear();Execute();
                if(IsGuardian && pattern==2 && ++sequence<3){phase=3;timer=.5f;return;}
                phase=2;timer=IsGuardian?1.5f:1.1f;return;
            }
            if(phase==3){Announce();return;}
            phase=0;timer=.3f;sequence=0;if(IsGuardian)pattern=(pattern+1)%3;
        }
        void Announce()
        {
            Clear();warning=new GameObject("AVISO Fundición · trayectoria fija");warning.transform.SetParent(s.RoomRoot,false);
            locked=(s.Player.Position-actor.Position).normalized;facing=locked;mark=s.Player.Position;
            if(actor.kind==EnemyKind.Prensa || IsGuardian && pattern==2)
            {
                // One strip at a time. The next blow has its own complete warning.
                mark=new Vector2(0,Mathf.Clamp(mark.y,-2.8f,2.8f));
                s.Visuals.Line("Franja · abandonar eje",warning.transform,new Vector2(-7,mark.y),new Vector2(7,mark.y),.65f,StageVisuals.Danger,3);
                timer=1;
            }
            else if(actor.kind==EnemyKind.Artillero || IsGuardian && pattern==1)
            {
                for(int i=-1;i<=1;i++)
                {Vector2 d=IsGuardian?locked:(Vector2)(Quaternion.Euler(0,0,i*15)*locked);Vector2 origin=actor.Position+(IsGuardian?Vector2.Perpendicular(locked)*i*.75f:Vector2.zero);s.Visuals.Line(IsGuardian?"Fila de presión entre columnas":"Hueco entre proyectiles",warning.transform,origin,origin+d*5,.04f,StageVisuals.Danger,3);}timer=.8f;
            }
            else
            {
                float range=IsGuardian?3:1.5f;
                foreach(int angle in new[]{-50,50})s.Visuals.Line("Borde de cono",warning.transform,actor.Position,actor.Position+(Vector2)(Quaternion.Euler(0,0,angle)*locked)*range,.065f,StageVisuals.Danger,3);
                timer=.6f;
            }
            phase=1;
        }
        void Execute()
        {
            if(actor.kind==EnemyKind.Prensa || IsGuardian && pattern==2)
            {
                Vector2 a=new Vector2(-7,mark.y),b=new Vector2(7,mark.y);s.FlashBeam(a,b,.65f,StageVisuals.Danger);
                if(StageRules.SegmentDistance(s.Player.Position,a,b)<=.325f+s.Player.Radius && StagePhysics.Visible(actor.Position,s.Player.Position,hits))Hurt();
            }
            else if(actor.kind==EnemyKind.Artillero || IsGuardian && pattern==1)
            {
                for(int i=-1;i<=1;i++)
                {Vector2 d=IsGuardian?locked:(Vector2)(Quaternion.Euler(0,0,i*15)*locked);Vector2 origin=actor.Position+(IsGuardian?Vector2.Perpendicular(locked)*i*.75f:Vector2.zero);s.SpawnShot(origin,d,StageRules.U(s.Config.enemyShotSpeed),14,new HitInfo(s.NextExecution(),Team.Enemy,HitSource.EnemyProjectile,s.Config.enemyDamage));}
            }
            else
            {
                Vector2 delta=s.Player.Position-actor.Position;float range=IsGuardian?3:1.5f;
                if(delta.magnitude<=range+s.Player.Radius && Vector2.Dot(delta.normalized,locked)>=Mathf.Cos(50*Mathf.Deg2Rad) && StagePhysics.Visible(actor.Position,s.Player.Position,hits))Hurt();
                s.FlashRing(actor.Position,range,StageVisuals.Danger);
            }
        }
        void Hurt()=>s.Player.Hit(new HitInfo(s.NextExecution(),Team.Enemy,HitSource.EnemyMelee,s.Config.enemyDamage));
        void Clear(){if(warning){Destroy(warning);warning=null;}}
        void OnDisable(){Clear();}
    }
}
