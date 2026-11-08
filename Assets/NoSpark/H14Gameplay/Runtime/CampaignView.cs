using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.World;
using UnityEngine;
using UnityEngine.Scripting;

[assembly: InternalsVisibleTo("NoSpark.H14Gameplay.Tests")]

namespace NoSpark.H14Gameplay
{
    // A review holds the exact checkpoint shown to the player. Cancel and Esc discard consent.
    internal sealed class ReplacementReview
    {
        internal RunSave Pending {get;private set;}
        internal void Begin(RunSave run)=>Pending=run;
        internal void Cancel()=>Pending=null;
        internal bool Confirm(OperationDirector owner,Func<bool> start)=>
            Pending!=null && owner.ConfirmReplacement(Pending,start);
    }

    [Preserve]
    sealed class CampaignView : IRefugeCampaignView
    {
        static readonly CampaignOperation[] Operations={CampaignOperation.Foundry,CampaignOperation.Reservoir,CampaignOperation.Archive,CampaignOperation.Vivero,CampaignOperation.Heart};
        static readonly string[] MissionIcons={"ui_mission_foundry","ui_mission_reservoir","ui_mission_archive","vivero_mission_card","heart_ready_card"};
        static readonly string[] ReturnIcons={"return_foundry_warm","return_reservoir_water","return_archive_record","vivero_return_success","heart_final_choice"};
        static readonly string[] Names={"Vivero de cobre","Fundición de barro","Embalse suspendido","Archivo de ecos","Corazón","Refugio"};
        static readonly string[] Sectors={"map_sector_vivero","map_sector_foundry","map_sector_reservoir","map_sector_archive","map_sector_heart","hub_wayfinder"};
        static readonly Vector2[] Nodes={new Vector2(.29f,.44f),new Vector2(.52f,.2f),new Vector2(.54f,.67f),
            new Vector2(.54f,.89f),new Vector2(.87f,.58f),new Vector2(.10f,.22f)};
        static readonly string[] Itineraries={"Cierre · Conmutador · Depósito · Retorno",
            "Turbinas · Tramo fracturado · Depósito · Desborde","Cierre · Turbinas · Retorno · Desborde"};
        static readonly string[] StationNames={"Mantenimiento","Compuertas","Habitante de registros","Mapa","Expediciones","Diario","Carcasas","Descanso"};
        static readonly Color Ink=new Color(.04f,.09f,.12f,1);
        static readonly Color Paper=new Color(.91f,.95f,.93f,1);
        readonly TramaRefuge refuge;
        readonly StageASession session;
        readonly OperationDirector owner;
        readonly Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>();
        readonly RefugeConsequences consequences=new RefugeConsequences();
        readonly CampaignReturnPanel returnSummary=new CampaignReturnPanel();
        CampaignOperation? selected,returned;
        readonly ReplacementReview review=new ReplacementReview();
        int plan;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            TramaRefuge.CampaignViewFactory=(refuge,session,owner)=>owner.HasArchiveContent && owner.HasLivingContent?
                new CampaignView(refuge,session,owner):null;
        }

        CampaignView(TramaRefuge refuge,StageASession session,OperationDirector owner)
        {
            this.refuge=refuge;this.session=session;this.owner=owner;
            owner.RequireReplacementConfirmation=true;
        }

        public string Arrive()
        {
            Close();
            returned=owner.TakeRestorationNotice();
            return returned.HasValue?"consequences":null;
        }

        public void Close()
        {
            review.Cancel();selected=null;returned=null;plan=0;
        }

        public Sprite Service(string id)
        {
            if(!sprites.TryGetValue(id,out var sprite))
            {
                sprite=Resources.Load<Sprite>("NoSpark/H14Presentation/"+id);
                sprites.Add(id,sprite);
            }
            return sprite;
        }

