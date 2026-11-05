using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.H13Gameplay
{
    public sealed class ArchiveRecorder : ArchiveMachine
    {
        public const float WarningTime=1f;
        float timer;
        Vector2 sample;
        bool locked;
        Rigidbody2D body;
        public override float MaximumHealth(StageAConfig config)=>config.corredorHealth;

        public override void Initialize(StageASession session,EnemyActor actor)
        {
            base.Initialize(session,actor);
            body=GetComponent<Rigidbody2D>();
            Body("enemy_echo_proxy",new Vector2(.74f,.9f),new Color(.24f,.48f,.51f),10);
            session.Visuals.Ring("Registrador · lente",transform,Vector2.zero,.38f,.047f,StageVisuals.Cyan,11,4);
            timer=1.4f+actor.SpawnIndex*.28f;
        }

        public override void Tick(float dt,float speed)
        {
            timer-=dt;
            if(locked)
            {
                if(timer>0)return;
                ClearCues();Project(sample);
                locked=false;timer=1.85f;
                return;
            }
            var player=Session.Player.Position;
            if(timer<=0 && Vector2.Distance(Actor.Position,player)<10.5f &&
                StagePhysics.Visible(Actor.Position,player,Hits))
            {
                sample=player;locked=true;timer=WarningTime;
                TargetMark(sample,1);
                Session.Visuals.Line("Trayectoria registrada",Cues,Actor.Position,sample,.042f,StageVisuals.Amber,5);
                return;
            }
            // It searches laterally for another line during cooldown, and stays fixed while recording.
            Vector2 axis=DirectionTo(player);
            Vector2 lateral=Vector2.Perpendicular(axis)*(Actor.SpawnIndex%2==0?1:-1);
            Vector2 origin=Actor.Position;
            Vector2 next=StagePhysics.Move(origin,Actor.Radius,lateral*StageRules.U(40)*speed*dt,Hits);
            if(Vector2.Distance(next,origin)<.01f)
                next=StagePhysics.Move(origin,Actor.Radius,-lateral*StageRules.U(40)*speed*dt,Hits);
            body.position=next;
        }
    }
}
