using NoSpark.Operation;
using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.H11Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(StageASession))]
    public sealed class H11ReservoirLink : MonoBehaviour, IReservoirGameplay
    {
        private static readonly string[] Actions =
        {
            "Abrir toma norte · rodeo seco", "Abrir toma sur · atajo con corriente",
            "Accionar puente norte · corriente a favor", "Accionar puente sur · rodeo seco",
            "Entrar en la plataforma de la Bomba madre"
        };
        private static readonly string[] Channels =
        { "Enviar agua al canal de los contrafuertes", "Enviar agua al canal de los pilotes", "Confirmar restauración y volver al refugio" };

        private readonly H11Art art = new H11Art();
        private readonly RaycastHit2D[] sight = new RaycastHit2D[64];
        private readonly GameObject[] dry = new GameObject[2], flowing = new GameObject[2];
        private StageASession session;
        private OperationDirector owner;
        private HydraulicSector sector;
        private GameObject service;
        private bool pause;
        private float latch;
        private string feedback = "";
        private Vector2 scroll;
        public bool Walking => sector != null;
        public GameObject ExplorationRoot => sector?.Root;
        public string Feedback => feedback;

        private void Awake()
        {
            session = GetComponent<StageASession>();
            art.Prepare(this);
        }

        public void ConfigureGuardian(EnemyActor actor)
        {
            actor.gameObject.AddComponent<MotherPump>().SetArt(art);
        }

        public void DressArena(StageASession stage)
        {
            var v = stage.Visuals;
            var root = stage.RoomRoot;
            art.Draw(v, root, "reservoir_dark_water", Vector2.zero, new Vector2(19, 7.5f), H11Art.DarkWater, -85);
            v.MakeSprite("Plataforma de mantenimiento", root, Vector2.zero, new Vector2(18.3f, 6.9f), new Color(.18f, .28f, .34f), -80);
            for (int i = -2; i <= 2; i++)
                v.Line("Junta de acero", root, new Vector2(-8.9f, i), new Vector2(8.9f, i), .035f, H11Art.Stone, -78);
            foreach (var dock in H11ReservoirArena.Docks)
                v.Ring("Atraque de Bomba madre", root, dock, .81f, .055f, H11Art.Flow, 1, 6);
            foreach (var cover in stage.CoverObjects)
            {
                var renderer = cover.GetComponent<SpriteRenderer>();
                if (renderer) renderer.color = H11Art.Stone;
            }

            service = new GameObject("H11 · Canales tras la Bomba");
            service.transform.SetParent(root, false);
            for (int i = 0; i < 2; i++)
            {
                var at = Hydraulics.Service[i];
                var channel = new GameObject(i == 0 ? "Canal de contrafuertes" : "Canal de pilotes").transform;
                channel.SetParent(service.transform, false);
                var linePosition = new Vector2(4f, at.y);
                dry[i] = art.Draw(v, channel, "channel_dry", linePosition, new Vector2(6.6f, .36f),
                    new Color(.19f, .24f, .25f), 2).gameObject;
                flowing[i] = art.Draw(v, channel, "channel_flowing", linePosition, new Vector2(6.6f, .36f),
                    H11Art.Flow, 2).gameObject;
                v.Ring("Canal · E", channel, at, .46f, .07f, StageVisuals.Amber, 20, 6);
            }
            art.Draw(v, service.transform, "return_marker", Hydraulics.Service[2], new Vector2(.7f, .7f),
                H11Art.Flow, 19, true);
            service.SetActive(false);
        }

        private void Update()
        {
            if (!owner) owner = GetComponent<OperationDirector>();
            if (!owner || !session.Player) return;
            if (owner.ReservoirExploring && !Walking) BeginWalk();
            if (!owner.ReservoirExploring && Walking) StopWalk();

            latch = Mathf.Max(0, latch - Time.unscaledDeltaTime);
            if (Walking && session.Input.PausePressed)
            {
                pause = !pause;
                session.Input.Flush();
                latch = .2f;
            }
            if (session.Input.InteractPressed && latch <= 0 && !pause)
            {
                if (TryInteract()) latch = .2f;
            }
            RefreshChannels();
        }

        private void BeginWalk()
        {
            sector = new HydraulicSector(session, art, owner.Save.profile.reservoirRestored);
            sector.Apply(owner.Water);
            if (session.RoomRoot) session.RoomRoot.gameObject.SetActive(false);
            var hud = GetComponent<ReadableHUD>();
            if (hud) hud.enabled = false;
            session.Player.FinishRoom();
            session.Player.Teleport(Hydraulics.Entry);
            session.Input.Flush();
            Physics2D.SyncTransforms();
            feedback = "Entrada segura · se guardan los mecanismos. Reanudar vuelve aquí.";
            latch = .25f;
            pause = false;
        }

        private void StopWalk()
        {
            sector.Root.SetActive(false);
            Destroy(sector.Root);
            sector = null;
            pause = false;
            session.Input.Flush();
            if (!owner.InRefuge)
            {
                if (session.RoomRoot) session.RoomRoot.gameObject.SetActive(true);
                session.Player.FinishRoom();
                session.Player.Teleport(RoomLayout.Spawn);
            }
            var hud = GetComponent<ReadableHUD>();
            if (hud) hud.enabled = !owner.InRefuge;
            Physics2D.SyncTransforms();
        }

        private void FixedUpdate()
        {
            if (!Walking || pause || !owner.ReservoirExploring) return;
            session.Input.Poll(false, true);
            session.Player.Tick(Time.fixedDeltaTime, false);
            sector.Tick(Time.fixedDeltaTime);
            Physics2D.SyncTransforms();
        }

        private bool CanWorkChannels => owner.IsReservoir && !owner.InRefuge && !owner.Overlay &&
            !session.Paused && !session.PanelOpen && session.RoomIndex == ReservoirProgress.ArenaRoom &&
            session.Phase == TrialPhase.Cleared && !owner.State.OfferPending;

        public bool TryInteract()
        {
            if (!owner) return false;
            if (Walking && owner.ReservoirExploring && !pause)
            {
                int i = Nearest(Hydraulics.Stations);
                if (i < 0) return false;
                if (!owner.TryReservoirAction((ReservoirAction)i))
                {
                    feedback = session.Player.Dodging ? "Termina la esquiva y pulsa E." :
                        i >= 2 && owner.Water.intake == WaterRoute.None ? "Abre una toma en la primera isla." :
                        i == 4 && owner.Water.crossing == WaterRoute.None ? "Acciona primero un puente desde la isla central." :
                        owner.Message.StartsWith("No se pudo guardar", System.StringComparison.Ordinal) ? owner.Message :
                        "La ruta de este mecanismo ya está confirmada.";
                    return true;
                }
                sector.Apply(owner.Water);
                feedback = i == 4 ? "Acceso listo." : i < 2 ? "Toma abierta. Cruza a la isla central." :
                    "Puente habilitado. Cruza hasta la compuerta de la Bomba.";
                if (i == 4) StopWalk();
                return true;
            }

            if (!CanWorkChannels) return false;
            int point = Nearest(Hydraulics.Service);
            if (point < 0) return false;
            if (point == 2)
            {
                if (!owner.CompleteReservoir())
                    session.Notify(owner.Water.channel == WaterRoute.None ? "Abre un canal de servicio antes de regresar." : owner.Message);
                return true;
            }
            var action = point == 0 ? ReservoirAction.ChannelNorth : ReservoirAction.ChannelSouth;
            if (owner.TryReservoirAction(action)) session.Notify("Canal en marcha. Confirma el regreso en el marcador del este.");
            else session.Notify(owner.Water.channel == WaterRoute.None ? owner.Message : "Ya elegiste el primer canal de este intento.");
            RefreshChannels();
            return true;
        }

        private int Nearest(Vector2[] positions)
        {
            int selected = -1;
            float best = 1.15f;
            for (int i = 0; i < positions.Length; i++)
            {
                Vector2 delta = positions[i] - session.Player.Position;
                float distance = delta.magnitude;
                if (distance >= best || distance > .0001f && !StagePhysics.Visible(session.Player.Position, positions[i], sight)) continue;
                selected = i;
                best = distance;
            }
            return selected;
        }

        private void RefreshChannels()
        {
            if (!service) return;
            bool ready = owner.IsReservoir && !owner.InRefuge && session.RoomIndex == ReservoirProgress.ArenaRoom &&
                session.Phase == TrialPhase.Cleared && !owner.State.OfferPending;
            service.SetActive(ready);
            if (!ready) return;
            for (int i = 0; i < 2; i++)
            {
                bool open = owner.Water.channel == (i == 0 ? WaterRoute.North : WaterRoute.South);
                dry[i].SetActive(!open);
                flowing[i].SetActive(open);
            }
        }

        private void OnGUI()
        {
            if (!owner || !Walking && !CanWorkChannels) return;
            int old = GUI.depth;
            GUI.depth = -3200;
            using (var ui = new ReadableUI())
            {
                if (Walking && pause)
                {
                    ReadableUI.Backdrop(new Rect(8, 8, ui.Width - 16, ui.Height - 16));
                    GUILayout.BeginArea(new Rect(20, 20, ui.Width - 40, ui.Height - 40));
                    scroll = GUILayout.BeginScrollView(scroll);
                    ReadableUI.Title("Embalse · punto seguro");
                    GUILayout.Label("El intento conserva las tomas y los puentes elegidos. Reanudar te devuelve a la entrada; el ciclo de corriente vuelve a empezar.");
                    if (ReadableUI.Button("Guardar y volver al refugio") && owner.ReturnToRefuge()) StopWalk();
                    if (ReadableUI.Button("Cerrar · Esc")) { pause = false; session.Input.Flush(); }
                    GUILayout.Label(owner.Message);
                    GUILayout.EndScrollView();
                    GUILayout.EndArea();
                }
                else
                {
                    int index = Nearest(Walking ? Hydraulics.Stations : Hydraulics.Service);
                    string hint = Walking ? "WASD mover · Espacio esquivar · Esc guardar y volver" :
                        "Bomba madre vencida · elige un primer canal y confirma en la salida este.";
                    if (index >= 0) hint = "E — " + (Walking ? Actions[index] : Channels[index]);
                    if (Walking)
                    {
                        ReadableUI.Backdrop(new Rect(0, 0, ui.Width, 57));
                        GUI.Label(new Rect(10, 4, ui.Width - 20, 52), "EMBALSE SUSPENDIDO · Toma → puente → compuerta");
                        hint += "\n" + feedback;
                    }
                    float height = Mathf.Max(62, GUI.skin.label.CalcHeight(new GUIContent(hint), ui.Width - 20) + 12);
                    ReadableUI.Backdrop(new Rect(0, ui.Height - height, ui.Width, height));
                    GUI.Label(new Rect(10, ui.Height - height + 4, ui.Width - 20, height - 8), hint);
                }
            }
            GUI.depth = old;
        }
    }
}