        public void Build(Transform root)
        {
            Place(root,"hub_wayfinder","Guía a las estaciones",new Vector2(-6.9f,-1.1f),new Vector2(.68f,.52f),StageVisuals.Copper,8);
            Place(root,"hub_soft_light","Luz fija del refugio",new Vector2(-2.9f,2.9f),new Vector2(3.2f,.7f),new Color(.37f,.24f,.14f,.6f),-8);
            Place(root,"hub_return_marker","Marcador de llegada",TramaRefuge.Arrival,new Vector2(.9f,.38f),new Color(.33f,.48f,.42f),1);
            Place(root,owner.Save.run==null?"hub_route_table_idle":"hub_route_table_active","Estación Expediciones",
                TramaRefuge.Points[4],new Vector2(.68f,.88f),StageVisuals.Cyan,8);
            foreach(int index in new[]{3,5})
            {
                Vector2 p=TramaRefuge.Points[index];
                Place(root,"hub_service_plaque","Placa "+StationNames[index],p+new Vector2(0,-.46f),
                    new Vector2(.72f,.24f),StageVisuals.Amber,8);
            }
            consequences.Build(root,session.Visuals,owner.Save.profile);
        }

        void Place(Transform root,string id,string label,Vector2 p,Vector2 size,Color fallback,int order)
        {
            var renderer=session.Visuals.MakeSprite(label,root,p,size,fallback,order);
            var sprite=Service(id);
            if(!sprite)return;
            renderer.sprite=sprite;renderer.color=Color.white;
            var bounds=sprite.bounds.size;
            renderer.transform.localScale=new Vector3(size.x/bounds.x,size.y/bounds.y,1);
        }

        public void DrawWalk(ReadableUI ui,int nearest)
        {
            float textScale=ReadableUI.TextScale;
            float line=36*textScale;
            ReadableUI.Backdrop(new Rect(0,0,ui.Width,line));
            GUI.Label(new Rect(4,0,ui.Width-8,line),"REFUGIO · WASD mover · E usar · Esc pausa");
            foreach(int index in new[]{3,4,5})
            {
                Vector2 p=TramaRefuge.Points[index];
                Vector3 screen=session.GameCamera.WorldToViewportPoint(new Vector3(p.x,p.y+.72f,0));
                float width=(index==4?158:94)*textScale;
                var rect=new Rect(Mathf.Clamp(screen.x*ui.Width-width*.5f,2,ui.Width-width-2),
                    Mathf.Clamp((1-screen.y)*ui.Height-line,line+4,Mathf.Max(line+4,ui.Height-line*2)),width,line);
                ReadableUI.Backdrop(rect);
                GUI.Label(rect,StationNames[index]);
            }
            float footer=nearest>=0?line:line*1.54f;
            ReadableUI.Backdrop(new Rect(0,ui.Height-footer,ui.Width,footer));
            if(nearest>=0)
            {
                Texture(new Rect(7,ui.Height-footer+6,28,28),"ui_focus_frame",StageVisuals.Cyan);
                GUI.Label(new Rect(42,ui.Height-footer,ui.Width-45,footer),"E · "+StationNames[nearest]);
            }
            else GUI.Label(new Rect(4,ui.Height-footer,ui.Width-8,footer),
                owner.Save.run!=null?"Intento suspendido · reanúdalo en Expediciones":Next());
        }

        public bool DrawPanel(string panel,float width)
        {
            if((panel=="prepare" || panel=="records") && !owner.CanUseCampaign)
            {
                DrawReturnSummary();
                return true; // Do not offer actions or show a fresh profile after a load error.
            }
            TramaRefuge.H18Header?.Invoke(panel);
            TramaRefuge.AlphaHeader?.Invoke(panel=="prepare"?"refuge_overview":panel=="records"?"campaign_progress":panel=="consequences"?"return_summary":"");
            switch(panel)
            {
                case "map":DrawMap(width);return true;
                case "prepare":DrawPreparation();return true;
                case "records":DrawJournal();return false;
                case "consequences":
                    if(returned.HasValue)
                    {
                        Header(ReturnIcons[(int)returned.Value],"Servicio recuperado · "+CampaignGuide.Mission(returned.Value));
                        GUILayout.Label(CampaignGuide.Result(returned.Value));
                        GUILayout.Label(Next());
                    }
                    if(ReadableUI.Button("Consultar el diario")){Close();refuge.OpenCampaignPanel("records");}
                    return true;
                default:return false;
            }
        }

