using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;

namespace NoSpark.Renacimiento.Geometry5E
{
    public sealed class CorridorHost : MonoBehaviour
    {
        public const string ScenePath = "Assets/NoSpark/Renacimiento/Prototypes/Geometry5E/Scenes/Geometry5E.unity";
        public const string ReviewPrefix = "expedicion-fundicion-qa-geometria5e-";
        CorridorPractice practice;
        CorridorView projection;
        ExclusiveInput input;
        Camera cameraView;
        StreamWriter trace;
        FrameInput pending;
        int entrance, ticks;
        bool map, paused;
        float nextSample;
        string error;

        [Serializable] sealed class Record
        {
            public string kind, detail;
            public int tick, entry;
            public float x, y, health, enemyX, enemyY, enemyHealth;
            public int enemyPhase, shots;
            public long execution;
            public float amount;
            public bool map;
        }

        void Awake()
        {
            try
            {
                if (gameObject.scene.path != ScenePath || SceneManager.sceneCount != 1 ||
                    FindObjectsByType<CorridorHost>().Length != 1 || FindAnyObjectByType<R01Host>())
                    throw new InvalidOperationException("El laboratorio requiere su escena exclusiva en modo Single.");
                if (!ReviewRoot.IsConfigured || !Path.GetFileName(ReviewRoot.Root).StartsWith(ReviewPrefix, StringComparison.Ordinal))
                    throw new InvalidOperationException("Abre el corredor con una raíz sintética nueva de Geometry5E.");
                string[] args = Environment.GetCommandLineArgs();
                int entryOption = Array.IndexOf(args, "--geometry-entry");
                if (entryOption >= 0)
                {
                    if (entryOption + 1 == args.Length ||
                        (args[entryOption + 1] != "west" && args[entryOption + 1] != "east"))
                        throw new ArgumentException("Entrada de prueba esperada: west o east.");
                    entrance = args[entryOption + 1] == "east" ? 1 : 0;
                }
                if (Array.IndexOf(args, "--geometry-trace") >= 0)
                {
                    string path = ReviewRoot.ValidateChild(Path.Combine(ReviewRoot.Telemetry, "corridor.jsonl"),
                        ReviewRoot.Telemetry);
                    trace = new StreamWriter(new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read))
                        { AutoFlush = true };
                }

                cameraView = new GameObject("Cámara del corredor").AddComponent<Camera>();
                cameraView.transform.SetParent(transform, false);
                cameraView.transform.localPosition = new Vector3(0, 0, -10);
                cameraView.orthographic = true;
                cameraView.clearFlags = CameraClearFlags.SolidColor;
                cameraView.backgroundColor = new Color(.029f,.056f,.066f);

                practice = new CorridorPractice(transform, RecordFact);
                practice.Begin(entrance);
                cameraView.orthographicSize = practice.Geometry.CameraSize(cameraView.aspect);
                projection = new CorridorView(transform, practice.Geometry);
                input = new ExclusiveInput { ContextualDeviceTracking = true };
                input.Flush();
                Write("lab.open", practice.Enemy.Id);
            }
            catch (Exception ex)
            {
                error = ex.Message;
                Debug.LogException(ex, this);
                Release();
            }
        }

        void Update()
        {
            if (input == null) return;
            cameraView.orthographicSize = practice.Geometry.CameraSize(cameraView.aspect);
            if (input.MapToggle || map && input.UIBack)
            {
                map = !map;
                pending = default;
                input.Flush();
                Write("map", map ? "open" : "closed");
            }
            else if (input.Pause && !map)
            {
                paused = !paused;
                pending = default;
                input.Flush();
            }
            if (!map && input.Retry)
            {
                practice.Begin(entrance);
                pending = default;
                paused = false;
                input.Flush();
                Write("retry", practice.Enemy.Id);
            }
            if (!map && !paused && !practice.Combat.Defeated)
            {
                var combat = practice.Combat;
                FrameInput frame = input.Read(cameraView, combat.Player.Position, combat.Player.Aim, false, true);
                pending.Move = frame.Move;
                pending.Aim = frame.Aim;
                pending.Fire = frame.Fire;
                pending.Dodge |= frame.Dodge;
            }
            projection.Paint(practice.Combat, practice.Enemy);
            if (trace != null && Time.unscaledTime >= nextSample)
            {
                Write("sample");
                nextSample = Time.unscaledTime + .05f;
            }
        }

        void FixedUpdate()
        {
            if (input == null || map || paused || practice.Combat.Defeated) return;
            ticks++;
            practice.Combat.Step(Time.fixedDeltaTime, pending);
            pending.Dodge = false;
        }

        void OnGUI()
        {
            if (error != null) { GUI.Label(new Rect(20,20,Screen.width-40,60), error); return; }
            if (projection != null) projection.DrawHud(practice.Combat, entrance, map, paused, input.Gamepad);
        }

        void RecordFact(string kind,string detail,long execution,float amount) => Write(kind,detail,execution,amount);

        void Write(string kind,string detail="",long execution=0,float amount=0)
        {
            if (trace == null) return;
            var combat = practice?.Combat;
            var enemy = practice?.Enemy;
            trace.WriteLine(JsonUtility.ToJson(new Record
            {
                kind=kind, detail=detail, tick=ticks, entry=entrance, execution=execution, amount=amount, map=map,
                x=combat?.Player.Position.x ?? 0, y=combat?.Player.Position.y ?? 0,
                health=combat?.Integrity.Value ?? 0, shots=combat?.Projectiles.Count ?? 0,
                enemyX=enemy?.Position.x ?? 0, enemyY=enemy?.Position.y ?? 0,
                enemyHealth=enemy?.Health ?? 0, enemyPhase=enemy?.AttackState ?? 0
            }));
        }

        void OnDestroy() => Release();

        void Release()
        {
            input?.Dispose();
            input = null;
            practice?.Dispose();
            projection?.Dispose();
            trace?.Dispose();
            trace = null;
        }
    }
}
