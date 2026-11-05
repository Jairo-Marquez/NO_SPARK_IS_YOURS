using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.H12Gameplay
{
    public sealed class LivingEncounter : MonoBehaviour
    {
        private LivingReservoirLink link;
        private StageASession session;
        private RoomSpec spec;
        private LivingScenario scenario;
        private Vector2[] controls;
        private GameObject[] gates, idle, enabledControls;
        private SpriteRenderer field;
        private Rect area;
        private readonly RaycastHit2D[] sight=new RaycastHit2D[64];
        private float clock=0, hitCooldown;
        private string feedback="";
        private float feedbackTime;
        private const float WarningStart=1.5f, ActiveStart=2.5f, ActiveEnd=4.5f, Cycle=7f;
        public int Mask {get;private set;}
        public bool Warning=>spec.RiskEnabled(Mask) && clock>=WarningStart && clock<ActiveStart;
        public bool Ready=>spec.Complete(Mask);
        public static bool Recovery(float time)=>time>=ActiveEnd;

        internal void Initialize(LivingReservoirLink link,StageASession s,LivingScenario layout,int mask)
        {
            this.link=link;session=s;scenario=layout;spec=layout.Spec;Mask=mask;
            controls=System.Array.ConvertAll(spec.Controls,scenario.Point);
            area=scenario.Area(spec.Risk);
            link.Stamp(s,spec.Art,Vector2.zero,new Vector2(19,7.5f),new Color(.10f,.18f,.24f),-84);
            foreach(var cover in s.CoverObjects)
            {
                var sprite=cover.GetComponent<SpriteRenderer>();
                if(sprite)sprite.color=new Color(.34f,.47f,.52f);
            }
            gates=new GameObject[spec.Gates.Length];
            for(int i=0;i<gates.Length;i++)
            {
                var gate=scenario.Area(spec.Gates[i]);
                var go=s.Visuals.MakeSprite("Tramo cerrado",transform,gate.center,gate.size,new Color(.16f,.34f,.40f),5).gameObject;
                go.AddComponent<SolidWall>();
                go.AddComponent<BoxCollider2D>().size=Vector2.one;
                gates[i]=go;
            }
            idle=new GameObject[controls.Length];enabledControls=new GameObject[controls.Length];
            for(int i=0;i<controls.Length;i++)
            {
                string key=spec.Id==0 || spec.Id==6?"valve":i==controls.Length-1?"checkpoint":"lever";
                string off=key=="checkpoint"?"off":"idle";
                string on=key=="checkpoint"?"on":"active";
                idle[i]=link.Stamp(s,"interact_"+key+"_"+off,controls[i],Vector2.one*.42f,StageVisuals.Amber,21).gameObject;
                enabledControls[i]=link.Stamp(s,"interact_"+key+"_"+on,controls[i],Vector2.one*.42f,StageVisuals.Cyan,21).gameObject;
                s.Visuals.Ring("E · control",transform,controls[i],.51f,.035f,StageVisuals.Copper,19,6);
            }
            string[] hazards={"hazard_pressure_jet","hazard_current_lane","hazard_electric_leak","hazard_falling_debris"};
            field=link.Stamp(s,hazards[(int)spec.Type],area.center,area.size,StageVisuals.Amber,2);
            field.enabled=false;
            foreach(var enemy in s.Enemies)
            {
                var id=enemy.kind==EnemyKind.Artillero?"enemy_canal_sentry":enemy.kind==EnemyKind.Corredor?
                    "enemy_pressure_drone":"enemy_water_scrapper";
                if(!link.Find(id))continue;
                var mark=link.Stamp(s,id,Vector2.zero,Vector2.one*.57f,Color.white,9);
                mark.transform.SetParent(enemy.transform,false);
            }
            Apply();
        }

        private void Apply()
        {
            for(int i=0;i<gates.Length;i++)gates[i].SetActive(!spec.GateOpen(i,Mask));
            for(int i=0;i<controls.Length;i++)
            {
                bool active=(Mask&(1<<i))!=0;
                idle[i].SetActive(!active);enabledControls[i].SetActive(active);
            }
            if(!spec.RiskEnabled(Mask))field.enabled=false;
            Physics2D.SyncTransforms();
        }

        private int Nearby()
        {
            int nearest=-1;
            float distance=1.15f;
            for(int i=0;i<controls.Length;i++)
            {
                if((Mask&(1<<i))!=0)continue;
                var d=Vector2.Distance(controls[i],session.Player.Position);
                if(d>=distance || d>.001f && !StagePhysics.Visible(session.Player.Position,controls[i],sight))continue;
                distance=d;nearest=i;
            }
            return nearest;
        }

        public bool Interact()
        {
            if(!session.InCombat || session.Paused || session.PanelOpen)return false;
            int control=Nearby();
            if(control<0)return false;
            if(!spec.TryAct(Mask,control,Recovery(clock),out int next))
            {
                feedback=(spec.Id==0 && control==0 || spec.Id==1)?"Espera la pausa antes de accionar.":"Completa el paso anterior.";
                feedbackTime=1.4f;
                return true;
            }
            Mask=next;Apply();
            if(spec.Id==4 && control<2)
                feedback=control==0?"La última marca de agua queda bajo las juntas.":"El limo se acumuló del lado de la entrada.";
            else feedback=Ready?"Mecanismos listos. Despeja las amenazas restantes.":"Acción confirmada. Busca el siguiente control.";
            feedbackTime=2.2f;
            var effect=Ready?"effect_route_success":spec.Type==HydraulicRisk.Current?"effect_water_flow":
                spec.Type==HydraulicRisk.Pressure?"effect_steam":spec.Type==HydraulicRisk.Electric?"effect_spark":"effect_splash";
            var cue=link.Stamp(session,effect,controls[control],Vector2.one*.42f,StageVisuals.Cyan,22);
            Destroy(cue.gameObject,1.2f);
            return true;
        }

        public string Hint
        {
            get
            {
                int index=Nearby();
                string risk=!spec.RiskEnabled(Mask)?"Controlado":Recovery(clock)?"Pausa segura":
                    clock>=ActiveStart?"Peligro activo":clock>=WarningStart?"Aviso: apártate":"En espera";
                string line=feedbackTime>0?feedback:index>=0?"E · "+spec.Actions[index]:
                    Ready?"Controles listos · despeja las amenazas.":spec.Objective;
                return spec.Name+" · "+risk+"\n"+line;
            }
        }

        public void Step(float dt)
        {
            feedbackTime=Mathf.Max(0,feedbackTime-dt);
            if(!spec.RiskEnabled(Mask)){field.enabled=false;return;}
            hitCooldown=Mathf.Max(0,hitCooldown-dt);
            clock=Mathf.Repeat(clock+dt,Cycle);
            bool slot=ActiveVolumes()<2;
            if(!slot && clock>=ActiveStart && clock<ActiveEnd)clock=WarningStart;
            bool active=clock>=ActiveStart && clock<ActiveEnd;
            field.enabled=clock>=WarningStart && clock<ActiveEnd;
            field.color=active?new Color(.39f,.84f,.97f,.72f):new Color(1f,.67f,.23f,.46f);
            if(!active || !area.Contains(session.Player.Position))return;
            if(spec.Type==HydraulicRisk.Current)
            {
                var direction=spec.Id==5?Vector2.left:scenario.Point(Vector2.up);
                session.Player.ApplyCurrent(direction*StageRules.U(25)*dt);
            }
            else if(hitCooldown<=0)
            {
                hitCooldown=.65f;
                session.Player.Hit(new HitInfo(session.NextExecution(),Team.Environment,HitSource.EnvironmentPulse,
                    session.Config.enemyDamage));
            }
        }

        private int ActiveVolumes()
        {
            int used=0;
            foreach(var pair in session.Pairs)if(pair.Charge.Phase==ConductorPhase.Warning || pair.Charge.Phase==ConductorPhase.Cooling)used++;
            foreach(var valve in session.Valves)if(valve.State.Phase==ValvePhase.Active)used++;
            foreach(var device in session.Devices)if(device.Cycle.Phase==DevicePhase.Active)used++;
            return used;
        }

        private void LateUpdate(){if(field && !session.InCombat)field.enabled=false;}
    }
}
