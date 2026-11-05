using NoSpark.Operation;
using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.H13Gameplay
{
    public sealed class ArchiveEncounter : MonoBehaviour
    {
        StageASession session;
        ArchiveRoomSpec spec;
        ArchiveArt art;
        MovingArchiveCover[] covers;
        GameObject[] doors;
        SpriteRenderer[] idle,active;
        ArchivePulse pulse;
        SpriteRenderer terminalOpen,terminalClosed,returnOpen,returnClosed;
        readonly RaycastHit2D[] sight=new RaycastHit2D[64];
        float feedbackTime;
        string feedback="";
        bool recordOpened;
        public ArchiveRoom Id=>spec.Id;
        public int Mask {get;private set;}
        public bool Warns
        {
            get
            {
                if(pulse?.Warning==true)return true;
                foreach(var cover in covers)if(cover.Motion.Phase==CoverPhase.Warning)return true;
                return false;
            }
        }

        internal void Initialize(StageASession stage,ArchiveRoomSpec room,ArchiveArt art,ArchiveProgress progress)
        {
            session=stage;spec=room;this.art=art;
            Mask=stage.Phase==TrialPhase.Cleared?progress.roomMask:0;
            recordOpened=stage.Phase==TrialPhase.Cleared && progress.recordOpened;
            DrawEnvironment();
            covers=new MovingArchiveCover[spec.Rails.Length];
            bool lockedAnchor=stage.Phase==TrialPhase.Cleared && (spec.Id==ArchiveRoom.Stacks || spec.Id==ArchiveRoom.Counterweights);
            for(int i=0;i<covers.Length;i++)
                covers[i]=new MovingArchiveCover(stage,art,transform,spec.Rails[i],i,lockedAnchor && i==0);

            doors=new GameObject[spec.Gates.Length];
            for(int i=0;i<doors.Length;i++)
            {
                var gate=spec.Gates[i];
                var wall=new GameObject("Compuerta del Archivo · colisión").transform;
                wall.SetParent(transform,false);
                wall.localPosition=gate.center;
                wall.gameObject.AddComponent<SolidWall>();
                wall.gameObject.AddComponent<BoxCollider2D>().size=gate.size;
                art.Stamp(stage.Visuals,wall,"interact_exit_gate_closed",Vector2.zero,gate.size,ArchiveArt.Violet,6);
                doors[i]=wall.gameObject;
                art.Stamp(stage.Visuals,transform,"interact_exit_gate_open",gate.center,new Vector2(gate.width*.7f,gate.height),
                    new Color(.21f,.37f,.42f),0);
            }

            idle=new SpriteRenderer[spec.Controls.Length];
            active=new SpriteRenderer[spec.Controls.Length];
            for(int i=0;i<spec.Controls.Length;i++)
            {
                var point=spec.Controls[i].Position;
                string stem=spec.Id==ArchiveRoom.Stacks || spec.Id==ArchiveRoom.Guardian || spec.Id==ArchiveRoom.Counterweights
                    ?"interact_switch":"interact_index";
                bool fragment=(spec.Id==ArchiveRoom.Collation && i>0 && i<4) || (spec.Id==ArchiveRoom.Vault && i==1) ||
                    (spec.Id==ArchiveRoom.Echoes && i==0);
                idle[i]=art.Stamp(stage.Visuals,transform,fragment?"interact_record_fragment":stem+"_off",
                    point,new Vector2(.47f,.36f),StageVisuals.Amber,22);
                active[i]=art.Stamp(stage.Visuals,transform,fragment?"interact_record_complete":stem+"_on",
                    point,new Vector2(.47f,.36f),StageVisuals.Cyan,22);
                var spokes=spec.Id==ArchiveRoom.Labels && i>=1 && i<=3?i+2:spec.Id==ArchiveRoom.Crossing && i<2?3+i:6;
                stage.Visuals.Ring("Control · E",transform,point,.48f,.052f,StageVisuals.Copper,19,spokes);
            }

            if(spec.Pulse.width>0)pulse=new ArchivePulse(stage,art,transform,spec.Pulse);
            if(spec.Id==ArchiveRoom.Guardian)BuildRecordStations();
            Apply();
        }

        void DrawEnvironment()
        {
            var v=session.Visuals;
            var tint=new Color(.10f+spec.Glyph*.006f,.10f,.17f+spec.Glyph*.007f);
            art.Stamp(v,transform,spec.Art,Vector2.zero,new Vector2(19,7.48f),tint,-83);
            foreach(var cover in session.CoverObjects)
            {
                var renderer=cover.GetComponent<SpriteRenderer>();
                if(renderer)renderer.color=ArchiveArt.Slate;
            }
            // Tabs give each floor and work surface a different cadence even with fallback art.
            for(int i=0;i<spec.Glyph;i++)
            {
                float x=-6.75f+i*(13.5f/Mathf.Max(1,spec.Glyph-1));
                v.Line("Junta de placas",transform,new Vector2(x,-3.45f),new Vector2(x,3.45f),.035f,
                    new Color(.22f,.24f,.33f),-77);
                art.Stamp(v,transform,"effect_archive_light",new Vector2(x,3.42f),new Vector2(.52f,.16f),
                    new Color(.32f,.27f,.48f),1);
            }
        }

        void BuildRecordStations()
        {
            var v=session.Visuals;
            var terminal=ArchiveRoomSpec.RecordTerminal;
            terminalClosed=art.Stamp(v,transform,"interact_archive_terminal",terminal,new Vector2(.84f,.77f),
                StageVisuals.Copper,22);
            terminalOpen=art.Stamp(v,transform,"effect_record_restored",terminal,new Vector2(.84f,.77f),
                StageVisuals.Cyan,22);
            var exit=ArchiveRoomSpec.ReturnGate;
            returnClosed=art.Stamp(v,transform,"interact_exit_gate_closed",exit,new Vector2(.52f,.55f),
                new Color(.4f,.34f,.43f),21);
            returnOpen=art.Stamp(v,transform,"interact_exit_gate_open",exit,new Vector2(.52f,.55f),
                StageVisuals.Cyan,21);
            v.Ring("Terminal del registro",transform,terminal,.59f,.055f,StageVisuals.Copper,19,6);
            v.Ring("Confirmar retorno",transform,exit,.58f,.055f,StageVisuals.Copper,19,4);
        }

        void Apply()
        {
            for(int i=0;i<doors.Length;i++)
                doors[i].SetActive(spec.Id==ArchiveRoom.Guardian?!recordOpened:!ArchivePuzzle.DoorOpen(spec.Id,i,Mask));
            for(int i=0;i<idle.Length;i++)
            {
                bool set=(Mask&(1<<i))!=0;
                idle[i].enabled=!set;
                active[i].enabled=set;
            }
            if(terminalClosed)
            {
                terminalClosed.enabled=!recordOpened;terminalOpen.enabled=recordOpened;
                returnClosed.enabled=!recordOpened;returnOpen.enabled=recordOpened;
            }
            Physics2D.SyncTransforms();
        }

        internal void ShowRecordOpened()
        {
            if(recordOpened)return;
            recordOpened=true;
            Apply();
        }

        bool VisibleFromPlayer(Vector2 local)
        {
            Vector2 point=transform.TransformPoint(local);
            Vector2 from=session.Player.Position;
            float distance=Vector2.Distance(from,point);
            return distance<1.15f && (distance<.001f || StagePhysics.Visible(from,point,sight));
        }

        internal bool AtRecordStation(bool returning) =>
            spec.Id==ArchiveRoom.Guardian && VisibleFromPlayer(returning?ArchiveRoomSpec.ReturnGate:ArchiveRoomSpec.RecordTerminal);

        int NearestControl()
        {
            int nearest=-1;float best=1.15f;
            for(int i=0;i<spec.Controls.Length;i++)
            {
                float distance=Vector2.Distance(session.Player.Position,transform.TransformPoint(spec.Controls[i].Position));
                if(distance>=best || !VisibleFromPlayer(spec.Controls[i].Position))continue;
                nearest=i;best=distance;
            }
            return nearest;
        }

        internal bool Interact()
        {
            if(!session.InCombat || session.Paused || session.PanelOpen)return false;
            int index=NearestControl();
            if(index<0)return false;
            bool shifted=covers.Length>0 && covers[0].Motion.ReachedSecond;
            var result=ArchivePuzzle.Act(spec.Id,Mask,index,shifted);
            if(result.ShiftCover && !RequestShift(spec.Id==ArchiveRoom.Guardian?index:0))
            {
                feedback="El anaquel está en un ciclo. Espera a que vuelva a Seguro.";
                feedbackTime=2.8f;
                return true;
            }
            if(Mask!=result.Mask){Mask=result.Mask;Apply();}
            feedback=result.Message;feedbackTime=result.Accepted?4.8f:3.2f;
            return true;
        }

        internal bool RequestShift(int index)=>index>=0 && index<covers.Length && covers[index].Motion.Request();

        internal void Step(float dt)
        {
            feedbackTime=Mathf.Max(0,feedbackTime-dt);
            foreach(var cover in covers)cover.Step(dt);
            bool pulseAllowed=spec.Id!=ArchiveRoom.Crossing || (Mask&1)==0;
            pulse?.Step(dt,pulseAllowed);
        }

        internal string Hint
        {
            get
            {
                string warning="";
                foreach(var cover in covers)
                    if(cover.Motion.Phase==CoverPhase.Warning){warning="Aviso · despeja el carril. ";break;}
                    else if(cover.Motion.Phase==CoverPhase.Moving)warning=cover.Motion.Retreating?"Anaquel retrocede. ":"Anaquel en marcha. ";
                    else if(cover.Motion.Phase==CoverPhase.Recovery && warning.Length==0)warning="Anaquel en recuperación. ";
                if(covers.Length>0 && warning.Length==0)warning="Anaqueles en seguro. ";
                if(pulse?.Warning==true)warning+="Aviso · sal de la franja de eco. ";
                int i=NearestControl();
                string action=feedbackTime>0?feedback:i>=0?"E · "+spec.Controls[i].Label:spec.Objective;
                return warning+action;
            }
        }

        void LateUpdate()
        {
            if(!session || session.InCombat)return;
            pulse?.Stop();
            foreach(var cover in covers)cover.Quiet();
        }
    }
}
