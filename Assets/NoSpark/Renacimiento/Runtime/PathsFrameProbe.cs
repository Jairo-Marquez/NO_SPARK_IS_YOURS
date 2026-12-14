using System;
using System.Diagnostics;
using System.IO;
using NoSpark.Renacimiento.Persistence;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    // Buffered timing for synthetic Windows profiles. No trace file writes during combat.
    [DefaultExecutionOrder(800)]
    public sealed class PathsFrameProbe : MonoBehaviour
    {
        public enum Part { Physics, Projection, Rebuild, Observer, Trace }
        static PathsFrameProbe active;
        readonly double[] totals=new double[5];
        readonly Sample[] samples=new Sample[24000];
        long previous;
        int frame=-1,count;
        static readonly double milliseconds=1000d/Stopwatch.Frequency;
        R01Host host;
        string outputFolder;

        struct Sample
        {
            public int Frame, Generation;
            public string Room, State;
            public long Utc;
            public double Wall, Delta, Physics, Projection, Rebuild, Observer, Trace;
        }

        public readonly struct Scope : IDisposable
        {
            readonly PathsFrameProbe owner;
            readonly int stage;
            readonly long start;
            internal Scope(PathsFrameProbe owner,Part part)
            {
                this.owner=owner;
                stage=(int)part;
                start=owner!=null?Stopwatch.GetTimestamp():0;
            }
            public void Dispose()
            {
                if(owner!=null) owner.Record(stage,(Stopwatch.GetTimestamp()-start)*milliseconds);
            }
        }

        public static Scope Measure(Part part)=>new Scope(active,part);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Initialize()
        {
            if(Application.isEditor||!FoundryExpeditionReview.RenacerR23Selected||!ReviewRoot.IsConfigured||
                !Path.GetFileName(ReviewRoot.Root).StartsWith("expedicion-fundicion-qa-r23-",StringComparison.Ordinal)||
                Array.IndexOf(Environment.GetCommandLineArgs(),"--r23-frame-probe")<0||active!=null) return;
            var go=new GameObject("R-23 QA · intervalos de cuadro");
            DontDestroyOnLoad(go);
            active=go.AddComponent<PathsFrameProbe>();
            active.outputFolder=ReviewRoot.Evidence;
        }

        void ResetForCurrentFrame()
        {
            if(frame==Time.frameCount) return;
            frame=Time.frameCount;
            Array.Clear(totals,0,totals.Length);
        }

        void Record(int part,double elapsed)
        {
            ResetForCurrentFrame();
            totals[part]+=elapsed;
        }

        void LateUpdate()
        {
            if(count>=samples.Length) return;
            ResetForCurrentFrame();
            if(!host) host=FindAnyObjectByType<R01Host>();
            var session=host&&host.Ready?host.Session:null;
            string state=session==null?"menu":session.Paused?"pausa":session.Defeated?"derrota":
                session.Combat.Completed?"despejado":session.Calm?"exploracion":"combate";
            long now=Stopwatch.GetTimestamp();
            samples[count++]=new Sample{
                Frame=frame, Generation=session?.Generation??-1, Room=session?.State.Temporary.Space??"",
                State=state,Utc=DateTime.UtcNow.Ticks,Wall=previous==0?0:(now-previous)*milliseconds,
                Delta=Time.unscaledDeltaTime*1000,Physics=totals[(int)Part.Physics],
                Projection=totals[(int)Part.Projection],Rebuild=totals[(int)Part.Rebuild],
                Observer=totals[(int)Part.Observer],Trace=totals[(int)Part.Trace]};
            previous=now;
        }

        void OnApplicationQuit()
        {
            if(outputFolder==null) return;
            string path=Path.Combine(outputFolder,"r23-cuadros-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".csv");
            using var writer=new StreamWriter(path);
            writer.WriteLine("frame,generation,room,state,utc_ticks,wall_ms,unity_dt_ms,physics_ms,projection_ms,rebuild_ms,observer_ms,trace_ms");
            for(int i=0;i<count;i++)
            {
                var row=samples[i];
                writer.WriteLine(FormattableString.Invariant(
                     $"{row.Frame},{row.Generation},{row.Room},{row.State},{row.Utc},{row.Wall:F3},{row.Delta:F3},{row.Physics:F3},{row.Projection:F3},{row.Rebuild:F3},{row.Observer:F3},{row.Trace:F3}"));
            }
        }
    }
}