        string Next()=>owner.CanUseCampaign?
            CampaignGuide.Next(owner.Save.profile,owner.ReservoirAvailable,owner.ArchiveAvailable,owner.ViveroAvailable):
            "La partida requiere recuperación antes de iniciar o reanudar una expedición.";

        void DrawReturnSummary()
        {
            if(owner.HasViveroContent && TramaRefuge.H18Summary!=null){TramaRefuge.H18Summary(owner);return;}
            returnSummary.Draw(CampaignReturnSnapshot.From(owner,Available(CampaignOperation.Foundry)));
        }

        bool Available(CampaignOperation operation)
        {
            switch(operation)
            {
                case CampaignOperation.Foundry:return owner.CanUseCampaign && (refuge.NewAttemptOverride!=null || owner.H08Enabled);
                case CampaignOperation.Reservoir:return owner.ReservoirAvailable;
                case CampaignOperation.Vivero:return owner.ViveroAvailable;
                case CampaignOperation.Heart:return owner.HeartAvailable;
                default:return owner.ArchiveAvailable;
            }
        }

        void DrawPreparation()
        {
            Header("hub_wayfinder","Preparar expedición");
            var run=owner.Save.run;
            var replacement=review.Pending;
            if(replacement!=null)
            {
                Header("ui_confirm_replace","Confirmar reemplazo");
                GUILayout.Label("Se perderá el intento suspendido y su equipo temporal. Tus servicios restaurados se conservan.");
                GUILayout.Label("Intento actual · "+CampaignGuide.Checkpoint(replacement));
                GUILayout.Label("Nueva salida · "+CampaignGuide.Mission(selected.Value));
                if(ReadableUI.Button("Cancelar · conservar intento")){review.Cancel();return;}
                GUI.enabled=ReferenceEquals(run,replacement) && Available(selected.Value);
                if(ReadableUI.Button("Confirmar reemplazo e iniciar"))
                {
                    if(review.Confirm(owner,StartSelected))Close();
                }
                GUI.enabled=true;
                return;
            }

            DrawReturnSummary();
            if(run!=null)
            {
                GUI.enabled=owner.CanUseCampaign;
                if(ReadableUI.Button("Reanudar este intento")){if(refuge.RequestResume())Close();GUI.enabled=true;return;}
                GUI.enabled=true;
            }
            if(!selected.HasValue)
            {
                foreach(var operation in Operations)
                {
                    bool restored=CampaignGuide.Restored(owner.Save.profile,operation);
                    bool available=Available(operation);
                    TramaRefuge.AlphaHeader?.Invoke(operation==CampaignOperation.Foundry?"mission_foundry":operation==CampaignOperation.Reservoir?"mission_reservoir":"mission_archive");
                    Header(MissionIcons[(int)operation],CampaignGuide.Mission(operation));
                    Header(restored?"ui_mission_restored":available?"ui_mission_available":"ui_mission_locked",
                        restored?(operation==CampaignOperation.Heart?"Quietud vencida":"Servicio restaurado"):available?"Disponible":"Bloqueada");
                    GUILayout.Label(CampaignGuide.Objective(operation));
                    GUILayout.Label((restored?"Consecuencia confirmada · ":operation==CampaignOperation.Heart?"Al vencer · ":"Al restaurar · ")+CampaignGuide.Result(operation));
                    if(operation==CampaignOperation.Heart && !owner.Save.profile.HeartReady)GUILayout.Label("Requisito · cuatro servicios restaurados y guardados.");
                    if(!available && !owner.Save.profile.foundryRestored && operation!=CampaignOperation.Foundry && operation!=CampaignOperation.Vivero && operation!=CampaignOperation.Heart)
                        GUILayout.Label("Requisito · confirmar la restauración de Fundición.");
                    if(!available)continue;
                    if(ReadableUI.Button("Preparar · "+CampaignGuide.Mission(operation)))
                    {selected=operation;plan=0;break;}
                }
                return;
            }

            var mission=selected.Value;
            Header(MissionIcons[(int)mission],CampaignGuide.Mission(mission));
            GUILayout.Label(CampaignGuide.Objective(mission));
            if(mission==CampaignOperation.Reservoir)
            {
                Header("ui_route_preview","Itinerario del Embalse");
                for(int i=0;i<Itineraries.Length;i++)
                    if(ReadableUI.Button((i==plan?"Elegido · ":"")+LivingRoute.Label(i)+"\n"+Itineraries[i]))plan=i;
            }
            else Header("ui_route_preview",mission==CampaignOperation.Heart?"Vivero → Fundición → cuatro salas del Corazón":mission==CampaignOperation.Vivero?"Salida desde Fundición · destino Vivero":"Salida desde Vivero · destino "+Names[mission==CampaignOperation.Foundry?1:3]);
            if(ReadableUI.Button("Volver a la lista de expediciones")){Close();return;}
            GUI.enabled=Available(mission);
            if(ReadableUI.Button(run==null?"Iniciar expedición":"Revisar reemplazo del intento"))
            {
                if(run!=null)review.Begin(run);
                else if(StartSelected())Close();
            }
            GUI.enabled=true;
        }

