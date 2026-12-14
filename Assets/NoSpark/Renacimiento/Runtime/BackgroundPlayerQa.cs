#if NOSPARK_QA_BACKGROUND && DEVELOPMENT_BUILD && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using NoSpark.Renacimiento.Persistence;
using Debug = UnityEngine.Debug;

namespace NoSpark.Renacimiento.Unity
{
    internal sealed class BackgroundPlayerQa : MonoBehaviour
    {
        internal const string Argument = "--nosp-qa-background";
        const string RootPrefix = "expedicion-fundicion-qa-orientacion-fondo-";
        const int Width = 1280, Height = 720;

        [Serializable] sealed class Plan
        {
            public int version;
            public string mode;
            public Group[] groups;
            public Inspection[] inspection;
            public bool gateAtPatio;
            public int waitSeconds;
        }
        [Serializable] sealed class Group
        {
            public string name, room;
            public int revision;
            public Stroke[] steps;
        }
        [Serializable] sealed class Stroke
        {
            public string tap;
            public string[] keys;
            public float s, wait;
            public int[] cursor;
            public float[] target;
            public bool yFirst, finishFight;
        }
        [Serializable] sealed class Inspection { public string file, room, sha256; }
        [Serializable] sealed class Entry
        {
            public string utc, kind, label, room, profile, manifest, mode, file, sha256;
            public int pid, frame, width, height, generation;
            public long tick, revision;
            public bool focused, unityFocused, paused;
            public double seconds, duration;
            public float hp, x, y;
        }
        [Serializable] sealed class Result
        {
            public string utc, mode, root, manifest, routeSha, error, room, profile;
            public int pid, width, height, realizedCaptures, confirmedCrossings;
            public long tick, revision;
            public double seconds, captureSeconds, closingSeconds, startupSeconds, loadSeconds, gameSeconds, externalWaitSeconds;
            public bool passed, devicesReleased, callbackReleased, settingsRestored, rootWriterReleased, profileWriterReleased;
        }

        static BackgroundPlayerQa active;
        internal static bool RouteActive => active != null && active.armed && active.plan.mode != "pausa";
        internal static Mouse Pointer => active == null ? null : active.mouse;
        internal static void Bind(ExclusiveInput input)
        {
            if (active == null || !active.armed) return;
            input.Map.devices = new InputDevice[] { active.keyboard, active.mouse };
            active.boundInput = input;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Admit()
        {
            string[] args = Environment.GetCommandLineArgs();
            if (!args.Contains(Argument)) return;
            try
            {
                int index = Array.IndexOf(args, Argument);
                Require(args.Count(a => a == Argument) == 1 && index + 1 < args.Length, "Se requiere una ruta local");
                Require(ReviewRoot.IsConfigured && Path.GetFileName(ReviewRoot.Root).StartsWith(RootPrefix, StringComparison.Ordinal),
                    "Se requiere la raíz sintética exclusiva del piloto");
                string path = LocalInput(args[index + 1]);
                string manifest = SingleArgument(args, "--nosp-qa-manifest");
                Require(DigestFormat(manifest), "Falta el SHA-256 del inventario de la candidata");
                var plan = JsonUtility.FromJson<Plan>(File.ReadAllText(path));
                Require(plan != null && plan.version == 1 && plan.waitSeconds >= 5 && plan.waitSeconds <= 180 &&
                    (plan.mode == "ruta" || plan.mode == "inspeccion" || plan.mode == "continuar" || plan.mode == "pausa"), "Ruta o modo inválidos");
                bool reopen = args.Contains("--review-reopen");
                Require(reopen == (plan.mode == "continuar" || plan.mode == "pausa"),
                    "La reapertura queda reservada para Continuar o su control de pausa");
                var go = new GameObject("NO SPARK · QA de Player en segundo plano");
                DontDestroyOnLoad(go);
                var qa = go.AddComponent<BackgroundPlayerQa>();
                qa.Begin(plan, path, manifest);
            }
            catch (Exception error)
            {
                Debug.LogError("Background QA: " + error);
                Application.Quit(7);
            }
        }

        static string SingleArgument(string[] args, string flag)
        {
            int i = Array.IndexOf(args, flag);
            return i >= 0 && i + 1 < args.Length && args.Count(x => x == flag) == 1 ? args[i + 1] : "";
        }

        static bool DigestFormat(string value) => value.Length == 64 && value.All(c => c >= '0' && c <= '9' || c >= 'a' && c <= 'f');

        static string LocalInput(string value)
        {
            Require(value.Length > 3 && value[1] == ':' && (value[2] == '/' || value[2] == '\\') &&
                value.IndexOf(':', 2) < 0 && !value.Split('/', '\\').Any(p => p == "." || p == ".."), "Se requiere archivo local absoluto");
            string path = Path.GetFullPath(value);
            for (string part = path; part != null; part = Path.GetDirectoryName(part))
                Require((File.GetAttributes(part) & FileAttributes.ReparsePoint) == 0, "Ruta con enlace rechazada");
            Require(File.Exists(path) && new FileInfo(path).Length <= 256 * 1024, "Insumo ausente o demasiado grande");
            return path;
        }

        static string Hash(byte[] bytes)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }

