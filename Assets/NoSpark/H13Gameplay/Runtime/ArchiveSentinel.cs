using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.H13Gameplay
{
    public sealed class ArchiveSentinel : ArchiveMachine
    {
        public const float WarningTime=1f,SweepTime=.65f,RecoveryTime=1.35f;
        const float HalfArc=41,Range=11.6f;
        int phase;
        float timer;
        bool hit;
        Vector2 axis;
        SpriteRenderer beam,eye;

        public override float MaximumHealth(StageAConfig config)=>config.artilleroHealth;
        public override void Initialize(StageASession session,EnemyActor actor)
        {
            base.Initialize(session,actor);
            Body("enemy_archive_sentinel",new Vector2(.9f,.78f),new Color(.39f,.35f,.55f),10);
            eye=session.Visuals.MakeSprite("Ranura del Centinela",transform,Vector2.zero,new Vector2(.64f,.10f),StageVisuals.Amber,11);
            timer=1.1f+actor.SpawnIndex*.22f;
        }

        public override void Tick(float dt,float speed)
        {
            timer-=dt;
            if(phase==2)
            {
                float t=1-Mathf.Clamp01(timer/SweepTime);
                hit=Sweep(Mathf.Lerp(-HalfArc,HalfArc,t),axis,Range,.19f,beam,hit);
                if(timer<=0){ClearCues();phase=3;timer=RecoveryTime;eye.color=StageVisuals.Cyan;}
                return;
            }
            if(timer>0)return;
            if(phase==3){phase=0;timer=.42f;return;}
            if(phase==1)
            {
                ClearCues();
                beam=Trace(Actor.Position,new Vector2(.1f,.18f),StageVisuals.Amber,7);
                phase=2;timer=SweepTime;hit=false;
                return;
            }
            Vector2 player=Session.Player.Position;
            if(Vector2.Distance(player,Actor.Position)>Range){timer=.28f;return;}
            axis=DirectionTo(player);
            ConeEdges(axis,HalfArc,Range);
            eye.color=StageVisuals.Amber;
            eye.transform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(axis.y,axis.x)*Mathf.Rad2Deg);
            phase=1;timer=WarningTime;
        }
    }
}
