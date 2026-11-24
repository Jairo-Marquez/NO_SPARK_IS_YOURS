using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R01Host:MonoBehaviour
    {
        public const string ScenePath="Assets/NoSpark/Renacimiento/Scenes/R01_NuevoNucleo.unity";
        public R04Presentation Presentation {get;private set;}
        public GameSession Session {get;private set;}public ExclusiveInput Input {get;private set;}public Camera View {get;private set;}public bool Ready=>Session!=null&&!closed&&!loadingWorld;
        public bool RecoveredSnapshot {get;private set;}
        public string Error {get;private set;}="";public string Notice {get;private set;}="";public string Selected {get;private set;}="";
        public bool ContextualControls {get;private set;}
        public bool CursorSelection {get;private set;}
        public bool SinergiaSignals {get;private set;}
        public ReceiverIntent ReceiverIntent {get;private set;}
        public string ControlLabel=>ContextualControls?"S02 contextual":CursorSelection?"S02 cursor / originales":"Controles originales";
        public string FixturePath {get;private set;}public string EvidencePath {get;private set;}public bool ResourcesReleased {get;private set;}
        public static string FixtureOverride {get;set;} // tests must still pass the strict repository path guard
        Texture2D texture;Sprite sprite;Material material;Transform worldRoot,actorsRoot;SpriteRenderer player,aim,heart,service,gate,wind,pulse;Transform cart,coverFirst,coverSecond;
        readonly Dictionary<string,SpriteRenderer> enemies=new Dictionary<string,SpriteRenderer>();readonly Dictionary<string,SpriteRenderer[]> warnings=new Dictionary<string,SpriteRenderer[]>();readonly Dictionary<Projectile,SpriteRenderer> shots=new Dictionary<Projectile,SpriteRenderer>();
        readonly Dictionary<string,SpriteRenderer> healthBars=new Dictionary<string,SpriteRenderer>();readonly List<SpriteRenderer> pulseLines=new List<SpriteRenderer>(),needleLines=new List<SpriteRenderer>();
        readonly List<System.Collections.Generic.KeyValuePair<Connection,SpriteRenderer>> doorVisuals=new List<System.Collections.Generic.KeyValuePair<Connection,SpriteRenderer>>();
        DespertarDiagnostics diagnostics;StreamWriter log;FrameInput pending;int generation=-1;bool closed;UnityPhysics physics;
        public static bool HistoricalPresent()
        {
            foreach(var b in Resources.FindObjectsOfTypeAll<MonoBehaviour>())if(b&&b.gameObject.scene.IsValid()&&b.gameObject.scene.isLoaded){string ns=b.GetType().Namespace??"";if(ns.StartsWith("NoSpark.",StringComparison.Ordinal)&&!ns.StartsWith("NoSpark.Renacimiento",StringComparison.Ordinal))return true;}return false;
        }
        bool loadingWorld;
        int loadCullingMask;

        void Awake()
        {
            if(FoundryExpeditionReview.ArchiveSelected)
            {
                StartWorldLoad(InitializeWorld(true));
                return;
            }
            using(TravesiaProfile.Measure("host.awake"))
            using(var work=InitializeWorld(false).GetEnumerator())
                while(AdvanceWorldLoad(work)){}
        }

        void StartWorldLoad(IEnumerable<object> work)
        {
            loadingWorld=true;
            loadCullingMask=View?View.cullingMask:-1;
            if(View)View.cullingMask=0;
            StartCoroutine(RunWorldLoad(work));
        }

        System.Collections.IEnumerator RunWorldLoad(IEnumerable<object> work)
        {
            using(var stages=work.GetEnumerator())
            {
                while(AdvanceWorldLoad(stages))
                {
                    if(View)View.cullingMask=0;
                    yield return stages.Current;
                }
            }
            loadingWorld=false;
            if(View)View.cullingMask=loadCullingMask;
            if(Ready)Paint();
        }

        bool AdvanceWorldLoad(IEnumerator<object> work)
        {
            try { return work.MoveNext(); }
            catch(Exception ex)
            {
                Error=ex.GetType().Name+": "+ex.Message;
                Debug.LogException(ex);
                Shutdown();
                enabled=false;
                return false;
            }
        }

        IEnumerable<object> InitializeWorld(bool staggered)
        {
            if(!ReviewRoot.IsConfigured){Error="Almacenamiento de revisiÃ³n sin configurar. Usa el lanzador autorizado.";enabled=false;yield break;}
            if(gameObject.scene.path!=ScenePath||SceneManager.sceneCount!=1||FindObjectsByType<R01Host>().Length!=1||HistoricalPresent()){Error="R01 bloqueado: escena exclusiva y sin hosts histÃ³ricos requerida.";enabled=false;yield break;}
            if(staggered)yield return null;
                texture=new Texture2D(1,1);texture.SetPixel(0,0,Color.white);texture.Apply();sprite=Sprite.Create(texture,new Rect(0,0,1,1),new Vector2(.5f,.5f),1);
                Shader shader=Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");if(!shader)shader=Shader.Find("Sprites/Default");material=new Material(shader);
                worldRoot=new GameObject("R01 Â· sÃ³lidos y geometrÃ­a tÃ©cnica").transform;worldRoot.SetParent(transform,false);
                RectVisual("Suelo",worldRoot,new V(0,0),new V(19,9),new Color(.04f,.09f,.12f),-20);
                Wall("Oeste",new V(-9.7f,0),new V(.4f,9.8f));Wall("Este",new V(9.7f,0),new V(.4f,9.8f));Wall("Norte",new V(0,4.7f),new V(19.8f,.4f));Wall("Sur",new V(0,-4.7f),new V(19.8f,.4f));
                coverFirst=Wall("Cobertura norte",new V(3,2.5f),new V(1.2f,1));coverSecond=Wall("Cobertura sur",new V(3,-2.5f),new V(1.2f,1));
                cart=Wall("Carro",new V(0,-1.9f),new V(.65f,1.6f));RectVisual("Receptor Fuelle",worldRoot,new V(-2.3f,1.25f),new V(.65f,.65f),new Color(.9f,.55f,.2f),3);
                wind=RectVisual("Corredor Fuelle",worldRoot,new V(.6f,1.25f),new V(5.8f,1.65f),new Color(.4f,.8f,.9f,.15f),1);
                service=RectVisual("Servicio alumbrado",worldRoot,new V(5.8f,2.6f),new V(.5f,.5f),Color.yellow,8);gate=RectVisual("Ruta desbloqueada",worldRoot,new V(8.1f,0),new V(.3f,1.7f),Color.red,3);
                View=new GameObject("R01 Â· cÃ¡mara Ãºnica").AddComponent<Camera>();View.transform.SetParent(transform,false);View.transform.position=new Vector3(0,0,-10);View.orthographic=true;View.orthographicSize=6.5f;View.clearFlags=CameraClearFlags.SolidColor;View.backgroundColor=new Color(.025f,.045f,.055f);View.gameObject.AddComponent<AudioListener>();if(!UmbralReview.Selected||UmbralReview.Qa||Application.isEditor)View.gameObject.AddComponent<R04AudioCapture>();
                if(staggered)yield return null;
                physics=new UnityPhysics(cart);FixturePath=FixtureOverride??ReviewProfiles.Active??Path.Combine(FixtureRepository.AllowedRoot,"DirectReview");
                bool tactical=false,despertar=true,sinergia=SinergiaReview.PlayerCandidate;
                ContextualControls=CursorSelection=SinergiaSignals=SinergiaReview.PlayerCandidate;
#if UNITY_EDITOR
                tactical=UnityEditor.SessionState.GetBool("NoSpark.IteracionDiseno01.Tactical",false);despertar=UnityEditor.SessionState.GetBool("NoSpark.Despertar.Enabled",false);sinergia=UnityEditor.SessionState.GetBool("NoSpark.Sinergia.S01",false);
                int flow=UnityEditor.SessionState.GetInt("NoSpark.Sinergia.S02",0);ContextualControls=despertar&&sinergia&&flow==1;CursorSelection=despertar&&sinergia&&(flow==1||flow==2);SinergiaSignals=despertar&&sinergia&&flow>0;
#endif
                bool expedition=FoundryExpeditionReview.Selected;bool expanded=ExpansionReview.Selected;bool foundry=FoundryReview.Selected||expedition||expanded;bool narrative=VinculoReview.NarrativePlayer,vinculo=VinculoReview.PlayerCandidate,adventure=VinculoReview.PlayerCandidate;
#if UNITY_EDITOR
                narrative=UnityEditor.SessionState.GetBool("NoSpark.Vinculo.V05",false);adventure=narrative||UnityEditor.SessionState.GetBool("NoSpark.Vinculo.V02",false);vinculo=UnityEditor.SessionState.GetBool("NoSpark.Vinculo.V01",false)||adventure;
#endif
                if(foundry)narrative=adventure=vinculo=true;
                if(vinculo){
                    string reviewId=Path.GetFileName(ReviewRoot.Root);
                    if(expanded)ExpansionReview.ValidateCampaign(ReviewRoot.Root);
                    else if(expedition&&!Application.isEditor)FoundryExpeditionReview.ValidateCampaign(ReviewRoot.Root);else if(foundry&&!Application.isEditor)FoundryReview.ValidateCampaign(ReviewRoot.Root);
                    else if(VinculoReview.PlayerCandidate)VinculoReview.ValidateCampaign(ReviewRoot.Root,Application.productName);
                    else if(!reviewId.StartsWith(foundry?"vinculo-v07-":narrative?"vinculo-v05-":adventure?"vinculo-v02-":"vinculo-v01-",StringComparison.Ordinal)&&!reviewId.StartsWith("f04-test-",StringComparison.Ordinal))throw new ArgumentException("VÃNCULO requiere su propia revisiÃ³n nueva o fixture de prueba; no se abre una campaÃ±a ajena.");
                    despertar=sinergia=true;ContextualControls=CursorSelection=SinergiaSignals=true;
                }
                bool fullFaro=FaroReview.FullCampaign,tesitura=TesituraReview.Selected||fullFaro;var repo=new FixtureRepository(FixturePath,tesitura?WorldGraph.TesituraContent:CosturaReview.Selected?WorldGraph.CosturaContent:UmbralReview.Selected?WorldGraph.EvolutionContent:null);try{Session=new GameSession(physics,repo,tactical,despertar,sinergia,vinculo,adventure,narrative,foundry,expanded,EcosReview.Selected,FinalReview.Selected,EvolutionReview.Selected,PulsoReview.Selected,CosturaReview.Selected,LatidoVivoReview.Selected,tesitura,expedition,Path.GetFileName(FixturePath),FoundryExpeditionReview.TramaSelected,FoundryExpeditionReview.DownstreamSelected,FoundryExpeditionReview.ArchiveSelected);}catch{repo.Dispose();throw;}
                string output=ReviewRoot.Telemetry;EvidencePath=Path.Combine(output,"R04-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N")+".jsonl");if(!UmbralReview.Selected||UmbralReview.Qa)log=new StreamWriter(EvidencePath,false,new System.Text.UTF8Encoding(false)){AutoFlush=true};
                RecoveredSnapshot=repo.Recovered;Session.Changed+=Observe;Input=new ExclusiveInput{ContextualDeviceTracking=CursorSelection};Observe(new Fact("session.opened",repo.Recovered?"backup recovered":"synthetic fixture only",Session.State.Temporary.Space,Session.Id,Session.Generation,Session.Tick));Observe(new Fact("review.encounter",Session.FoundryExpedition?"PRIMERA EXPEDICION A LA FUNDICION":Session.FoundryCampaign?"VINCULO V07 Fundicion de barro":Session.VinculoNarrative?"VINCULO V05 identidad narrativa":Session.VinculoAdventure?"VINCULO V02 aventura integrada":Session.Despertar?"DESPERTAR D01":Session.TacticalEntrance?"ID01 variante entrada":"R04 original",Session.State.Temporary.Space,Session.Id,Session.Generation,Session.Tick));Rebuild();
                if(staggered)yield return null;
                Presentation=new R04Presentation(this,sprite,material,staggered);
                if(staggered)
                {
                    Presentation.BuildPlayerAtlas();
                    yield return null;
                    Presentation.InitializeAudio();
                    yield return null;
                    foreach(var part in Presentation.BuildRoom(true))yield return part;
                }
                if(Session.Despertar&&System.IO.Path.GetFileName(ReviewRoot.Root).StartsWith("despertar-qa-",StringComparison.Ordinal)&&Array.IndexOf(Environment.GetCommandLineArgs(),"--despertar-qa-observe")>=0)diagnostics=new DespertarDiagnostics();
                if(!Application.isEditor&&UmbralReview.Qa&&System.IO.Path.GetFileName(ReviewRoot.Root).StartsWith("umbral-qa-",StringComparison.Ordinal))diagnostics=new DespertarDiagnostics();
                if(!Application.isEditor&&PulsoReview.Selected&&System.IO.Path.GetFileName(ReviewRoot.Root).StartsWith("pulso-qa-",StringComparison.Ordinal)&&Array.IndexOf(Environment.GetCommandLineArgs(),"--pulso-qa-observe")>=0)diagnostics=new DespertarDiagnostics();
                if(!Application.isEditor&&(FinalReview.Selected&&System.IO.Path.GetFileName(ReviewRoot.Root).StartsWith("latido-qa-",StringComparison.Ordinal)&&Array.IndexOf(Environment.GetCommandLineArgs(),"--latido-qa-observe")>=0||EvolutionReview.Selected&&System.IO.Path.GetFileName(ReviewRoot.Root).StartsWith("evolucion-qa-",StringComparison.Ordinal)&&Array.IndexOf(Environment.GetCommandLineArgs(),"--evolucion-qa-observe")>=0))diagnostics=new DespertarDiagnostics();
                if(EcosReview.Selected&&!Application.isEditor&&System.IO.Path.GetFileName(ReviewRoot.Root).StartsWith("ecos-qa-",StringComparison.Ordinal)&&Array.IndexOf(Environment.GetCommandLineArgs(),"--ecos-qa-observe")>=0)diagnostics=new DespertarDiagnostics();
                if(expanded&&!Application.isEditor&&System.IO.Path.GetFileName(ReviewRoot.Root).StartsWith("trama-expansion-qa-",StringComparison.Ordinal)&&Array.IndexOf(Environment.GetCommandLineArgs(),"--trama-qa-observe")>=0)diagnostics=new DespertarDiagnostics();
                if(expedition&&!Application.isEditor&&System.IO.Path.GetFileName(ReviewRoot.Root).StartsWith("expedicion-fundicion-qa-",StringComparison.Ordinal)&&Array.IndexOf(Environment.GetCommandLineArgs(),"--fundicion-qa-observe")>=0)diagnostics=new DespertarDiagnostics();if(foundry&&!expedition&&!Application.isEditor&&System.IO.Path.GetFileName(ReviewRoot.Root).StartsWith("vinculo-v07-qa-",StringComparison.Ordinal)&&Array.IndexOf(Environment.GetCommandLineArgs(),"--vinculo-qa-observe")>=0)diagnostics=new DespertarDiagnostics();
                if(SinergiaReview.PlayerCandidate&&System.IO.Path.GetFileName(ReviewRoot.Root).StartsWith("sinergia-c-qa-",StringComparison.Ordinal)&&Array.IndexOf(Environment.GetCommandLineArgs(),"--sinergia-qa-observe")>=0)diagnostics=new DespertarDiagnostics();
                if(VinculoReview.PlayerCandidate&&VinculoReview.IsQaCampaign(ReviewRoot.Root,Application.productName)&&Array.IndexOf(Environment.GetCommandLineArgs(),"--vinculo-qa-observe")>=0)diagnostics=new DespertarDiagnostics();
        }
        Transform Wall(string name,V pos,V size){var sr=RectVisual(name,worldRoot,pos,size,new Color(.23f,.31f,.34f),2);sr.gameObject.AddComponent<SolidTag>();sr.gameObject.AddComponent<BoxCollider2D>();return sr.transform;}
        SpriteRenderer RectVisual(string name,Transform root,V p,V size,Color color,int order)
        {var go=new GameObject(name);go.transform.SetParent(root,false);go.transform.position=UnityPhysics.ToUnity(p);go.transform.localScale=new Vector3(size.x,size.y,1);var r=go.AddComponent<SpriteRenderer>();r.sprite=sprite;r.sharedMaterial=material;r.color=color;r.sortingOrder=order;return r;}
        void Observe(Fact fact)
        {
            Presentation?.Fact(fact);
            switch(fact.Kind){
                case "costura.message":case "final.message":case "ecos.message":case "ecos.cancelled":case "jun.attention":case "infrastructure.channel":case "infrastructure.rejected":Notice=fact.Detail;break;
                case "tesa.attention":Notice=Session.TesaText;break;
                case "vinculo.latch":Notice="El pestillo deja libre el retorno.";break;
                case "vinculo.prepared":Notice="El cierre estÃ¡ libre. El circuito puede arrancar.";break;
                case "session.opened":Notice="Elige aguja y pulso. Entra por el botÃ³n o la puerta este.";break;
                case "space.entered":Notice="Has llegado a "+WorldGraph.Label(fact.Space)+".";break;
                case "restoration.confirmed":Notice="Servicio confirmado y rutas guardadas. Consulta el objetivo y el mapa.";break;
                case "equipment.selected":Notice="Equipo preparado. Puedes cambiarlo de nuevo en el Patio.";break;
                case "pause":Notice=fact.Detail=="True"?"En pausa.":"En marcha. El progreso confirmado permanece.";break;
                case "encounter.complete":Notice="Encuentro resuelto y confirmado. Consulta el objetivo del espacio.";break;
                case "travel.rejected":Notice="No puedes cruzar todavÃ­a: despeja el encuentro y restaura el servicio indicado.";break;
                case "transfer.rejected":case "order.rejected":case "pulse.rejected":Notice="AcciÃ³n no disponible: "+fact.Detail;break;
                case "pulse.empty":Notice="Pulso sin contacto: acÃ©rcate o alinea la amenaza.";break;
                case "pulse.interrupted":Notice="Ataque interrumpido por el pulso.";break;
                case "projectile.deflected":Notice="Proyectil desviado: ahora es neutral.";break;
                case "bellows.displaced":Notice="La corriente separa cuerpos; tambiÃ©n puede empujarte.";break;
                case "cart.state":Notice=fact.Detail=="Blocked"?"Carro bloqueado: despeja el raÃ­l o recupera.":"Carro: "+fact.Detail;break;
                case "save.failed":Notice="No se confirmÃ³ el progreso. Revisa el error y vuelve a intentarlo.";break;
            }
            try{log?.WriteLine(JsonUtility.ToJson(new LogRow{kind=fact.Kind,detail=fact.Detail,space=fact.Space,session=fact.SessionId,generation=fact.Generation,tick=fact.Tick,execution=fact.Execution,amount=fact.Amount,utc=DateTime.UtcNow.ToString("o")}));}catch(IOException ex){Error="TelemetrÃ­a interrumpida: "+ex.Message;log?.Dispose();log=null;}
        }
        [Serializable] sealed class LogRow {public string kind,detail,space,session,utc;public int generation;public long tick,execution;public float amount;}
        void Rebuild(bool buildPresentation=true)
        {
            using var timing=TravesiaProfile.Measure("host.rebuild");
            ConfigureFoundryGeometry();physics.ExpansionBarrier(Session.ExpansionBarrierClosed);
            coverFirst.position=UnityPhysics.ToUnity(Session.Combat.CoverFirst);coverSecond.position=UnityPhysics.ToUnity(Session.Combat.CoverSecond);Physics2D.SyncTransforms();
            if(actorsRoot){actorsRoot.gameObject.SetActive(false);Destroy(actorsRoot.gameObject);}actorsRoot=new GameObject("R01 Â· proyecciÃ³n visual").transform;actorsRoot.SetParent(transform,false);enemies.Clear();warnings.Clear();shots.Clear();healthBars.Clear();pulseLines.Clear();needleLines.Clear();
            player=RectVisual("Miga Â· geometrÃ­a provisional",actorsRoot,V.zero,new V(.62f,.72f),new Color(.3f,.65f,.75f),12);aim=RectVisual("Apuntado independiente",actorsRoot,V.zero,new V(.5f,.06f),Color.white,13);heart=RectVisual("Latido Ãºnico",actorsRoot,V.zero,new V(.2f,.2f),Color.cyan,18);pulse=RectVisual("Pulso tÃ©cnico",actorsRoot,V.zero,new V(1,1),new Color(.3f,1,1,.25f),5);
            foreach(var e in Session.Combat.Enemies){enemies[e.Id]=RectVisual(e.Id,actorsRoot,e.Position,new V(.72f,.72f),e.Shooter?new Color(.8f,.5f,.25f):new Color(.75f,.28f,.28f),10);var lines=new SpriteRenderer[e.Role==EnemyRole.Quietud?35:e.Role==EnemyRole.Marker||Session.ArchiveRun&&e.Role==EnemyRole.SlagBellows?32:Session.ArchiveRun&&e.Role==EnemyRole.CableWinch?5:Session.Downstream&&e.Role==EnemyRole.CrossShuttle?4:3];for(int i=0;i<lines.Length;i++)lines[i]=RectVisual("Aviso Â· "+e.Id,actorsRoot,V.zero,new V(1,.04f),new Color(1,.3f,.2f,.7f),4);warnings[e.Id]=lines;}
            foreach(var e in Session.Combat.Enemies)healthBars[e.Id]=RectVisual("Integridad Â· "+e.Id,actorsRoot,V.zero,new V(.8f,.07f),Color.cyan,14);
            for(int i=0;i<26;i++)pulseLines.Add(RectVisual("Borde de pulso",actorsRoot,V.zero,new V(1,.04f),Color.cyan,16));
            for(int i=0;i<12;i++)needleLines.Add(RectVisual("Arco de aguja cercana",actorsRoot,V.zero,new V(1,.035f),Color.white,17));
            doorVisuals.Clear();foreach(var edge in Session.Connections)if(edge.From==Session.State.Temporary.Space&&!ExplorationMapView.Hidden(edge,Session))doorVisuals.Add(new System.Collections.Generic.KeyValuePair<Connection,SpriteRenderer>(edge,RectVisual("Puerta Â· "+WorldGraph.Label(edge.To),actorsRoot,edge.Door,((edge.RequiredRoute==WorldGraph.DistributionRestored||WorldGraph.ReturnRoute(edge.RequiredRoute))
                ? WorldGraph.DoorInward(edge).y!=0
                : edge.Door.y<0||Session.ArchiveRun&&edge.Door.y>0)?new V(1.7f,.25f):new V(.25f,1.7f),Session.RouteOpen(edge)?Color.cyan:new Color(.8f,.3f,.25f),3)));
            generation=Session.Generation;pending=default;Input?.Flush();if(buildPresentation)Presentation?.Rebuild();Paint();
        }
        void Update()
        {
            if(!Ready||closed)return;View.orthographicSize=Session.Combat.Room!=null?Mathf.Max(8.2f,13.5f/Mathf.Max(.5f,View.aspect)):Mathf.Max(5.6f,10.1f/Mathf.Max(.5f,View.aspect));
            bool wasModal=Presentation.Modal;Presentation.HandleUI();if(!Ready)return;
            if(Input.Pause&&!wasModal&&!Presentation.Modal){Session.SetPaused(!Session.Paused);pending=default;Input.Flush();}
            if(Input.Retry&&Session.Defeated){Session.Retry();Rebuild();}
            if(Session.Safe){if(Input.Swap)Session.Select(Session.Combat.Needle.Kind==NeedleKind.Close?NeedleKind.Thrown:NeedleKind.Close,Session.Combat.Form);if(Input.PulseChoice>=0)Session.Select(Session.Combat.Needle.Kind,(PulseForm)Input.PulseChoice);}
            if(Session.Paused||Session.Defeated||Presentation.Modal){pending=default;Paint();return;}
            bool ui=!Input.Gamepad&&Presentation.PointerOnUI();
            var f=Input.Read(View,Session.Combat.Player.Position,Session.Combat.Player.Aim,ui,ContextualControls);
            if(ReviewProfiles.AimAssist&&Input.Gamepad)f.Aim=AssistAim(f.Aim);
            bool heartInputs = Session.AllowsHeartInputs;
            if (heartInputs)
            {
                if (CursorSelection) SelectContextReceiver(f.Aim, Input.CursorWorld(View), !Input.Gamepad);
                else SelectReceiver(f.Aim);
                f.Receiver = Selected;
                f = RouteContextual(f, ContextualControls && !ui && Input.Released && Input.ContextPressed);
            }
            else
            {
                Selected = "";
                ReceiverIntent = default;
            }
            if(f.Interact){if(Session.AtDoor){using(TravesiaProfile.Measure("session.interact"))Session.Interact();pending=default;if(generation!=Session.Generation)Rebuild();f=default;}else if(heartInputs&&!Session.Safe)f.Transfer=true;f.Interact=false;}
            pending.Move=f.Move;pending.Aim=f.Aim;pending.Fire=f.Fire;if(!ContextualControls||!pending.Transfer)pending.Receiver=f.Receiver;pending.Dodge|=f.Dodge;pending.Recover|=f.Recover;pending.Transfer|=f.Transfer;pending.Order|=f.Order;pending.Pulse|=f.Pulse;
            Paint();
        }
        V AssistAim(V aimDirection)
        {
            V origin=Session.Combat.Player.Position;V chosen=aimDirection;float best=0.82f,bestDistance=float.PositiveInfinity;
            foreach(var enemy in Session.Combat.Enemies)
            {
                if(!enemy.Alive)continue;V delta=enemy.Position-origin;float distance=delta.magnitude;if(distance>.01f&&distance<7f)
                {float dot=V.Dot(aimDirection.normalized,delta.normalized);if(dot>best||(Mathf.Abs(dot-best)<.001f&&distance<bestDistance)){best=dot;bestDistance=distance;chosen=V.Lerp(aimDirection,delta.normalized,.28f).normalized;}}
            }
            return chosen;
        }
        public void SelectContextReceiver(V direction,V cursor,bool mouse)
        {
            ReceiverIntent=ReceiverSelection.Evaluate(Session.Combat,direction,cursor,mouse,Selected);Selected=ReceiverIntent.Selected;
        }
        // Resolves intent once, never invokes a second simulation or queues an arrival action.
        public FrameInput RouteContextual(FrameInput input,bool pressed)
        {
            if(!pressed||!ContextualControls)return input;
            var c=Session.Combat;string why="";
            if(Session.Calm&&!Session.EnvironmentalWork)why="Latido en reposo en espacio tranquilo";
            else if(pending.Transfer||pending.Order||pending.Recover||pending.Pulse)why="AcciÃ³n ya solicitada; pulsa de nuevo tras resolverla";
            else if(c.Heart.Location==HeartLocation.Frame){
                if(!c.CanSelect(c.Receiver(Selected)))why=ReceiverIntent.Reason??"Sin receptor vÃ¡lido";
                else {input.Transfer=true;input.Receiver=Selected;input.Order=input.Pulse=false;return input;}
            }
            else if(c.Heart.Location==HeartLocation.Receiver){input.Order=true;input.Transfer=input.Pulse=false;return input;}
            else why="Latido en trÃ¡nsito; pulsa de nuevo al llegar";
            Observe(new Fact("order.rejected",why,Session.State.Temporary.Space,Session.Id,Session.Generation,Session.Tick));
            return input;
        }
        void SelectReceiver(V direction)
        {
            string previous=Selected;Selected="";float best=float.PositiveInfinity;
            foreach(var id in Session.Combat.ReceiverIds){
                var r=Session.Combat.Receiver(id);if(!Session.Combat.CanSelect(r))continue;
                V delta=Session.Combat.ReceiverPosition(r)-Session.Combat.Player.Position;float dot=V.Dot(direction.normalized,delta.normalized);
                if(Session.Despertar&&delta.magnitude>.6f&&dot<.35f)continue;
                float score=1-dot+delta.magnitude*.005f-(Session.Despertar&&previous==id?.08f:0);
                if(score<best){best=score;Selected=id;}
            }
        }
        void FixedUpdate(){if(!Ready||closed)return;Session.Step(Time.fixedDeltaTime,pending);pending.Dodge=pending.Recover=pending.Transfer=pending.Order=pending.Pulse=false;if(generation!=Session.Generation)Rebuild();}
        readonly List<V> pulsePoints=new List<V>(27);
        readonly List<Projectile> expiredShots=new List<Projectile>();
        void Paint()
        {
            if(!Ready||!player)return;diagnostics?.SampleHost(this);foreach(var door in doorVisuals)door.Value.color=R04Presentation.NavigationDoorOpen(Session,door.Key)?Color.cyan:new Color(.8f,.3f,.25f);var c=Session.Combat;player.transform.position=UnityPhysics.ToUnity(c.Player.Position);player.color=c.Invulnerable?Color.white:new Color(.3f,.65f,.75f);
            aim.transform.position=UnityPhysics.ToUnity(c.Player.Position+c.Player.Aim*.65f);aim.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(c.Player.Aim.y,c.Player.Aim.x)*Mathf.Rad2Deg);
            V hp=c.Heart.Location==HeartLocation.Frame?c.Player.Position:c.Heart.Location==HeartLocation.Receiver?c.ReceiverPosition(c.Heart.Host):c.Heart.Location==HeartLocation.ToReceiver?V.Lerp(c.Player.Position,c.ReceiverPosition(c.Heart.Reserved),1-c.Heart.TravelRemaining/.25f):V.Lerp(c.CartPosition,c.Player.Position,1-c.Heart.TravelRemaining/.25f);
            heart.transform.position=UnityPhysics.ToUnity(hp);service.enabled=Session.HasService;service.transform.position=UnityPhysics.ToUnity(Session.ServicePosition);service.color=(Session.State.Temporary.Space==WorldGraph.Regulator?Session.State.AirRestored:Session.State.Restored)?Color.cyan:Color.yellow;gate.enabled=false;wind.enabled=c.Bellows.Phase==WorkPhase.Working;
            pulse.enabled=c.PulseRemaining>0;if(pulse.enabled){var z=c.PulseVolume;pulse.transform.position=UnityPhysics.ToUnity(z.Origin+z.Direction*z.Length*.5f);pulse.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(z.Direction.y,z.Direction.x)*Mathf.Rad2Deg);pulse.transform.localScale=new Vector3(z.Length,z.Sector==null?z.Width:.12f,1);}
            var points=pulsePoints;points.Clear();if(c.PulseRemaining>0){var z=c.PulseVolume;if(z.Sector==null){V side=V.Perpendicular(z.Direction)*z.Width*.5f;points.Add(z.Origin-side);points.Add(z.Origin+side);points.Add(z.Origin+z.Direction*z.Length+side);points.Add(z.Origin+z.Direction*z.Length-side);points.Add(z.Origin-side);}else{points.Add(z.Origin);for(int i=0;i<=24;i++)points.Add(z.Origin+V.Rotate(z.Direction,-z.Sector.HalfAngle+2*z.Sector.HalfAngle*i/24)*z.Length);points.Add(z.Origin);}}
            for(int i=0;i<pulseLines.Count;i++){var line=pulseLines[i];line.enabled=i+1<points.Count;if(line.enabled)PlaceLine(line,points[i],points[i+1],.045f);}
            for(int i=0;i<needleLines.Count;i++){var line=needleLines[i];line.enabled=c.Needle.Kind==NeedleKind.Close&&c.Needle.Phase!=NeedlePhase.Ready;if(line.enabled){V a=c.Player.Position+V.Rotate(c.NeedleDirection,-45+90f*i/12)*1.2f,b=c.Player.Position+V.Rotate(c.NeedleDirection,-45+90f*(i+1)/12)*1.2f;PlaceLine(line,a,b,.04f);line.color=c.Needle.Phase==NeedlePhase.Impact?Color.white:c.Needle.Phase==NeedlePhase.Preparation?new Color(1,.65f,.3f):new Color(.4f,.7f,.7f,.35f);}}
            aim.color=c.Needle.Phase==NeedlePhase.Preparation?new Color(1,.65f,.3f):c.Needle.Phase==NeedlePhase.Recovery?new Color(.4f,.7f,.7f,.4f):Color.white;
            foreach(var e in c.Enemies){var bar=healthBars[e.Id];bar.enabled=e.Alive;bar.transform.position=UnityPhysics.ToUnity(e.Position+new V(0,.65f));bar.transform.localScale=new Vector3(.8f*e.Health/(e.Role==EnemyRole.FurnaceBell?2:e.Role==EnemyRole.SlagBellows?40:e.Shooter?48:56),.07f,1);}
            foreach(var e in c.Enemies){var r=enemies[e.Id];r.enabled=e.Alive;r.transform.position=UnityPhysics.ToUnity(e.Position);var lines=warnings[e.Id];for(int i=0;i<lines.Length;i++){var l=lines[i];if(PaintFinalWarning(e,i,l)||PaintFoundryWarning(e,i,l))continue;l.enabled=e.Alive&&e.AttackState==1&&(e.Role!=EnemyRole.Rusher||i==1);if(!l.enabled)continue;if(e.Role==EnemyRole.Marker){PlaceLine(l,e.AttackPoint+V.Rotate(V.right,360f*i/32)*1.15f,e.AttackPoint+V.Rotate(V.right,360f*(i+1)/32)*1.15f,.055f);l.color=new Color(1,.45f,.6f);continue;}V dir=V.Rotate(e.Aim,(i-1)*(e.Shooter?15:45));float length=e.Role==EnemyRole.Rusher?4.4f:e.Shooter?5:1.4f;l.transform.position=UnityPhysics.ToUnity(e.Position+dir*length*.5f);l.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg);l.transform.localScale=new Vector3(length,.04f,1);}}
            foreach(var s in c.Projectiles)
            {
                if(!s.Active)continue;
                if(!shots.TryGetValue(s,out var r))
                {
                    r=RectVisual("Proyectil "+s.Execution,actorsRoot,s.Position,s.IsSplinter?new V(.16f,.046f):new V(.22f,.08f),Color.white,15);
                    if(s.Own&&!s.IsSplinter&&Presentation!=null&&Presentation.TramaNeedle is Sprite flight)
                    {
                        r.sprite=flight;
                        r.transform.localScale=new Vector3(.64f/flight.bounds.size.x,.27f/flight.bounds.size.y,1);
                    }
                    shots.Add(s,r);
                }
                r.transform.position=UnityPhysics.ToUnity(s.Position);
                r.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(s.Direction.y,s.Direction.x)*Mathf.Rad2Deg);
                r.color=Session.TramaFoundry&&s.Own&&!s.IsSplinter&&!s.Deflected?Color.white:s.Deflected?Color.yellow:s.IsSplinter?new Color(1f,.79f,.40f):s.Team==Team.Player?Color.cyan:Color.red;
            }
            foreach(var pair in shots)if(!pair.Key.Active){if(pair.Value)Destroy(pair.Value.gameObject);expiredShots.Add(pair.Key);}foreach(var s in expiredShots)shots.Remove(s);expiredShots.Clear();Presentation?.Tick(Time.deltaTime);
        }
        void OnApplicationFocus(bool focus){if(!focus&&Ready){Session.SetPaused(true);pending=default;Input.Flush();}}
        static void PlaceLine(SpriteRenderer line,V a,V b,float width){V delta=b-a;line.transform.position=UnityPhysics.ToUnity((a+b)*.5f);line.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);line.transform.localScale=new Vector3(delta.magnitude,width,1);}
        public static string FormLabel(PulseForm form)=>form==PulseForm.Fan?"Abanico":form==PulseForm.Wedge?"CuÃ±a":"Original";
        void OnGUI()
        {
            if(!Ready)
            {
                if(loadingWorld&&Error=="")
                {
                    var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=22};
                    style.normal.textColor=new Color(.93f,.88f,.77f);
                    GUI.Label(new Rect(0,Screen.height/2-27,Screen.width,54),"Preparando la sala…",style);
                }
                else GUI.Label(new Rect(20,20,1100,120),Error);
                return;
            }
            Presentation?.DrawUI();
        }
        public void ChooseArchiveFromUI(bool accept,bool cancel=false)
        {
            bool entering=accept&&Session.PendingArchivePrompt==ArchivePrompt.Enter;
            Session.ResolveArchivePrompt(accept,cancel);
            pending=default;
            Input.Flush();
            if(generation==Session.Generation)return;
            if(entering&&FoundryExpeditionReview.ArchiveSelected)StartWorldLoad(RebuildArchiveEntry());
            else Rebuild();
        }
        IEnumerable<object> RebuildArchiveEntry()
        {
            yield return null;
            Rebuild(false);
            yield return null;
            foreach(var part in Presentation.BuildRoom(true))yield return part;
        }
        public void RetryFromUI(){if(Session.Retry()){pending=default;Rebuild();}}
        public void ResumeFromUI(){Session.SetPaused(false);pending=default;Input.Flush();}
        public void ReturnToMenu(){if(!Ready)return;Shutdown();SceneManager.LoadScene(R04Menu.ScenePath,LoadSceneMode.Single);}
        public void ReleaseForReview()=>Shutdown();
        void OnDestroy()=>Shutdown();void OnApplicationQuit()=>Shutdown();
        void Shutdown()
        {
            if(closed)return;closed=true;pending=default;diagnostics?.Dispose();Presentation?.Dispose();Input?.Dispose();Session?.Dispose();if(Session!=null)Session.Changed-=Observe;log?.Dispose();log=null;
            if(sprite)Destroy(sprite);if(texture)Destroy(texture);if(material)Destroy(material);ResourcesReleased=true;
        }
    }
}


