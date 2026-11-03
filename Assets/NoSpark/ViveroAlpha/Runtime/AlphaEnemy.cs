using UnityEngine;
using NoSpark.StageA;
namespace NoSpark.ViveroAlpha {
 // Only attached by the Alpha journey. Existing actors never execute this code.
 public sealed class AlphaEnemy : EnemyBehaviour {
  StageASession s; EnemyActor actor; float timer=1.5f; int pattern,phase; int produced;
  Vector2[] marks; Vector2 direction; GameObject warning;
  readonly RaycastHit2D[] hits=new RaycastHit2D[64];
  public override bool IsGuardian => GetComponent<EnemyActor>().kind==EnemyKind.Jardinero;
  public override float Radius => IsGuardian ? .65f : StageRules.U(11);
  public override float MaximumHealth(StageAConfig c)=>IsGuardian ? 3500 : c.podadorHealth;
  public override void Initialize(StageASession session,EnemyActor owner){s=session;actor=owner;
   session.Visuals.Ring(owner.kind.ToString(),transform,Vector2.zero,IsGuardian?.85f:.5f,.09f,StageVisuals.Copper,10,IsGuardian?12:6);
  }
  public override void Tick(float dt,float speed){
   timer-=dt;
   if(actor.kind==EnemyKind.Nido){
    if(timer<=0 && produced<4){var director=s.GetComponent<AlphaDirector>();
     Vector2 point=actor.Position+Vector2.down*1.2f;
     if(director && director.TryBud(point)){produced++;}timer=2;
    }return;
   }
   if(phase==2){
    Vector2 old=actor.Position;GetComponent<Rigidbody2D>().position=StagePhysics.Move(old,Radius,direction*StageRules.U(260)*speed*dt,hits,false);
    if(StageRules.SegmentDistance(s.Player.Position,old,actor.Position)<Radius+s.Player.Radius)Hurt();
    if(timer<=0){phase=0;timer=1.2f;Clear();}return;
   }
   if(timer>0)return;
   if(phase==0){
    Clear();warning=new GameObject("Aviso Alpha · sin colisión");warning.transform.SetParent(s.RoomRoot,false);
    direction=(s.Player.Position-actor.Position).normalized;
    if(!IsGuardian || pattern==1){
     marks=new[]{s.Player.Position,s.Player.Position+Vector2.right*1.5f};
     foreach(var p in marks)s.Visuals.Ring("Semilla marcada",warning.transform,p,.75f,.07f,StageVisuals.Danger,3,12);
    }else if(pattern==0){
     s.Visuals.Ring("Corte radial · borde exterior",warning.transform,actor.Position,3,.08f,StageVisuals.Danger,3,32);
     s.Visuals.Ring("Sector interior seguro",warning.transform,actor.Position,1,.06f,StageVisuals.Cyan,3,24);
    }else s.Visuals.Line("Carga bloqueada por jardineras",warning.transform,actor.Position,actor.Position+direction*5,.7f,StageVisuals.Danger,3);
    phase=1;timer=.8f;return;
   }
   Clear();
   if(!IsGuardian || pattern==1){foreach(var p in marks){s.FlashRing(p,.75f,StageVisuals.Danger);if(Vector2.Distance(p,s.Player.Position)<=.75f+s.Player.Radius)Hurt();}}
   else if(pattern==0){float d=Vector2.Distance(actor.Position,s.Player.Position);s.FlashRing(actor.Position,3,StageVisuals.Danger);if(d>1+s.Player.Radius && d<3+s.Player.Radius && StagePhysics.Visible(actor.Position,s.Player.Position,hits))Hurt();}
   else{phase=2;timer=.62f;pattern=0;return;}
   pattern=(pattern+1)%3;phase=0;timer=1.5f;
  }
  void Hurt()=>s.Player.Hit(new HitInfo(s.NextExecution(),Team.Enemy,HitSource.EnemyMelee,s.Config.enemyDamage));
  void Clear(){if(warning){Destroy(warning);warning=null;}}
  void OnDisable(){Clear();}
 }
}