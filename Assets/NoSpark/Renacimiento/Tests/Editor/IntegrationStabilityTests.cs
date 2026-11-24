using System;
using System.IO;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class IntegrationStabilityTests:ReviewTestScope
    {
        [UnityTest] public IEnumerator FinalOriginalGate()=>Observe("final");
        [UnityTest] public IEnumerator Repeat01()=>Observe("01");
        [UnityTest] public IEnumerator Repeat02()=>Observe("02");
        [UnityTest] public IEnumerator Repeat03()=>Observe("03");
        static IEnumerator Observe(string id)
        {
            string path="D:/Unity/OperacionTrama/T06_5/evidencias/stability-"+id+"-"+Guid.NewGuid().ToString("N")+".jsonl";
            Time.timeScale=1;typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView");EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
            var original=new RuntimeTests().NewCompositionGate();R01Host subscribed=null;
            using(var log=new StreamWriter(path)){
                Action<Fact> fact=f=>log.WriteLine(JsonUtility.ToJson(new Event{kind=f.Kind,detail=f.Detail,tick=f.Tick,generation=f.Generation}));
                try{
                    while(true){var h=UnityEngine.Object.FindAnyObjectByType<R01Host>();if(h&&h.Ready&&h!=subscribed){if(subscribed)subscribed.Session.Changed-=fact;subscribed=h;h.Session.Changed+=fact;}
                        log.WriteLine(Snapshot(h,"before"));log.Flush();bool more;
                        try{more=original.MoveNext();}catch(Exception e){log.WriteLine(Snapshot(h,"exception "+e.Message));log.Flush();throw;}
                        log.WriteLine(Snapshot(h,"after"));log.Flush();if(!more)break;yield return original.Current;
                    }
                }finally{if(subscribed&&subscribed.Session!=null)subscribed.Session.Changed-=fact;(original as IDisposable)?.Dispose();}
            }
        }
        static string Snapshot(R01Host h,string phase)
        {
            var c=h&&h.Ready?h.Session.Combat:null;return JsonUtility.ToJson(new State{phase=phase,utc=DateTime.UtcNow.ToString("O"),focus=EditorWindow.focusedWindow?EditorWindow.focusedWindow.GetType().Name:"",delta=Time.deltaTime,scale=Time.timeScale,tick=c==null?0:h.Session.Tick,generation=c==null?0:h.Session.Generation,space=c==null?"":h.Session.State.Temporary.Space,paused=c!=null&&h.Session.Paused,clocks=c!=null&&c.ClocksReady,defeated=c!=null&&c.Defeated,needle=c==null?"":c.Needle.Phase.ToString(),remaining=c==null?0:c.Needle.Remaining,projectile=c!=null&&c.OwnProjectileActive,heart=c==null?"":c.Heart.Location.ToString(),cooldown=c==null?0:c.Heart.Cooldown,dodge=c==null?0:c.DodgeCooldown,released=h&&h.Ready&&h.Input.Released});
        }
        [Serializable] sealed class State {public string phase,utc,focus,space,needle,heart;public long tick;public int generation;public float delta,scale,remaining,cooldown,dodge;public bool paused,clocks,defeated,projectile,released;}
        [Serializable] sealed class Event {public string kind,detail;public long tick;public int generation;}
    }
}
