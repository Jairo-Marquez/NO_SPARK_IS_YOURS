using System;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Menu:MonoBehaviour
    {
        public const string ScenePath="Assets/NoSpark/Renacimiento/Scenes/R04_Menu.unity";
        public ExclusiveInput Input {get;private set;}public R04Audio Audio {get;private set;}public string Available {get;private set;}public string Error {get;private set;}="";
        public bool Released {get;private set;}string page="main";int focus;float elapsed,lastSubmit=-1;Texture2D background,logo,mist,glow,plate,selected;GUIStyle label,title,small;bool leaving;
        void Awake()
        {using(TravesiaProfile.Measure("menu.awake")){
            integrated=IntegrationReview.Selected;
            if(!NoSpark.Renacimiento.Persistence.ReviewRoot.IsConfigured)
            {
                Error=ReviewStorageBootstrap.Error;
                if (string.IsNullOrEmpty(Error)) { Error="No se pudo abrir el perfil.";enabled=false;return; }
                menuView=new GameObject("Aviso de almacenamiento").AddComponent<Camera>();
                menuView.transform.SetParent(transform,false);
                menuView.clearFlags=CameraClearFlags.SolidColor;
                menuView.backgroundColor=new Color(.025f,.045f,.055f);
                Input=new ExclusiveInput();
                return;
            }
            if(SceneManager.sceneCount!=1||FindObjectsByType<R04Menu>().Length!=1||FindObjectsByType<R01Host>().Length>0||R01Host.HistoricalPresent()){Error="La presentación requiere una única composición.";enabled=false;return;}
            var camera=menuView=new GameObject("Cámara menú").AddComponent<Camera>();camera.transform.SetParent(transform,false);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.02f,.03f,.06f);camera.gameObject.AddComponent<AudioListener>();
            if(FoundryExpeditionReview.TramaSelected)LoadTramaMenu();
            else if(integrated&&!EvolutionReview.Selected)background=TravesiaProfile.Load<Texture2D>("NoSpark/Renacimiento/IntegrationT065/menu-t065");else {background=TravesiaProfile.Load<Texture2D>("NoSpark/Renacimiento/Art/Menu/city_background");logo=TravesiaProfile.Load<Texture2D>("NoSpark/Renacimiento/Art/Menu/cinematic_logo");mist=TravesiaProfile.Load<Texture2D>("NoSpark/Renacimiento/Art/Menu/mist");glow=TravesiaProfile.Load<Texture2D>("NoSpark/Renacimiento/Art/Menu/spark_glow");plate=TravesiaProfile.Load<Texture2D>("NoSpark/Renacimiento/Art/Menu/button_normal");selected=TravesiaProfile.Load<Texture2D>("NoSpark/Renacimiento/Art/Menu/button_selected");
            }
            Input=new ExclusiveInput();Audio=new R04Audio(transform,true);Available=ReviewProfiles.FindLatest();if(tramaScenery!=null){focus=TramaInitialFocus;Error=ReviewProfiles.LatestError;}if(UmbralReview.Selected)Error=TravesiaReview.Selected?TravesiaReview.SaveMessage(ReviewProfiles.LatestError):ReviewProfiles.LatestError; 
#if !NOSPARK_V4_PLAYER
            StartEvolutionMenuCapture(camera);if(PulidoMaestroReview.Selected&&Array.IndexOf(Environment.GetCommandLineArgs(),"--pulido-smoke-world")>=0)Invoke(nameof(StartPulidoSmoke),.5f);for(int i=0;i<Environment.GetCommandLineArgs().Length-1;i++)if(Environment.GetCommandLineArgs()[i]=="--pulido-smoke-seconds"&&float.TryParse(Environment.GetCommandLineArgs()[i+1],out float smokeSeconds)&&smokeSeconds>0)Invoke(nameof(Quit),smokeSeconds);
#endif
        }}
        void Start()
        {
#if !NOSPARK_V4_PLAYER
            if (OpenRenacerReview()) return;
            if (FoundryExpeditionReview.RenacerR05Selected && Available != null &&
                Array.IndexOf(Environment.GetCommandLineArgs(),"--r05-sample")>=0 &&
                System.IO.Path.GetFileName(NoSpark.Renacimiento.Persistence.ReviewRoot.Root)
                    .StartsWith(FoundryExpeditionReview.ProfilePrefix+"review-r05-muestra-",StringComparison.Ordinal))
                Continue();
#endif
        }

