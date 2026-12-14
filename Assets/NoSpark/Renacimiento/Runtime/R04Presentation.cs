using System;
using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    // Projection only: reads the one session, never grants damage, movement or progress.
    public sealed partial class R04Presentation:IDisposable
    {
        readonly R01Host host;readonly Sprite white;readonly Material material;readonly Sprite[,] cat=new Sprite[4,10];readonly Dictionary<string,Sprite> assets=new Dictionary<string,Sprite>();readonly List<Sprite> transient=new List<Sprite>();
        readonly List<SpriteRenderer> lights=new List<SpriteRenderer>(),cloth=new List<SpriteRenderer>();readonly Dictionary<string,SpriteRenderer> enemies=new Dictionary<string,SpriteRenderer>();readonly Dictionary<string,float> hit=new Dictionary<string,float>();
        Transform root,playerRoot;SpriteRenderer body,shadow,heart,needle,fan;SpriteRenderer cartGear;V previous,lastHeartSource;float stride,clock,hurt,transition;int frame=-1,generation=-1;bool disposed,bank,map,technical;GUIStyle text,small,title;
        public R04Audio Audio {get;private set;}public int Direction {get;private set;}public int AnimationFrame {get;private set;}public bool Moving {get;private set;}public float ActualSpeed {get;private set;}public bool LightingVisible {get;private set;}public bool VentilationVisible {get;private set;}public string AnimationState {get;private set;}="reposo";
        int pauseChoice;NeedlePhase lastNeedlePhase;GUIStyle button;SpriteRenderer floorSurface,serviceMarker;
        public bool Modal=>VigiliaCutOpen||bank||map||host.Session!=null&&(host.Session.EndingModal||host.Session.PendingArchivePrompt!=ArchivePrompt.None||host.Session.ClosingEdition&&host.Session.LoomChoicePending||
            host.Session.OpenPowerOffer!=ExpeditionOfferSite.None);public bool Technical=>technical;
        internal bool ZoneAtlasOpen=>map && FoundryExpeditionReview.RoomPlanSelected && host.Session.ArchiveRun;
        static readonly Color Copper=new Color(.67f,.40f,.23f),Cyan=new Color(.30f,.88f,.84f),Warm=new Color(1,.72f,.35f);
        public R04Presentation(R01Host host,Sprite white,Material material,bool deferred=false)
        {
            this.host=host;this.white=white;this.material=material;
            TramaEnabled=host.Session.FoundryCampaign&&(TramaReview.Selected||ExpansionReview.Selected||FoundryExpeditionReview.Selected);
            if (FoundryExpeditionReview.RoomPlanSelected && host.Session.ArchiveRun)
                ObserveAtlasArrival(host.Session.State.Temporary.Space);
            if(deferred)return;
            BuildPlayerAtlas();
            InitializeAudio();
            Rebuild();
        }

        internal void BuildPlayerAtlas()
        {
            var atlas=integrated?null:TravesiaProfile.Load<Texture2D>("NoSpark/Renacimiento/miga-review");
            if(!integrated&&!atlas)throw new InvalidOperationException("Missing native review atlas");
            for(int d=0;d<4;d++)for(int f=0;f<10;f++){cat[d,f]=integrated?ActorSprite("miga",f,d):Sprite.Create(atlas,new Rect(f*64,d*64,64,64),new Vector2(.5f,.22f),48);if(!integrated)transient.Add(cat[d,f]);}
        }
        internal void InitializeAudio()=>Audio=new R04Audio(host.transform,false,TramaEnabled);
        Sprite Asset(string path)
        {
            if(assets.TryGetValue(path,out var s))return s;s=TravesiaProfile.Load<Sprite>(path);
            if(!s){var t=TravesiaProfile.Load<Texture2D>(path);if(t){s=Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.5f),32);transient.Add(s);}}
            if(!s)throw new InvalidOperationException("Missing preserved resource: "+path);assets.Add(path,s);return s;
        }
        SpriteRenderer Image(string name,string path,V p,V size,int order,Transform parent=null)
        {
            var go=new GameObject(name);go.transform.SetParent(parent?parent:root,false);go.transform.position=UnityPhysics.ToUnity(p);var sr=go.AddComponent<SpriteRenderer>();sr.sprite=path==null?white:Asset(path);sr.sharedMaterial=material;sr.sortingOrder=order;Fit(sr,size);return sr;
        }
        static void Fit(SpriteRenderer sr,V size){var b=sr.sprite.bounds.size;sr.transform.localScale=new Vector3(size.x/b.x,size.y/b.y,1);}
        public void Rebuild()
        {
            using(TravesiaProfile.Measure("presentation.rebuild"))
                foreach(var _ in BuildRoom(false)){}
        }

        internal IEnumerable<object> BuildRoom(bool staggered)
        {
            if(root){root.gameObject.SetActive(false);UnityEngine.Object.Destroy(root.gameObject);}root=new GameObject("Mundo audiovisual · proyección").transform;root.SetParent(host.transform,false);lights.Clear();cloth.Clear();enemies.Clear();hit.Clear();storyPool.Clear();poseState.Clear();emissions.Clear();lotImpact=false;generation=host.Session.Generation;previous=host.Session.Combat.Player.Position;stride=0;transition=staggered?0:.6f;bank=map=false;
            ReleaseRoomFinish();
            string space=host.Session.State.Temporary.Space;bool patio=host.Session.Safe;
            bool regulation=host.Session.Combat.RegulationEncounter;
            floorSurface=Image("Cerámica desgastada","NoSpark/Renacimiento/Art/Environment/floor_heart_ceramic",V.zero,host.Session.FoundryCampaign&&WorldGraph.FoundryLayout(space)!=null?new V(26,14):new V(19,9),-19);
            bool irregular=host.Session.Combat.Footprint!=null;
            bool paintedExpeditionRoom=HasPaintedExpeditionFurniture(space) || PaintedDistribution;
            bool paintedDeliveryHall=PaintedFirstDeliveryHall;
            bool paintedAntechamber=PaintedAntechamber;
            bool paintedDispatchWalk=PaintedDispatchWalk;
            bool paintedWorkshop=PaintedReturnWorkshop;
            // The eight R02 solids remain the sole colliders. Decoration follows their exact footprints.
            foreach(var s in host.transform.GetComponentsInChildren<SolidTag>()){
                if (paintedDeliveryHall)
                {
                    if (s.name is "Oeste" or "Este" or "Norte" or "Sur" or "Cobertura norte" or "Cobertura sur" ||
                        s.name.StartsWith("V07 · pieza ", StringComparison.Ordinal))
                        s.GetComponent<SpriteRenderer>().enabled=false;
                    continue;
                }
                if (paintedAntechamber) continue;
                if (PaintedReturnSluice || (paintedDispatchWalk || PaintedDispatchDock || paintedWorkshop) && s.name is ("Oeste" or "Este" or "Norte" or "Sur")) continue;
                if (paintedExpeditionRoom && (irregular ||
                    s.name=="Cobertura norte" || s.name=="Cobertura sur" || s.name.StartsWith("V07 · pieza ",StringComparison.Ordinal)))
                    continue;
                if(s.name.StartsWith("Costura ·",StringComparison.Ordinal)||s.name=="Carro"||s.name.StartsWith("V01 ·",StringComparison.Ordinal)||s.name.StartsWith("TRAMA ·",StringComparison.Ordinal))continue;var box=s.GetComponent<BoxCollider2D>();var v=Image("Pieza de cobre · "+s.name,"NoSpark/Renacimiento/Art/Environment/wall",UnityPhysics.ToDomain(s.transform.position),new V(s.transform.lossyScale.x*box.size.x,s.transform.lossyScale.y*box.size.y),3);v.color=new Color(.9f,.85f,.75f);
            }
            for(int i=0;!irregular&&!regulation&&!paintedExpeditionRoom&&!paintedDeliveryHall&&!paintedAntechamber&&!PaintedDispatchDock&&!paintedWorkshop&&!PaintedReturnSluice&&i<9;i++){var pipe=Image("Conducción de aire","NoSpark/Renacimiento/Art/Environment/pipe",new V(-8+i*2,4.10f),new V(2,.38f),4);pipe.color=Copper;}
            for(int i=0;!irregular&&!regulation&&!paintedExpeditionRoom&&!paintedDeliveryHall&&!paintedAntechamber&&!PaintedDispatchDock&&!paintedWorkshop&&!PaintedReturnSluice&&i<5;i++){
                var p=new V(-7+i*3.5f,3.8f);Image("Luminaria","NoSpark/Renacimiento/Art/Environment/relay",p,new V(.42f,.60f),6);
                var glow=Image("Luz cálida","NoSpark/Renacimiento/Art/Menu/spark_glow",p,new V(2.1f,2.1f),5);lights.Add(glow);
            }
            if(staggered)yield return null;
            if(patio){Image("Banco de reparación","NoSpark/Renacimiento/Art/Environment/workbench",new V(-5.7f,2.6f),new V(2.1f,1.1f),6);Image("Cerámica del Patio","NoSpark/Renacimiento/Art/Environment/ceramics_repaired",new V(-7.7f,3.15f),new V(1,1),5);Image("Cuenco de agua","NoSpark/Renacimiento/Art/Environment/warm_pool",new V(-4.3f,2.5f),new V(.5f,.24f),5);}
            else if(space==StableIds.Beyond){for(int i=0;i<5;i++){var t=Image("Tela del Lavadero",null,new V(-6+i*2.4f,3.05f),new V(.8f,.9f),4);t.color=new Color(.55f,.53f,.43f,.8f);cloth.Add(t);}}
            else if(space==WorldGraph.Passage){for(int i=0;i<4;i++)Image("Rejilla de servicio","NoSpark/Renacimiento/Art/Environment/grate",new V(-6+i*4,0),new V(1.7f,1.6f),-17);}
            if(!patio&&host.Session.Combat.HasBellows){fan=Image("Fuelle · mecanismo","NoSpark/Renacimiento/Art/Environment/press",host.Session.Combat.BellowsPosition,new V(.8f,1.05f),7);}
            else fan=null;
            cartGear=null;
            var cart=host.transform.GetComponentsInChildren<SolidTag>();foreach(var c in cart)if(c.name=="Carro"){
                cartGear=Image("Carro de cobertura","NoSpark/Renacimiento/Art/Environment/crate",UnityPhysics.ToDomain(c.transform.position),new V(.65f,1.6f),7);
            }
            foreach(var edge in host.Session.Connections)if(!irregular&&!paintedAntechamber&&!PaintedReturnSluice&&edge.From==space){Image("Umbral · "+WorldGraph.Label(edge.To),"NoSpark/Renacimiento/Art/Environment/grate",edge.Door,edge.Door.y!=0?new V(1.5f,.4f):new V(.4f,1.5f),4);}
            bool localVentilation = host.Session.FoundryExpedition && space == WorldGraph.Regulator;
            serviceMarker=host.Session.HasService
                ? Image(localVentilation ? "Rejilla del conducto local" : "Control del servicio",
                    localVentilation ? "NoSpark/Renacimiento/Art/Environment/grate" : "NoSpark/Renacimiento/Art/Environment/relay",
                    host.Session.ServicePosition,new V(.45f,.65f),9)
                : null;
            playerRoot=new GameObject("Gata reparadora · provisional").transform;playerRoot.SetParent(root,false);
            shadow=Image("Sombra","NoSpark/Renacimiento/Art/Menu/spark_glow",previous,new V(.85f,.35f),8);shadow.color=new Color(0,0,0,.55f);
            body=Image("Protagonista · píxel nativo",null,previous,new V(1,1),13,playerRoot);body.sprite=cat[0,0];body.transform.localScale=Vector3.one;
            heart=Image("Latido cian","NoSpark/Renacimiento/Art/Menu/spark_glow",previous,new V(.36f,.36f),18);
            needle=Image("Aguja apuntada",null,previous,new V(.72f,.035f),15);needle.color=new Color(.9f,.8f,.55f);
            foreach(var e in host.Session.Combat.Enemies){if((CombatWorld.IsExpansionEnemy(e.Role)||CombatWorld.IsPilotEnemy(e.Role)||CombatWorld.IsRenacerExpansionRole(e.Role)||CombatWorld.IsRepertoryEnemy(e.Role)||e.Role==EnemyRole.Custodio||e.Role==EnemyRole.Sembradora||e.Role==EnemyRole.BrassIndex||e.Role==EnemyRole.Compas||CombatWorld.HasRegionalProjection(e.Role)))continue;var v=Image(e.Shooter?"Lanzadera":"Cerrador",e.Shooter?"NoSpark/Renacimiento/Art/Enemies/sembrador_idle":"NoSpark/Renacimiento/Art/Enemies/corredor_idle",e.Position,new V(.88f,1.02f),11);enemies[e.Id]=v;}
            BuildEnemyExpansionVisuals(host.Session.Combat);
            BuildPilotVisuals(host.Session.Combat);
            BuildRenacerExpansionViews(host.Session.Combat);
            BuildRepertoryViews(host.Session.Combat);
            BuildCustodio();
            BuildCompasView(host.Session.Combat);
            BuildRicochetSweepView();
            if(staggered)yield return null;
            BuildVinculo();BuildFeedback();BuildFoundryArt();BuildExpeditionArt();
            if(staggered)yield return null;
            BuildTrama();BuildExpansionArt();BuildPatio();BuildDistricts();
            if(staggered)yield return null;
            BuildDownstreamArt();BuildActors();BuildAtmosphere();BuildNavigationArt();
            if(staggered)yield return null;
            BuildEcosArt();BuildFinalArt();BuildEvolution();BuildPulso();BuildCostura();BuildContactEdges();BuildConvergence();BuildConvergenceSurfaces();BuildLive();BuildTesitura();BuildAlmaFinish();BuildTramaFinish();
            if(staggered)yield return null;
            BuildArchiveRunArt();
            BuildRepartoR11Art();
            BuildCasaR10Art();
            BuildExpeditionCover();
            BuildDefense();
            BuildCampana();
            BuildFoundryIdentity();
            BuildFoundryPainting();
            BuildDungeonAccessArt();
            BuildRicochetView();
            BuildRenacerArrival();
            BuildTramaEntry();
            BuildWindArt();
            BuildCisternArt();
            BuildPathsArt();
            BuildVigiliaArt();
            BuildAtrioArt();
            BuildTowers();
            BuildRefugeArt();
            BuildRoomFinish(space);
            if(staggered)yield return null;
            if(integrated){finalRenderers=host.transform.GetComponentsInChildren<SpriteRenderer>();finalEnemyIds.Clear();foreach(var enemy in host.Session.Combat.Enemies)finalEnemyIds.Add(enemy.Id);}
            Audio.Context(space,host.Session.EnvironmentalWork);
            if(!staggered)Tick(0);
        }
        public void Fact(Fact f)
        {
            if(Audio==null)return;
            if (f.Kind == "space.entered" && FoundryExpeditionReview.RoomPlanSelected && host.Session.ArchiveRun)
                ObserveAtlasArrival(f.Space);
            PoseFact(f);
            SectorDiscoveryFact(f);
            PilotFact(f);
            RepertoryVisualFact(f);
            CustodioVisualFact(f);
            PressureShotFact(f);
            RicochetFact(f);
            DownstreamFact(f);
            PatioSupportFact(f);
            ArchiveRunFact(f);
            if(f.Kind=="canal.flow.confirmed")canalFlowAt=clock;
            ArrivalPresentationFact(f);
            CosturaFact(f);PulsoFact(f);EvolutionFact(f);IntegrationFact(f);EcosArtFact(f);FeedbackFact(f);VinculoFact(f);TramaFact(f);ExpansionFact(f);ActorFact(f);AtmosphereFact(f);Audio.Fact(f,host.Session.EnvironmentalWork);LiveFact(f);TesituraFact(f);AlmaFact(f);RhythmFact(f);WindFact(f);CisternPresentationFact(f);PathsPresentationFact(f);VigiliaFactArt(f);AtrioFactArt(f);if(f.Kind=="player.damage")hurt=.25f;if(f.Kind=="enemy.damage")hit[f.Detail]=.14f;
            if(f.Kind=="transfer.accepted"||f.Kind=="recover.accepted")lastHeartSource=UnityPhysics.ToDomain(heart.transform.position);
            if(f.Kind=="space.entered"||f.Kind=="retry.nearby")transition=.65f;
        }
        public void Tick(float dt)
        {
            if(disposed||!host.Ready)return;if(generation!=host.Session.Generation){Rebuild();return;}if(frame==Time.frameCount&&dt>0)return;frame=Time.frameCount;
            var s=host.Session;var c=s.Combat;float t=s.Paused?0:Mathf.Max(0,dt);clock+=t;TickSectorDiscovery(t);finalMessageLeft=Mathf.Max(0,finalMessageLeft-t);finalJunRead=Mathf.Max(0,finalJunRead-t);hurt=Mathf.Max(0,hurt-t);transition=Mathf.Max(0,transition-dt);
            V delta=c.Player.Position-previous;ActualSpeed=dt>0?delta.magnitude/dt:0;Moving=delta.magnitude>.0005f&&!s.Paused;
            if(Moving){Direction=Mathf.Abs(delta.x)>Mathf.Abs(delta.y)?delta.x>0?1:2:delta.y>0?3:0;stride+=delta.magnitude*5;}
            AnimationFrame=c.Defeated?9:hurt>0?8:c.DashRemaining>0?5:c.Needle.Phase==NeedlePhase.Preparation?6:c.Needle.Phase==NeedlePhase.Impact?7:Moving?1+(int)stride%4:0;
            AnimationState=c.Defeated?"derrota":hurt>0?"daño":c.DashRemaining>0?"esquiva":c.Needle.Phase!=NeedlePhase.Ready?"aguja":Moving?"movimiento":"reposo";
            body.sprite=cat[Direction,AnimationFrame];body.transform.position=UnityPhysics.ToUnity(c.Player.Position+new V(0,Moving?(int)stride%2*.018f:ReviewProfiles.ReducedMotion?0:Mathf.Sin(clock*2)*.012f));body.color=c.Invulnerable?new Color(1,.95f,.8f):hurt>0?new Color(1,.55f,.45f):Color.white;
            body.transform.localRotation=Quaternion.Euler(0,0,c.Defeated?80:c.DashRemaining>0?(Direction==2?15:-15):0);shadow.transform.position=UnityPhysics.ToUnity(c.Player.Position+new V(0,-.17f));
            V hp=c.Heart.Location==HeartLocation.Frame?c.Player.Position+new V(0,.32f):c.Heart.Location==HeartLocation.Receiver?c.ReceiverPosition(c.Heart.Host):V.Lerp(lastHeartSource,c.Heart.Location==HeartLocation.ToReceiver?c.ReceiverPosition(c.Heart.Reserved):c.Player.Position+new V(0,.32f),1-c.Heart.TravelRemaining/HeartAuthority.TransferTime);
            heart.transform.position=UnityPhysics.ToUnity(hp);heart.color=Cyan;heart.transform.localScale=Vector3.one*(.36f/heart.sprite.bounds.size.x)*(1+Mathf.Sin(clock*5)*.07f);
            needle.transform.position=UnityPhysics.ToUnity(c.Player.Position+c.Player.Aim*.49f);needle.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(c.Player.Aim.y,c.Player.Aim.x)*Mathf.Rad2Deg);needle.color=c.Needle.Phase==NeedlePhase.Preparation?Warm:new Color(.9f,.85f,.65f);
            LightingVisible=s.State.Restored;VentilationVisible=s.State.AirRestored;floorSurface.color=s.Safe?new Color(.82f,.78f,.67f):LightingVisible?new Color(.84f,.78f,.65f):new Color(.55f,.62f,.64f);foreach(var l in lights)l.color=LightingVisible?new Color(1,.68f,.28f,.55f):new Color(.25f,.4f,.48f,.09f);
            for(int i=0;i<cloth.Count;i++)cloth[i].transform.localRotation=Quaternion.Euler(0,0,VentilationVisible&&!ReviewProfiles.ReducedMotion?Mathf.Sin(clock*1.8f+i)*5:0);
            if(fan){bool working=c.Bellows.Phase==WorkPhase.Working;bool running=working||VentilationVisible;fan.transform.localScale=new Vector3(.8f/fan.sprite.bounds.size.x,(1.05f+(running&&!ReviewProfiles.ReducedMotion?Mathf.Sin(clock*(working?22:7))*.035f:0))/fan.sprite.bounds.size.y,1);fan.color=running?new Color(.75f,1,.91f):Color.white;}
            foreach(var e in c.Enemies){if((CombatWorld.IsExpansionEnemy(e.Role)||CombatWorld.IsPilotEnemy(e.Role)||CombatWorld.IsRenacerExpansionRole(e.Role)||CombatWorld.IsRepertoryEnemy(e.Role)||e.Role==EnemyRole.Custodio||e.Role==EnemyRole.Sembradora||e.Role==EnemyRole.BrassIndex||e.Role==EnemyRole.Compas||CombatWorld.HasRegionalProjection(e.Role)))continue;var v=enemies[e.Id];v.enabled=e.Alive;v.transform.position=UnityPhysics.ToUnity(e.Position);float left=hit.TryGetValue(e.Id,out var h)?h:0;hit[e.Id]=Mathf.Max(0,left-t);v.color=left>0?Color.white:e.AttackState==1?new Color(1,.52f,.32f):e.AttackState==2?new Color(1,.75f,.3f):e.Role==EnemyRole.Marker?new Color(.85f,.55f,.82f):e.Role==EnemyRole.Rusher?new Color(.95f,.67f,.35f):new Color(.80f,.84f,.83f);}
            TickEnemyExpansionVisuals(t);
            TickPilotVisuals(c,t);
            TickRenacerExpansionViews(c,t);
            TickRepertoryViews(c,t);
            TickCustodio(c,t);
            TickCompasView(c);
            TickDefenseView();
            TickCampanaView();
            TickRicochetView();
            TickRicochetSweep(c);
            // Hide only old actor/machine debug fills. Keep exact analytic warning/arc/projectile projections.
            // Hide R01 technical projections even when labels use localized UTF-8 names.
            foreach(var r in integrated&&finalRenderers!=null?finalRenderers:host.transform.GetComponentsInChildren<SpriteRenderer>()){
                string n=r.name;
                bool oldGeometry=n.IndexOf("Miga",StringComparison.Ordinal)>=0&&n.IndexOf("geometr",StringComparison.Ordinal)>=0;
                bool oldHeart=n=="Latido único"||n.StartsWith("Latido ",StringComparison.Ordinal)&&n!="Latido cian";
                bool oldAim=n=="Apuntado independiente";
                bool oldMachine=n=="Receptor Fuelle"||n=="Carro"||n=="Servicio alumbrado";
                if((integrated?finalEnemyIds.Contains(n):host.Session.Combat.Enemies.Exists(e=>e.Id==n))||oldGeometry||oldHeart||oldAim||oldMachine)r.enabled=false;
                if(n=="Pulso técnico"||n=="Corredor Fuelle")r.color=new Color(.25f,.9f,.85f,.12f);
            }
            if(cartGear)cartGear.transform.position=UnityPhysics.ToUnity(c.CartPosition);
            if(serviceMarker)serviceMarker.color=(s.State.Temporary.Space==WorldGraph.Regulator?VentilationVisible:LightingVisible)?Cyan:Warm;
            if(!Audio.Atmospheric&&c.Needle.Phase==NeedlePhase.Recovery&&lastNeedlePhase!=NeedlePhase.Recovery)Audio.Cue("NoSpark/Renacimiento/Audio/Menu/ui_back",.10f);lastNeedlePhase=c.Needle.Phase;
            TickVinculo(t);TickFeedback(t);TickFoundryArt();TickExpeditionArt();TickTrama(t);TickExpansionArt();TickPatio();TickCanalArt(s);TickDistricts();TickActors(t);TickAtmosphere();TickEcosArt();TickFinalArt();TickEvolution(t);TickPulso(t);TickCostura();TickConvergence();TickConvergenceSurfaces();TickLive(t);TickTesitura(t);TickAlma(t);TickTramaFinish();TickDownstreamArt(t);TickArchiveRunArt();TickRepartoR11Art();TickCasaR10Art();TickFoundryIdentity();TickDungeonAccessArt();TickRenacerArrival(t);TickTramaEntry();TickRhythm(t);TickWindArt(t);TickCisternArt(t);TickPathsArt(t);TickVigiliaArt(t);TickAtrioArt(t);TickRefugeArt();TickVigiliaCut(dt);StoryActors(c);TickTowers(s,c);previous=c.Player.Position;Audio.Tick(c.Bellows.Busy||c.Cart.Busy||s.Vinculo&&s.State.AirRestored);
        }
        bool DungeonPromptPaused=>host.Session.Paused&&host.Session.PendingDungeonName!=null;
        internal void ResetDungeonPauseFocus()=>pauseChoice=0;

        void HandlePausedDungeonPrompt()
        {
            var input=host.Input;
            if(input.Pause){host.ResumeFromUI();return;}
            if(input.UIPrevious){pauseChoice=0;return;}
            if(input.UINext){pauseChoice=1;return;}
            if(input.UIConfirm&&pauseChoice==1)host.ReturnToMenu();
        }

        void ChoosePauseMenuFromPointer()
        {
            // The old threshold button occupied this same area. Focus the menu action before activating it.
            if(DungeonPromptPaused&&pauseChoice==0){pauseChoice=1;return;}
            host.ReturnToMenu();
        }

        public void HandleUI()
        {
            if(HandleTowers()||HandleVigiliaCut())return;
            if(DungeonPromptPaused){HandlePausedDungeonPrompt();return;}
            if(HandleArchivePrompt())return;
            if(HandlePowerOffer())return;
            if(map&&host.Session.Costura){HandleCosturaMap();return;}
            if(map&&host.Session.Despertar)
            {
                if(host.Input.UIBack)SetMap(false);
                else if(ZoneAtlasOpen)HandleRoomPlanInput();
                else if(host.Input.MapToggle)SetMap(false);
                else if(host.Input.UIConfirm)SetMap(false);
                else if(host.Session.ArchiveRun&&host.Input.UIAdjust!=0)expeditionOverview=host.Input.UIAdjust>0;
                return;
            }
            if(UmbralReview.Selected&&host.Session.Paused){HandleUmbralPause();return;}
            if(host.Session.Paused){if(host.Input.UINext||host.Input.UIPrevious)pauseChoice=1-pauseChoice;if(host.Input.UIConfirm){if(pauseChoice==0)host.ResumeFromUI();else host.ReturnToMenu();}return;}
            if (FoundryExpeditionReview.CampanaFlanksAndLoomKeyboard && HandleLoomKeyboard()) return;
            if(host.Input.Bank&&host.Session.Safe&&host.Session.HasNeedle){bank=!bank;map=false;host.Input.Flush();}
            if(host.Input.MapToggle){SetMap(!map);}
#if !NOSPARK_V4_PLAYER
            if(host.Input.Technical)technical=!technical;
#endif
            if((host.Input.UIBack||host.Input.UIConfirm)&&(bank||map)){bank=map=false;host.Input.Flush();}
        }
        public bool PointerOnUI()
        {if(Modal||host.Session.Paused||host.Session.Defeated||host.Session.LoomChoicePending||host.Session.TesaReading)return true;var m=UnityEngine.InputSystem.Mouse.current;
#if NOSPARK_QA_BACKGROUND && DEVELOPMENT_BUILD && !UNITY_EDITOR
         if(BackgroundPlayerQa.RouteActive)m=BackgroundPlayerQa.Pointer;
#endif
         if(m==null||host.Session.Ending==StoryEnding.Fight)return false;Vector2 p=m.position.ReadValue();
            if (ProductionFieldHud(host.Session) && !QuietArrival(host.Session))
            {
                float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
                float width = Screen.width / scale, height = Screen.height / scale;
                var player = HudWorldPoint(host.Session.Combat.Player.Position, height, scale);
                return FieldMapButton(FieldMiniRect(width, height, player)).Contains(new Vector2(p.x / scale, height - p.y / scale));
            }
            if(integrated){float k=Mathf.Min(Screen.width/1280f,Screen.height/720f);return p.y>Screen.height-82*k||p.y<65*k;}return p.y>Screen.height-90||p.y<70||p.x>Screen.width-250&&p.y>Screen.height-180;}
        void Styles()
        {if(text!=null)return;text=new GUIStyle(GUI.skin.label){fontSize=20,wordWrap=true};text.normal.textColor=ReviewProfiles.HighContrast?Color.white:new Color(.93f,.88f,.77f);small=new GUIStyle(text){fontSize=16};title=new GUIStyle(text){fontSize=28,fontStyle=FontStyle.Bold};button=new GUIStyle(GUI.skin.button){fontSize=19,wordWrap=true};}
        static void Panel(Rect r){Color old=GUI.color;GUI.color=ReviewProfiles.HighContrast?Color.black:new Color(.035f,.055f,.065f,.94f);GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
        static void Bar(Rect r,float ratio,Color c){Color old=GUI.color;GUI.color=new Color(.18f,.20f,.20f);GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=c;GUI.DrawTexture(new Rect(r.x,r.y,r.width*Mathf.Clamp01(ratio),r.height),Texture2D.whiteTexture);GUI.color=old;}
        public string HeartLabel=>host.Session.Combat.Heart.Location==HeartLocation.Frame?"Contigo":host.Session.Combat.Heart.Location==HeartLocation.Receiver?"En "+host.Session.Combat.Heart.Host.Id:"En tránsito";
        string ExpeditionLocationHeading(GameSession session, bool rescueDungeon)
        {
            string room = session.State.Temporary.Space;
            if (rescueDungeon) return "RESCATE";
            if (FoundryExpeditionReview.RenacerR27Selected)
            {
                var sector = WorldGraph.C08Sector(room);
                if (session.InRefuge) return RefugePlan.Name.ToUpperInvariant();
                if (sector == FoundrySector.Dispatch || sector == FoundrySector.PatioLavadero && !session.Safe)
                    return WorldGraph.C08SectorName(sector).ToUpperInvariant();
            }

            if (session.InRefuge) return RefugeTerritory(room);
            if (session.InAtrio) return "ATRIO DE LAS DOS TORRES";
            if (session.InVigilia) return "DINTELES DE VIGILIA";
            if (session.InPathsRegion)
                return WorldGraph.PathsGardenSpace(room) ? "HUERTOS DE LA HONDONADA" :
                    WorldGraph.PathsDungeon(room) ? "CANTERA DEL UMBRAL" : "CRUCE DE LOS MOJONES";
            if (session.InCisternRegion) return "CISTERNAS DEL ECO";
            if (session.InWindRegion) return WorldGraph.IsWindDungeon(room) ? "TELAR DEL VIENTO" : "ALTO DE LAS COMETAS";
            if (session.Safe) return "TALLER";
            if (WorldGraph.FirstDeliverySpace(room)) return "EL PRIMER REPARTO";
            if (session.InsideArchive) return "CASA DE LAS FICHAS";
            if (session.Downstream && WorldGraph.DownstreamSpace(room)) return "HISTORIA · VIVERO";
            return room == WorldGraph.Canal ? "HISTORIA · CANAL" : "EXPEDICIÓN · FUNDICIÓN";
        }

        public void DrawUI()
        {
            if(disposed||!host.Ready)return;if(DrawTowers()||DrawVigiliaCut())return;if(integrated){DrawIntegratedUI();return;}Styles();var oldButton=GUI.skin.button;GUI.skin.button=button;float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);float width=Screen.width/scale,height=Screen.height/scale;var old=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));var s=host.Session;var c=s.Combat;
            if (QuietArrival(s) && (!s.Paused || map))
            {
                if(s.PendingArchivePrompt==ArchivePrompt.None) DrawArrivalQuiet(width,height);
                if(s.DungeonAccessEdition) DrawArchivePrompt(width,height);
                GUI.matrix=old;GUI.skin.button=oldButton;
                return;
            }
            bool fieldHud = ProductionFieldHud(s);
            if (fieldHud)
            {
                if (FieldHudActive(s))
                    DrawProductionFieldHud(s,width,height,scale);
            }
            else
            {
                Panel(new Rect(16,14,320,85));
                GUI.Label(new Rect(30,20,290,28),"INTEGRIDAD  "+c.Integrity.Value.ToString("0"),text);
                Bar(new Rect(30,57,285,11),c.Integrity.Value/100,Warm);
                bool rescueDungeon=s.RescueActive && s.IsRescueInterior;
                string needleLabel=rescueDungeon && s.RescueLoanInUse ? "Aguja básica · prestada" :
                    !s.HasNeedle?"Sin arma":s.FoundryExpedition?ExpeditionPowerLabel(s):(c.Needle.Kind==NeedleKind.Close?"Aguja cercana":"Aguja lanzada")+" \u00B7 Pulso "+R01Host.FormLabel(c.Form);
                GUI.Label(new Rect(30,72,295,25),needleLabel,small);
                if(!s.FoundryExpedition){
                    Panel(new Rect(350,14,320,85)); GUI.Label(new Rect(364,22,295,27),"LATIDO \u00B7 "+HeartLabel,text); Bar(new Rect(364,57,285,8),1-c.Heart.Cooldown/2,Cyan); GUI.Label(new Rect(364,72,295,24),c.Heart.Cooldown>0?"Recarga compartida \u00B7 "+c.Heart.Cooldown.ToString("0.0")+" s":c.Heart.PulseAvailable?"Q / B \u00B7 Pulso disponible":"R / LB \u00B7 Recuperar",small);
                }else{
                    Panel(new Rect(350,14,320,85));
                    GUI.Label(new Rect(364,22,295,27),ExpeditionLocationHeading(s,rescueDungeon),text);
                    GUI.Label(new Rect(364,58,295,24),s.SpaceLabel(s.State.Temporary.Space),small);
                    if(s.State.Temporary.SplinterSpool)GUI.Label(new Rect(364,77,295,22),"Carrete astillado",small);
                    else if(s.EchoNeedleEquipped)GUI.Label(new Rect(364,77,295,22),"Aguja de Eco",small);
                }
                Panel(new Rect(width-395,14,379,85));
                string roomTitle=s.SpaceLabel(s.State.Temporary.Space);
                if (FoundryExpeditionReview.RenacerR11Selected) DrawRepartoRoomTitle(width,roomTitle);
                else GUI.Label(new Rect(width-380,22,350,27),roomTitle,text);
                if (s.RenacerExpansion && CombatWorld.RenacerNewRoom(s.State.Temporary.Space) && !map && !bank)
                    DrawRenacerNew(new Rect(width-87,65,61,23));
                if(!s.FoundryExpedition)GUI.Label(new Rect(width-380,58,350,28),s.VinculoAdventure?(s.State.AirRestored?"Aire del Patio \u00B7 en circulaci\u00F3n":"Aire del Patio \u00B7 detenido"):"Servicios "+s.State.Restorations.Length+"/2 \u00B7 Lugares "+s.State.DiscoveredSpaces.Length+"/5",small);
                bool compactObjectives=FoundryExpeditionReview.RenacerR10Selected;
                Panel(new Rect(16,height-(compactObjectives?68:100),width-32,compactObjectives?52:84));
                GUI.Label(new Rect(30,height-(compactObjectives?61:94),width-60,48),s.Error!=""?"No se confirm\u00F3 el progreso. Reintenta cuando se resuelva el error.":s.Objective,text);
                string controls=s.FoundryExpedition?(ReviewProfiles.ArrowMovement?"Flechas":"WASD")+" \u00B7 mover   Rat\u00F3n \u00B7 apuntar   Clic \u00B7 disparar   E / X \u00B7 interactuar   M / Select \u00B7 mapa   K / Y \u00B7 banco   Esc / Start \u00B7 pausa":host.ContextualControls?"Clic / RT \u00B7 aguja   Derecho / RB \u00B7 prestar, despu\u00E9s ordenar   E / X \u00B7 interactuar   F \u00B7 orden/pulso   Q / B \u00B7 pulso   R / LB \u00B7 recuperar":"Clic / RT \u00B7 aguja   E / X \u00B7 interactuar / prestar   Derecho / F / RB \u00B7 orden o pulso   Q / B \u00B7 pulso   R / LB \u00B7 recuperar";
                if (rescueDungeon) controls=host.Input.Gamepad
                    ? "X · interactuar   View · mapa   Start · pausa"
                    : "E · interactuar   M · mapa   Esc · pausa";
                if(!compactObjectives) GUI.Label(new Rect(30,height-50,width-60,30),controls,small);
                string interaction=s.FoundryExpedition?ExpeditionContext(s):s.VinculoInteractionAvailable?s.VinculoInteractionLabel:s.AtDoor?"E / X \u00B7 Interactuar":(!s.Calm||s.EnvironmentalWork)&&host.Selected!=""?"E / X \u00B7 Prestar a "+host.Selected:s.Safe?"K / Y \u00B7 Banco de preparaci\u00F3n":"M / Select \u00B7 Mapa";
                bool doorCaption = FoundryExpeditionReview.RoomPlanSelected && interaction.Contains(" → ");
                if(!FoundryExpeditionReview.RoomPlanSelected && interaction.IndexOf("Falta riego.",System.StringComparison.Ordinal)>=0)
                {
                    var hint=new Rect(20,height-152,width-40,48);
                    Panel(hint);
                    GUI.Label(new Rect(hint.x+12,hint.y,hint.width-24,hint.height),interaction,text);
                }
                else if(doorCaption)
                {
                    Vector3 player=host.View.WorldToScreenPoint(UnityPhysics.ToUnity(c.Player.Position));
                    int irrigation = interaction.IndexOf("Falta riego.",System.StringComparison.Ordinal);
                    string cue = irrigation < 0 ? interaction : interaction.Substring(0,irrigation)+"Falta riego";
                    DrawRoomPlanCaption(cue,player.x/scale,height-player.y/scale-47,width,height,false);
                }
                else if(interaction!="")GUI.Label(new Rect(20,112,s.ArchiveRun?width-320:650,s.ArchiveRun?52:30),interaction,text);
                if(!ZoneAtlasOpen&&s.PendingArchivePrompt==ArchivePrompt.None&&s.OpenPowerOffer==ExpeditionOfferSite.None&&GUI.Button(new Rect(width-126,s.FoundryExpedition?92:108,110,30),s.FoundryExpedition?"Mapa · M":"Mapa  M")&&(!s.Paused||map)){SetMap(!map);}
                if(s.FoundryExpedition&&!map&&!bank&&!s.Paused&&!s.Defeated)DrawFinalMinimap(width);
                if(s.ArchiveRun&&!map&&!bank&&!s.Paused&&!s.Defeated&&s.PendingArchivePrompt==ArchivePrompt.None)
                {
                    if (FoundryExpeditionReview.RoomPlanSelected)
                    {
                        if (!doorCaption) DrawRoomPlanThreshold(s,width,height,scale);
                    }
                    else DrawExpeditionDoorPlates(s,width,height,scale);
                }
            }
            if(s.Despertar&&!s.FoundryExpedition&&!map&&!bank){
                foreach(var edge in s.Connections)if(edge.From==s.State.Temporary.Space){
                    Vector3 door=host.View.WorldToScreenPoint(UnityPhysics.ToUnity(edge.Door));string direction=WorldGraph.Direction(edge);
                    string label=direction+" - "+s.DiscoveryLabel(edge.To)+(s.RouteOpen(edge)?"":" - cerrado");
                    GUI.Label(new Rect(Mathf.Clamp(door.x/scale-105,8,width-218),Mathf.Clamp(height-door.y/scale+15,220,height-135),210,58),label,small);
                }
                if(s.RouteCompleted&&s.VinculoNarrative)DrawNarrativeCompletion(width);
                else if(s.RouteCompleted){float completionY=s.VinculoAdventure?height-400:195;Panel(new Rect(width/2-320,completionY,640,100));GUI.Label(new Rect(width/2-300,completionY+10,600,38),CompletionTitle,title);GUI.Label(new Rect(width/2-300,completionY+55,600,32),CompletionText,text);}
            }
            if(!map&&!bank){if(!fieldHud)DrawFeedback(width);if(!s.FoundryExpedition){DrawSinergia(width);DrawRhythm(width);}}
            DrawVinculo(width,height);if(!fieldHud)DrawExpansionUI(width,height);DrawExpeditionUI(width,height);
            if(!fieldHud&&downstreamMessageTime>0&&!map&&!s.Paused){Panel(new Rect(40,height-183,width-80,61));GUI.Label(new Rect(54,height-177,width-108,53),downstreamMessage,text);}
            if(technical)GUI.Label(new Rect(20,150,1000,80),"TÉCNICO · "+s.Id+" · generación "+s.Generation+" · tick "+s.Tick+"\n"+AnimationState+" · "+ActualSpeed.ToString("0.00")+" u/s · "+host.FixturePath,small);
            if(bank&&s.Safe){Panel(new Rect(width/2-320,165,640,400));GUI.Label(new Rect(width/2-295,182,590,40),"Banco de preparación",title);GUI.Label(new Rect(width/2-295,240,590,65),"Cercana: arco corto y varios blancos. Lanzada: distancia media, primer contacto y cobertura. Elige antes de salir.",text);
                if(GUI.Button(new Rect(width/2-295,325,280,45),"Cercana · 1,2 / 0,5 s"))s.Select(NeedleKind.Close,c.Form);if(GUI.Button(new Rect(width/2+15,325,280,45),"Lanzada · 4,5 / 0,7 s"))s.Select(NeedleKind.Thrown,c.Form);
                for(int i=0;i<(s.Vinculo?1:3);i++)if(GUI.Button(new Rect(width/2-295+i*200,390,185,42),R01Host.FormLabel((PulseForm)i)))s.Select(c.Needle.Kind,(PulseForm)i);
                GUI.Label(new Rect(width/2-295,440,590,30),"V / RS · aguja    1–3 / cruceta · pulso    Enter / A · listo",small);
                if(GUI.Button(new Rect(width/2-295,475,590,44),"Listo · volver al Patio")){bank=false;host.Input.Flush();}}
            if(map){if(navigation)DrawNavigationMap(width,height);else if(s.Despertar)DrawWorldMap(width,height);else DrawLegacyMap(width);}

            if(s.Defeated)
            {
                DrawFieldPlate(new Rect(width/2-280,230,560,205),FieldCopper);
                GUI.Label(new Rect(width/2-255,250,510,45),"La chispa puede volver",title);
                bool restartFoundry=s.FoundryRestartPending;
                GUI.Label(new Rect(width/2-255,305,510,52),restartFoundry
                    ? "Volverás al vestíbulo. El progreso permanente se conserva."
                    : s.Ending==StoryEnding.Fight ? s.Error!=""?"No se pudo guardar. Reintenta o vuelve con Esc.":"Las tres obras siguen en pie. Esc / B · volver al menú." : "Servicios y equipo conservados.",text);
                if(GUI.Button(new Rect(width/2-255,365,510,45),restartFoundry
                    ? "Reiniciar incursión · Backspace / Y"
                    : "Reintentar cerca · Backspace / Y"))host.RetryFromUI();
            }
            else if(fieldHud && s.Paused && !map && !bank) DrawFieldPause(width,height);
            else if(s.Paused&&!map&&!bank){Panel(new Rect(width/2-280,200,560,300));GUI.Label(new Rect(width/2-255,220,510,45),"En pausa",title);if(GUI.Button(new Rect(width/2-255,285,510,44),(pauseChoice==0?"› ":"")+"Continuar · Esc / Start"))host.ResumeFromUI();GUI.Label(new Rect(width/2-255,345,250,32),"Volumen general",text);ReviewProfiles.Master=GUI.HorizontalSlider(new Rect(width/2+10,358,235,20),ReviewProfiles.Master,0,1);if(GUI.Button(new Rect(width/2-255,405,510,44),(pauseChoice==1?"› ":"")+"Volver al menú · progreso confirmado conservado"))ChoosePauseMenuFromPointer();}
            if(!fieldHud || FieldHudActive(s))
            {
            DrawDefenseHUD(width,height);
            if(!fieldHud) DrawCampanaHUD(width,height);
            DrawCasaR10HUD(width,height);
            DrawCustodioHUD(width);
            DrawWindHud(width,height);
            DrawCisternHud(width,height);
            DrawPathsHud(width,height);
            DrawVigiliaHud(width,height);
            DrawAtrioHud(width,height);
            if(!fieldHud) DrawArchiveRunNotice(width,height);
            }
            DrawArchivePrompt(width,height);
            if(transition>0&&!ReviewProfiles.ReducedMotion){Color color=GUI.color;GUI.color=new Color(.02f,.03f,.04f,transition/.65f);GUI.DrawTexture(new Rect(0,0,width,height),Texture2D.whiteTexture);GUI.color=color;}
            DrawSectorDiscovery(width,height);
            DrawRescueCombatHint(width,height);
            DrawArrivalCaption(width,height);
            GUI.matrix=old;GUI.skin.button=oldButton;
        }
        void SetMap(bool value){map=value;bank=false;expeditionOverview=false;ResetRoomPlan();if(host.Session.Despertar)host.Session.SetPaused(value);host.Input.Flush();}
        void DrawLegacyMap(float width)
        {
            var s=host.Session;Panel(new Rect(width/2-360,160,720,415));GUI.Label(new Rect(width/2-335,175,670,40),"Trama · lugares y conexiones",title);int i=0;
            foreach(var node in s.Spaces)GUI.Label(new Rect(width/2-335,230+i++*35,650,35),(node.Id==s.State.Temporary.Space?"› ":"  ")+s.DiscoveryLabel(node.Id)+(WorldGraph.Has(s.State.ClearedSpaces,node.Id)?" · resuelto":""),text);
            i=0;foreach(var e in s.Connections)if(e.From==s.State.Temporary.Space)GUI.Label(new Rect(width/2-335,420+i++*27,650,30),WorldGraph.Direction(e)+" → "+WorldGraph.Label(e.To)+(s.RouteOpen(e)?" · abierta":" · servicio pendiente"),small);
            if(GUI.Button(new Rect(width/2+225,530,100,32),"Cerrar")){map=false;host.Input.Flush();}
        }
        public void Dispose(){if(disposed)return;disposed=true;Audio?.Dispose();ReleasePilotVisuals();DisposeRenacerExpansionViews();if(root)UnityEngine.Object.Destroy(root.gameObject);foreach(var s in transient)if(s)UnityEngine.Object.Destroy(s);transient.Clear();foreach(var tex in storyTextures.Values)if(tex)UnityEngine.Object.Destroy(tex);storyTextures.Clear();ReleaseFoundryPainting();ReleaseRoomFinish();}
    }
}