        static string Stamp() => DateTime.UtcNow.ToString("o");
        static void Require(bool condition, string reason)
        {
            if (!condition) throw new InvalidOperationException(reason);
        }

        Keyboard keyboard;
        Mouse mouse;
        InputSettings originalSettings, qaSettings;
        ExclusiveInput boundInput;
        KeyboardState keys;
        Vector2 cursor = new Vector2(650, 360);
        bool fire, armed, hooked, initialFocus, cleanup, originalBackground;
        Plan plan;
        Result result;
        string routeFolder, evidence, captureFolder;
        StreamWriter trace;
        R01Host host;
        GameSession observed;
        readonly List<Fact> facts = new List<Fact>();
        readonly Stopwatch clock = Stopwatch.StartNew();
        string FilePath => host && host.Ready ? Path.Combine(host.FixturePath, "r04-synthetic.json") : "";
        GameSession Session => host && host.Ready ? host.Session : null;
        string Room => Session?.State.Temporary.Space ?? "menu";

        void Begin(Plan selected, string file, string manifest)
        {
            plan = selected;
            routeFolder = Path.GetDirectoryName(file);
            evidence = ReviewRoot.Evidence;
            captureFolder = ReviewRoot.Captures;
            result = new Result { utc = Stamp(), pid = Process.GetCurrentProcess().Id, mode = plan.mode,
                root = ReviewRoot.Root, manifest = manifest, routeSha = Hash(File.ReadAllBytes(file)),
                width = Screen.width, height = Screen.height };
            trace = new StreamWriter(Path.Combine(evidence, "background-qa-" + plan.mode + ".jsonl"), false) { AutoFlush = true };
            originalBackground = Application.runInBackground;
            originalSettings = InputSystem.settings;
            qaSettings = Instantiate(originalSettings);
            qaSettings.hideFlags = HideFlags.HideAndDontSave;
            qaSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings = qaSettings;
            Application.runInBackground = true;
            keyboard = InputSystem.AddDevice<Keyboard>("QA Background Keyboard");
            mouse = InputSystem.AddDevice<Mouse>("QA Background Mouse");
            active = this;
            armed = true;
            initialFocus = PlayerHasForeground();
            var menu = FindAnyObjectByType<R04Menu>();
            if (menu && menu.Input != null) Bind(menu.Input);
            InputSystem.onBeforeUpdate += Feed;
            hooked = true;
            Note("driver", initialFocus ? "initial-focused" : "initial-unfocused");
            StartCoroutine(Drive(Run()));
        }

        void Feed()
        {
            if (!armed || InputState.currentUpdateType != InputUpdateType.Dynamic) return;
            InputSystem.QueueStateEvent(keyboard, keys);
            var state = new MouseState { position = cursor };
            if (fire) state = state.WithButton(MouseButton.Left);
            InputSystem.QueueStateEvent(mouse, state);
        }

        [DllImport("user32.dll")]
        static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

        bool PlayerHasForeground()
        {
            var window = GetForegroundWindow();
            return window != IntPtr.Zero && GetWindowThreadProcessId(window, out uint owner) != 0 &&
                owner == (uint)result.pid;
        }

        void Update()
        {
            if (!armed) return;
            bool focused = PlayerHasForeground();
            if (focused == initialFocus) return;
            initialFocus = focused;
            Note("focus", initialFocus ? "gained" : "lost");
        }

        void BindHost()
        {
            Require(host && host.Ready, "Host activo ausente");
            if (observed != null) observed.Changed -= OnFact;
            observed = host.Session;
            observed.Changed += OnFact;
            Bind(host.Input);
        }

