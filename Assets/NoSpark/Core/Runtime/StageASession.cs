using System.Collections.Generic;
using System.Text;
using NoSpark.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace NoSpark.StageA
{
    [DisallowMultipleComponent]
    public sealed class StageASession : MonoBehaviour
    {
        [Header("Referencias incluidas; no modificar ProjectSettings ni Packages")]
        public StageAConfig config;
        [Header("Recorrido opcional; null conserva A y B1")]
        public JourneyDefinition journey;
        public InputActionAsset existingInput;
        public Sprite provisionalCat;
        public Material unlitMaterial;
        public PlayerActor playerPrefab;
        public EnemyActor podadorPrefab, artilleroPrefab, corredorPrefab;
        public ProjectileActor projectilePrefab;
        public ConductorPair conductorPrefab;
        readonly List<EnemyActor> enemies = new List<EnemyActor>();
        readonly List<OrbitPair> satellitePairs=new List<OrbitPair>();
        readonly List<ImpulseBellows> bellows=new List<ImpulseBellows>();
        readonly Dictionary<EnemyActor,PostureClock> posture=new Dictionary<EnemyActor,PostureClock>();
        public bool SatellitesActive(int channel)=>satellitePairs.Exists(p=>p.Channel==channel && p.Alive);
        public void StartSatellites(int channel,HitInfo hit)=>satellitePairs.Add(new OrbitPair(this,channel,hit));
        public bool HasEnvironmentalSlot=>devices.FindAll(d=>d.Enabled && d.Cycle.Phase==DevicePhase.Active).Count+
            bellows.FindAll(b=>b.Active).Count<2;

        readonly List<ConductorPair> pairs = new List<ConductorPair>();
        readonly List<EnvironmentalDevice> devices=new List<EnvironmentalDevice>();
        public IReadOnlyList<EnvironmentalDevice> Devices=>devices;
        readonly List<ResinValve> valves = new List<ResinValve>();
        readonly List<BridgeLink> bridges = new List<BridgeLink>();
        readonly List<GameObject> coverObjects = new List<GameObject>();
        readonly RaycastHit2D[] interactionHits = new RaycastHit2D[64];
        public IReadOnlyList<GameObject> CoverObjects => coverObjects;
        public EncounterDefinition ObjectiveDefinition { get; private set; }
        public EncounterState Objective { get; private set; }
        public string ObjectiveStatus => Objective == null ? "" : Objective.Kind == EncounterKind.Combat ? "COMBATE · elimina las amenazas"
            : Objective.Kind == EncounterKind.Rescue ? $"RESCATE · cierres {Objective.Count}/3 · eliminar enemigos es opcional"
            : $"DESCONEXIÓN · cobertura {(Objective.CoverOffline ? "OFF" : "ON")} / instalación {(Objective.InstallationOffline ? "OFF" : "ON")} / núcleo {(Objective.CoreOffline ? "OFF" : "ON")}";
        public string InteractionHint
        {
            get
            {
                if (Objective == null || !InCombat) return "";
                if (Objective.Kind == EncounterKind.Combat) return "E en la salida cuando esté despejado";
                int index = NearestInteraction();
                if (index >= 0) return "E · " + InteractionLabel(index);
                return Objective.Ready ? "E junto al rombo · confirmar extracción" : "Busca los tres marcadores I / II / III y pulsa E cerca";
            }
        }
        string InteractionLabel(int index) => Objective.Kind == EncounterKind.Rescue ? "abrir cierre " + (index+1)
            : index == 0 ? "desactivar cobertura" : index == 1 ? "apagar instalación local" : "apagar núcleo";
        readonly ExecutionHistory history = new ExecutionHistory();
        ChannelState[] comparisonChannels;
        EffectKind comparisonLaw;
        LayoutKind comparisonLayout;
        readonly List<TravelForm> travelForms = new List<TravelForm>();
        readonly List<ProjectileActor> shots = new List<ProjectileActor>();
        readonly HashSet<ProjectileActor> hostileShots=new HashSet<ProjectileActor>();
        readonly List<GameObject> flashes = new List<GameObject>();
        readonly List<float> flashTimes = new List<float>();
        readonly List<string> roomResults = new List<string>();
        ChannelState[] drafts;
        StageHUD hud;
        DonationState donation;
        long execution;
        float suppression, noticeTime, roomStarted, roomEnemyDamage, roomNetworkDamage;
        int totalArcs, totalJumps, totalImpacts, totalKills;
        bool recorded, pasoPending;
        string previousResult = "Aún no hay un ensayo anterior.";
        public StageAConfig Config => config;
        public bool IsJourney => journey != null;
        public bool IsComparison => !IsJourney && config && config.comparison;
        public bool UsesScenario => IsJourney || IsComparison;
        public JourneyProgress Progress { get; private set; }
        public ComparisonScenario Scenario(int room) => IsJourney ? journey.GetRoom(room) : config.comparison;
        public int PreviewRoomIndex => IsJourney && Phase == TrialPhase.Workshop ? RoomIndex + 1 : RoomIndex;
        public string RoomLabel(int room) => UsesScenario ? Scenario(room).DisplayName : RoomLayout.Names[room];
        public IReadOnlyList<ResinValve> Valves => valves;
        public string RoomName => IsJourney && Phase == TrialPhase.Workshop ? journey.WorkshopName : RoomLabel(RoomIndex);
        public Rect[] Covers(int room) => UsesScenario ? Scenario(room).Cover : RoomLayout.Cover(room);
        public Vector2[] Conductors(int room, LayoutKind layout) => UsesScenario ? Scenario(room).Conductors(layout) : RoomLayout.Nodes(room, layout);
        public float PlayerSpeedMultiplier
        {
            get
            {
                foreach(var device in devices)if(device.Cycle.Law==EffectKind.Escarcha && device.Contains(Player.Position,Player.Radius))return .75f;
                foreach (var valve in valves)
                    if (valve.State.Phase == ValvePhase.Active && valve.Contains(Player.Position, Player.Radius)) return .75f;
                return 1;
            }
        }
        public StageInput Input { get; private set; }
        public StageVisuals Visuals { get; private set; }
        public Camera GameCamera { get; private set; }
        public PlayerActor Player { get; private set; }
        public Transform RoomRoot { get; private set; }
        public IReadOnlyList<EnemyActor> Enemies => enemies;
        public IReadOnlyList<ConductorPair> Pairs => pairs;
        public ChannelState[] Channels { get; private set; }
        public ChannelState[] Drafts => drafts;
        public DonationState Donation => donation;
        TrialPhase legacyPhase;
        int legacyRoomIndex;
        public TrialPhase Phase => Progress != null ? Progress.Phase : legacyPhase;
        public int RoomIndex => Progress != null ? Progress.RoomIndex : legacyRoomIndex;
        public bool InCombat => Phase == TrialPhase.Combat;
        public bool PanelOpen { get; private set; }
        public bool Paused { get; private set; }
        public bool CanEdit => Phase == TrialPhase.Entry || Phase == TrialPhase.Workshop;
        public EffectKind PreviewLaw { get; private set; }
        public bool PreviewDonation => PreviewLaw != EffectKind.Neutro;
        public int PreviewSource
        {
            get
            {
                if (!PreviewDonation || drafts == null) return -1;
                int previous = donation.SourceChannel;
                if (previous >= 0 && drafts[previous].Effect == PreviewLaw) return previous;
                for (int i = 0; i < drafts.Length; i++) if (drafts[i].Effect == PreviewLaw) return i;
                return -1;
            }
        }
        public LayoutKind PreviewLayout { get; private set; }
        public float Elapsed { get; private set; }
        public string Notice { get; private set; } = "";
        public string PreviousResult => previousResult;

        void Start()
        {
            if (journey) journey=journey.CreateRuntime();
            if (!config || !existingInput || !unlitMaterial || !playerPrefab || !podadorPrefab || !artilleroPrefab || !corredorPrefab || !projectilePrefab || !conductorPrefab)
            { Debug.LogError("NO SPARK IS YOURS: referencia incompleta. Usa el menú Etapa A > Validar entrega.", this); enabled = false; return; }
            if (IsComparison && !config.comparison.Validate(out string scenarioError))
            { Debug.LogError(scenarioError, this); enabled = false; return; }
            if (IsJourney)
            {
                if (config.comparison)
                { Debug.LogError("Vivero: no mezcles un recorrido con el perfil de comparación B1.", this); enabled = false; return; }
                if (!journey.Validate(out string journeyError))
                { Debug.LogError(journeyError, this); enabled = false; return; }
            }
            Input = new StageInput(existingInput);
            Visuals = new StageVisuals(unlitMaterial, provisionalCat);
            var cameraObject = new GameObject("Cámara del ensayo"); cameraObject.transform.SetParent(transform, false);
            cameraObject.transform.localPosition = new Vector3(0, 0, -10);
            GameCamera = cameraObject.AddComponent<Camera>(); GameCamera.orthographic = true;
            GameCamera.clearFlags = CameraClearFlags.SolidColor; GameCamera.backgroundColor = new Color(.035f, .05f, .065f);
            GameCamera.nearClipPlane = .1f; GameCamera.farClipPlane = 100;
            cameraObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            cameraObject.AddComponent<AudioListener>();
            hud = gameObject.AddComponent<StageHUD>(); hud.Initialize(this);
            NewTrial();
        }
        void Update()
        {
            if (Input == null) return;
            GameCamera.orthographicSize = Mathf.Max(5.625f, 10f / Mathf.Max(.1f, GameCamera.aspect));
            noticeTime -= Time.unscaledDeltaTime; if (noticeTime <= 0) Notice = "";
            suppression = Mathf.Max(0, suppression - Time.unscaledDeltaTime);
            if (Input.ResetPressed && !(IsJourney && journey.ControlsRestart)) { NewTrial(); return; }
            if (IsJourney && journey.BlocksSimulation(this)) { Input.Flush(); return; }
            if (Input.PausePressed)
            {
                if (PanelOpen) ClosePanel(); else Paused = !Paused;
                Input.Flush();
            }
            if (Input.FramePressed)
            {
                if (PanelOpen) ClosePanel(); else { OpenPlan(); }
            }
            if (Input.InteractPressed && !Paused)
            {
                if (InCombat && !PanelOpen && IsJourney && journey.TryRoomInteraction(this)) { }
                else if (InCombat && Objective != null && Objective.Kind != EncounterKind.Combat)
                {
                    if (!TryInteractObjective()) TryAdvanceAtExit();
                }
                else if (Phase==TrialPhase.Cleared && IsJourney && journey.TryRoomInteraction(this)) { }
                else if (Phase == TrialPhase.Cleared && Vector2.Distance(Player.Position, RoomLayout.Exit) < 1.5f)
                {
                    if (IsJourney) TryAdvanceAtExit(); else Advance();
                }
                else if (CanEdit && Vector2.Distance(Player.Position, RoomLayout.Relay) < 1.5f) OpenPlan();
            }
            if (Input.StartPressed && CanEdit && !Paused) ConfirmAndStart();
            bool blocked = Paused || PanelOpen || Phase == TrialPhase.Defeated || Phase == TrialPhase.Finished || suppression > 0;
            Input.Poll(blocked, hud.PointerOverControls);
        }
        void FixedUpdate()
        {
            if (Input == null || Paused || PanelOpen || Phase == TrialPhase.Defeated || Phase == TrialPhase.Finished) return;
            if (IsJourney && journey.BlocksSimulation(this)) return;
            float dt = Time.fixedDeltaTime; Elapsed += dt;
            foreach (var c in Channels) c.Tick(dt);
            pasoPending = false;
            Player.Tick(dt, InCombat); Physics2D.SyncTransforms();
            bool a = Input.TakeA(), b = Input.TakeB();
            if (InCombat)
            {
                if (a && Channels[0].Trigger == TriggerKind.Paso) Notify("Canal A usa Paso: se activa al terminar la esquiva.");
                if (b && Channels[1].Trigger == TriggerKind.Paso) Notify("Canal B usa Paso: se activa al terminar la esquiva.");
                // Stable A/B priority for activations generated during this same simulation step.
                for (int i = 0; i < 2; i++)
                    if ((Channels[i].Trigger == TriggerKind.Manual && (i == 0 ? a : b)) ||
                        (Channels[i].Trigger == TriggerKind.Paso && pasoPending)) AbilityCaster.Cast(this, i);
                foreach (var enemy in enemies) enemy.Status.BridgeActive = false;
                for (int i = bridges.Count - 1; i >= 0; i--) if (!bridges[i].Tick(dt)) bridges.RemoveAt(i);
                int tickCount = enemies.Count;
                for (int e=0;e<tickCount;e++){enemies[e].Status.EnvironmentalFrost=false;foreach(var device in devices)if(device.Cycle.Law==EffectKind.Escarcha && device.Contains(enemies[e].Position,enemies[e].Radius))enemies[e].Status.EnvironmentalFrost=true;if(posture.TryGetValue(enemies[e],out var clock))clock.Tick(dt);enemies[e].Tick(dt);}
                Physics2D.SyncTransforms();
                TickShots(dt);
                for(int i=satellitePairs.Count-1;i>=0 && InCombat;i--)if(!satellitePairs[i].Tick(dt)){satellitePairs[i].Stop();satellitePairs.RemoveAt(i);}
                foreach(var bellow in bellows)bellow.Tick(dt);
                if(Input.Fire && HasNearbyEnemy(StageRules.U(70)))
                    for(int i=0;i<Channels.Length;i++)if(Channels[i].Trigger==TriggerKind.Cercania)AbilityCaster.Cast(this,i);
                for(int i=travelForms.Count-1;i>=0 && InCombat;i--)
                    if(!travelForms[i].Tick(dt)){travelForms[i].Stop();travelForms.RemoveAt(i);}
                foreach (var pair in pairs) { if (!InCombat) break; pair.Tick(dt); }
                foreach (var valve in valves) { if (!InCombat) break; valve.Tick(dt); }
                foreach(var device in devices){if(!InCombat)break;device.Tick(dt);}
                if(InCombat && IsJourney)journey.TickRoom(this,dt);
                if (InCombat && (Objective == null || Objective.Kind == EncounterKind.Combat) && enemies.TrueForAll(e => !e.Alive) && (!IsJourney || journey.CanResolveCombat(this))) ResolveRoom();
            }
            TickFlashes(dt);
        }
        public void NewTrial()
        {
            if (Input == null) return;
            if (recorded) previousResult = BuildSummary();
            recorded = false; roomResults.Clear();
            if(IsJourney)journey.BeginTrial();
            foreach (var shot in shots) if (shot) Destroy(shot.gameObject);
            shots.Clear();hostileShots.Clear(); ClearRoom();
            if (Player) { Player.gameObject.SetActive(false); Destroy(Player.gameObject); }
            Channels = new[] {
                new ChannelState(config.triggerA, config.shapeA, config.effectA, config.channelCapacity, config.channelRegen),
                new ChannelState(config.triggerB, config.shapeB, config.effectB, config.channelCapacity, config.channelRegen)
            };
            donation = new DonationState();
            if (IsComparison && comparisonChannels != null)
            {
                Channels = CopyChannels(comparisonChannels);
                donation.TryConfirm(comparisonLaw, comparisonLayout, Channels, false, out _);
            }
            Progress = IsJourney ? new JourneyProgress(journey.RoomCount, journey.WorkshopAfterRoom, journey.ExtraWorkshops, journey.DistrictEntries) : null;
            legacyPhase = TrialPhase.Entry; legacyRoomIndex = 0; Elapsed = 0;
            totalArcs = totalJumps = totalImpacts = totalKills = 0;
            roomEnemyDamage = roomNetworkDamage = 0; Paused = false;
            Player = Instantiate(playerPrefab, transform); Player.name = "Protagonista felino (provisional)"; Player.Initialize(this, RoomLayout.Spawn);
            BuildRoom(false); OpenPlan(); suppression = .1f; Input.Flush();
            Notify(IsJourney ? journey.Introduction : IsComparison ? "B1: configura el catálogo, conserva o cede Chispa/Resina. F inicia; R repite la misma sala." : "Elige conservar Chispa o cederla. F inicia el mismo conjunto fijo de amenazas.");
        }
        public SessionCheckpoint CaptureSafeCheckpoint()
        {
            if(!IsJourney || !Player || Player.Dodging || InCombat || Phase==TrialPhase.Defeated || Phase==TrialPhase.Finished)return null;
            return new SessionCheckpoint{room=RoomIndex,phase=(int)Phase,law=(int)Donation.Law,source=Donation.SourceChannel,layout=(int)Donation.Layout,revision=Donation.RevisionUsed,
                integrity=Player.Integrity.Value,maximum=Player.Integrity.Maximum,elapsed=Elapsed,protection=Player.Integrity.Protection,dodge=Player.DodgeRemaining,
                channels=System.Array.ConvertAll(Channels,c=>new ChannelCheckpoint{trigger=(int)c.Trigger,shape=(int)c.Shape,effect=(int)c.Effect,capacity=c.Capacity,regen=c.Regen,charge=c.Charge,remaining=c.Remaining})};
        }
        public bool RestoreSafeCheckpoint(SessionCheckpoint data)
        {
            if(!IsJourney || data==null || !data.Validate(journey.RoomCount))return false;
            var progress=new JourneyProgress(journey.RoomCount,journey.WorkshopAfterRoom,journey.ExtraWorkshops,journey.DistrictEntries);
            if(!progress.Restore(data.room,(TrialPhase)data.phase))return false;
            var channels=System.Array.ConvertAll(data.channels,c=>new ChannelState((TriggerKind)c.trigger,(ShapeKind)c.shape,(EffectKind)c.effect,c.capacity,c.regen));
            var restoredDonation=new DonationState();
            if(!restoredDonation.Restore((EffectKind)data.law,(LayoutKind)data.layout,data.revision,channels,data.source))return false;
            Progress=progress;Channels=channels;donation=restoredDonation;Elapsed=data.elapsed;
            Player.ConfigureIntegrity(data.maximum,data.integrity,data.protection);Player.RestoreSafeDodge(data.dodge);BuildRoom(false);
            for(int i=0;i<2;i++)Channels[i].RestoreCharge(data.channels[i].charge,data.channels[i].remaining);
            if(Objective!=null && Phase==TrialPhase.Cleared && Objective.Kind!=EncounterKind.Combat)
            {for(int i=0;i<3;i++)Objective.TryActivate(i);Objective.TryExtract(true);
                if(Objective.Kind==EncounterKind.Disconnect){coverObjects[ObjectiveDefinition.removableCover].SetActive(false);pairs[ObjectiveDefinition.localPair].Stop();}}
            PanelOpen=false;Paused=true;ResetPreview();Input.Flush();return true;
        }
        void BuildRoom(bool combat)
        {
            ClearRoom();
            ObjectiveDefinition = IsJourney && Phase != TrialPhase.Workshop ? journey.GetEncounter(RoomIndex) : null;
            Objective = ObjectiveDefinition ? new EncounterState(ObjectiveDefinition.kind) : null;
            var root = new GameObject("Sala " + RoomName); root.transform.SetParent(transform, false); RoomRoot = root.transform;
            Visuals.MakeSprite("Suelo", RoomRoot, Vector2.zero, new Vector2(19, 7.6f), IsJourney ? journey.FloorTint : new Color(.075f, .105f, .115f), -100);
            for (int x = -9; x <= 9; x++) Visuals.Line("Junta de cerámica", RoomRoot, new Vector2(x, -3.7f), new Vector2(x, 3.7f), .012f, new Color(.13f, .18f, .18f), -90);
            for (int y = -3; y <= 3; y++) Visuals.Line("Junta de cerámica", RoomRoot, new Vector2(-9.5f, y), new Vector2(9.5f, y), .012f, new Color(.13f, .18f, .18f), -90);
            Wall(new Vector2(-9.7f, 0), new Vector2(.4f, 8.2f)); Wall(new Vector2(9.7f, 0), new Vector2(.4f, 8.2f));
            Wall(new Vector2(0, 3.9f), new Vector2(19.8f, .4f)); Wall(new Vector2(0, -3.9f), new Vector2(19.8f, .4f));
            bool workshop = IsJourney && Phase == TrialPhase.Workshop;
            if (!workshop) foreach (var rect in Covers(RoomIndex)) coverObjects.Add(Wall(rect.center, rect.size));
            Visuals.Ring("Entrada despejada", RoomRoot, RoomLayout.Spawn, .6f, .045f, StageVisuals.Copper, -1, 20);
            Visuals.Ring("Relé seguro", RoomRoot, RoomLayout.Relay, .48f, .12f, StageVisuals.Cyan, 2, 8);
            Visuals.MakeSprite("Terminal del relé", RoomRoot, RoomLayout.Relay, new Vector2(.3f, .42f), StageVisuals.Copper, 3);
            Visuals.Ring("Salida de ensayo", RoomRoot, RoomLayout.Exit, .55f, .12f, StageVisuals.Amber, 2, 4);
            if (workshop)
            {
                // A separate safe space: no enemies, residual projectiles or environmental devices.
                Visuals.Ring("Mesa del taller", RoomRoot, new Vector2(0, 1), 1.1f, .12f, StageVisuals.Copper, 1, 6);
                journey.DressRoom(this);
                Player.Teleport(RoomLayout.Spawn); Physics2D.SyncTransforms(); return;
            }
            Vector2[] nodes = Conductors(RoomIndex, donation.Layout);
            if (!IsComparison || donation.Law != EffectKind.Resina)
            for (int i = 0; i < nodes.Length; i += 2)
            {
                var pair = Instantiate(conductorPrefab, RoomRoot); pair.name = "Pareja " + (i / 2 + 1);
                bool local = ObjectiveDefinition && ObjectiveDefinition.kind == EncounterKind.Disconnect && i/2 == ObjectiveDefinition.localPair;
                pair.Initialize(this, nodes[i], nodes[i + 1], combat && (local || donation.Law == EffectKind.Chispa)); pairs.Add(pair);
                if (local) pair.name = "Instalación local independiente de cesión";
            }
            if (UsesScenario && donation.Law == EffectKind.Resina)
            {
                var positions = Scenario(RoomIndex).Valves(donation.Layout);
                // The B1 fixture contains exactly two compatible devices: at most two environmental volumes.
                for (int i = 0; i < positions.Length; i++)
                {
                    var go = new GameObject("Válvula " + (i + 1)); go.transform.SetParent(RoomRoot, false);
                    var valve = go.AddComponent<ResinValve>();
                    valve.Initialize(this, positions[i], Scenario(RoomIndex).StableId + "/valve/" + i, combat);
                    valves.Add(valve);
                }
            }
            if(combat && IsJourney && journey.ExtendedLaws && (donation.Law==EffectKind.Brasa || donation.Law==EffectKind.Escarcha))
            {
                int count=ObjectiveDefinition && ObjectiveDefinition.kind==EncounterKind.Disconnect?1:2;
                var positions=Conductors(RoomIndex,donation.Layout);
                for(int i=0;i<count;i++)
                {
                    Vector2 position=positions[i*2];
                    if(Vector2.Distance(position,RoomLayout.Spawn)<2 || Vector2.Distance(position,RoomLayout.Exit)<2)continue;
                    var go=new GameObject(donation.Law==EffectKind.Brasa?"Rejilla cedida":"Ventilación cedida");go.transform.SetParent(RoomRoot,false);
                    var device=go.AddComponent<EnvironmentalDevice>();device.Initialize(this,position,donation.Law);devices.Add(device);
                }
            }
            if(combat && donation.Law==EffectKind.Impulso)
            {
                var lanes=BellowsLayouts.Resolve(UsesScenario?Scenario(RoomIndex):null,donation.Layout,
                    Conductors(RoomIndex,donation.Layout),Covers(RoomIndex),ObjectiveDefinition);
                foreach(var lane in lanes)
                {
                    var device=new GameObject("Fuelle cedido · corredor anunciado");device.transform.SetParent(RoomRoot,false);
                    var b=device.AddComponent<ImpulseBellows>();b.Initialize(this,lane.Origin,lane.Direction,1.5f+bellows.Count*2.5f);bellows.Add(b);
                }
                if(bellows.Count<2)Notify("No hay espacio seguro para activar ambos fuelles.");
            }
            if (combat)
            {
                var positions = UsesScenario ? Scenario(RoomIndex).Enemies : RoomLayout.EnemyPositions(RoomIndex);
                var kinds = UsesScenario ? Scenario(RoomIndex).EnemyKinds : RoomLayout.Kinds(RoomIndex);
                for (int i = 0; i < positions.Length; i++)
                {
                    var prefab = kinds[i] == EnemyKind.Podador ? podadorPrefab : kinds[i] == EnemyKind.Artillero ? artilleroPrefab : corredorPrefab;
                    var actor = Instantiate(prefab, RoomRoot); actor.name = kinds[i].ToString(); actor.kind = kinds[i]; if (IsJourney) journey.ConfigureEnemy(actor); actor.Initialize(this, positions[i], i); enemies.Add(actor);
                }
            }
            if (IsJourney) journey.DressRoom(this);
            if (Objective != null)
            {
                var markers = new GameObject("Objetivos y salida · sin colisiones"); markers.transform.SetParent(RoomRoot, false);
                markers.AddComponent<EncounterView>().Initialize(this);
            }
            Player.Teleport(RoomLayout.Spawn); Physics2D.SyncTransforms();
        }
        GameObject Wall(Vector2 position, Vector2 size)
        {
            var wall = Visuals.MakeSprite("Muro sólido", RoomRoot, position, size, new Color(.23f, .28f, .28f), 0);
            wall.gameObject.AddComponent<SolidWall>(); var box = wall.gameObject.AddComponent<BoxCollider2D>(); box.size = Vector2.one;
            Visuals.Line("Remate de cobre", RoomRoot, position + new Vector2(-size.x / 2, size.y / 2), position + size / 2, .07f, StageVisuals.Copper, 1);
            return wall.gameObject;
        }
        void ClearRoom()
        {
            StopTravelForms();
            foreach (var shot in shots) if (shot) shot.Despawn();
            foreach (var flash in flashes) if (flash) Destroy(flash);
            flashes.Clear(); flashTimes.Clear();
            if (RoomRoot) { RoomRoot.gameObject.SetActive(false); Destroy(RoomRoot.gameObject); }
            enemies.Clear(); pairs.Clear(); valves.Clear(); bridges.Clear(); history.Clear();
            devices.Clear(); coverObjects.Clear(); Objective = null; ObjectiveDefinition = null;
        }
        void StopHazards()
        {
            StopTravelForms();
            foreach (var shot in shots) shot.Despawn();
            foreach(var device in devices)device.Stop();
            foreach (var pair in pairs) pair.Stop();
            foreach (var valve in valves) valve.Stop();
            foreach (var bridge in bridges) bridge.Stop(); bridges.Clear();
            foreach (var enemy in enemies) enemy.Status.BridgeActive = false;
            foreach (var enemy in enemies) enemy.ClearTelegraph();
        }
        void ResolveRoom()
        {
            if (IsJourney && !Progress.TryResolve()) return;
            RecordRoom("resuelta"); legacyPhase = TrialPhase.Cleared; StopHazards();
            if (Objective != null && Objective.Kind != EncounterKind.Combat)
                foreach (var enemy in enemies) enemy.gameObject.SetActive(false);
            foreach (var c in Channels) c.Restore(); Player.FinishRoom();
            if (IsJourney) journey.RoomResolved(this);
            if (IsJourney)
            {
                Notify(RoomIndex == journey.RoomCount - 1
                    ? "Tramo despejado. Ve al rombo y pulsa E para salir de Vivero."
                    : RoomIndex == journey.WorkshopAfterRoom
                    ? "Camino al taller despejado. Ve al rombo y pulsa E; podrás revisar una vez tu cesión."
                    : "Encuentro resuelto. Ve al rombo y pulsa E para continuar. La integridad se conserva.");
                return;
            }
            if (IsComparison) { recorded = true; Notify("Comparación resuelta. E en la salida muestra el resultado; R vuelve al panel con los mismos canales."); return; }
            if (RoomIndex == 2)
            {
                donation.Recover(Channels); legacyPhase = TrialPhase.Finished; recorded = true;
                Notify("Ensayo completo. Chispa recuperada. R permite comparar otra decisión.");
            }
            else Notify(RoomIndex == 0 ? "Sala resuelta. Ve a la salida (rombo) y pulsa E para la revisión del taller." : "Sala resuelta. Ve a la salida y pulsa E para la tercera sala.");
        }
        public bool TryAdvanceAtExit()
        {
            if (IsJourney && (journey.BlocksSimulation(this) || !journey.CanAdvance(this))) return false;
            if (Paused || PanelOpen || !Player || Vector2.Distance(Player.Position, RoomLayout.Exit) >= 1.5f) return false;
            if (InCombat && Objective != null && Objective.TryExtract(true)) ResolveRoom();
            if (IsJourney && journey.BlocksSimulation(this)) return false;
            if (Phase != TrialPhase.Cleared || Paused || PanelOpen || !Player ||
                Vector2.Distance(Player.Position, RoomLayout.Exit) >= 1.5f) return false;
            Advance(); return true;
        }
        int NearestInteraction()
        {
            if (Objective == null || Objective.Kind == EncounterKind.Combat || !Player) return -1;
            int selected = -1; float nearest = 1.15f;
            for (int i = 0; i < 3; i++)
            {
                float distance = Vector2.Distance(Player.Position, ObjectiveDefinition.interactions[i]);
                if (Objective.Activated(i) || distance >= nearest || !StagePhysics.Visible(Player.Position, ObjectiveDefinition.interactions[i], interactionHits)) continue;
                nearest = distance; selected = i;
            }
            return selected;
        }
        public bool TryInteractObjective()
        {
            if (!InCombat || Paused || PanelOpen || Objective == null) return false;
            int index = NearestInteraction();
            if (!Objective.TryActivate(index)) return false;
            if (Objective.Kind == EncounterKind.Disconnect)
            {
                if (index == 0) { coverObjects[ObjectiveDefinition.removableCover].SetActive(false); Physics2D.SyncTransforms(); }
                if (index == 1) pairs[ObjectiveDefinition.localPair].Stop();
            }
            Notify(InteractionLabel(index) + " · hecho. " + (Objective.Ready ? "Ve a la salida y confirma extracción con E." : $"Progreso {Objective.Count}/3."));
            return true;
        }
        void Advance()
        {
            if (Phase != TrialPhase.Cleared) return;
            if (IsJourney)
            {
                if (!Progress.TryAdvance()) return;
                if (Phase == TrialPhase.Finished)
                {
                    donation.Recover(Channels); recorded = true; Input.Flush(); Notify(journey.Completion);
                }
                else if (Phase == TrialPhase.Workshop)
                {
                    BuildRoom(false); OpenPlan(); Notify("Taller seguro: conservar, recuperar Chispa o cambiar Cruce/Borde. Cancelar no gasta la revisión; F confirma y continúa.");
                }
                else if (Phase == TrialPhase.Entry)
                {
                    // H18 carries the confirmed law/layout/slot into its destination; only the district revision renews.
                    if(journey is IDistrictDonationContinuity continuity && continuity.CarryDonationAcrossDistrict)donation.Restore(donation.Law,donation.Layout,false,Channels,donation.SourceChannel);
                    else {donation.Recover(Channels);donation=new DonationState();}
                    journey.DistrictEntered(this);BuildRoom(false);OpenPlan();
                }
                else StartRoom(RoomIndex);
                return;
            }
            if (IsComparison) { donation.Recover(Channels); legacyPhase = TrialPhase.Finished; recorded = true; return; }
            if (RoomIndex == 0) { legacyPhase = TrialPhase.Workshop; OpenPlan(); }
            else StartRoom(2);
        }
        void StartRoom(int index)
        {
            legacyRoomIndex = index; legacyPhase = TrialPhase.Combat; PanelOpen = Paused = false;
            foreach (var c in Channels) c.Restore(); Player.FinishRoom();
            roomStarted = Elapsed; roomEnemyDamage = roomNetworkDamage = 0;
            BuildRoom(true); suppression = .15f; Input.Flush();
            Notify(IsJourney ? journey.CombatNotice(this)
                : IsComparison ? "Sala fija B1. Válvulas: un impacto crea charco; conductores: tres impactos crean arco. R repite." : RoomLayout.Lessons[index]);
            if (Objective != null) Notify(RoomName + " · " + ObjectiveStatus + ". " + InteractionHint);
        }
        public void OpenPlan()
        {
            ResetPreview(); PanelOpen = true; Input.Flush();
        }
        public void ClosePanel()
        { ResetPreview(); PanelOpen = false; suppression = .15f; Input.Flush(); }
        public void ResetPreview()
        {
            PreviewLaw = donation.Law; PreviewLayout = donation.Layout;
            drafts = CopyChannels(Channels);
        }
        static ChannelState[] CopyChannels(ChannelState[] source)
        {
            var copy = new ChannelState[source.Length];
            for (int i = 0; i < source.Length; i++)
                copy[i] = new ChannelState(source[i].Trigger, source[i].Shape, source[i].Effect, source[i].Capacity, source[i].Regen) { Sealed = source[i].Sealed };
            return copy;
        }
        public System.Func<EffectKind,bool> LawSelectionRule {private get;set;}
        public bool CanSelectLaw(EffectKind law) => LawSelectionRule?.Invoke(law) ?? true;

        public void SelectPlan(bool donate, LayoutKind layout) => SelectLaw(donate ? EffectKind.Chispa : EffectKind.Neutro, layout);
        public void SelectLaw(EffectKind law, LayoutKind layout)
        {
            if (!CanEdit || !CanSelectLaw(law) || (law == EffectKind.Resina && !IsComparison && !(IsJourney && journey.AllowsResinLaw)) || ((law==EffectKind.Brasa || law==EffectKind.Escarcha) && !(IsJourney && journey.ExtendedLaws))) return;
            PreviewLaw = law; PreviewLayout = layout;
        }
        public void CycleDraft(int index, int category)
        {
            if (!CanEdit || !IsComparison) return;
            var c = drafts[index];
            if (category == 0) c.Trigger = AbilityCatalog.Triggers[(System.Array.IndexOf(AbilityCatalog.Triggers, c.Trigger) + 1) % AbilityCatalog.Triggers.Length];
            if (category == 1) c.Shape = AbilityCatalog.Shapes[(System.Array.IndexOf(AbilityCatalog.Shapes, c.Shape) + 1) % AbilityCatalog.Shapes.Length];
            if (category == 2)
            {
                if (donation.Active && donation.SourceChannel == index)
                { Notify("Casilla cedida reservada. Selecciona Conservar y confirma; R permite editarla en el siguiente ensayo."); return; }
                c.Effect = AbilityCatalog.Effects[(System.Array.IndexOf(AbilityCatalog.Effects, c.Effect) + 1) % AbilityCatalog.Effects.Length];
            }
        }
        public void SwapDraft(int category)
        {
            if (IsJourney && journey.ExternalLoadout) return;
            if (!CanEdit) return;
            if (category == 0) { var v = drafts[0].Trigger; drafts[0].Trigger = drafts[1].Trigger; drafts[1].Trigger = v; }
            if (category == 1) { var v = drafts[0].Shape; drafts[0].Shape = drafts[1].Shape; drafts[1].Shape = v; }
            if (category == 2)
            {
                if (donation.Active) { Notify("La casilla cedida está sellada. Recupera Chispa al confirmar la revisión."); return; }
                var v = drafts[0].Effect; drafts[0].Effect = drafts[1].Effect; drafts[1].Effect = v;
            }
        }
        public void ConfirmAndStart()
        {
            if (IsJourney && journey.BlocksSimulation(this)) return;
            if (!CanEdit || Input == null || drafts == null) return;
            if (!CanSelectLaw(PreviewLaw)) { ResetPreview(); return; }
            bool workshop = Phase == TrialPhase.Workshop;
            if (!donation.TryConfirm(PreviewLaw, PreviewLayout, drafts, workshop, out string error)) { Notify(error); return; }
            Channels = drafts;
            if (IsJourney)
            {
                Progress.TryConfirm(); StartRoom(RoomIndex); return;
            }
            if (IsComparison)
            {
                comparisonChannels = CopyChannels(Channels); comparisonLaw = donation.Law; comparisonLayout = donation.Layout;
            }
            StartRoom(workshop ? 1 : 0);
        }
        public void TogglePause() { Paused = !Paused; Input.Flush(); }
        public void TriggerPaso()
        {
            if (InCombat) pasoPending = true;
        }
        public void OriginalNeedleContact(HitInfo hit)
        {
            if (!InCombat || !history.FirstNeedleContact(hit)) return;
            // Only an original basic needle can enter here; A before B on the same contact.
            for (int i = 0; i < Channels.Length; i++)
                if (Channels[i].Trigger == TriggerKind.Aguja) AbilityCaster.Cast(this, i);
        }
        public long NextExecution() { return ++execution; }
        internal void StartTravelForm(Vector2 origin,Vector2 aim,ShapeSpec shape,HitInfo hit) =>
            travelForms.Add(new TravelForm(this,origin,aim,shape,hit));
        public void ClearGuardianProjectiles(){foreach(var shot in shots)if(shot && shot.Active && hostileShots.Contains(shot))shot.Despawn();}
        void StopTravelForms()
        {
            foreach(var p in satellitePairs)p.Stop();satellitePairs.Clear();
            foreach(var b in bellows)if(b)b.Stop();bellows.Clear();posture.Clear();
            foreach(var form in travelForms)form.Stop();
            travelForms.Clear();
        }
        public void SpawnShot(Vector2 from, Vector2 direction, float speed, float range, HitInfo hit)
        {
            ProjectileActor shot = shots.Find(p => !p.Active);
            if (!shot) { shot = Instantiate(projectilePrefab, transform); shots.Add(shot); }
            if(hit.Faction==Team.Enemy)hostileShots.Add(shot);else hostileShots.Remove(shot);
            shot.Launch(this, from, direction, speed, range, hit);
        }
        void TickShots(float dt)
        {
            float remaining = dt;
            // Re-query after each terminal contact, since a dead target no longer blocks a later shot.
            // Each contact retires one projectile, so this loop is bounded by the active pool size.
            while (remaining > .000001f && InCombat)
            {
                ProjectileActor first = null; Collider2D target = null; float earliest = remaining + 1;
                foreach (var shot in shots)
                {
                    if (!shot.PredictContact(remaining, out Collider2D collider, out float time)) continue;
                    if (time < earliest - .000001f || (Mathf.Abs(time - earliest) <= .000001f && first != null && shot.Execution < first.Execution))
                    { first = shot; target = collider; earliest = time; }
                }
                if (!first) { foreach (var shot in shots) shot.Advance(remaining); break; }
                foreach (var shot in shots) shot.Advance(earliest);
                first.ResolveContact(target); remaining = Mathf.Max(0, remaining - earliest);
            }
        }
        public bool IsPostureInterrupted(EnemyActor actor)=>posture.TryGetValue(actor,out var clock) && clock.BlockedThisStep;
        public bool HasNearbyEnemy(float radius)
        {
            foreach(var e in enemies)if(e.Alive && Vector2.Distance(Player.Position,e.Position)<=radius)return true;
            return false;
        }
        public void ApplyImpulse(EnemyActor target,Vector2 origin,float pixels=24,bool wallDamage=true,int units=1)
        {
            if(!target.Alive)return;
            var behaviour=target.GetComponent<EnemyBehaviour>();
            if(behaviour && behaviour.IsGuardian)
            {
                if(!posture.TryGetValue(target,out var clock)){clock=new PostureClock();posture.Add(target,clock);}
                if(clock.Add(units))Notify("Postura · ataque interrumpido 0,7 s; protección 5 s.");
                return;
            }
            Vector2 direction=(target.Position-origin).normalized;if(direction.sqrMagnitude<.001f)direction=Player.Aim;
            Vector2 delta=direction*StageRules.U(pixels);
            var hits=new RaycastHit2D[64];Vector2 previous=target.Position;
            Vector2 next=StagePhysics.Move(previous,target.Radius,delta,hits,false);
            target.GetComponent<Rigidbody2D>().position=next;Physics2D.SyncTransforms();
            if(wallDamage && (next-previous).magnitude+.015f<delta.magnitude)target.Damage(8);
        }
        public void ResolveHit(EnemyActor target, HitInfo hit)
        {
            if (!target.Alive || !InCombat) return;
            bool marked = target.Marked && hit.DirectPlayer;
            Vector2 origin = target.Position;
            var behaviour=target.GetComponent<EnemyBehaviour>();
            float scale=behaviour && hit.Faction==Team.Player?behaviour.IncomingDamageScale(hit.HasOrigin?hit.Origin:Player.Position):1;
            if(scale<=0)return;
            target.Damage(hit.Damage * scale); // Always first, even when it kills the preparer.
            if (!hit.DirectPlayer) return; // Terminal damage cannot apply states, react, or activate channels.
            bool reacted = history.Reacted(hit.Execution, target.SpawnIndex);
            if(target.Alive && !reacted && hit.Effect==EffectKind.Impulso)
            {
                bool fracture=target.Status.FrostRemaining>0;
                if(fracture)
                {
                    // Consume frost through the published timer API, preserving resin's exact remaining time.
                    float resin=target.Status.ResinRemaining;
                    target.Status.Tick(target.Status.FrostRemaining);
                    if(resin>0){target.Status.Resin();target.Status.Tick(4-resin);}
                    history.RecordReaction(hit.Execution,target.SpawnIndex);reacted=true;target.Damage(8);
                }
                ApplyImpulse(target,hit.HasOrigin?hit.Origin:Player.Position,fracture?48:24,true,fracture?2:1);
            }
            if (target.Alive && !reacted && hit.Effect == EffectKind.Chispa && target.Status.ResinRemaining > 0)
            {
                var secondary = NearestEnemy(target, origin, StageRules.U(80));
                if (target.Status.TryBridge(hit.Effect, secondary != null, false))
                {
                    history.RecordReaction(hit.Execution, target.SpawnIndex); reacted = true;
                    bridges.Add(new BridgeLink(this, target, secondary, hit.Execution));
                    Notify("Puente conductor: Resina consumida, ambos -30% durante 1,5 s; sin daño ni nueva marca.");
                }
            }
            bool discharged = false;
            // An existing mark responds to a direct hit independently of the incoming effect.
            if (marked)
            {
                var nearest = NearestEnemy(target, origin, StageRules.U(70));
                if (target.TryConsumeMark(nearest != null))
                {
                    ResolveHit(nearest, new HitInfo(hit.Execution, Team.Player, HitSource.SparkDischarge, 8,
                        EffectKind.Neutro, hit.ChannelIndex, hit.Shape, origin:origin));
                    totalJumps++; discharged = true;
                    FlashLine(origin, nearest.Position, StageVisuals.Cyan);
                }
            }
            if (reacted || !target.Alive) return;
            switch (hit.Effect)
            {
                case EffectKind.Brasa: target.ApplyBurn(); break;
                case EffectKind.Escarcha: target.ApplyFrost(); break;
                case EffectKind.Resina: target.ApplyResin(); break;
                case EffectKind.Chispa:
                    // A failed secondary search retains the old mark and its remaining timer.
                    if (!discharged && !marked) target.Mark();
                    break;
            }
        }
        EnemyActor NearestEnemy(EnemyActor excluded, Vector2 origin, float radius)
        {
            EnemyActor nearest = null; float best = radius;
            foreach (var enemy in enemies)
            {
                if (!enemy.Alive || enemy == excluded) continue;
                float distance = Vector2.Distance(origin, enemy.Position);
                if (distance > radius) continue;
                if (nearest == null || distance < best - .00001f ||
                    (Mathf.Abs(distance - best) <= .00001f && enemy.SpawnIndex < nearest.SpawnIndex))
                { best = distance; nearest = enemy; }
            }
            return nearest;
        }
        public bool TrySpawnEnemy(EnemyKind kind, Vector2 position) {
            if (!InCombat || !IsJourney) return false;
            int alive=0; foreach(var enemy in enemies) if(enemy.Alive) alive++;
            if(alive>=8 || Vector2.Distance(position,Player.Position)<2) return false;
            var actor=Instantiate(podadorPrefab,RoomRoot); actor.kind=kind;
            journey.ConfigureEnemy(actor); actor.Initialize(this,position,enemies.Count); enemies.Add(actor); return true;
        }
        public bool TryApplyLoadout(ChannelState[] proposed) {
            if ((!CanEdit && Phase!=TrialPhase.Cleared) || proposed==null || proposed.Length!=2 || Channels==null) return false;
            for(int i=0;i<2;i++) {
                var c=proposed[i];
                if(c==null || !System.Enum.IsDefined(typeof(TriggerKind),c.Trigger) || !System.Enum.IsDefined(typeof(ShapeKind),c.Shape) || !System.Enum.IsDefined(typeof(EffectKind),c.Effect))return false;
                if(donation.Active && donation.SourceChannel==i && c.Effect!=Channels[i].Effect)return false;
            }
            for(int i=0;i<2;i++) proposed[i].Sealed=donation.Active && donation.SourceChannel==i;
            Channels=proposed; ResetPreview(); return true;
        }
        public bool IsDonatedPair(ConductorPair pair) => Donation.Active && Donation.Law==EffectKind.Chispa &&
            !(ObjectiveDefinition && ObjectiveDefinition.kind==EncounterKind.Disconnect && pairs.IndexOf(pair)==ObjectiveDefinition.localPair);
        public void EnemyKilled(EnemyActor enemy) { totalKills++; }
        public void NodeImpact() { totalImpacts++; }
        public int ArcCount=>totalArcs;
        public void ArcFired() { totalArcs++; }
        public void PlayerDamage(float amount, HitSource source)
        { if (source == HitSource.Arc) roomNetworkDamage += amount; else roomEnemyDamage += amount; }
        public void Defeat()
        {
            if (!InCombat) return;
            if (IsJourney) Progress.TryDefeat();
            RecordRoom("derrota"); legacyPhase = TrialPhase.Defeated; recorded = true; StopHazards();
            donation.Recover(Channels); Notify("Integridad agotada. R reinicia el ensayo completo.");
        }
        void RecordRoom(string result)
        {
            string law = donation.Active ? donation.Law + " cedida / " + donation.Layout : "Efectos conservados";
            roomResults.Add($"Sala {RoomIndex + 1}: {law} · {result} · {Elapsed - roomStarted:0.0}s · daño enemigo {roomEnemyDamage:0}, red {roomNetworkDamage:0}");
        }
        public string BuildSummary()
        {
            var text = new StringBuilder();
            foreach (var row in roomResults) text.AppendLine(row);
            text.Append($"Bajas: {totalKills} · impactos en red: {totalImpacts} · arcos: {totalArcs} · descargas personales: {totalJumps}");
            return text.ToString();
        }
        public void Notify(string text) { Notice = text; noticeTime = 6; }
        public void FlashRing(Vector2 center, float radius, Color color)
        {
            if(IsJourney && journey.ExternalLoadout && ReadableUI.ReduceFlashes)color.a=.35f;
            var go = new GameObject("Pulso visual"); go.transform.SetParent(RoomRoot, false);
            Visuals.Ring("Pulso", go.transform, center, radius, .065f, color, 15); flashes.Add(go); flashTimes.Add(.2f);
        }
        public void FlashBeam(Vector2 from, Vector2 to, float width, Color color)
        {
            if(IsJourney && journey.ExternalLoadout && ReadableUI.ReduceFlashes)color.a=.35f;
            var go = new GameObject("Lanza · colisión instantánea"); go.transform.SetParent(RoomRoot, false);
            Visuals.Line("Trazo", go.transform, from, to, width, color, 15);
            Visuals.MakeSprite("Extremo", go.transform, from, Vector2.one * width, color, 15, true);
            Visuals.MakeSprite("Extremo", go.transform, to, Vector2.one * width, color, 15, true);
            flashes.Add(go); flashTimes.Add(.18f);
        }
        void FlashLine(Vector2 from, Vector2 to, Color color)
        {
            var go = new GameObject("Descarga terminal"); go.transform.SetParent(RoomRoot, false);
            Visuals.Line("Descarga", go.transform, from, to, .08f, color, 15); flashes.Add(go); flashTimes.Add(.18f);
        }
        void TickFlashes(float dt)
        {
            for (int i = flashes.Count - 1; i >= 0; i--)
            {
                flashTimes[i] -= dt;
                if (flashTimes[i] > 0) continue;
                Destroy(flashes[i]); flashes.RemoveAt(i); flashTimes.RemoveAt(i);
            }
        }
        void OnApplicationFocus(bool focus) { if (!focus && Input != null) { Paused = true; Input.Flush(); } }
        void OnDestroy() { Input?.Dispose(); Visuals?.Dispose(); if(journey)journey.ReleaseRuntime(); }
        void OnDrawGizmos()
        {
            if (Application.isPlaying) return;
            Gizmos.color = new Color(.2f, .8f, .8f); Gizmos.DrawWireCube(Vector3.zero, new Vector3(19, 7.6f, .1f));
            foreach (var r in RoomLayout.Cover(0)) Gizmos.DrawWireCube(r.center, r.size);
            Vector2[] n = RoomLayout.Nodes(0, LayoutKind.Cruce);
            for (int i = 0; i < n.Length; i += 2) { Gizmos.DrawLine(n[i], n[i + 1]); Gizmos.DrawWireSphere(n[i], .32f); Gizmos.DrawWireSphere(n[i + 1], .32f); }
        }
    }
}
