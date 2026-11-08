using NoSpark.StageA;
using NoSpark.H18Signals;
using UnityEngine;

namespace NoSpark.H18Gameplay
{
    // The existing Podador/Corredor keep their Core behaviors. Only Vivero H18 uses this controller.
    public sealed class GardenEnemy:EnemyBehaviour
    {
        StageASession s;EnemyActor actor;GameObject warning;float remaining=1.5f;
        int phase,pattern,produced;Vector2 aim;Vector2[] marks;
        readonly RaycastHit2D[] hits=new RaycastHit2D[64];
        public bool WarningActive=>actor && actor.Alive && phase==1 && warning && warning.activeInHierarchy;
        public override bool IsGuardian=>GetComponent<EnemyActor>().kind==EnemyKind.Jardinero;
        public override float MaximumHealth(StageAConfig config)=>IsGuardian?3500:config.podadorHealth;
        public override float Radius=>IsGuardian?.65f:StageRules.U(11);
        public override void Initialize(StageASession session,EnemyActor target){s=session;actor=target;}
        public override void Tick(float dt,float speed)
        {
            remaining-=dt;
            if(actor.kind==EnemyKind.Nido)
            {
                if(remaining<=0 && produced<4)
                {if(s.GetComponent<GardenOperation>().TryBud(actor.Position))produced++;remaining=2;}
                return;
            }
            if(phase==2)
            {
                Vector2 old=actor.Position;
                // Never move beyond the remaining approved 0.62 s charge on a long frame.
                float step=Mathf.Min(dt,Mathf.Max(0,remaining+dt));
                var next=StagePhysics.Move(old,Radius,aim*StageRules.U(260)*speed*step,hits,false);
                actor.GetComponent<Rigidbody2D>().position=next;
                if(StageRules.SegmentDistance(s.Player.Position,old,next)<Radius+s.Player.Radius)Hurt();
                if(remaining<=0){Clear();phase=0;remaining=1;pattern=(pattern+1)%3;}
                return;
            }
            if(remaining>0)return;
            if(phase==0){BeginWarning();return;}
            Clear();
            if(!IsGuardian || pattern==1)
            {
                foreach(var p in marks)
                {s.FlashRing(p,.75f,StageVisuals.Danger);if(Vector2.Distance(s.Player.Position,p)<=.75f+s.Player.Radius)Hurt();}
            }
            else if(pattern==0)
            {
                float distance=Vector2.Distance(actor.Position,s.Player.Position);
                s.FlashRing(actor.Position,3,StageVisuals.Danger);
                if(distance>1+s.Player.Radius && distance<3+s.Player.Radius && StagePhysics.Visible(actor.Position,s.Player.Position,hits))Hurt();
            }
            else {phase=2;remaining=.62f;return;}
            phase=0;pattern=(pattern+1)%3;remaining=1;
        }
        void BeginWarning()
        {
            Clear();warning=new GameObject("Vivero · aviso de ataque");warning.transform.SetParent(s.RoomRoot,false);
            aim=(s.Player.Position-actor.Position).normalized;
            if(!IsGuardian || pattern==1)
            {
                marks=new[]{s.Player.Position,s.Player.Position+Vector2.right*1.5f};
                foreach(var p in marks)s.Visuals.Ring("Semilla · posición registrada",warning.transform,p,.75f,.07f,StageVisuals.Danger,3,12);
                if(IsGuardian)H18SignalBus.Emit("jardinero_seed_warn");
            }
            else if(pattern==0)
            {
                s.Visuals.Ring("Corte · anillo exterior",warning.transform,actor.Position,3,.08f,StageVisuals.Danger,3,32);
                s.Visuals.Ring("Interior seguro",warning.transform,actor.Position,1,.06f,StageVisuals.Cyan,3,24);
                H18SignalBus.Emit("jardinero_cut_warn");
            }
            else
            {
                s.Visuals.Line("Carga · dirección fija",warning.transform,actor.Position,actor.Position+aim*5,Radius*2,StageVisuals.Danger,3);
                H18SignalBus.Emit("jardinero_charge_warn");
            }
            phase=1;remaining=.8f;
        }
        void Hurt()=>s.Player.Hit(new HitInfo(s.NextExecution(),Team.Enemy,HitSource.EnemyMelee,s.Config.enemyDamage));
        void Clear(){if(warning){warning.SetActive(false);Destroy(warning);warning=null;}}
        void OnDisable(){Clear();}
    }
}
