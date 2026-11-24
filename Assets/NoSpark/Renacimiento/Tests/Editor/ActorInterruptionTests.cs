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
    public sealed class ActorInterruptionTests:ReviewTestScope
    {
        [UnityTest] public IEnumerator EightRealViewsAndInterruption()=>Actions(NeedleKind.Close);
        static IEnumerator Actions(NeedleKind kind)
        {
            bool old=ActorReview.Selected,exp=ExpansionReview.Selected,patio=PatioReview.Selected,district=DistrictReview.Selected;R01Host h=null;float scale=Time.timeScale,vol=AudioListener.volume;
            string output="D:/Unity/OperacionTrama/T06_3/evidencias/actions-interruption-"+kind+"-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);
            string profile=Path.Combine(FixtureRepository.AllowedRoot,"actors-actions-"+Guid.NewGuid().ToString("N"));var d=new SaveData{Content=WorldGraph.ExpansionContent};d.Temporary.Space=d.Checkpoint=StableIds.Encounter;d.Equipment.Needle=(int)kind;using(var r=new FixtureRepository(profile))r.Commit(d,0);
            try{
                SessionState.SetBool(ActorReview.Key,true);SessionState.SetBool(ExpansionReview.Key,true);SessionState.SetBool(PatioReview.Key,true);SessionState.SetBool(DistrictReview.Key,true);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=profile;
                yield return new EnterPlayMode(false);h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"no host");h.enabled=false;Assert.IsTrue(h.Presentation.ActorsActive);h.Input.Map.Disable();h.Session.SetPaused(false);Time.timeScale=0;AudioListener.volume=0;
                var s=h.Session;var c=s.Combat;var frames=new HashSet<int>();
                Action<FrameInput> step=f=>{Assert.IsFalse(s.Paused);long tick=s.Tick;s.Step(.02f,f);Assert.Greater(s.Tick,tick);h.SendMessage("Paint");h.Presentation.Tick(0);frames.Add(h.Presentation.ActorFrame);Assert.AreEqual(UnityPhysics.ToUnity(c.Player.Position),(Vector2)h.GetComponentsInChildren<SpriteRenderer>().First(x=>x.name=="Protagonista · píxel nativo").transform.position);};
                for(int i=0;i<8;i++){
                    V direction=V.Rotate(new V(0,-1),i*45);step(new FrameInput{Move=direction,Aim=-direction});Assert.AreEqual(i,h.Presentation.ActorDirection);Capture(h,output,"orientacion-"+i);
                }
                bool observed=false;int budget=1800;
                while(!observed&&budget-->0){
                    var target=c.Enemies.First(x=>x.Alive&&!x.Shooter);V delta=target.Position-c.Player.Position;
                    bool pulse=(target.AttackState==1||target.AttackState==2)&&delta.magnitude<1.6f&&c.Heart.Cooldown<=0;
                    step(new FrameInput{Move=delta.magnitude>1.2f?delta.normalized:V.zero,Aim=delta,Pulse=pulse});
                    var sprites=h.GetComponentsInChildren<SpriteRenderer>();observed=sprites.Any(x=>x.sprite&&x.sprite.name.EndsWith("/5")&&x.sprite.name.StartsWith("cerrador/"));
                    if(observed)Capture(h,output,"interrupcion-real");Assert.IsFalse(s.Defeated);
                }
                Assert.IsTrue(observed,"No actual interruption projected within bounded input scenario");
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


