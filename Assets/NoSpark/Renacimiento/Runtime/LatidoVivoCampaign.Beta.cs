using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Profiling;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class LatidoVivoCampaign
    {
        [Serializable] sealed class WindowTiming
        {
            public string room, operation;
            public int generation, frames, over33, over50, over100;
            public float seconds, averageMs, p95Ms, maxMs;
            public long unityAllocatedBytes, unityReservedBytes;
        }
        [Serializable] sealed class TimingReport {public string clock="Unity unscaled frame interval, includes CPU/GPU waits and QA capture";public WindowTiming[] windows;}
        readonly List<float> frameIntervals=new List<float>(300);
        readonly List<WindowTiming> frameWindows=new List<WindowTiming>(1200);
        string timingRoom;
        int timingGeneration;
        float frameSeconds;

        void LateUpdate()
        {
            if(!TesituraReview.BetaSelected||done||!h||!h.Ready)return;
            string room=h.Session.State.Temporary.Space;
            if(room!=timingRoom||h.Session.Generation!=timingGeneration){
                SealFrameWindow();timingRoom=room;timingGeneration=h.Session.Generation;
            }
            float seconds=Time.unscaledDeltaTime;
            if(seconds<=0)return;
            frameIntervals.Add(seconds*1000);
            frameSeconds+=seconds;
            if(frameSeconds>=1)SealFrameWindow();
        }

        void SealFrameWindow()
        {
            if(frameIntervals.Count==0)return;
            if(frameWindows.Count<3600){
                frameIntervals.Sort();
                var row=new WindowTiming{room=timingRoom,generation=timingGeneration,operation=operation,seconds=frameSeconds,frames=frameIntervals.Count,
                    averageMs=frameSeconds*1000/frameIntervals.Count,p95Ms=frameIntervals[Mathf.CeilToInt(frameIntervals.Count*.95f)-1],maxMs=frameIntervals[frameIntervals.Count-1],
                    unityAllocatedBytes=Profiler.GetTotalAllocatedMemoryLong(),unityReservedBytes=Profiler.GetTotalReservedMemoryLong()};
                foreach(float ms in frameIntervals){if(ms>33.333f)row.over33++;if(ms>50)row.over50++;if(ms>100)row.over100++;}
                frameWindows.Add(row);
            }
            frameIntervals.Clear();frameSeconds=0;
        }

        void WriteBetaTiming()
        {
            if(!TesituraReview.BetaSelected||string.IsNullOrEmpty(folder))return;
            SealFrameWindow();
            if(frameWindows.Count>0)File.WriteAllText(Path.Combine(folder,"frame-windows-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff")+".json"),JsonUtility.ToJson(new TimingReport{windows=frameWindows.ToArray()},true));
        }

        IEnumerator MoveMenuDown(int count){for(int i=0;i<count;i++)yield return Button(GamepadButton.DpadDown);}
        static bool WindowIs(int width,int height,FullScreenMode mode)=>Screen.width==width&&Screen.height==height&&Screen.fullScreenMode==mode;
        bool RequirePC(bool condition,string reason){if(!condition)Fail("PC check: "+reason);return condition;}
        IEnumerator CheckBetaPC()
        {
            bool reopen=Array.IndexOf(Environment.GetCommandLineArgs(),"--beta-pc-reopen")>=0;
            if(reopen){
                if(!RequirePC(WindowIs(960,540,FullScreenMode.Windowed)&&ReviewProfiles.ReducedMotion&&ReviewProfiles.TextScale>1&&ReviewProfiles.Master<.72f,"stored options did not load"))yield break;
                var menu=FindAnyObjectByType<R04Menu>();
                if(!RequirePC(menu&&menu.Available!=null&&menu.Error=="","saved profile not available in the new process"))yield break;
                Capture("pc-opciones-restauradas");
                yield return Button(GamepadButton.DpadDown);yield return Button(GamepadButton.South);yield return new WaitForSecondsRealtime(1.5f);
                h=FindAnyObjectByType<R01Host>();
                if(!RequirePC(h&&h.Ready&&h.Session.State.Schema==2&&h.Session.State.Temporary.Space==StableIds.Bank,"ordinary Continue after restart failed"))yield break;
                File.WriteAllText(Path.Combine(folder,"PC_REOPEN_RESULT.json"),JsonUtility.ToJson(new Final{passed=true,visits=h.Session.State.DiscoveredSpaces.Length,revision=h.Session.State.Revision,tick=h.Session.Tick,profile=h.FixturePath},true));
                yield return PauseReturnAndQuit();yield break;
            }

            int initialWidth=Screen.width,initialHeight=Screen.height;var initialMode=Screen.fullScreenMode;
            yield return MoveMenuDown(2);yield return Button(GamepadButton.South);
            Capture("pc-opciones-antes");
            yield return Button(GamepadButton.DpadLeft);
            yield return MoveMenuDown(3);yield return Button(GamepadButton.South);
            yield return MoveMenuDown(1);yield return Button(GamepadButton.DpadRight);
            yield return MoveMenuDown(1);yield return Button(GamepadButton.DpadRight);
            yield return MoveMenuDown(2);yield return Button(GamepadButton.South);
            yield return new WaitForSecondsRealtime(1);
            bool borderless=Screen.fullScreenMode==FullScreenMode.FullScreenWindow&&UmbralOptions.DisplayPending;
            if(!RequirePC(borderless,"borderless preview failed"))yield break;
            Capture("pc-pantalla-sin-bordes");
            yield return new WaitForSecondsRealtime(12);
            if(!RequirePC(WindowIs(initialWidth,initialHeight,initialMode)&&!UmbralOptions.DisplayPending,"display did not revert after timeout"))yield break;
            Capture("pc-ventana-restaurada");
            yield return Button(GamepadButton.DpadUp);yield return Button(GamepadButton.DpadLeft);
            yield return MoveMenuDown(1);yield return Button(GamepadButton.South);yield return new WaitForSecondsRealtime(.6f);
            if(!RequirePC(WindowIs(960,540,FullScreenMode.Windowed)&&UmbralOptions.DisplayPending,"960x540 preview failed"))yield break;
            yield return Button(GamepadButton.South);
            if(!RequirePC(!UmbralOptions.DisplayPending&&UmbralOptions.Error=="","display could not be saved"))yield break;
            yield return MoveMenuDown(1);yield return Button(GamepadButton.South);Capture("pc-controles-960x540");
            yield return Button(GamepadButton.East);yield return Button(GamepadButton.East);
            yield return Button(GamepadButton.South);yield return Wait(.5f);yield return Button(GamepadButton.South);yield return new WaitForSecondsRealtime(1.5f);
            h=FindAnyObjectByType<R01Host>();
            if(!RequirePC(h&&h.Ready&&h.Session.State.DiscoveredSpaces.Length==1&&h.Session.State.Restorations.Length==0,"New did not start clean"))yield break;
            Capture("pc-hud-960x540");
            yield return Button(GamepadButton.Select);yield return Wait(.3f);Capture("pc-mapa-960x540");yield return Button(GamepadButton.Select);
            File.WriteAllText(Path.Combine(folder,"PC_RESULT.json"),JsonUtility.ToJson(new Final{passed=true,visits=1,revision=h.Session.State.Revision,tick=h.Session.Tick,profile=h.FixturePath},true));
            yield return PauseReturnAndQuit();
        }

        IEnumerator PauseReturnAndQuit()
        {
            yield return Button(GamepadButton.Start);yield return Wait(.25f);Capture("pc-pausa");
            if(!RequirePC(h.Session.Paused,"pause did not open"))yield break;
            yield return MoveMenuDown(6);yield return Button(GamepadButton.South);yield return new WaitForSecondsRealtime(1.5f);
            var menu=FindAnyObjectByType<R04Menu>();
            if(!RequirePC(menu&&!FindAnyObjectByType<R01Host>()&&menu.Available!=null,"return to menu did not release the host and allow Continue"))yield break;
            Capture("pc-retorno-menu");
            h=null;done=true;yield return MoveMenuDown(3);yield return Button(GamepadButton.South);yield return Wait(.5f);yield return Button(GamepadButton.South);
        }
    }
}