        void OnFact(Fact fact)
        {
            if (fact.Kind == "travel.confirmed" || fact.Kind == "space.entered" || fact.Kind == "enemy.damage" ||
                fact.Kind == "encounter.complete" || fact.Kind == "restoration.confirmed" || fact.Kind == "pause" ||
                fact.Kind == "archive.prompt" || fact.Kind == "save.failed")
            {
                facts.Add(fact);
                var entry = Snapshot(fact.Kind, fact.Detail);
                entry.room = fact.Space;
                entry.tick = fact.Tick;
                entry.generation = fact.Generation;
                trace.WriteLine(JsonUtility.ToJson(entry));
            }
        }

        Entry Snapshot(string kind, string label)
        {
            var session = Session;
            var at = session?.Combat.Player.Position ?? V.zero;
            return new Entry { utc = Stamp(), kind = kind, label = label, room = Room,
                pid = result.pid, seconds = clock.Elapsed.TotalSeconds, focused = PlayerHasForeground(),
                unityFocused = Application.isFocused,
                paused = session?.Paused ?? false, frame = Time.frameCount, tick = session?.Tick ?? 0,
                revision = session?.State.Revision ?? 0, generation = session?.Generation ?? 0,
                hp = session?.Combat.Integrity.Value ?? 0, x = at.x, y = at.y, mode = plan.mode,
                width = Screen.width, height = Screen.height, manifest = result.manifest, profile = ReviewProfiles.Active };
        }

        void Note(string kind, string label) => trace.WriteLine(JsonUtility.ToJson(Snapshot(kind, label)));

        IEnumerator Capture(string label)
        {
            yield return new WaitForEndOfFrame();
            double start = clock.Elapsed.TotalSeconds;
            Require(Screen.width == Width && Screen.height == Height, "La captura requiere 1280 por 720");
            var entry = Snapshot("capture", label);
            entry.file = "fondo-" + plan.mode + "-" + label + ".png";
            var texture = ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                Require(texture && texture.width == Width && texture.height == Height, "Render nativo ausente");
                byte[] bytes = texture.EncodeToPNG();
                Require(bytes != null && bytes.Length > 4096, "PNG vacío");
                File.WriteAllBytes(Path.Combine(captureFolder, entry.file), bytes);
                entry.sha256 = Hash(bytes);
            }
            finally { if (texture) Destroy(texture); }
            entry.duration = clock.Elapsed.TotalSeconds - start;
            result.captureSeconds += entry.duration;
            result.realizedCaptures++;
            trace.WriteLine(JsonUtility.ToJson(entry));
            File.WriteAllText(Path.Combine(captureFolder, Path.ChangeExtension(entry.file, ".json")), JsonUtility.ToJson(entry, true));
        }

        IEnumerator Until(Func<bool> ready, float seconds, string reason)
        {
            double end = Time.realtimeSinceStartupAsDouble + seconds;
            while (!ready() && Time.realtimeSinceStartupAsDouble < end) yield return null;
            Require(ready(), reason + " @" + Room + " " + Session?.Combat.Player.Position);
        }

        static Key ParseKey(string key)
        {
            if (key == "UP") return Key.UpArrow;
            if (key == "DOWN") return Key.DownArrow;
            if (key == "ESC") return Key.Escape;
            return (Key)Enum.Parse(typeof(Key), key, true);
        }

        void Keys(params string[] names)
        {
            fire = names.Contains("LMB");
            keys = new KeyboardState(names.Where(n => n != "LMB").Select(n => ParseKey(n.ToUpperInvariant())).ToArray());
        }

        IEnumerator Tap(string name)
        {
            Keys(name);
            Note("input", name);
            yield return new WaitForSecondsRealtime(.085f);
            Keys();
            yield return new WaitForSecondsRealtime(.115f);
        }