        bool StartSelected()
        {
            switch(selected.Value)
            {
                case CampaignOperation.Foundry:return refuge.RequestNewAttempt();
                case CampaignOperation.Reservoir:return refuge.RequestReservoir(plan);
                case CampaignOperation.Vivero:return refuge.RequestVivero();
                case CampaignOperation.Heart:return refuge.RequestHeart();
                default:return refuge.RequestArchive();
            }
        }

        void DrawJournal()
        {
            DrawReturnSummary();
            Header("ui_record_status","Diario · hechos confirmados");
            var profile=owner.Save.profile;
            bool any=false;
            foreach(var service in RefugeConsequences.Services)
            {
                var status=service.Status(profile);
                if(status==JournalStatus.Locked)continue;
                any=true;
                BeginJournalRow(service.Title,status);
                GUILayout.Label(CampaignGuide.Result(service.Operation));
                if(status==JournalStatus.New && ReadableUI.Button("Marcar confirmación como leída"))
                    service.MarkRead(owner);
                EndJournalRow();
            }
            foreach(string fact in CampaignGuide.Journal(profile,false)){GUILayout.Label(fact);any=true;}
            if(!any)GUILayout.Label("Todavía no hay avances ni pistas confirmadas.");

            var recordStatus=RefugeConsequences.ArchiveRecordStatus(profile);
            BeginJournalRow("Registro recuperado",recordStatus);
            if(recordStatus==JournalStatus.Locked)
                GUILayout.Label("Disponible después de restaurar Archivo.");
            else if(ReadableUI.Button(recordStatus==JournalStatus.New?"Abrir registro":"Releer registro"))
                refuge.OpenArchiveRecord();
            EndJournalRow();
            GUILayout.Space(12);
        }

        void BeginJournalRow(string title,JournalStatus status)
        {
            GUILayout.BeginHorizontal();
            var sprite=consequences.SpriteFor(RefugeConsequences.JournalSpriteId(status));
            if(sprite)
                DrawSprite(GUILayoutUtility.GetRect(32,32,GUILayout.Width(32),GUILayout.Height(32)),sprite,ScaleMode.ScaleToFit);
            GUILayout.BeginVertical();
            string label=status==JournalStatus.New?"Nuevo":status==JournalStatus.Read?"Leído":"Bloqueado";
            ReadableUI.Title(title+" · "+label);
        }

        static void EndJournalRow()
        {
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
        }

