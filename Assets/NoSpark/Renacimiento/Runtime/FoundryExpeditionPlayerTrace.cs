using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using NoSpark.Renacimiento.Persistence;

namespace NoSpark.Renacimiento.Unity
{
    public sealed class FoundryExpeditionPlayerTrace : MonoBehaviour
    {
        static FoundryExpeditionPlayerTrace instance;
        StreamWriter writer;
        float elapsed;
        bool menuStarted;
        bool hostReadyLogged;
        bool motionLogged;
        bool mapQueued;
        bool mapLogged;
        bool mapCapturePending;
        float mapCaptureAt;
        bool mapCloseQueued;
        bool mapCloseKeyQueued;
        bool mapClosed;
        float mapCloseAt;
        int roomProbeIndex = -1;
        float roomProbeNext;
        string[] roomProbePath;
        bool roomProbeCapturePending;
        string roomProbeCaptureId;
        R04AudioCapture audioCapture;
        bool audioStarted, audioFinished;
        string audioSpace;
        float audioNextSample, audioStartedAt, dispatchSampleAt;
        int lastDoorGeneration = -1;
        bool lastPaused;
        string lastRoomPlan;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Initialize()
        {
            if (!FoundryExpeditionReview.PlayerCandidate || !HasArgument("--expedition-qa-trace")) return;
            if (instance != null) return;
            var go = new GameObject("Fundicion QA trace");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<FoundryExpeditionPlayerTrace>();
        }

        static bool HasArgument(string value)
        {
            return Array.IndexOf(Environment.GetCommandLineArgs(), value) >= 0;
        }

        static string ArgumentValue(string flag)
        {
            var arguments=Environment.GetCommandLineArgs();
            int index=Array.IndexOf(arguments,flag);
            return index>=0&&index+1<arguments.Length?arguments[index+1]:null;
        }

        void Awake()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            OpenWriter();
            LogScene(SceneManager.GetActiveScene());
        }

        void OpenWriter()
        {
            try
            {
                string root = ReviewRoot.IsConfigured ? ReviewRoot.Telemetry : Application.persistentDataPath;
                Directory.CreateDirectory(root);
                writer = new StreamWriter(Path.Combine(root, "expedition-player-trace.jsonl"), true, new System.Text.UTF8Encoding(false))
                {
                    AutoFlush = true
                };
            }
            catch (Exception e)
            {
                Debug.LogError("Fundicion QA trace unavailable: " + e);
            }
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            LogScene(scene);
        }