        IEnumerator Scripted(Stroke[] steps)
        {
            Require(steps != null && steps.Length <= 50, "Pasos fuera del límite del piloto");
            foreach (var step in steps)
            {
                if (step.target != null)
                {
                    Require(step.target.Length == 2 && step.target.All(v => Mathf.Abs(v) <= 110), "Destino del guion inválido");
                    yield return WalkAxis(new V(step.target[0], step.target[1]), step.yFirst);
                }
                if (step.finishFight) yield return FightEncounter();
                if (step.cursor != null)
                {
                    Require(step.cursor.Length == 2, "Cursor local inválido");
                    cursor = new Vector2(step.cursor[0], Height - step.cursor[1]);
                }
                if (!string.IsNullOrEmpty(step.tap)) yield return Tap(step.tap);
                if (step.keys != null)
                {
                    Require(step.s > 0 && step.s <= 15, "Pulsación fuera de límite");
                    Keys(step.keys);
                    Note("input", string.Join("+", step.keys));
                    yield return new WaitForSecondsRealtime(step.s);
                    Keys();
                    yield return null;
                }
                if (step.wait > 0 && step.wait <= 5)
                    yield return new WaitForSecondsRealtime(step.wait);
            }
        }

        IEnumerator EnterWorld(string room)
        {
            yield return Until(() => (host = FindAnyObjectByType<R01Host>()) && host.Ready && Room == room, 50, "Carga de " + room);
            BindHost();
            yield return Until(() => Session.Tick > 0 || Session.Paused, 5, "Primer tick activo");
            Note("load", room);
        }

        IEnumerator Run()
        {
            Require(Time.timeScale == 1, "El piloto requiere velocidad 1×");
            yield return Until(() => FindAnyObjectByType<R04Menu>()?.Input != null, 20, "Menú normal");
            yield return Capture("menu");
            result.startupSeconds = Time.realtimeSinceStartupAsDouble;
            if (plan.mode == "ruta") yield return PlayRoute();
            else if (plan.mode == "inspeccion") yield return Inspect();
            else yield return ContinueProfile();
        }

        IEnumerator PlayRoute()
        {
            var menu = FindAnyObjectByType<R04Menu>();
            Require(menu.Available == null && plan.groups != null && plan.groups.Length == 9, "Nueva partida requiere raíz limpia y nueve grupos de llegada");
            yield return Tap("ENTER");
            yield return new WaitForSecondsRealtime(.27f);
            yield return Tap("ENTER");
            yield return Until(() => menu && menu.QaPrologue != null, 18, "Nueva partida no abrió el Prólogo");
            yield return Capture("prologo");
            yield return Prologue(menu);
            double loadStarted = clock.Elapsed.TotalSeconds;
            yield return EnterWorld("trama.llegada.pasillo");
            result.loadSeconds = clock.Elapsed.TotalSeconds - loadStarted;
            double gameStarted = clock.Elapsed.TotalSeconds;
            yield return Capture("llegada");
            foreach (var group in plan.groups)
            {
                Note("group", group.name);
                yield return Scripted(group.steps);
                yield return Until(() => Room == group.room && Session.State.Revision >= group.revision, 3, "Hito " + group.name);
                yield return Capture(group.name);
            }

            if (plan.gateAtPatio)
            {
                File.WriteAllText(Path.Combine(evidence, "fondo-espera-patio.json"), JsonUtility.ToJson(Snapshot("gate", "Aparte la ventana"), true));
                double waited = clock.Elapsed.TotalSeconds;
                yield return Until(() => !PlayerHasForeground(), plan.waitSeconds, "Falta pérdida de foco en Patio");
                result.externalWaitSeconds = clock.Elapsed.TotalSeconds - waited;
                long tick = Session.Tick;
                yield return new WaitForSecondsRealtime(.32f);
                Require(!Session.Paused && Session.Tick > tick, "Patio debe avanzar mientras otra ventana tiene el foco");
                yield return Capture("patio-detras");
            }

            yield return WalkAxis(new V(7.75f, 0), yFirst:true);
            yield return Tap("E");
            if (Session.PendingArchivePrompt != ArchivePrompt.None)
            {
                yield return Tap("UP");
                yield return Tap("ENTER");
            }
            yield return Until(() => Room == StableIds.Encounter, 6, "Entrada por patio.entrada");
            if (plan.gateAtPatio) Require(!PlayerHasForeground(), "El cruce de entrada recuperó el foco");
            yield return Capture("lavadero-entrada");

            yield return FightEncounter();
            yield return Until(() => Session.State.Temporary.EncounterCleared, 8, "Primer despeje persistido");
            Require(facts.Count(f => f.Kind == "encounter.complete" && f.Space == StableIds.Encounter) == 1, "Despeje repetido");
            yield return Capture("lavadero-despejado");

            V at = Session.Combat.Player.Position;
            yield return WalkAxis(new V(at.x, 0), yFirst:true);
            yield return WalkAxis(new V(5.78f, 0));
            yield return WalkAxis(new V(5.785f, 2.72f), yFirst:true);
            yield return Tap("E");
            yield return Until(() => Session.State.Restored, 7, "Relé confirmado");
            yield return Capture("lavadero-rele");
            yield return WalkAxis(new V(6.55f, -.67f), yFirst:true);
            yield return WalkAxis(new V(8.05f, -.67f));
            yield return Tap("E");
            yield return Until(() => Room == StableIds.Beyond, 8, "Cruce por entrada.galeria");
            Require(facts.Count(f => f.Kind == "travel.confirmed" && f.Detail == "entrada.galeria") == 1, "Cruce este sin confirmar");
            if (plan.gateAtPatio) Require(!PlayerHasForeground(), "El Player recuperó el foco antes de Galería");
            yield return Capture("galeria-02r");
            result.gameSeconds = clock.Elapsed.TotalSeconds - gameStarted - result.externalWaitSeconds;
        }

