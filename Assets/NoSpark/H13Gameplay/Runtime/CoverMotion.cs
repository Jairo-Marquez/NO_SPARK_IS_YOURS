using System;
using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.H13Gameplay
{
    public enum CoverPhase { Safe, Warning, Moving, Recovery }

    public sealed class CoverMotion
    {
        public const float WarningTime=1,TravelTime=.72f,RecoveryTime=.95f,IdleTime=2.4f;
        public CoverPhase Phase {get;private set;}
        public float Position {get;private set;}
        public float Destination {get;private set;}
        public bool Retreating {get;private set;}
        public bool ReachedSecond {get;private set;}
        float anchor, timer;

        public CoverMotion(float initialIdle=IdleTime,bool atSecondAnchor=false)
        {
            timer=initialIdle;
            Position=Destination=anchor=atSecondAnchor?1:0;
            ReachedSecond=atSecondAnchor;
        }

        public bool Request()
        {
            if(Phase!=CoverPhase.Safe)return false;
            Destination=1-anchor;
            Retreating=false;
            Phase=CoverPhase.Warning;
            timer=WarningTime;
            return true;
        }

        public void Step(float dt,bool automatic,Func<float,float,bool> canMove)
        {
            if(dt<=0)return;
            switch(Phase)
            {
                case CoverPhase.Safe:
                    if(automatic && (timer-=dt)<=0)Request();
                    return;
                case CoverPhase.Warning:
                    if((timer-=dt)<=0)Phase=CoverPhase.Moving;
                    return;
                case CoverPhase.Recovery:
                    if((timer-=dt)<=0){Phase=CoverPhase.Safe;timer=IdleTime;}
                    return;
            }
            float next=Mathf.MoveTowards(Position,Destination,dt/TravelTime);
            if(next!=Position && !canMove(Position,next))
            {
                // A blocked forward step reverses. A blocked retreat waits without pushing actors.
                Destination=anchor;
                Retreating=true;
                if(Position!=anchor)return;
            }
            else Position=next;
            if(Position!=Destination)return;
            anchor=Position;
            ReachedSecond|=anchor==1;
            Phase=CoverPhase.Recovery;
            timer=RecoveryTime;
        }

        public static Rect Swept(Vector2 from,Vector2 to,Vector2 size)
        {
            var min=Vector2.Min(from,to)-size*.5f;
            var max=Vector2.Max(from,to)+size*.5f;
            return Rect.MinMaxRect(min.x,min.y,max.x,max.y);
        }

        public static bool Overlaps(Rect rect,Vector2 center,float radius)
        {
            Vector2 closest=new Vector2(Mathf.Clamp(center.x,rect.xMin,rect.xMax),Mathf.Clamp(center.y,rect.yMin,rect.yMax));
            return (closest-center).sqrMagnitude<=radius*radius;
        }
    }

    internal sealed class MovingArchiveCover
    {
        readonly StageASession session;
        readonly CoverRail rail;
        readonly Transform panel;
        readonly SpriteRenderer closed,open,moving,warning;
        readonly Transform parent;
        public CoverMotion Motion {get;}

        internal MovingArchiveCover(StageASession stage,ArchiveArt art,Transform root,CoverRail rail,int index,bool atSecondAnchor)
        {
            session=stage;this.rail=rail;parent=root;
            Motion=new CoverMotion(CoverMotion.IdleTime+index*.9f,atSecondAnchor);
            panel=new GameObject("Anaquel · sólido móvil").transform;
            panel.SetParent(root,false);
            panel.localPosition=atSecondAnchor?rail.B:rail.A;
            panel.gameObject.AddComponent<SolidWall>();
            panel.gameObject.AddComponent<BoxCollider2D>().size=rail.Size;
            closed=art.Stamp(stage.Visuals,panel,"cover_stack_closed",Vector2.zero,rail.Size,ArchiveArt.Slate,6);
            open=art.Stamp(stage.Visuals,panel,"cover_stack_open",Vector2.zero,rail.Size,ArchiveArt.Violet,6);
            moving=art.Stamp(stage.Visuals,panel,"cover_panel_moving",Vector2.zero,rail.Size,new Color(.65f,.44f,.2f),7);
            warning=art.Stamp(stage.Visuals,root,"cover_panel_warning",rail.B,rail.Size,new Color(1f,.58f,.22f,.4f),3);
            stage.Visuals.Line("Carril · mantener libre",root,rail.A,rail.B,.065f,StageVisuals.Copper,1);
            Paint();
        }

        internal void Step(float dt)
        {
            float before=Motion.Position;
            Motion.Step(dt,rail.Automatic,CanMove);
            if(before!=Motion.Position)
            {
                panel.localPosition=Vector2.Lerp(rail.A,rail.B,Motion.Position);
                Physics2D.SyncTransforms();
            }
            Paint();
        }

        bool CanMove(float from,float to)
        {
            var swept=CoverMotion.Swept(Vector2.Lerp(rail.A,rail.B,from),Vector2.Lerp(rail.A,rail.B,to),rail.Size);
            var min=parent.TransformPoint(new Vector2(swept.xMin,swept.yMin));
            var max=parent.TransformPoint(new Vector2(swept.xMax,swept.yMax));
            var world=Rect.MinMaxRect(min.x,min.y,max.x,max.y);
            if(CoverMotion.Overlaps(world,session.Player.Position,session.Player.Radius+.035f))return false;
            foreach(var enemy in session.Enemies)
                if(enemy.Alive && CoverMotion.Overlaps(world,enemy.Position,enemy.Radius+.035f))return false;
            return true;
        }

        void Paint()
        {
            bool inMotion=Motion.Phase==CoverPhase.Moving;
            closed.enabled=!inMotion && Motion.Position<=.5f;
            open.enabled=!inMotion && !closed.enabled;
            moving.enabled=inMotion;
            warning.enabled=Motion.Phase==CoverPhase.Warning;
            if(warning.enabled)warning.transform.localPosition=Vector2.Lerp(rail.A,rail.B,Motion.Destination);
        }

        internal void Quiet()
        {
            warning.enabled=false;
            moving.enabled=false;
            closed.enabled=Motion.Position<=.5f;
            open.enabled=!closed.enabled;
        }
    }
}