        void Update()
        {
            using var measured=PathsFrameProbe.Measure(PathsFrameProbe.Part.Trace);
            elapsed += Time.unscaledDeltaTime;
            var menu = FindFirstObjectByType<R04Menu>();
            if (!menuStarted && HasArgument("--expedition-qa-start") && menu != null && elapsed >= 1f)
            {
                menuStarted = menu.StartNew();
                Log("qa_start", menuStarted ? "accepted" : "rejected");
            }

            var host = FindFirstObjectByType<R01Host>();
            if (host == null || !host.Ready) return;
            if (!hostReadyLogged)
            {
                hostReadyLogged = true;
                Log("host_ready", host.Session.State.Temporary.Space + "|" + host.Session.Objective);
            }
            string currentSpace=host.Session.State.Temporary.Space;
            bool dispatchAudio=HasArgument("--expedition-qa-audio-on-dispatch");
            bool returnAudio=HasArgument("--expedition-qa-audio-on-return");
            if (HasArgument("--expedition-qa-return-observe") && elapsed>=dispatchSampleAt)
            {
                dispatchSampleAt=elapsed+.045f;
                var combat=host.Session.Combat;
                var p=combat.Player.Position;
                var line=FormattableString.Invariant($"{host.Session.Generation}|{host.Session.Tick}|{currentSpace}|{p.x:F4}|{p.y:F4}|{combat.Integrity.Value:F0}");
                foreach (var enemy in combat.Enemies)
                    line+=FormattableString.Invariant($"|{enemy.Id},{enemy.Position.x:F4},{enemy.Position.y:F4},{enemy.AttackState},{enemy.Health:F0},{enemy.Aim.x:F4},{enemy.Aim.y:F4}");
                Log("return_sample",line);
            }
            if (currentSpace==WorldGraph.DispatchDock && HasArgument("--expedition-qa-dispatch-observe") && elapsed>=dispatchSampleAt)
            {
                dispatchSampleAt=elapsed+.045f;
                var combat=host.Session.Combat;
                var e=combat.Enemies.Find(actor=>actor.Role==EnemyRole.DispatchProwler);
                if(e!=null)
                {
                    var p=combat.Player.Position;
                    Log("dispatch_sample",FormattableString.Invariant($"{host.Session.Tick}|{p.x:F3}|{p.y:F3}|{e.Position.x:F3}|{e.Position.y:F3}|{e.AttackState}|{e.Health:F0}|{combat.Integrity.Value:F0}|{e.Aim.x:F3}|{e.Aim.y:F3}"));
                }
            }
            if (HasArgument("--expedition-qa-audio") && !audioStarted &&
                (returnAudio ? host.Session.PendingArchivePrompt==ArchivePrompt.ReturnPiece :
                    dispatchAudio ? currentSpace==WorldGraph.DispatchDock :
                    !HasArgument("--expedition-qa-audio-on-distribution") || currentSpace==WorldGraph.DistributionRoom))
            {
                audioCapture = host.View.GetComponent<R04AudioCapture>();
                if (audioCapture != null)
                {
                    audioCapture.Begin();
                    audioStarted = true;
                    audioSpace = host.Session.State.Temporary.Space;
                    audioStartedAt = elapsed;
                    audioNextSample = elapsed + 1;
                    LogAudio(host, "start");
                }
            }
            if (audioStarted && !audioFinished && elapsed >= audioStartedAt + (returnAudio ? 43f : dispatchAudio ? 23f : 50f))
            {
                audioFinished = true;
                try
                {
                    string destination=ArgumentValue("--expedition-qa-audio-directory");
                    string fileName="expedition-audio-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".wav";
                    string path=Path.Combine(destination??ReviewRoot.Captures,fileName);
                    if (destination==null) audioCapture.Finish(path);
                    else audioCapture.FinishDistributionQa(path);
                    Log("audio_capture", path + "|samples=" + audioCapture.SampleCount + "|peak=" + audioCapture.Peak.ToString("0.000") + "|rms=" + audioCapture.Rms.ToString("0.000000") + "|clipped=" + audioCapture.Clipped);
                }
                catch (Exception e) { Log("audio_capture_error", e.Message); }
            }
            if (audioStarted && !audioFinished)
            {
                string space = host.Session.State.Temporary.Space;
                bool paused = host.Session.Paused;
                if (space != audioSpace || paused != lastPaused || elapsed >= audioNextSample)
                {
                    LogAudio(host, space != audioSpace ? "space" : paused != lastPaused ? paused ? "pause" : "resume" : "sample");
                    audioNextSample = elapsed + 1;
                    audioSpace = space;
                    lastPaused = paused;
                }
            }
            if (FoundryExpeditionReview.RoomPlanSelected && HasArgument("--expedition-qa-door-observe"))
            {
                var session = host.Session;
                var next = R04Presentation.RoomPlanObjective(session);
                string row = currentSpace + "|" + (next?.Id ?? "") + "|" +
                    (next == null ? "" : R04Presentation.RoomPlanDoorLabel(next)) + "|" +
                    R04Presentation.DoorContext(session);
                if (row != lastRoomPlan)
                {
                    lastRoomPlan = row;
                    Log("room_plan",row);
                }
            }

            if (HasArgument("--expedition-qa-door-observe") && lastDoorGeneration != host.Session.Generation)
            {
                lastDoorGeneration = host.Session.Generation;
                var session = host.Session;
                Log("door_room", session.State.Temporary.Space + "|" + session.Objective);
                foreach (var edge in session.Connections)
                    if (edge.From == session.State.Temporary.Space)
                        Log("door_edge", edge.Id + "|" + edge.To + "|" + WorldGraph.Direction(edge) + "|" + edge.Door + "|open=" + session.RouteOpen(edge));
            }

            if (!motionLogged && HasArgument("--expedition-qa-motion") && host.Session.Safe)
            {
                V before = host.Session.Combat.Player.Position;
                host.Session.Step(.5f, new FrameInput { Move = V.right, Aim = V.right });
                V after = host.Session.Combat.Player.Position;
                motionLogged = true;
                Log("motion_probe", before.x.ToString("0.000") + "," + before.y.ToString("0.000") + "->" + after.x.ToString("0.000") + "," + after.y.ToString("0.000") + "|moved=" + (V.Distance(before, after) > .01f));
            }
            if (!mapQueued && (HasArgument("--expedition-qa-map") || HasArgument("--expedition-qa-map-after-rooms")) && (host.Session.Safe || HasArgument("--expedition-qa-map-after-rooms") && roomProbeIndex >= 5) && (!HasArgument("--expedition-qa-map-after-rooms") || roomProbeIndex >= 5))
            {
                mapQueued = true;
                if (Keyboard.current != null) InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.M));
                Log("map_key_queued", "M");
            }
            if (mapQueued && !mapLogged && host.Presentation.Modal)
            {
                mapLogged = true;
                Log("map_opened", "Presentation.Modal=true");
                mapCapturePending = true;
                mapCaptureAt = elapsed + 1f;
                mapCloseAt = elapsed + 2f;
            }
            if (mapCapturePending && elapsed >= mapCaptureAt)
            {
                mapCapturePending = false;
                string folder = ReviewRoot.IsConfigured ? ReviewRoot.Evidence : Application.persistentDataPath;
                Directory.CreateDirectory(folder);
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, "map-after-rooms.png"));
            }
            if (mapLogged && !mapCloseQueued && elapsed >= mapCloseAt)
            {
                mapCloseQueued = true;
                if (Keyboard.current != null) InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
                Log("map_close_key_released", "M");
            }
            if (mapCloseQueued && !mapCloseKeyQueued && elapsed >= mapCloseAt + .2f)
            {
                mapCloseKeyQueued = true;
                if (Keyboard.current != null) InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.M));
                Log("map_close_key_queued", "M");
                if (host.Presentation.Modal)
                {
                    host.Presentation.GetType().GetMethod("SetMap", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(host.Presentation, new object[] { false });
                    Log("map_closed_probe", "SetMap(false)");
                }
            }
            if (mapCloseQueued && !mapClosed && !host.Presentation.Modal)
            {
                mapClosed = true;
                Log("map_closed", "Presentation.Modal=false");
            }
            if (HasArgument("--expedition-qa-rooms") && (host.Session.Safe || roomProbeIndex >= 0))
            {
                if (roomProbePath == null)
                {
                    roomProbePath = new[] { WorldGraph.Passage, StableIds.Beyond, WorldGraph.Regulator, StableIds.Beyond, WorldGraph.FoundryEntry };
                    roomProbeIndex = 0;
                    roomProbeNext = elapsed + 1f;
                }
                if (roomProbeCapturePending && elapsed >= roomProbeNext)
                {
                    string folder = ReviewRoot.IsConfigured ? ReviewRoot.Evidence : Application.persistentDataPath;
                    Directory.CreateDirectory(folder);
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, "room-" + roomProbeIndex + "-" + roomProbeCaptureId.Replace('.', '-') + ".png"));
                    roomProbeCapturePending = false;
                    roomProbeNext = elapsed + 1f;
                }
                if (!roomProbeCapturePending && roomProbeIndex < roomProbePath.Length && elapsed >= roomProbeNext)
                {
                    string destination = roomProbePath[roomProbeIndex];
                    bool traveled = host.Session.Travel(destination);
                    Log("room_probe", destination + "|travel=" + traveled);
                    if (traveled)
                    {
                        roomProbeCapturePending = true;
                        roomProbeCaptureId = destination;
                    }
                    roomProbeIndex++;
                    roomProbeNext = elapsed + 1f;
                }
            }
        }

        void LogScene(Scene scene)
        {
            Log("scene_loaded", scene.path + "|" + scene.name);
        }

        void LogAudio(R01Host host, string phase)
        {
            var audio = host.Presentation.Audio;
            Log("audio_probe", phase + "|space=" + host.Session.State.Temporary.Space +
                "|master=" + ReviewProfiles.Master.ToString("0.000") + "|ambience=" + ReviewProfiles.Ambience.ToString("0.000") +
                "|listener=" + AudioListener.volume.ToString("0.000") + "|paused=" + host.Session.Paused +
                "|atmosphere=" + audio.AtmosphereMusicId);
            foreach (var source in host.GetComponentsInChildren<AudioSource>())
            {
                if (!source.clip) continue;
                Log("audio_source", source.name + "|" + source.clip.name + "|playing=" + source.isPlaying + "|timeSamples=" + source.timeSamples +
                    "|volume=" + source.volume.ToString("0.000") + "|spatial=" + source.spatialBlend +
                    "|group=" + (source.outputAudioMixerGroup ? source.outputAudioMixerGroup.name : "direct"));
            }
        }

        void Log(string kind, string detail)
        {
            try
            {
                string safeDetail = (detail ?? string.Empty).Replace("\\", "/").Replace("\"", "'");
                writer?.WriteLine("{\"utc\":\"" + DateTime.UtcNow.ToString("o") + "\",\"kind\":\"" + kind + "\",\"detail\":\"" + safeDetail + "\"}");
            }
            catch (Exception e)
            {
                Debug.LogError("Fundicion QA trace write failed: " + e);
            }
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            writer?.Dispose();
            writer = null;
            if (ReferenceEquals(instance, this)) instance = null;
        }
    }
}
