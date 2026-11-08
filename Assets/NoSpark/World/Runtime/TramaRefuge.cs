using System;
using NoSpark.Operation;
using NoSpark.StageA;
using UnityEngine;
namespace NoSpark.World
{
    public interface IRefugeCampaignView
    {
        string Arrive();
        void Build(Transform root);
        void Close();
        Sprite Service(string id);
        void DrawWalk(ReadableUI ui,int nearest);
        bool DrawPanel(string panel,float width);
    }

    // The scene contains the original operation session. World borrows its movement and visuals
    // while OperationDirector keeps simulation blocked and remains the sole save authority.
    public sealed class TramaRefuge:MonoBehaviour
    {
        public static Action<string> AlphaHeader,H18Header;
        public static Action<OperationDirector> H18Summary;
        public static Func<bool> AlphaBlocksInput,H18BlocksInput;
        public TextAsset narrative;
        StageASession s;OperationDirector owner;WorldContent content;Transform worldRoot;
        bool active;string panel="",speaker="",seenId="";string[] lines;int line;
        Vector2 scroll;int nearest=-1;float interactLatch;AudioSource audioSource;
        AudioClip click,mapTone,returnTone;bool lastRestored;
        public bool Active=>active;
        public static Func<TramaRefuge,StageASession,OperationDirector,IRefugeCampaignView> CampaignViewFactory;
        IRefugeCampaignView campaignView;
        public void OpenCampaignPanel(string target)
        {
            if(!active || (target!="map" && target!="prepare" && target!="records"))return;
            panel=target;scroll=Vector2.zero;s.Input.Flush();interactLatch=.2f;
        }
        public Func<bool> NewAttemptOverride,ResumeOverride;
        public bool ExternalPresentation {get;private set;}
        public void SuspendPresentation(){ExternalPresentation=true;if(active)LeaveWorld();}
        public void RestorePresentation(){ExternalPresentation=false;}
        public static readonly Vector2 Arrival=new Vector2(-7.8f,-2.7f);
        public static readonly Vector2[] Points={new Vector2(-3.6f,1.8f),new Vector2(0,2.3f),new Vector2(4,1.8f),new Vector2(0,-.1f),new Vector2(7,-1.8f),new Vector2(4,-1.2f),new Vector2(-6,1.7f),new Vector2(-5.8f,-1.8f)};
        static readonly string[] Actions={"Hablar · mantenimiento","Hablar · compuertas","Hablar · registros","Consultar mapa","Preparar expedición","Examinar registros e investigaciones","Elegir carcasa del próximo intento","Examinar descanso"};
        void Update()
        {
            if(!s)s=GetComponent<StageASession>();
            if(!s || s.Input==null || !s.Player)return;
            if(!owner)
            {
                owner=s.GetComponent<OperationDirector>();if(!owner)return;
                try{content=JsonUtility.FromJson<WorldContent>(narrative.text);if(content==null || !content.Validate())throw new InvalidOperationException("Contenido narrativo inválido.");}
                catch(Exception ex){Debug.LogError("Trama: "+ex.Message,this);enabled=false;return;}
                owner.WorldAttached=true;
                campaignView=CampaignViewFactory?.Invoke(this,s,owner);
                MakeAudio();
            }
            if(ExternalPresentation)return;
            if(owner.InRefuge && !active)EnterWorld();
            else if(!owner.InRefuge && active)LeaveWorld();
            if(!active || AlphaBlocksInput?.Invoke()==true || H18BlocksInput?.Invoke()==true)return;
            interactLatch=Mathf.Max(0,interactLatch-Time.unscaledDeltaTime);
            if(s.PanelOpen)s.ClosePanel();
            if(s.Input.PausePressed)
            {if(panel=="")panel="pause";else Close();}
            if(s.Input.InteractPressed && interactLatch<=0)
            {interactLatch=.2f;if(panel=="" && nearest>=0)Interact(nearest);else if(panel=="dialogue")AdvanceDialogue();}
        }
        void FixedUpdate()
        {
            if(!active || !s || !s.Player)return;
            s.Input.Poll(panel!="" || AlphaBlocksInput?.Invoke()==true || H18BlocksInput?.Invoke()==true,true);s.Player.Tick(Time.fixedDeltaTime,false);Physics2D.SyncTransforms();
            nearest=-1;float distance=1.15f;
            for(int i=0;i<Points.Length;i++){float d=Vector2.Distance(s.Player.Position,Points[i]);if(d<distance){nearest=i;distance=d;}}
        }
        void LateUpdate()
        {
            if(!active || !s)return;
            if(s.RoomRoot)s.RoomRoot.gameObject.SetActive(false);
            var hud=s.GetComponent<ReadableHUD>();if(hud)hud.enabled=false;
            s.GameCamera.orthographicSize=Mathf.Max(4.9f,10/Mathf.Max(.1f,s.GameCamera.aspect));
        }
        void EnterWorld()
        {
            active=true;panel="";if(worldRoot){worldRoot.gameObject.SetActive(false);Destroy(worldRoot.gameObject);}
            BuildWorld();s.Player.FinishRoom();s.Player.Teleport(Arrival);s.Input.Flush();
            lastRestored=owner.Save.profile.foundryRestored;
            string arrivalPanel=campaignView?.Arrive();
            if(arrivalPanel!=null){panel=arrivalPanel;scroll=Vector2.zero;Play(returnTone);return;}
            if(campaignView==null && lastRestored)Play(returnTone);
            if(!WorldFacts.Seen(owner.Save.profile,"world.intro") && !WorldFacts.Seen(owner.Save.profile,"world.intro.skip"))Dialogue("Trama",lastRestored?content.introRestored:content.intro,"world.intro");
        }
        void LeaveWorld()
        {
            active=false;panel="";if(worldRoot)worldRoot.gameObject.SetActive(false);
            if(s.RoomRoot)s.RoomRoot.gameObject.SetActive(true);
            var hud=s.GetComponent<ReadableHUD>();if(hud)hud.enabled=true;s.Input.Flush();
        }
        void Interact(int index)
        {
            Play(click);scroll=Vector2.zero;
            if(index<3){var resident=content.residents[index];var variant=WorldFacts.Dialogue(owner.Save.profile,resident);Dialogue(resident.name,variant.lines,"world.dialog."+resident.id+"."+variant.when);}
            else if(index==3){panel="map";Play(mapTone);}
            else if(index==4)panel="prepare";
            else if(index==5)panel="records";
            else if(index==6)panel="shell";
            else Dialogue("Área de descanso",new[]{"Aquí no hay amenazas ni pagos repetibles. Puedes revisar el mapa con calma.","El refugio no cura ni modifica una expedición suspendida. Reanudar reconstruye su punto de control guardado."},"world.rest");
        }
        void Dialogue(string who,string[] text,string id){panel="dialogue";speaker=who;lines=text;line=0;seenId=id;scroll=Vector2.zero;}
        void AdvanceDialogue()
        {
            Play(click);
            if(line+1<lines.Length){line++;scroll=Vector2.zero;return;}
            if(owner.MarkWorldSeen(seenId))Close();
        }
        void Close(){campaignView?.Close();panel="";s.Input.Flush();interactLatch=.2f;}
        public bool RequestNewAttempt()
        {if(!active || !owner.CanUseCampaign)return false;if(NewAttemptOverride!=null)return NewAttemptOverride();owner.StartOperation();if(owner.InRefuge)return false;LeaveWorld();return true;}
        public bool RequestReservoir()=>RequestReservoir(0);
        public bool RequestReservoir(int plan)
        {
            if(!active || !owner.TryStartReservoir(plan))return false;
            LeaveWorld();return true;
        }
        public bool RequestHeart()
        {if(!active || !owner.TryStartHeart())return false;LeaveWorld();return true;}
        public bool RequestVivero()
        {if(!active || !owner.TryStartVivero())return false;LeaveWorld();return true;}
        public bool RequestArchive()
        {
            if(!active || !owner.TryStartArchive())return false;
            LeaveWorld();return true;
        }
        public bool RequestResume()
        {if(!active || !owner.CanUseCampaign)return false;if(ResumeOverride!=null)return ResumeOverride();if(!owner.Resume())return false;LeaveWorld();return true;}
        void OnGUI()
        {
            if(!active || !owner)return;
            int depth=GUI.depth;GUI.depth=-4000;
            using(var ui=new ReadableUI())
            {
                if(panel=="")
                {
                    if(campaignView!=null){campaignView.DrawWalk(ui,nearest);GUI.depth=depth;return;}
                    ReadableUI.Backdrop(new Rect(0,0,ui.Width,55));GUI.Label(new Rect(10,4,ui.Width-20,48),"TRAMA · Refugio seguro · WASD mover · E interactuar · Esc pausa");
                    if(nearest>=0){ReadableUI.Backdrop(new Rect(0,ui.Height-64,ui.Width,64));GUI.Label(new Rect(10,ui.Height-60,ui.Width-20,56),"E — "+Actions[nearest]);}
                    return;
                }
                ReadableUI.Backdrop(new Rect(8,8,ui.Width-16,ui.Height-16));GUILayout.BeginArea(new Rect(22,16,ui.Width-44,ui.Height-32));scroll=GUILayout.BeginScrollView(scroll);
                string drawnPanel=panel;
                if(campaignView?.DrawPanel(drawnPanel,ui.Width-64)==true) { }
                else if(drawnPanel=="dialogue")
                {
                    ReadableUI.Title(speaker);GUILayout.Space(12);GUILayout.Label(lines[line]);
                    GUILayout.Label((line+1)+" / "+lines.Length);
                    if(ReadableUI.Button(line+1<lines.Length?"Continuar · E":"Terminar y registrar lectura · E"))AdvanceDialogue();
                    if(seenId=="world.intro" && ReadableUI.Button("Omitir introducción")){if(owner.MarkWorldSeen("world.intro.skip"))Close();}
                }
                else if(drawnPanel=="map")DrawMap(ui.Width-70);
                else if(drawnPanel=="prepare")DrawPreparation();
                else if(drawnPanel=="shell")DrawShells();
                else if(drawnPanel=="records")DrawRecords();
                else
                {
                    ReadableUI.Title("Pausa en el refugio");GUILayout.Label("El refugio no modifica el equipo de una expedición suspendida. Sus decisiones se mantienen en el guardado de operación.");
                    if(ReadableUI.Button("Texto 100 / 125 / 150 %")){ReadableUI.TextScale=ReadableUI.TextScale>=1.5f?1:ReadableUI.TextScale+.25f;if(!owner.SaveWorldPreferences(ReadableUI.TextScale,ReadableUI.ReduceFlashes))ReadableUI.TextScale=owner.Save.textScale;}
                    if(campaignView!=null && ReadableUI.Button("Reducir destellos · "+(ReadableUI.ReduceFlashes?"sí":"no")) &&
                        owner.SaveWorldPreferences(ReadableUI.TextScale,!ReadableUI.ReduceFlashes))
                        ReadableUI.ReduceFlashes=owner.Save.reduceFlashes;
                }
                GUILayout.Label(owner.Message);
                if(ReadableUI.Button("Cerrar · Esc"))Close();GUILayout.EndScrollView();GUILayout.EndArea();
            }
            GUI.depth=depth;
        }
        void DrawPreparation()
        {
            ReadableUI.Title("Preparar una expedición");GUILayout.Label("Recorrido: Vivero → Jardinero → Fundición → Campana → tres válvulas seguras. Siete encuentros principales y un taller después del cuarto en cada distrito.");
            if(NewAttemptOverride!=null)GUILayout.Label("H08: primero explora Vivero con WASD y E. Su salida da paso a los encuentros; tras el Jardinero hay otro enlace seguro hacia Fundición. Recorrer Vivero no restaura su estación.");
            GUILayout.Label("Objetivo permanente: restaurar Fundición, habilitar Custodia y piezas del grupo. Completar la operación no impide repetirla.");
            GUILayout.Label(owner.Save.profile.foundryRestored?"Campaña: Fundición restaurada.":"Campaña: Fundición pendiente de restauración.");
            var run=owner.Save.run;
            if(owner.HasArchiveContent || owner.Save.profile.archiveRestored)
                GUILayout.Label(owner.Save.profile.archiveRestored
                    ?"Archivo recuperado · consulta el registro en el proyector."
                    :"Archivo pendiente · el proyector espera un registro abierto y confirmado.");
            if(owner.HasLivingContent)
                GUILayout.Label(owner.Save.profile.reservoirRestored
                    ?"Embalse restaurado. La canaleta sigue activa. Las piezas y remaches pertenecen a cada salida."
                    :"Embalse pendiente. Las decisiones de ruta y los remaches pertenecen al intento.");
            if(run!=null)
            {
                GUILayout.Label($"Intento suspendido: {(run.session.room<8?"Vivero":run.operation==CampaignOperation.Archive?"Archivo":run.operation==CampaignOperation.Reservoir?"Embalse":"Fundición")} · encuentro {run.session.room%8+1} · {run.economy.money} remaches · Su equipo no cambia al seleccionar otra carcasa.");
                if(run.operation==CampaignOperation.Reservoir)
                    GUILayout.Label(run.livingRoute.Active
                        ?LivingRoute.Label(run.livingRoute.plan)+" · semilla "+run.livingRoute.seed+" · último punto seguro."
                        :"Devolver el agua · Reanudación desde el último punto seguro.");
                if(run.operation==CampaignOperation.Archive)
                    GUILayout.Label("Recuperar el Archivo · "+ArchiveProgress.WingName(run.archive.wing)+" · último punto seguro.");
                if(run.h08Exploration)GUILayout.Label("Checkpoint de exploración H08: se reanuda en su entrada segura. La posición exacta no se guarda.");
                GUI.enabled=owner.CanUseCampaign;if(ReadableUI.Button("Reanudar el mismo intento"))RequestResume();
            }
            GUI.enabled=owner.CanUseCampaign;
            if(ReadableUI.Button(run==null?"Preparar Encender la Fundición":"Encender la Fundición · sustituye el intento suspendido"))RequestNewAttempt();
            if(owner.ArchiveAvailable)
            {
                GUILayout.Label("Recuperar el Archivo · Vivero → Archivo de Ecos. Elige un ala en el Cruce de índices.");
                if(ReadableUI.Button(run==null?"Preparar Recuperar el Archivo":"Recuperar el Archivo · sustituye el intento suspendido"))
                    RequestArchive();
            }
            if(owner.ReservoirAvailable && !owner.HasLivingContent && ReadableUI.Button(run==null?"Preparar Devolver el agua":"Devolver el agua · sustituye el intento suspendido"))
                RequestReservoir();
            if(owner.ReservoirAvailable && owner.HasLivingContent)
            {
                GUILayout.Label("Devolver el agua · elige cuatro salas antes de salir. Bomba madre cierra los tres recorridos.");
                if(run!=null)GUILayout.Label("Una salida nueva sustituye el intento suspendido.");
                for(int i=0;i<3;i++)
                {
                    string itinerary=i==0?"Cierre · Conmutador · Depósito · Retorno":
                        i==1?"Turbinas · Tramo fracturado · Depósito · Desborde":"Cierre · Turbinas · Retorno · Desborde";
                    if(ReadableUI.Button(LivingRoute.Label(i)+"\n"+itinerary))RequestReservoir(i);
                }
            }
            GUI.enabled=true;
        }
        void DrawShells()
        {
            ReadableUI.Title("Preparación del próximo intento");GUILayout.Label("La carcasa elegida aquí solo se usa al iniciar otro intento. Reanudar conserva la carcasa registrada en la expedición.");
            string[] shells={"Remendadora · 100 integridad / 8 regeneración","Corredora · 80 integridad / esquiva 0,85 s","Custodia · 120 integridad / 6 regeneración","Acumuladora · 90 integridad / 65 carga / paso 135"};
            for(int i=0;i<shells.Length;i++){GUI.enabled=owner.Save.profile.CanUse(i) && owner.CanUseCampaign;if(ReadableUI.Button((owner.Save.profile.shell==i?"[Elegida] ":"")+shells[i]))owner.SelectWorldShell(i);}
            GUI.enabled=true;GUILayout.Label("Acumuladora requiere restaurar el Embalse. Aquí no se editan piezas ni reliquias de una expedición suspendida.");
        }
        public void OpenArchiveRecord()
        {
            if(!active || !WorldFacts.Matches(owner.Save.profile,"archiveRestored"))return;
            Dialogue("Proyector · índice de servicios",new[]{
                "El registro recompuesto muestra la orden «Quietud» y un diagrama con los sectores aislados.",
                "El índice distingue qué servicios siguen aislados. La ficha consultada no indica el motivo del cierre."
            },WorldFacts.ArchiveRecordId);
        }

