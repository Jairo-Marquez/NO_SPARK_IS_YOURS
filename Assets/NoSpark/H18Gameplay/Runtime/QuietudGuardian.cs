using NoSpark.StageA;
using NoSpark.H18Signals;
using UnityEngine;
namespace NoSpark.H18Gameplay
{
    // Pairs reuse the published timings/geometry of Campana, Jardinero, Bomba madre and Archivista.
    public sealed class QuietudGuardian:EnemyBehaviour
    {
        public const float Integrity=6000,TransitionSeconds=1;
        StageASession s;EnemyActor actor;Pattern[] patterns;float transition;
        public int CurrentPhase {get;private set;}
        public bool Transitioning=>transition>0;
        public override bool IsGuardian=>true;
        public override float Radius=>.72f;
        public override float MaximumHealth(StageAConfig config)=>Integrity;
        public static int PhaseFor(float health)=>health>4000?0:health>2000?1:2;
        public override void Initialize(StageASession session,EnemyActor target)
        {s=session;actor=target;CurrentPhase=0;SetPair(0,1.5f);s.Visuals.Ring("Quietud · núcleo",transform,Vector2.zero,.92f,.08f,StageVisuals.Amber,12,12);}
        void SetPair(int phase,float initial)
        {patterns=new[]{new Pattern(this,phase*2,initial),new Pattern(this,phase*2+1,initial+.25f)};}
        // Called by the journey simulation, including during posture. Phase transitions never inherit a stun delay.
        public void AdvancePhase(float dt)
        {
            if(!actor || !actor.Alive || !s.InCombat)return;
            int next=PhaseFor(actor.Health);
            if(next!=CurrentPhase)
            {
                foreach(var p in patterns)p.Clear();s.ClearGuardianProjectiles();CurrentPhase=next;
                SetPair(next,.2f);transition=TransitionSeconds;
                H18SignalBus.Emit("heart_pair_transition");s.Notify("Quietud · transición de 1 s · pareja "+(next+1)+"/3.");return;
            }
            transition=Mathf.Max(0,transition-dt);
        }
        public override void Tick(float dt,float speed)
        {if(PhaseFor(actor.Health)!=CurrentPhase){AdvancePhase(0);return;}if(Transitioning || !s.InCombat)return;foreach(var p in patterns)p.Tick(dt,speed);}
        void OnDisable(){if(patterns!=null)foreach(var p in patterns)p.Clear();}
        sealed class Pattern
        {
            readonly QuietudGuardian boss;readonly int kind;readonly RaycastHit2D[] hits=new RaycastHit2D[64];
            float remaining;int state,sequence;GameObject warning;Vector2 aim,first,second;
            StageASession S=>boss.s;EnemyActor A=>boss.actor;
            public Pattern(QuietudGuardian boss,int kind,float initial){this.boss=boss;this.kind=kind;remaining=initial;}
            public void Tick(float dt,float speed)
            {
                remaining-=dt;
                if(state==2 && kind==5)
                {
                    Vector2 old=A.Position;float step=Mathf.Min(dt,Mathf.Max(0,remaining+dt));
                    var next=StagePhysics.Move(old,boss.Radius,aim*StageRules.U(260)*speed*step,hits,false);
                    A.GetComponent<Rigidbody2D>().position=next;
                    if(StageRules.SegmentDistance(S.Player.Position,old,next)<=boss.Radius+S.Player.Radius)Hurt();
                    if(remaining<=0)Recover(1);return;
                }
                if(remaining>0)return;
                if(state==0){Warn();return;}
                if(kind==3)
                {
                    if(state==10){second=S.Player.Position;Mark(second);Line(first);Line(second);state=11;remaining=1;return;}
                    if(state==11){Fire(first);state=12;remaining=.42f;return;}
                    if(state==12){Fire(second);Recover(1.96f);return;}
                }
                Clear();
                switch(kind)
                {
                    case 0:
                        var delta=S.Player.Position-A.Position;
                        if(delta.magnitude<=3+S.Player.Radius && Vector2.Dot(delta.normalized,aim)>=Mathf.Cos(50*Mathf.Deg2Rad) && StagePhysics.Visible(A.Position,S.Player.Position,hits))Hurt();
                        S.FlashRing(A.Position,3,StageVisuals.Danger);Recover(1.8f);break;
                    case 1:
                        foreach(var p in new[]{first,second}){S.FlashRing(p,.75f,StageVisuals.Danger);if(Vector2.Distance(S.Player.Position,p)<=.75f+S.Player.Radius && StagePhysics.Visible(A.Position,S.Player.Position,hits))Hurt();}
                        Recover(1);break;
                    case 2:
                        for(int angle=-180;angle<180;angle+=15)if(Mathf.Abs(angle)>30)
                            S.SpawnShot(A.Position,Turn(aim,angle),StageRules.U(150),12,new HitInfo(S.NextExecution(),Team.Enemy,HitSource.EnemyProjectile,S.Config.enemyDamage));
                        Recover(1.55f);break;
                    case 4:
                        var left=new Vector2(-7,first.y);var right=new Vector2(7,first.y);
                        S.FlashBeam(left,right,.65f,StageVisuals.Danger);
                        if(StageRules.SegmentDistance(S.Player.Position,left,right)<=.325f+S.Player.Radius && StagePhysics.Visible(A.Position,S.Player.Position,hits))Hurt();
                        if(++sequence<3){state=0;remaining=.5f;}else{sequence=0;Recover(1.8f);}break;
                    case 5:state=2;remaining=.62f;break;
                }
            }
            void Warn()
            {
                Clear();warning=new GameObject("Quietud · aviso de patrón "+kind);warning.transform.SetParent(S.RoomRoot,false);
                aim=(S.Player.Position-A.Position).normalized;if(aim==Vector2.zero)aim=Vector2.left;
                first=S.Player.Position;second=new Vector2(Mathf.Clamp(first.x+1.5f,-8.4f,8.4f),Mathf.Clamp(first.y,-3,3));state=1;
                H18SignalBus.Emit("quietud_attack_warn");
                switch(kind)
                {
                    case 0:
                        foreach(int angle in new[]{-50,50})S.Visuals.Line("Cono de Campana",warning.transform,A.Position,A.Position+Turn(aim,angle)*3,.065f,StageVisuals.Danger,3);
                        remaining=.6f;break;
                    case 1:Mark(first);Mark(second);remaining=.8f;break;
                    case 2:
                        for(int angle=-180;angle<180;angle+=15)if(Mathf.Abs(angle)>30)S.Visuals.Line("Anillo de Bomba madre",warning.transform,A.Position+Turn(aim,angle)*.8f,A.Position+Turn(aim,angle)*1.45f,.06f,StageVisuals.Danger,3);
                        S.Visuals.Line("Abertura segura",warning.transform,A.Position+aim*.8f,A.Position+aim*2,.07f,StageVisuals.Cyan,4);remaining=1.05f;break;
                    case 3:Mark(first);state=10;remaining=.57f;break;
                    case 4:
                        first=new Vector2(0,Mathf.Clamp(first.y,-2.8f,2.8f));
                        S.Visuals.Line("Franja de Campana",warning.transform,new Vector2(-7,first.y),new Vector2(7,first.y),.65f,StageVisuals.Danger,3);remaining=1;break;
                    case 5:S.Visuals.Line("Carga fija de Jardinero",warning.transform,A.Position,A.Position+aim*5,boss.Radius*2,StageVisuals.Danger,3);remaining=.8f;break;
                }
            }
            void Mark(Vector2 p)=>S.Visuals.Ring("Posición registrada",warning.transform,p,.75f,.07f,StageVisuals.Danger,3,12);
            void Line(Vector2 p)=>S.Visuals.Line("Repetición de Archivista",warning.transform,A.Position,p,.048f,StageVisuals.Amber,4);
            void Fire(Vector2 p)=>S.SpawnShot(A.Position,(p-A.Position).normalized,StageRules.U(S.Config.enemyShotSpeed),16,new HitInfo(S.NextExecution(),Team.Enemy,HitSource.EnemyProjectile,S.Config.enemyDamage));
            void Hurt()=>S.Player.Hit(new HitInfo(S.NextExecution(),Team.Enemy,HitSource.EnemyMelee,S.Config.enemyDamage));
            void Recover(float duration){Clear();state=0;remaining=duration;}
            public void Clear(){if(warning){warning.SetActive(false);Object.Destroy(warning);warning=null;}}
            static Vector2 Turn(Vector2 p,float angle)=>(Vector2)(Quaternion.Euler(0,0,angle)*p);
        }
    }
}
