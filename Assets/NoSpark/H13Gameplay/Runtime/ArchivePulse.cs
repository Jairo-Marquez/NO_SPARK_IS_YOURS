using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.H13Gameplay
{
    // Shared wall-clipping contract for fixed echoes, sweeping sentinels and the boss.
    public static class ArchiveBeam
    {
        public static Vector2 End(Vector2 origin,Vector2 direction,float length,RaycastHit2D[] hits)
        {
            if(length<=0 || direction.sqrMagnitude<.0001f)return origin;
            float allowed=length;
            direction=direction.normalized;
            int count=StagePhysics.Cast(origin,.025f,direction,length,hits,false);
            for(int i=0;i<count;i++)
                if(hits[i].collider && hits[i].collider.GetComponent<SolidWall>())
                    allowed=Mathf.Min(allowed,hits[i].distance);
            return origin+direction*allowed;
        }

        public static bool Touches(Vector2 origin,Vector2 end,Vector2 point,float radius,float width,RaycastHit2D[] hits) =>
            (end-origin).sqrMagnitude>.0001f && StageRules.SegmentDistance(point,origin,end)<=radius+width*.5f &&
            ((point-origin).sqrMagnitude<.0001f || StagePhysics.Visible(origin,point,hits));

        internal static void Paint(SpriteRenderer line,Vector2 start,Vector2 end,float width,Color color)
        {
            var delta=end-start;
            line.transform.position=(start+end)*.5f;
            line.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
            ArchiveArt.Resize(line,new Vector2(Mathf.Max(.001f,delta.magnitude),width));
            line.color=color;
        }
    }

    internal sealed class ArchivePulse
    {
        const float WarningStart=2.1f,FireStart=3.1f,FireEnd=3.65f,Cycle=6.2f;
        readonly StageASession session;
        readonly SpriteRenderer field;
        readonly Vector2 localStart;
        readonly Rect rect;
        readonly RaycastHit2D[] hits=new RaycastHit2D[64];
        float time;
        bool hitThisCycle;
        internal bool Warning=>field.enabled && time>=WarningStart && time<FireStart;

        internal ArchivePulse(StageASession stage,ArchiveArt art,Transform parent,Rect rect)
        {
            this.rect=rect;session=stage;
            localStart=new Vector2(rect.xMin,rect.center.y);
            field=art.Stamp(stage.Visuals,parent,"effect_echo_wave",rect.center,rect.size,StageVisuals.Amber,3);
            field.enabled=false;
        }

        internal void Step(float dt,bool enabled)
        {
            if(!enabled){field.enabled=false;return;}
            time+=dt;
            if(time>=Cycle){time%=Cycle;hitThisCycle=false;}
            if(time>=FireStart && time<FireEnd && ActiveVolumes()>=2)time=WarningStart;
            bool firing=time>=FireStart && time<FireEnd;
            field.enabled=time>=WarningStart && time<FireEnd;
            if(!field.enabled)return;
            Vector2 from=field.transform.parent.TransformPoint(localStart);
            Vector2 end=ArchiveBeam.End(from,Vector2.right,rect.width,hits);
            ArchiveBeam.Paint(field,from,end,rect.height,firing?new Color(.88f,.64f,.98f,.82f):new Color(1f,.64f,.25f,.46f));
            if(!firing || hitThisCycle || !ArchiveBeam.Touches(from,end,session.Player.Position,session.Player.Radius,rect.height,hits))return;
            hitThisCycle=true;
            session.Player.Hit(new HitInfo(session.NextExecution(),Team.Environment,HitSource.EnvironmentPulse,session.Config.enemyDamage));
        }

        internal void Stop()=>field.enabled=false;

        int ActiveVolumes()
        {
            int used=0;
            foreach(var pair in session.Pairs)
                if(pair.Charge.Phase==ConductorPhase.Warning || pair.Charge.Phase==ConductorPhase.Cooling)used++;
            foreach(var valve in session.Valves)if(valve.State.Phase==ValvePhase.Active)used++;
            foreach(var device in session.Devices)if(device.Cycle.Phase==DevicePhase.Active)used++;
            return used;
        }
    }
}