        void DrawMap(float width)
        {
            Header("map_city_base","Trama · mapa de campaña");
            var map=GUILayoutUtility.GetRect(width,240);
            ReadableUI.Backdrop(map);
            var baseArt=Service("map_city_base");
            if(baseArt)DrawSprite(map,baseArt,ScaleMode.StretchToFill);
            DrawEdge(map,5,0,SectorState.Available);
            DrawEdge(map,0,1,State(1));
            DrawEdge(map,0,2,State(2));
            DrawEdge(map,0,3,State(3));
            DrawEdge(map,2,4,State(4));
            DrawEdge(map,3,4,State(4));
            for(int i=0;i<Nodes.Length;i++)
            {
                Vector2 p=Point(map,i);
                Texture(new Rect(p.x-18,p.y-18,36,36),Sectors[i],ColorFor(State(i)));
                ReadableUI.Backdrop(new Rect(p.x+18,p.y-17,32,34));
                GUI.Label(new Rect(p.x+18,p.y-19,34,38),(i+1).ToString());
            }
            for(int i=0;i<Names.Length;i++)
            {
                string status=i==4?(owner.Save.profile.HeartReady?"Cuatro estaciones confirmadas · Interrumpir Quietud disponible":"Bloqueado · requiere cuatro estaciones"):i==5?"Disponible · centro seguro":WorldFacts.Status(State(i));
                GUILayout.Label((i+1)+". "+Names[i]+" · "+status);
            }
            GUILayout.Label("El mapa informa. Los destinos jugables se eligen en Expediciones; los enlaces grises no se pueden recorrer.");
            if(ReadableUI.Button("Abrir preparación")){Close();refuge.OpenCampaignPanel("prepare");}
        }

        SectorState State(int index)
        {
            var state=WorldFacts.Sector(owner.Save.profile,index,owner.ReservoirAvailable,owner.ArchiveAvailable);
            return index==1 && state!=SectorState.Restored && !Available(CampaignOperation.Foundry)?SectorState.Blocked:state;
        }
        static Vector2 Point(Rect map,int index)=>map.position+Vector2.Scale(map.size,Nodes[index]);
        static Color ColorFor(SectorState state)=>state==SectorState.Blocked?new Color(.57f,.61f,.64f):
            state==SectorState.Restored?StageVisuals.Cyan:state==SectorState.PendingRestoration?StageVisuals.Copper:StageVisuals.Amber;

        void DrawEdge(Rect map,int from,int to,SectorState state)
        {
            var a=Point(map,from);
            var delta=Point(map,to)-a;
            var matrix=GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg,a);
            string id=state==SectorState.Blocked?"map_path_locked":state==SectorState.Restored?"map_path_restored":"map_path_available";
            float stride=state==SectorState.Blocked?18:11;
            for(float x=0;x<delta.magnitude;x+=stride)
                Texture(new Rect(a.x+x,a.y-3,Mathf.Min(stride-3,delta.magnitude-x),6),id,ColorFor(state));
            GUI.matrix=matrix;
        }

        void Header(string id,string label)
        {
            GUILayout.BeginHorizontal();
            var rect=GUILayoutUtility.GetRect(36,36,GUILayout.Width(36),GUILayout.Height(36));
            Texture(rect,id,StageVisuals.Copper);
            ReadableUI.Title(label);
            GUILayout.EndHorizontal();
        }

        void Texture(Rect rect,string id,Color fallback)
        {
            var sprite=Service(id);
            if(sprite){DrawSprite(rect,sprite,ScaleMode.ScaleToFit);return;}
            Color previous=GUI.color;
            GUI.color=Ink;GUI.DrawTexture(rect,Texture2D.whiteTexture);
            GUI.color=fallback;GUI.DrawTexture(new Rect(rect.x+1,rect.y+1,Mathf.Max(0,rect.width-2),Mathf.Max(0,rect.height-2)),Texture2D.whiteTexture);
            GUI.color=previous;
        }

        static void DrawSprite(Rect rect,Sprite sprite,ScaleMode mode)
        {
            // Resources sprites are individual textures. Aspect fitting keeps pictograms readable.
            Color previous=GUI.color;GUI.color=Paper;
            GUI.DrawTexture(rect,sprite.texture,mode,true);
            GUI.color=previous;
        }
    }
}
