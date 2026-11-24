using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Unity;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class ActorActionTests:ReviewTestScope
    {
        [Test] public void EightViewsAndAimAreSeparate(){for(int i=0;i<8;i++){V v=V.Rotate(new V(0,-1),i*45);Assert.AreEqual(i,ActorReview.Direction8(v));}Assert.AreEqual(1,ActorReview.Direction4(V.right));}
        [UnityTest] public IEnumerator CloseActions()=>Actions(NeedleKind.Close);
        [UnityTest] public IEnumerator ThrownActions()=>Actions(NeedleKind.Thrown);
        static IEnumerator Actions(NeedleKind kind)
        {
            bool old=ActorReview.Selected,exp=ExpansionReview.Selected,patio=PatioReview.Selected,district=DistrictReview.Selected;R01Host h=null;float scale=Time.timeScale,vol=AudioListener.volume;
            string output="D:/Unity/OperacionTrama/T06_3/evidencias/actions-"+kind+"-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);
            string profile=Path.Combine(FixtureRepository.AllowedRoot,"actors-actions-"+Guid.NewGuid().ToString("N"));var d=new SaveData{Content=WorldGraph.ExpansionContent};d.Temporary.Space=d.Checkpoint=StableIds.Encounter;d.Equipment.Needle=(int)kind;using(var r=new FixtureRepository(profile))r.Commit(d,0);
            try{
                SessionState.SetBool(ActorReview.Key,true);SessionState.SetBool(ExpansionReview.Key,true);SessionState.SetBool(PatioReview.Key,true);SessionState.SetBool(DistrictReview.Key,true);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=profile;
                yield return new EnterPlayMode(false);h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"no host");h.enabled=false;Assert.IsTrue(h.Presentation.ActorsActive);h.Input.Map.Disable();h.Session.SetPaused(false);Time.timeScale=0;AudioListener.volume=0;
                var s=h.Session;var c=s.Combat;var frames=new HashSet<int>();
                Action<FrameInput> step=f=>{Assert.IsFalse(s.Paused);long tick=s.Tick;s.Step(.02f,f);Assert.Greater(s.Tick,tick);h.SendMessage("Paint");h.Presentation.Tick(0);frames.Add(h.Presentation.ActorFrame);Assert.AreEqual(UnityPhysics.ToUnity(c.Player.Position),(Vector2)h.GetComponentsInChildren<SpriteRenderer>().First(x=>x.name=="Protagonista · píxel nativo").transform.position);};
                step(new FrameInput{Move=V.right,Aim=new V(0,1)});Assert.AreEqual(2,h.Presentation.ActorDirection);Assert.Greater(c.Player.Aim.y,.9f);
                step(new FrameInput{Aim=new V(-1,0),Fire=true});Assert.AreEqual(kind==NeedleKind.Close?5:7,h.Presentation.ActorFrame);Capture(h,output,"prepara");
                for(int i=0;i<38;i++){step(new FrameInput{Aim=new V(-1,0)});if(i==7)Capture(h,output,"ejecuta");if(i==14)Capture(h,output,"recupera");}
                Assert.IsTrue(frames.Contains(9));Assert.IsTrue(frames.Contains(kind==NeedleKind.Close?6:8));
                step(new FrameInput{Move=new V(0,1),Aim=V.right,Dodge=true});Assert.AreEqual(10,h.Presentation.ActorFrame);Capture(h,output,"esquiva");for(int i=0;i<20;i++)step(default);
                step(new FrameInput{Pulse=true});Assert.Greater(c.PulseRemaining,0);Assert.AreEqual(11,h.Presentation.ActorFrame);Capture(h,output,"pulso");
                // Capture a real sequence while ordinary simulation continues; no forced poses or impact API.
                for(int i=0;i<12;i++){step(new FrameInput{Move=V.right,Aim=new V(0,1)});Capture(h,output,"secuencia-"+i.ToString("00"));}
                string state=JsonUtility.ToJson(s.State);long before=s.Tick;float elapsed=c.Elapsed,remaining=c.Needle.Remaining,cooldown=c.Heart.Cooldown;var health=c.Enemies.Select(e=>e.Health).ToArray();
                for(int i=0;i<100;i++)h.Presentation.Tick(0);Assert.AreEqual(state,JsonUtility.ToJson(s.State));Assert.AreEqual(before,s.Tick);Assert.AreEqual(elapsed,c.Elapsed);Assert.AreEqual(remaining,c.Needle.Remaining);Assert.AreEqual(cooldown,c.Heart.Cooldown);CollectionAssert.AreEqual(health,c.Enemies.Select(e=>e.Health));
                yield return DistrictPresentationTests.Capture(h,output,"acciones-gameview");h.Session.SetPaused(false);
                File.WriteAllText(output+"/result.json",JsonUtility.ToJson(new Report{kind=kind.ToString(),frames=frames.ToArray()},true));h.ReleaseForReview();Time.timeScale=scale;yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();h=null;using(var stream=new FileStream(Path.Combine(profile,"writer.lock"),FileMode.Open,FileAccess.ReadWrite,FileShare.None)){}
            }finally{if(h)h.ReleaseForReview();Time.timeScale=scale;AudioListener.volume=vol;R01Host.FixtureOverride=null;SessionState.SetBool(ActorReview.Key,old);SessionState.SetBool(ExpansionReview.Key,exp);SessionState.SetBool(PatioReview.Key,patio);SessionState.SetBool(DistrictReview.Key,district);}
        }
        internal static void Capture(R01Host h,string output,string name)
        {
            var rt=new RenderTexture(1000,600,24);var old=RenderTexture.active;var target=h.View.targetTexture;var t=new Texture2D(1000,600,TextureFormat.RGB24,false);
            try{h.View.targetTexture=rt;h.View.Render();RenderTexture.active=rt;t.ReadPixels(new Rect(0,0,1000,600),0,0);t.Apply();File.WriteAllBytes(output+"/"+name+".png",t.EncodeToPNG());}
            finally{h.View.targetTexture=target;RenderTexture.active=old;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(t);}
            File.WriteAllText(output+"/"+name+".json",JsonUtility.ToJson(new Shot{utc=DateTime.UtcNow.ToString("O"),frame=h.Presentation.ActorFrame,direction=h.Presentation.ActorDirection,tick=h.Session.Tick,elapsed=h.Session.Combat.Elapsed,needle=h.Session.Combat.Needle.Phase.ToString(),heart=h.Session.Combat.Heart.Location.ToString()},true));
        }
        [Serializable] sealed class Shot {public string utc,needle,heart;public string source="Real integrated presentation Camera.Render, excludes OnGUI; directed synthetic scenario with ordinary FrameInput";public int frame,direction;public long tick;public float elapsed;}
        [Serializable] sealed class Report {public bool passed=true,human=false,audioMuted=true,realActions=true,positionAndClocksPreserved=true;public string kind;public int[] frames;}
    }
}