        IEnumerator Prologue(R04Menu menu)
        {
            var path = new[] { new V(0,0),new V(8.5f,0),new V(13,3.42f),new V(19,3.42f),new V(29.5f,-3.35f),
                new V(37,-3.35f),new V(46.5f,3.05f),new V(54.5f,3.05f),new V(64,-2.95f),new V(72,-2.95f),new V(81,0),new V(104,0) };
            double deadline = Time.realtimeSinceStartupAsDouble + 95;
            int observedLeg = -1;
            while (menu && menu.QaPrologue != null && Time.realtimeSinceStartupAsDouble < deadline)
            {
                var prologue = menu.QaPrologue;
                Require(!prologue.QaCaught, "El perseguidor alcanzó a Miga");
                if (prologue.QaInEscape)
                {
                    var at = prologue.QaPosition;
                    float look = at.x + 2.1f;
                    int i = 0;
                    while (i + 2 < path.Length && look > path[i + 1].x) i++;
                    if (observedLeg != i) { observedLeg = i; Note("prologue", "tramo-" + i); }
                    float y = Mathf.Lerp(path[i].y, path[i+1].y, Mathf.InverseLerp(path[i].x, path[i+1].x, look));
                    Keys(y > at.y + .26f ? new[] {"D","W"} : y < at.y - .26f ? new[] {"D","S"} : new[] {"D"});
                    yield return null;
                }
                else
                {
                    Keys();
                    yield return Tap("ENTER");
                    yield return new WaitForSecondsRealtime(.29f);
                }
            }
            Keys();
            Require(Time.realtimeSinceStartupAsDouble < deadline, "Prólogo fuera de tiempo");
        }

        IEnumerator WalkAxis(V to, bool yFirst = false)
        {
            string origin = Room;
            Note("target", FormattableString.Invariant($"{to.x:F2}, {to.y:F2}"));
            foreach (bool y in yFirst ? new[] { true,false } : new[] { false,true })
            {
                double end = Time.realtimeSinceStartupAsDouble + 18;
                while (true)
                {
                    var at = Session.Combat.Player.Position;
                    float delta = y ? to.y-at.y : to.x-at.x;
                    if (Mathf.Abs(delta) <= .19f) break;
                    Require(Room == origin && Time.realtimeSinceStartupAsDouble < end, "No llegó a " + to + " desde " + at);
                    Keys(y ? delta > 0 ? "W" : "S" : delta > 0 ? "D" : "A");
                    yield return null;
                }
                Keys();
                yield return new WaitForSecondsRealtime(.12f);
            }
        }