        void DrawRecords()
        {
            ReadableUI.Title("Registros y ensayos");GUILayout.Label("Registros de la ciudad. Leer no paga remaches ni concede restauraciones.");
            if(campaignView==null && WorldFacts.Matches(owner.Save.profile,"archiveRestored") &&
                ReadableUI.Button(WorldFacts.Seen(owner.Save.profile,WorldFacts.ArchiveRecordId)
                    ?"Releer registro recuperado · Leído":"Abrir registro recuperado · Nuevo"))
                OpenArchiveRecord();
            foreach(var record in content.records)
            {
                GUI.enabled=WorldFacts.Matches(owner.Save.profile,record.when);
                if(campaignView!=null && !GUI.enabled)continue;
                if(ReadableUI.Button(record.title+(WorldFacts.Seen(owner.Save.profile,"world.record."+record.id)?" · leído":"")))Dialogue("Registro · "+record.title,record.lines,"world.record."+record.id);
            }
            GUI.enabled=owner.Save.profile.viveroClue && owner.CanUseCampaign;
            if(ReadableUI.Button("Investigar pista del Vivero")){Play(click);ResearchJourney.Launch(s,owner,0);}
            GUI.enabled=owner.Save.profile.foundryClue && owner.CanUseCampaign;
            if(ReadableUI.Button("Investigar pista de Fundición")){Play(click);ResearchJourney.Launch(s,owner,1);}
            GUI.enabled=true;GUILayout.Label("Las investigaciones conservan sus préstamos aislados y premios únicos. Al volver reaparece este refugio; el intento suspendido no se modifica.");
        }
        void DrawMap(float width)
        {
            ReadableUI.Title("Trama · mapa de campaña");GUILayout.Label("Los sectores apagados todavía no se pueden visitar. Las conexiones punteadas no son rutas jugables; el camino dentro de cada distrito se elige durante la expedición.");
            Rect map=GUILayoutUtility.GetRect(width,380);ReadableUI.Backdrop(map);
            Vector2[] positions={new Vector2(.2f,.3f),new Vector2(.48f,.58f),new Vector2(.17f,.78f),new Vector2(.79f,.3f),new Vector2(.79f,.78f),new Vector2(.47f,.06f)};
            string[] names={"Vivero de cobre","Fundición de barro","Embalse suspendido","Archivo de ecos","Corazón","Refugio"};
            Func<int,Vector2> p=i=>new Vector2(map.x+positions[i].x*map.width,map.y+positions[i].y*map.height);
            Color old=GUI.color;
            foreach(var edge in new[]{new[]{5,0},new[]{0,1},new[]{5,2},new[]{5,3},new[]{3,4},new[]{2,4}})
            {Vector2 a=p(edge[0]),b=p(edge[1]);Matrix4x4 matrix=GUI.matrix;GUI.color=edge[0]==0?StageVisuals.Copper:Color.gray;GUIUtility.RotateAroundPivot(Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg,a);for(float x=0;x<Vector2.Distance(a,b);x+=15)GUI.DrawTexture(new Rect(a.x+x,a.y,9,3),Texture2D.whiteTexture);GUI.matrix=matrix;}
            for(int i=0;i<6;i++)
            {var pos=p(i);var state=WorldFacts.Sector(owner.Save.profile,i,owner.ReservoirAvailable,owner.ArchiveAvailable);GUI.color=state==SectorState.Restored?StageVisuals.Amber:state==SectorState.Blocked?Color.gray:StageVisuals.Cyan;GUI.DrawTexture(new Rect(pos.x-13,pos.y-13,26,26),Texture2D.whiteTexture);GUI.color=old;GUI.Label(new Rect(pos.x-86,pos.y+14,172,64),names[i]);}
            GUI.color=old;
            for(int i=0;i<6;i++)GUILayout.Label(names[i]+" — "+WorldFacts.Status(WorldFacts.Sector(owner.Save.profile,i,owner.ReservoirAvailable,owner.ArchiveAvailable)));
            GUILayout.Label("Vivero: estación reguladora pendiente. El Corazón sigue bloqueado.");
            if(owner.Save.profile.reservoirRestored)
                GUILayout.Label("Plan urbano · la canaleta del refugio y los pasos de servicio del Embalse reciben agua.");
            else if(owner.HasReservoirContent && !owner.Save.profile.foundryRestored)
                GUILayout.Label("La ruta al Embalse requiere confirmar la restauración de Fundición.");
            DrawPreparation();
        }
        void BuildWorld()
        {
            var root=new GameObject("Refugio físico · sin combate");root.transform.SetParent(transform,false);worldRoot=root.transform;
            var v=s.Visuals;bool restored=owner.Save.profile.foundryRestored;
            v.MakeSprite("Suelo de cobre envejecido",worldRoot,Vector2.zero,new Vector2(19,7.6f),new Color(.105f,.11f,.105f),-100);
            for(int x=-9;x<=9;x++)v.Line("Junta",worldRoot,new Vector2(x,-3.7f),new Vector2(x,3.7f),.015f,new Color(.22f,.17f,.12f),-90);
            foreach(var r in new[]{new Rect(-10,-4,.5f,8),new Rect(9.5f,-4,.5f,8),new Rect(-10,-4,20,.3f),new Rect(-10,3.7f,20,.3f)})Furniture("Pared",r.center,r.size,new Color(.3f,.23f,.18f),true);
            Furniture("Banco del bastidor",Points[6],new Vector2(2,.65f),StageVisuals.Copper,true);
            Furniture("Mesa del mapa",Points[3],new Vector2(1.5f,.65f),new Color(.28f,.38f,.37f),true);
            Furniture("Archivo de tejidos",Points[5],new Vector2(1.3f,.6f),new Color(.36f,.29f,.26f),true);
            Furniture("Cama de mantenimiento",Points[7],new Vector2(1.8f,.75f),new Color(.32f,.35f,.27f),true);
            Furniture("Terminal de salida",Points[4],new Vector2(.7f,.9f),StageVisuals.Cyan,false);
            v.Ring("Llegada",worldRoot,Arrival,.55f,.08f,StageVisuals.Copper,1,8);
            for(int i=0;i<3;i++)Resident(Points[i],i);
            // Consequences are derived solely from the permanent flag, including old profiles.
            Furniture("Horno del refugio",new Vector2(7.4f,2.2f),new Vector2(1.5f,1.6f),new Color(.37f,.24f,.19f),true);
            var furnace=v.MakeSprite("Horno: encendido / apagado",worldRoot,new Vector2(7.4f,2.2f),new Vector2(.75f,.85f),restored?new Color(1,.56f,.16f):new Color(.06f,.075f,.08f),5,true);
            ApplySprite(furnace,campaignView?.Service(restored?"service_furnace_on":"service_furnace_off"),new Vector2(.75f,.85f));
            for(int i=0;i<4;i++)
            {
                Vector2 p=new Vector2(1.6f+i*.9f,-3.15f);Furniture("Cerámica",p,new Vector2(.65f,.35f),restored?new Color(.75f,.49f,.28f):new Color(.22f,.21f,.19f),false);
                if(!restored)v.Line("Grieta",worldRoot,p+Vector2.left*.22f,p+Vector2.right*.17f+Vector2.up*.1f,.04f,Color.black,7);
            }
            for(int i=0;i<5;i++)v.Line("Conducto recuperado",worldRoot,new Vector2(-8+i*3.2f,3.25f),new Vector2(-6.8f+i*3.2f,3.25f),.07f,restored?StageVisuals.Amber:StageVisuals.Copper,2);
            if(owner.HasReservoirContent || owner.Save.profile.reservoirRestored)
                BuildGutter(owner.Save.profile.reservoirRestored);
            if(owner.HasArchiveContent || owner.Save.profile.archiveRestored)
                BuildProjector(owner.Save.profile.archiveRestored);
            campaignView?.Build(worldRoot);
            // Vegetation stays modest: no Vivero restoration flag exists in the base.
            for(int i=0;i<3;i++){Furniture("Jardinera contenida",new Vector2(-8.5f+i*.65f,.2f),new Vector2(.4f,.6f),new Color(.26f,.33f,.21f),false);}
        }
        void BuildGutter(bool wet)
        {
            var v=s.Visuals;
            var p=new Vector2(0,3.53f);var size=new Vector2(13,.22f);
            var gutter=v.MakeSprite(wet?"Canaleta del Embalse · agua":"Canaleta del Embalse · seca",
                worldRoot,p,size,wet?StageVisuals.Cyan:new Color(.15f,.19f,.22f),3);
            var sprite=campaignView?.Service(wet?"service_gutter_flowing":"service_gutter_dry");
            if(!sprite)sprite=Resources.Load<Sprite>("NoSpark/H11Presentation/"+(wet?"refuge_gutter_flowing":"refuge_gutter_dry"));
            ApplySprite(gutter,sprite,size);
            if(wet && owner.HasLivingContent)
            {
                var detail=Resources.Load<Sprite>("NoSpark/H12Presentation/refuge_water_detail");
                if(detail)
                {
                    var marker=v.MakeSprite("Detalle de agua",worldRoot,new Vector2(6.55f,3.37f),Vector2.one,Color.white,5);
                    marker.sprite=detail;
                    marker.transform.localScale=new Vector3(.6f/detail.bounds.size.x,.27f/detail.bounds.size.y,1);
                }
            }
            for(int x=-6;x<=6;x+=3)
                v.MakeSprite("Baliza de paso hidráulico",worldRoot,new Vector2(x,3.33f),new Vector2(.24f,.15f),
                    wet?StageVisuals.Amber:new Color(.26f,.24f,.2f),4);
        }
        void BuildProjector(bool lit)
        {
            var p=Points[5]+new Vector2(.04f,.69f);
            ProjectorSprite(lit?"refuge_projector_on":"refuge_projector_off",
                lit?"Proyector del Archivo · activo":"Proyector del Archivo · apagado",
                p,new Vector2(.88f,.62f),lit?StageVisuals.Cyan:new Color(.22f,.22f,.31f),5);
            if(lit)
            {
                var display=p+new Vector2(1.22f,.35f);
                ProjectorSprite("refuge_record_display","Proyección del registro recuperado",display,
                    new Vector2(1.27f,.76f),new Color(.27f,.60f,.64f),4);
                for(int i=0;i<3;i++)
                    s.Visuals.Line("Línea del índice",worldRoot,display+new Vector2(-.38f,.2f-.18f*i),
                        display+new Vector2(.37f,.2f-.18f*i),.038f,new Color(.70f,.91f,.87f),5);
            }
        }
        void ProjectorSprite(string id,string label,Vector2 position,Vector2 size,Color fallback,int order)
        {
            var renderer=s.Visuals.MakeSprite(label,worldRoot,position,size,fallback,order);
            var sprite=id=="refuge_record_display"?null:campaignView?.Service(id=="refuge_projector_on"?"service_projector_on":"service_projector_off");
            if(!sprite)sprite=Resources.Load<Sprite>("NoSpark/H13Presentation/"+id);
            ApplySprite(renderer,sprite,size);
        }
        static void ApplySprite(SpriteRenderer renderer,Sprite sprite,Vector2 size)
        {
            if(!sprite)return;
            renderer.sprite=sprite;renderer.color=Color.white;
            renderer.transform.localScale=new Vector3(size.x/sprite.bounds.size.x,size.y/sprite.bounds.size.y,1);
        }
        void Furniture(string name,Vector2 p,Vector2 size,Color color,bool solid)
        {var sr=s.Visuals.MakeSprite(name,worldRoot,p,size,color,1);if(solid){sr.gameObject.AddComponent<SolidWall>();sr.gameObject.AddComponent<BoxCollider2D>().size=Vector2.one;}}
        void Resident(Vector2 p,int i)
        {
            var v=s.Visuals;Color coat=i==0?new Color(.6f,.32f,.17f):i==1?new Color(.22f,.4f,.43f):new Color(.45f,.32f,.45f);
            v.MakeSprite(content.residents[i].name,worldRoot,p,new Vector2(.7f,.85f),coat,9,i!=0);
            v.MakeSprite("Cabeza",worldRoot,p+Vector2.up*.45f,new Vector2(.44f,.4f),new Color(.21f,.22f,.2f),10,true);
            v.MakeSprite("Ojo",worldRoot,p+new Vector2(.12f,.47f),new Vector2(.08f,.06f),StageVisuals.Amber,11);
            v.Ring("Rol distintivo",worldRoot,p,.52f,.06f,coat,2,i==0?4:i==1?3:8);
            v.MakeSprite("Herramienta",worldRoot,p+Vector2.right*.4f,new Vector2(.12f,i==0?.55f:.32f),StageVisuals.Copper,10);
        }
        void MakeAudio()
        {
            audioSource=gameObject.AddComponent<AudioSource>();audioSource.playOnAwake=false;audioSource.spatialBlend=0;audioSource.volume=.13f;
            click=Tone("Interacción original",420,.08f);mapTone=Tone("Mapa original",620,.16f);returnTone=Tone("Restauración original",330,.4f);
        }
        static AudioClip Tone(string name,float frequency,float duration)
        {int rate=22050;float[] data=new float[(int)(rate*duration)];for(int i=0;i<data.Length;i++){float t=(float)i/rate;data[i]=Mathf.Sin(t*frequency*2*Mathf.PI)*Mathf.Sin(Mathf.PI*i/data.Length)*.2f;}var clip=AudioClip.Create(name,data.Length,1,rate,false);clip.SetData(data,0);return clip;}
        void Play(AudioClip clip){if(audioSource && clip)audioSource.PlayOneShot(clip);}
        void OnDestroy(){if(owner)owner.WorldAttached=false;if(click)Destroy(click);if(mapTone)Destroy(mapTone);if(returnTone)Destroy(returnTone);}
    }
}
