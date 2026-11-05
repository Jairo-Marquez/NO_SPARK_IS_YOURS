using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.H13Gameplay
{
    public enum ArchivistBeat { Observe, SecondSample, ReplayWarning, SecondReplay, SweepWarning, Sweep, Recovery }

    public sealed class ArchivistGuardian : ArchiveMachine
    {
        public const int Integrity=4200;
        public const float SweepThreshold=.5f,ReplayWarning=1f,SweepWarning=1.1f;
        const float SweepDuration=.86f,HalfArc=48f,Range=14f;
        float timer;
        Vector2 first,second,axis;
        bool sweepHit;
        int sweepIndex;
        SpriteRenderer idle,attacking,exposed,beam;
        public ArchivistBeat Beat {get;private set;}
        public bool SecondPhase=>Actor && Actor.Health<=Integrity*SweepThreshold;
        public override bool IsGuardian=>true;
        public override float Radius=>.72f;
        public override float MaximumHealth(StageAConfig config)=>Integrity;

        public override void Initialize(StageASession session,EnemyActor actor)
        {
            base.Initialize(session,actor);
            idle=Body("boss_archivist_idle",new Vector2(1.6f,1.46f),new Color(.43f,.36f,.57f),10);
            attacking=Body("boss_archivist_attack",new Vector2(1.6f,1.46f),new Color(.76f,.48f,.29f),10);
            exposed=Body("boss_archivist_exposed",new Vector2(1.6f,1.46f),new Color(.23f,.61f,.65f),10);
            session.Visuals.Ring("Cuerpo de anclaje del guardián",transform,Vector2.zero,.88f,.065f,StageVisuals.Copper,12,8);
            Enter(ArchivistBeat.Observe,1.45f);
        }

        public override void Tick(float dt,float speed)
        {
            timer-=dt;
            if(Beat==ArchivistBeat.Sweep)
            {
                float progress=1-Mathf.Clamp01(timer/SweepDuration);
                sweepHit=Sweep(Mathf.Lerp(-HalfArc,HalfArc,progress),axis,Range,.24f,beam,sweepHit);
                if(timer<=0)Recover();
                return;
            }
            if(timer>0)return;
            switch(Beat)
            {
                case ArchivistBeat.Observe:
                    first=Session.Player.Position;
                    TargetMark(first,1);
                    Session.Notify("Archivista · primera posición registrada.");
                    Enter(ArchivistBeat.SecondSample,.57f);
                    break;
                case ArchivistBeat.SecondSample:
                    second=Session.Player.Position;
                    TargetMark(second,2);
                    WarnLine(first);WarnLine(second);
                    Session.Notify("Archivista · repetirá los dos tiros. Sal de las huellas.");
                    Enter(ArchivistBeat.ReplayWarning,ReplayWarning);
                    break;
                case ArchivistBeat.ReplayWarning:
                    Project(first);
                    Enter(ArchivistBeat.SecondReplay,.42f);
                    break;
                case ArchivistBeat.SecondReplay:
                    Project(second);
                    if(SecondPhase)BeginSweep();else Recover();
                    break;
                case ArchivistBeat.SweepWarning:
                    ClearCues();
                    beam=Trace(Actor.Position,new Vector2(.16f,.24f),StageVisuals.Amber,7);
                    sweepHit=false;
                    Enter(ArchivistBeat.Sweep,SweepDuration);
                    break;
                case ArchivistBeat.Recovery:
                    Enter(ArchivistBeat.Observe,.58f);
                    break;
            }
        }

        void WarnLine(Vector2 mark)
        {
            Vector2 p=Actor.Position;
            Vector2 end=ArchiveBeam.End(p,DirectionTo(mark),Mathf.Max(.01f,Vector2.Distance(p,mark)),Hits);
            Session.Visuals.Line("Tiro que se repetirá",Cues,p,end,.048f,StageVisuals.Amber,6);
        }

        void BeginSweep()
        {
            ClearCues();
            axis=DirectionTo(Session.Player.Position);
            var room=Session.RoomRoot.GetComponent<ArchiveEncounter>();
            if(room)room.RequestShift(sweepIndex++%2);
            ConeEdges(axis,HalfArc,Range);
            Session.Notify("Archivista · barrido. Usa la cara protegida del anaquel.");
            Enter(ArchivistBeat.SweepWarning,SweepWarning);
        }

        void Recover()
        {
            ClearCues();
            Session.Notify("Archivista · recuperación. Ventana para atacar.");
            Enter(ArchivistBeat.Recovery,SecondPhase?1.65f:1.38f);
        }

        void Enter(ArchivistBeat beat,float duration)
        {
            Beat=beat;timer=duration;
            idle.enabled=beat==ArchivistBeat.Observe || beat==ArchivistBeat.SecondSample;
            exposed.enabled=beat==ArchivistBeat.Recovery;
            attacking.enabled=!idle.enabled && !exposed.enabled;
        }
    }
}