        IEnumerator FightEncounter()
        {
            var queries = new UnityPhysics(null);
            double end = Time.realtimeSinceStartupAsDouble + 34;
            while (!Session.Combat.Completed && !Session.Defeated && Time.realtimeSinceStartupAsDouble < end)
            {
                var c = Session.Combat;
                var at = c.Player.Position;
                var enemy = c.Enemies.Where(e => e.Alive).OrderBy(e => V.Distance(at,e.Position)).FirstOrDefault();
                if (enemy == null) break;
                var target = enemy.Position;
                var aim = host.View.WorldToScreenPoint(new Vector3(target.x,target.y,0));
                cursor = new Vector2(aim.x, aim.y);
                float gap = V.Distance(at,target);
                if (gap > .72f && gap < 4.25f && !queries.SolidEntry(at,target,.07f).HasValue)
                    Keys("LMB");
                else
                {
                    var delta = target-at;
                    if (gap <= .72f) delta = new V(.3f,at.y > 0 ? -1 : 1);
                    var step = new List<string>();
                    if (Mathf.Abs(delta.x) >= .45f * Mathf.Abs(delta.y)) step.Add(delta.x > 0 ? "D" : "A");
                    if (Mathf.Abs(delta.y) >= .45f * Mathf.Abs(delta.x)) step.Add(delta.y > 0 ? "W" : "S");
                    Keys(step.ToArray());
                }
                yield return null;
            }
            Keys();
            Require(Session.Combat.Completed && !Session.Defeated, "Combate sin completar en " + Room);
        }

        IEnumerator ContinueProfile()
        {
            var menu = FindAnyObjectByType<R04Menu>();
            Require(menu && menu.Available != null, "Continuar requiere la ranura del piloto anterior");
            string profile = menu.Available;
            var save = ReviewRoot.ValidateChild(Path.Combine(profile, "r04-synthetic.json"), ReviewRoot.Fixtures);
            byte[] before = File.ReadAllBytes(save);
            double start = clock.Elapsed.TotalSeconds;
            yield return Tap("ENTER");
            yield return EnterWorld(StableIds.Beyond);
            result.loadSeconds = clock.Elapsed.TotalSeconds - start;
            Require(ReviewProfiles.Active == profile && Session.State.Schema == 2 && before.SequenceEqual(File.ReadAllBytes(save)),
                "Continuar cambió la ranura o el estado de Galería 02R");
            yield return Capture("continuar");

            if (plan.mode == "pausa")
            {
                File.WriteAllText(Path.Combine(evidence, "fondo-espera-pausa.json"), JsonUtility.ToJson(Snapshot("gate", "Pausa normal"), true));
                yield return Until(() => Session.Paused && !PlayerHasForeground(), plan.waitSeconds, "Falta pausa automática habitual");
                long tick = Session.Tick;
                yield return new WaitForSecondsRealtime(.6f);
                Require(Session.Tick == tick, "La pausa habitual debe detener los ticks");
                yield return Capture("pausa-por-foco");
            }
            else
            {
                yield return Tap("ESC");
                Require(Session.Paused, "Esc debe conservar la pausa explícita en QA");
                long tick = Session.Tick;
                yield return new WaitForSecondsRealtime(.37f);
                Require(Session.Tick == tick, "La pausa explícita debe detener los ticks");
                yield return Capture("pausa-explicita");
                yield return Tap("ESC");
                yield return Until(() => !Session.Paused && Session.Tick > tick, 5, "Reanudación explícita");
                Require(before.SequenceEqual(File.ReadAllBytes(save)), "La prueba de pausa alteró el progreso confirmado");
                yield return Capture("reanudada");
            }
        }

        IEnumerator Inspect()
        {
            Require(plan.inspection != null && plan.inspection.Length == 2 &&
                plan.inspection[0].room == StableIds.Bank && plan.inspection[1].room == StableIds.Beyond,
                "La inspección exige Patio del Nudo y Galería 02R en ese orden");
            string profiles = ReviewRoot.ValidateChild(Path.Combine(ReviewRoot.Fixtures,"Profiles"), ReviewRoot.Fixtures);
            Require(!Directory.Exists(profiles), "La inspección requiere una raíz que todavía no contiene perfiles");
            int count = 0;
            foreach (var scenario in plan.inspection)
            {
                var menu = FindAnyObjectByType<R04Menu>();
                Require(menu && !host, "Inspección solo desde el menú y con el escritor anterior cerrado");
                string expected = count == 0 ? "patio.json" : "galeria.json";
                Require(scenario.file == expected && DigestFormat(scenario.sha256), "Nombre o hash de escenario no admitido");
                byte[] bytes = File.ReadAllBytes(LocalInput(Path.Combine(routeFolder,expected)));
                Require(Hash(bytes) == scenario.sha256, "SHA del escenario no coincide");
                string profile = ReviewRoot.ValidateChild(Path.Combine(profiles, "inspeccion-" + count), ReviewRoot.Fixtures);
                Directory.CreateDirectory(profile);
                File.WriteAllBytes(Path.Combine(profile,"r04-synthetic.json"),bytes);
                Require(menu.Continue(), "El repositorio rechazó el escenario sintético");
                yield return EnterWorld(scenario.room);
                Require(Session.State.Schema == 2 && ReviewProfiles.Active == profile, "Perfil sintético de inspección no cargado");
                Note("inspection-load", scenario.file);
                yield return Capture("inspeccion-" + count);
                count++;
                if (count == 1)
                {
                    string writer = Path.Combine(profile,"writer.lock");
                    observed.Changed -= OnFact;
                    observed = null;
                    host.ReturnToMenu();
                    host = null;
                    Require(WriterFree(writer), "Escritor del primer escenario ocupado");
                    yield return Until(() => FindAnyObjectByType<R04Menu>()?.Input != null,25,"Regreso al menú entre escenarios");
                    yield return null;
                }
            }
            Require(!facts.Any(f => f.Kind == "travel.confirmed"), "La carga de un escenario no es un cruce jugado");
        }

