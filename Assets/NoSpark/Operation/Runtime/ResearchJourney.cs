using NoSpark.Core;
using NoSpark.StageA;
using UnityEngine;
namespace NoSpark.Operation
{
    // Reuses the real combat/device engine. Loan equipment never enters the campaign's BetaState.
    public sealed class ResearchJourney:JourneyDefinition
    {
        OperationJourney source;OperationDirector owner;GameObject original;int index;
        ResearchGuide guide;int chamberArcs;bool chamberStarted;
        public override int RoomCount=>3;
        public override int WorkshopAfterRoom=>1;
        public override bool ExternalLoadout=>true;
        public override bool ExtendedLaws=>true;
        public override bool ControlsRestart=>true;
        public override string Introduction=>"Investigación piloto: dos salas de combate y una cámara conocida. Equipo prestado, sin dinero ni botín.";
        public override string Completion=>"Ensayo resuelto. Emblema cosmético único; repetir no paga dinero ni objetos.";
        public override ComparisonScenario GetRoom(int room)=>source.Preview(index*8+(room==2?0:room),0);
        public override EncounterDefinition GetEncounter(int room)=>null;
        public override bool Validate(out string error){error=null;return source && source.Validate(out error);}
        public override bool BlocksSimulation(StageASession s)=>guide && guide.NeedsConfirmation;
        public override bool CanResolveCombat(StageASession s)
        {
            if(s.RoomIndex<2)return true;
            if(index==0)return s.ArcCount>chamberArcs;
            foreach(var d in s.Devices)if(d.Cycle.TotalPulses>=4)return true;return false;
        }
        public override void ConfigureEnemy(EnemyActor actor){if(guide && guide.Session.RoomIndex==2)actor.gameObject.AddComponent<ResearchTarget>();else source.ConfigureEnemy(actor);}
        public override void DressRoom(StageASession s)
        {
            if(s.RoomIndex==2 && s.InCombat && !chamberStarted){chamberStarted=true;chamberArcs=s.ArcCount;}
            var brood=s.GetComponent<NoSpark.ViveroAlpha.AlphaDirector>();if(!brood)brood=s.gameObject.AddComponent<NoSpark.ViveroAlpha.AlphaDirector>();brood.Built(s);brood.enabled=false;
            if(!guide)guide=s.gameObject.AddComponent<ResearchGuide>();guide.Bind(s,this,owner,original,index);
        }
        public static System.Func<StageASession,OperationDirector,int,bool> H21Launch;
        public static void Launch(StageASession existing,OperationDirector owner,int index)
        {
            if(H21Launch?.Invoke(existing,owner,index)==true)return;
            // H25: older scenes without the H21 bootstrap must not bypass a suspended attempt.
            if(!owner || !owner.InRefuge || owner.Save.run!=null || owner.Save.h21Attempt!=null)return;
            var original=existing.gameObject;var source=(OperationJourney)existing.journey;
            var journey=CreateInstance<ResearchJourney>();journey.source=source;journey.owner=owner;journey.original=original;journey.index=index;
            var host=new GameObject("Investigación piloto independiente");var s=host.AddComponent<StageASession>();
            s.config=Instantiate(existing.config);s.config.effectA=index==0?EffectKind.Chispa:EffectKind.Brasa;
            s.journey=journey;s.existingInput=existing.existingInput;s.provisionalCat=existing.provisionalCat;s.unlitMaterial=existing.unlitMaterial;
            s.playerPrefab=existing.playerPrefab;s.podadorPrefab=existing.podadorPrefab;s.artilleroPrefab=existing.artilleroPrefab;s.corredorPrefab=existing.corredorPrefab;s.projectilePrefab=existing.projectilePrefab;s.conductorPrefab=existing.conductorPrefab;
            original.SetActive(false);
        }
    }
    public sealed class ResearchTarget:EnemyBehaviour
    {
        public override float MaximumHealth(StageAConfig c)=>c.podadorHealth;
        public override void Initialize(StageASession s,EnemyActor actor){s.Visuals.Ring("Muñeco de ensayo",transform,Vector2.zero,.5f,.08f,StageVisuals.Cyan,10,4);}
        public override void Tick(float dt,float speed){}
    }
    public sealed class ResearchGuide:MonoBehaviour
    {
        public StageASession Session {get;private set;}
        ResearchJourney journey;OperationDirector owner;GameObject original;int index;bool solution;Vector2 scroll;
        public bool NeedsConfirmation {get;private set;}
        public void Bind(StageASession s,ResearchJourney data,OperationDirector director,GameObject root,int research)
        {Session=s;journey=data;owner=director;original=root;index=research;NeedsConfirmation=s.CanEdit;}
        void LateUpdate(){if(NeedsConfirmation && Session.PanelOpen)Session.ClosePanel();}
        void OnGUI()
        {
            if(!Session || !Session.Player)return;
            int depth=GUI.depth;GUI.depth=-3000;
            using(var ui=new ReadableUI())
            {
                if(NeedsConfirmation || Session.Phase==TrialPhase.Cleared && Session.RoomIndex==2 || Session.Phase==TrialPhase.Defeated || Session.Paused)
                {
                    ReadableUI.Backdrop(new Rect(8,8,ui.Width-16,ui.Height-16));GUILayout.BeginArea(new Rect(20,20,ui.Width-40,ui.Height-40));scroll=GUILayout.BeginScrollView(scroll);
                    ReadableUI.Title(index==0?"Investigación piloto · circuito":"Investigación piloto · horno");
                    GUILayout.Label(journey.Introduction);
                    GUILayout.Label(index==0?"Pista: una máquina necesita impactos antes de devolver energía.":"Pista: el horno debe completar su ciclo, no solo recibir un golpe.");
                    if(ReadableUI.Button(solution?"Ocultar solución":"Consultar solución completa (mantiene premio)"))solution=!solution;
                    if(solution)GUILayout.Label(index==0?"En la cámara, carga una pareja con tres impactos válidos. Espera el aviso de 0,8 s y la descarga. Neutraliza los muñecos para resolver el ensayo.":"En la cámara, golpea una rejilla con la Brasa prestada cedida. Sal del área durante el aviso; deja que complete cuatro pulsos. Neutraliza los muñecos.");
                    GUILayout.Label("La herramienta prestada se retira al salir. No hay reciclaje, compras ni pagos por combate en esta sesión; la expedición suspendida no cambia.");
                    if(Session.Paused && ReadableUI.Button("Continuar el ensayo"))Session.TogglePause();
                    if(NeedsConfirmation && ReadableUI.Button("Usar equipo prestado y continuar"))
                    {NeedsConfirmation=false;Session.SelectLaw(index==0?EffectKind.Chispa:EffectKind.Brasa,LayoutKind.Cruce);Session.ConfirmAndStart();}
                    if(Session.Phase==TrialPhase.Cleared && Session.RoomIndex==2 && ReadableUI.Button("Registrar emblema único"))owner.RecordResearch(index);
                    if(ReadableUI.Button("Volver al refugio y devolver préstamo")){gameObject.SetActive(false);original.SetActive(true);Destroy(Session.config);Destroy(journey);Destroy(gameObject);}
                    GUILayout.EndScrollView();GUILayout.EndArea();
                }
                else GUI.Label(new Rect(12,152,ui.Width-24,80),Session.RoomIndex==2?"Cámara: completa el mecanismo y neutraliza los muñecos. Tab: ayuda. Volver al refugio: termina el ensayo o pulsa Esc.":"Investigación: dos combates finitos; E junto al rombo avanza. El taller intermedio es el umbral seguro de la cámara, sin tienda.");
            }
            GUI.depth=depth;
        }
    }
}