#if !NOSPARK_V4_PLAYER
        void StartPulidoSmoke(){if(!leaving)StartNew();}
#endif
        void Update()
        {
            if(leaving||Input==null)return;
            if (Audio==null) { if (Input.UIConfirm || Input.UIBack) Quit(); return; }
            if(prologue!=null){prologue.Update();return;}elapsed+=Time.unscaledDeltaTime;Audio.Tick(false);
#if !NOSPARK_V4_PLAYER
            TickEvolutionMenuCapture();
#endif
            if(tramaScenery!=null){HandleTramaInput();return;}
            if(UmbralReview.Selected&&page=="options"){HandleUmbralOptions();return;}
            int before=focus;if(Input.UIPrevious)focus=Mathf.Max(0,focus-1);if(Input.UINext)focus=Mathf.Min(page=="main"?3:1,focus+1);if(before!=focus)Audio.Cue("NoSpark/Renacimiento/Audio/Menu/ui_focus",.14f);
            if(Input.UIBack){page="main";focus=0;Audio.Cue("NoSpark/Renacimiento/Audio/Menu/ui_back");}
            if(Input.UIConfirm&&Time.unscaledTime-lastSubmit>.2f){lastSubmit=Time.unscaledTime;Activate(focus);}
        }
        public bool StartNew()
        {
            if(leaving||prologue!=null)return false;
            if(FoundryExpeditionReview.RenacerOpeningSelected){BeginRenacer(false);return true;}
            return EnterNewCampaign();
        }
        bool EnterNewCampaign(bool atTesa=false,RescueReviewStart rescueStart=RescueReviewStart.Passage)
        {if(leaving)return false;try{string profile=ReviewProfiles.Create(atTesa,rescueStart);if(FoundryExpeditionReview.RenacerR05Selected&&!FoundryExpeditionReview.TramaArrivalSelected)ReviewProfiles.MarkNewPatio(profile);return Launch();}catch(Exception e){Error=TravesiaReview.Selected?TravesiaReview.SaveMessage(e.ToString(),true):NoSpark.Renacimiento.Persistence.ReviewRoot.Explain(e);return false;}}
        public bool Continue()
        {if(leaving||prologue!=null)return false;Available=ReviewProfiles.FindLatest();Error=ReviewProfiles.LatestError;if(UmbralReview.Selected)Error=TravesiaReview.Selected?TravesiaReview.SaveMessage(ReviewProfiles.LatestError):ReviewProfiles.LatestError;return Available!=null&&Launch();}
        bool Launch()
        {
            leaving=true;
            if(FoundryExpeditionReview.ArchiveSelected)
            {
                StartCoroutine(LoadArchiveWorld());
                return true;
            }
            Shutdown();
            if(FaroReview.Selected||UmbralReview.Selected){BeginFaroLoad();return true;}
            SceneManager.LoadScene(R01Host.ScenePath,LoadSceneMode.Single);
            return true;
        }

        System.Collections.IEnumerator LoadArchiveWorld()
        {
            // Present the load state before Unity starts integrating the next scene.
            yield return null;
            yield return new WaitForEndOfFrame();
            SceneManager.LoadSceneAsync(R01Host.ScenePath,LoadSceneMode.Single);
        }
        void Activate(int index)
        {
            Audio?.Cue("NoSpark/Renacimiento/Audio/Menu/ui_accept");
            if(page=="main"){if(index==0){page="new";focus=0;}else if(index==1){if(Available!=null)Continue();}else if(index==2){page="options";focus=0;if(TesituraReview.BetaSelected||PulidoMaestroReview.Selected)OpenBetaOptions();}else{page="quit";focus=0;}}
            else if(page=="new"){if(index==0)StartNew();else page="main";}
            else if(page=="quit"){if(index==0)Quit();else page="main";}
            else {page="main";if(UmbralReview.Selected)UmbralOptions.Save();}
        }
        static void Draw(Texture texture,Rect r,Color c){Color old=GUI.color;GUI.color=c;GUI.DrawTexture(r,texture?texture:Texture2D.whiteTexture,ScaleMode.StretchToFill,true);GUI.color=old;}
        static Color MenuTextColor=>ReviewProfiles.HighContrast?Color.white:new Color(.98f,.89f,.75f);
        void Styles(){if(label!=null){label.normal.textColor=title.normal.textColor=small.normal.textColor=MenuTextColor;return;}label=new GUIStyle(GUI.skin.label){fontSize=29,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleLeft};label.normal.textColor=MenuTextColor;title=new GUIStyle(label){fontSize=38,wordWrap=true};small=new GUIStyle(label){fontSize=21,fontStyle=FontStyle.Normal,wordWrap=true};}
        void Button(int id,string text,int y,bool enabled=true)
        {
            var rect=new Rect(1210,y,570,78);Draw(focus==id?selected:plate,rect,enabled?Color.white:new Color(.5f,.5f,.5f));GUI.Label(new Rect(1250,y+8,510,60),(focus==id?"›  ":"   ")+text,label);
            bool old=GUI.enabled;GUI.enabled=old&&enabled;if(GUI.Button(rect,GUIContent.none,GUIStyle.none)){focus=id;Activate(id);}GUI.enabled=old;
        }
        static bool V05EditorSelected {get {
#if UNITY_EDITOR
            return UnityEditor.SessionState.GetBool("NoSpark.Vinculo.V05",false);
#else
            return false;
#endif
        }}
        void OnGUI()
        {
            if (Input!=null && Audio==null && !Released)
            {
                Styles();
                float w=Mathf.Min(680,Screen.width-40);
                GUI.Label(new Rect((Screen.width-w)/2,Screen.height/2-125,w,188),Error,small);
                if (GUI.Button(new Rect(Screen.width/2-110,Screen.height/2+68,220,54),"Salir")) Quit();
                return;
            }
            if(prologue!=null){prologue.Draw(leaving);return;}
            if(FoundryExpeditionReview.TramaSelected){if(Input!=null&&(!leaving||FoundryExpeditionReview.ArchiveSelected))DrawTramaMenu();return;}
            if(integrated&&!EvolutionReview.Selected){DrawIntegratedMenu();return;}Styles();if(UmbralReview.Selected)small.fontSize=Mathf.RoundToInt(21*ReviewProfiles.TextScale);float s=Mathf.Min(Screen.width/1920f,Screen.height/1080f);var old=GUI.matrix;GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1920*s)/2,(Screen.height-1080*s)/2,0),Quaternion.identity,new Vector3(s,s,1));
            Draw(background,new Rect(0,0,1920,1080),Color.white);Draw(mist,new Rect(-60+(ReviewProfiles.ReducedMotion?0:Mathf.Sin(elapsed*.17f)*18),810,2040,270),new Color(.72f,.82f,1,.28f));Draw(glow,new Rect(470,565,285,285),new Color(1,.78f,.44f,.28f));
            Draw(logo,new Rect(178,62,900,304),Color.white);Draw(null,new Rect(1170,300,650,590),ReviewProfiles.HighContrast?Color.black:new Color(.025f,.035f,.05f,.72f));
            if(page=="main"){
                GUI.Label(new Rect(1230,330,530,90),"La ciudad espera una chispa",title);
                Button(0,CosturaReview.Demo?"Nueva muestra preparada":ConvergenciaReview.Selected?"Nueva partida":FoundryExpeditionReview.Selected?"PRIMERA EXPEDICIÓN - FUNDICIÓN - candidata jugable":"Nueva experiencia",430);Button(1,"Continuar",525,Available!=null);Button(2,"Opciones",620);Button(3,"Salir",715);
                GUI.Label(new Rect(1230,820,530,65),Available==null?"A\u00FAn no hay progreso de revisi\u00F3n.":"Tu \u00FAltimo progreso de revisi\u00F3n est\u00E1 disponible.",small);
            }else if(page=="new"){
                GUI.Label(new Rect(1220,340,560,100),CosturaReview.Demo?"Los oficios del relevo":FoundryExpeditionReview.Selected?"PRIMERA EXPEDICI\u00D3N - FUNDICI\u00D3N - candidata jugable":"Una nueva aventura",title);GUI.Label(new Rect(1230,450,560,145),ConvergenciaReview.Selected?"Tesa espera en el Patio. Escucha las m\u00E1quinas, comparte el latido y devuelve el trabajo a la ciudad. Tu partida anterior se conserva.":"Se crear\u00E1 una experiencia de revisi\u00F3n separada. Tu progreso anterior se conserva y no se sobrescribe.",small);Button(0,"Comenzar",630);Button(1,"Volver",730);
            }else if(page=="quit"){
                GUI.Label(new Rect(1220,350,560,100),"¿Salir del juego?",title);GUI.Label(new Rect(1230,470,520,90),"Las restauraciones confirmadas permanecen.",small);Button(0,"Salir",630);Button(1,"Volver",730);
            }else if(UmbralReview.Selected){DrawUmbralOptions();}else{
                GUI.Label(new Rect(1220,330,560,70),"Opciones",title);GUI.Label(new Rect(1230,430,520,40),"Volumen general",small);ReviewProfiles.Master=GUI.HorizontalSlider(new Rect(1230,480,500,30),ReviewProfiles.Master,0,1);
                GUI.Label(new Rect(1230,530,520,40),"Ambientes y música",small);ReviewProfiles.Ambience=GUI.HorizontalSlider(new Rect(1230,580,500,30),ReviewProfiles.Ambience,0,1);
                ReviewProfiles.ReducedMotion=GUI.Toggle(new Rect(1230,640,520,45),ReviewProfiles.ReducedMotion," Reducir movimiento ambiental",small);Button(0,"Volver",730);
            }
            GUI.Label(new Rect(160,965,1200,52),TesituraReview.BetaSelected?"UMBRAL BETA · Candidata interna":TesituraReview.Selected?"TESITURA · Los usos que continúan":LatidoVivoReview.Selected?"LATIDO VIVO · Experiencia integrada":ConvergenciaReview.Selected?"CONVERGENCIA · Alfa integral · C01":CosturaReview.Selected?"TRAMA · La Costura · núcleo C05":FaroReview.Selected?"FARO · Alpha interna · evaluación técnica":TravesiaReview.Selected?"TRAVESÍA · Alpha interna · evaluación técnica":UmbralReview.Selected?"UMBRAL · Alpha interna 1 · evaluación técnica":PulsoReview.Selected?"PULSO · Una ciudad que aprende a moverse · candidata":EvolutionReview.Selected?"EVOLUCIÓN · Trama y sus caminos · candidata":PatioReview.IsEdition(Application.productName)||PatioReview.Selected?"TRAMA T06.1 · Patio doméstico · candidata para dirección":ExpansionReview.Selected?"TRAMA ? Vivero de cobre / Embalse suspendido ? candidata integrada":FoundryExpeditionReview.Selected?"PRIMERA EXPEDICIÓN - FUNDICIÓN - candidata jugable":FoundryReview.Selected?"V?NCULO V07 ? Fundici?n de barro ? cap?tulo experimental":V05EditorSelected?"VÍNCULO V05 · identidad narrativa experimental · Editor":VinculoReview.PlayerCandidate?VinculoReview.PlayerLabel(Application.productName):SinergiaReview.PlayerCandidate?"OPERACIÓN SINERGIA · C contextual · S03 · diseño provisional":Application.productName.StartsWith("NoSparkDespertar",StringComparison.Ordinal)?"DESPERTAR D05 · candidata integrada · diseño provisional":"Revisión integrada · decisiones de diseño y arte provisionales",small);
            string problem=Error!=""?Error:(TesituraReview.BetaSelected||PulidoMaestroReview.Selected)?UmbralOptions.Error:"";
            if(problem!=""){Draw(null,new Rect(1195,907,625,132),new Color(.025f,.035f,.05f,.94f));GUI.Label(new Rect(1210,920,595,105),problem,small);}
            if(elapsed<1)Draw(null,new Rect(0,0,1920,1080),new Color(.008f,.013f,.027f,1-elapsed));if(faroLoading){Draw(null,new Rect(1170,300,650,590),new Color(.025f,.035f,.05f,.96f));GUI.Label(new Rect(1220,500,560,150),"Entrando en la ciudad…",title);}GUI.matrix=old;
        }
        void Quit()
        {
            leaving=true;Shutdown();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit();
#endif
        }
        void Shutdown(){if(Released)return;if(FoundryExpeditionReview.TramaSelected&&page=="options")UmbralOptions.Save();
#if !NOSPARK_V4_PLAYER
            FinishEvolutionMenuCapture();
#endif
            EndRenacer();Released=true;ReleaseTramaMenu();Input?.Dispose();Audio?.Dispose();}
        void OnDestroy()=>Shutdown();void OnApplicationQuit()=>Shutdown();
    }
}