        static bool WriterFree(string path)
        {
            if (!File.Exists(path)) return false;
            try { using var check = File.Open(path,FileMode.Open,FileAccess.ReadWrite,FileShare.None); return true; }
            catch (IOException) { return false; }
        }

        IEnumerator Drive(IEnumerator route)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(route);
            string error = null;
            while (stack.Count != 0)
            {
                object value = null;
                try
                {
                    var step = stack.Peek();
                    if (!step.MoveNext()) { stack.Pop(); (step as IDisposable)?.Dispose(); continue; }
                    value = step.Current;
                }
                catch (Exception ex) { error = ex.ToString(); break; }
                if (value is IEnumerator nested) stack.Push(nested);
                else yield return value;
            }
            Finish(error);
        }

        void StopInput()
        {
            armed = false;
            if (hooked) { InputSystem.onBeforeUpdate -= Feed; hooked = false; }
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
            if (boundInput != null)
            {
                try { boundInput.Map.devices = null; }
                catch (ObjectDisposedException) { }
                boundInput = null;
            }
            if (originalSettings) InputSystem.settings = originalSettings;
            if (qaSettings) Destroy(qaSettings);
            Application.runInBackground = originalBackground;
            active = null;
        }

        void Finish(string error)
        {
            if (cleanup) return;
            cleanup = true;
            double start = clock.Elapsed.TotalSeconds;
            result.room = Room;
            result.profile = ReviewProfiles.Active;
            result.revision = Session?.State.Revision ?? 0;
            result.tick = Session?.Tick ?? 0;
            result.confirmedCrossings = facts.Count(f => f.Kind == "travel.confirmed");
            Note(error == null ? "route-finish" : "failure", error ?? result.room);
            if (observed != null) observed.Changed -= OnFact;
            trace.Dispose();
            try
            {
                string rootWriter = Path.Combine(ReviewRoot.Root, ".review-writer.lock");
                string profileWriter = string.IsNullOrEmpty(result.profile) ? null : Path.Combine(result.profile, "writer.lock");
                StopInput();
                ReviewStorageBootstrap.Release();
                result.rootWriterReleased = WriterFree(rootWriter);
                result.profileWriterReleased = profileWriter == null || WriterFree(profileWriter);
                result.devicesReleased = !keyboard.added && !mouse.added;
                result.callbackReleased = !hooked;
                result.settingsRestored = InputSystem.settings == originalSettings && Application.runInBackground == originalBackground;
                Require(result.rootWriterReleased && result.profileWriterReleased && result.devicesReleased &&
                    result.callbackReleased && result.settingsRestored, "Falta liberar recursos o restaurar ajustes");
            }
            catch (Exception ex) { error = (error == null ? "" : error + "\n") + ex; }
            result.closingSeconds = clock.Elapsed.TotalSeconds - start;
            result.seconds = clock.Elapsed.TotalSeconds;
            result.error = error;
            result.passed = error == null;
            File.WriteAllText(Path.Combine(evidence,"background-qa-" + plan.mode + "-result.json"), JsonUtility.ToJson(result,true));
            if (error != null) Debug.LogError(error);
            Application.Quit(result.passed ? 0 : 8);
        }

        void OnDestroy()
        {
            if (cleanup || !armed) return;
            if (observed != null) observed.Changed -= OnFact;
            trace?.Dispose();
            StopInput();
        }
    }
}
#endif
