using NoSpark.Core;
using UnityEngine;
namespace NoSpark.StageA
{
    public sealed class ImpulseBellows:MonoBehaviour
    {
        StageASession s;Vector2 origin,direction;float remaining,active;bool warning;
        SpriteRenderer marker;
        readonly RaycastHit2D[] hits=new RaycastHit2D[64];
        public bool Active=>active>0;
        public int DisplacedEnemies {get;private set;}
        public static System.Action<bool> SupportCue; // true: warning began; false: pulse actually activated.
        public static readonly Vector2 DepotClearance=new Vector2(-6.8f,2.7f);
        public static bool Safe(Vector2 origin,Vector2 direction,EncounterDefinition objective)
        {
            Vector2 end=origin+direction*StageRules.U(110);
            foreach(var p in new[]{RoomLayout.Spawn,RoomLayout.Exit,RoomLayout.Relay,DepotClearance})
                if(StageRules.SegmentDistance(p,origin,end)<1.3f)return false;
            if(objective && objective.interactions!=null)foreach(var p in objective.interactions)
                if(StageRules.SegmentDistance(p,origin,end)<1.3f)return false;
            return true;
        }
        public void Initialize(StageASession owner,Vector2 point,Vector2 aim,float delay)
        {
            s=owner;origin=point;direction=aim.normalized;remaining=delay;
            marker=s.Visuals.MakeSprite("Fuelle · triángulo hueco",transform,origin,Vector2.one*.4f,StageVisuals.Copper,3);
            s.Visuals.Line("Corredor 40 × 110 px",transform,origin,origin+direction*StageRules.U(110),StageRules.U(40),new Color(.9f,.75f,.4f,.12f),1);
        }
        bool Contains(Vector2 p,float radius)
        {
            Vector2 delta=p-origin;float along=Vector2.Dot(delta,direction);
            return along>=-radius && along<=StageRules.U(110)+radius && Mathf.Abs(Vector2.Dot(delta,Vector2.Perpendicular(direction)))<=StageRules.U(20)+radius;
        }
        public void Tick(float dt)
        {
            active=Mathf.Max(0,active-dt);remaining-=dt;
            if(remaining>0)return;
            if(!warning){warning=true;remaining=.8f;marker.color=Color.white;SupportCue?.Invoke(true);return;}
            if(!s.HasEnvironmentalSlot){s.Notify("Fuelle en espera · límite de dos peligros.");return;}
            warning=false;remaining=4.2f;active=.2f;marker.color=StageVisuals.Copper;SupportCue?.Invoke(false);
            foreach(var e in s.Enemies)if(e.Alive && Contains(e.Position,e.Radius)){Vector2 before=e.Position;s.ApplyImpulse(e,e.Position-direction,32,false,0);if((e.Position-before).sqrMagnitude>.000001f)DisplacedEnemies++;}
            if(Contains(s.Player.Position,s.Player.Radius))
                s.Player.Teleport(StagePhysics.Move(s.Player.Position,s.Player.Radius,direction*StageRules.U(32),hits,false));
        }
        public void Stop(){enabled=false;active=0;}
    }
}
