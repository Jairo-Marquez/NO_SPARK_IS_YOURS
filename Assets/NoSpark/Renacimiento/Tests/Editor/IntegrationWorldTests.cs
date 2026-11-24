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
    public sealed class IntegrationWorldTests:ReviewTestScope
    {
        [TearDown] public void ClearEdition()=>SessionState.SetBool(IntegrationReview.Key,false);
        [UnityTest] public IEnumerator HeartMachinesAndCancellation()=>Run(true);
        [UnityTest] public IEnumerator NaturalDamageAndDefeat()=>Run(false);
        static IEnumerator Run(bool machines)
        {
            bool atmosphere=AtmosphereReview.Selected,actor=ActorReview.Selected,exp=ExpansionReview.Selected,patio=PatioReview.Selected,district=DistrictReview.Selected,reduce=ReviewProfiles.ReducedMotion;float scale=Time.timeScale,volume=AudioListener.volume;R01Host h=null;
            string output="D:/Unity/OperacionTrama/T06_5/evidencias/world-"+(machines?"maquinas":"dano")+"-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);
            var data=machines?ExpansionContractTests.Heated(WorldGraph.Head):new SaveData{Content=WorldGraph.ExpansionContent};
            if(machines)data.ClearedSpaces=WorldGraph.Add(data.ClearedSpaces,WorldGraph.Head);else{data.Temporary.Space=data.Checkpoint=StableIds.Encounter;data.Temporary.Integrity=20;}
            string path=Path.Combine(FixtureRepository.AllowedRoot,"actors-world-"+Guid.NewGuid().ToString("N"));using(var repo=new FixtureRepository(path))repo.Commit(data,0);
            try{
                SessionState.SetBool(IntegrationReview.Key,true);SessionState.SetBool(AtmosphereReview.Key,true);SessionState.SetBool(ActorReview.Key,true);SessionState.SetBool(ExpansionReview.Key,true);SessionState.SetBool(PatioReview.Key,true);SessionState.SetBool(DistrictReview.Key,true);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=path;yield return new EnterPlayMode(false);
                h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"no host");h.enabled=false;h.Input.Map.Disable();h.Session.SetPaused(false);Time.timeScale=0;AudioListener.volume=0;var s=h.Session;var c=s.Combat;
                Action<FrameInput> step=f=>{Assert.IsFalse(s.Paused);s.Step(.02f,f);h.SendMessage("Paint");h.Presentation.Tick(0);};
                Action<float> wait=seconds=>{for(int i=0;i<Mathf.CeilToInt(seconds/.02f);i++)step(default);};
                Action<V> move=goal=>{int limit=1000;while(V.Distance(c.Player.Position,goal)>.12f&&limit-->0)step(new FrameInput{Move=(goal-c.Player.Position).normalized,Aim=V.right});Assert.Greater(limit,0,"Directed movement blocked");};
                if(machines){
                    move(c.BellowsPosition+new V(-.5f,0));step(new FrameInput{Transfer=true,Receiver="Fuelle"});Assert.AreEqual(HeartLocation.ToReceiver,c.Heart.Location);Assert.AreEqual(12,h.Presentation.ActorFrame);ActorActionTests.Capture(h,output,"01-prestamo");
                    wait(.26f);Assert.AreSame(c.Bellows,c.Heart.Host);Assert.AreEqual(1,h.Presentation.ActorBellowsFrame);step(new FrameInput{Order=true});Assert.AreEqual(WorkPhase.Warning,c.Bellows.Phase);Assert.AreEqual(2,h.Presentation.ActorBellowsFrame);ActorActionTests.Capture(h,output,"02-aviso");
                    wait(.36f);Assert.AreEqual(WorkPhase.Working,c.Bellows.Phase);Assert.AreEqual(3,h.Presentation.ActorBellowsFrame);Assert.IsTrue(h.Presentation.Audio.Work.clip&&h.Presentation.Audio.Work.clip.name=="work_fuelle");ActorActionTests.Capture(h,output,"03-trabajo");
                    for(int i=0;i<12;i++){step(default);ActorActionTests.Capture(h,output,"secuencia-"+i.ToString("00"));}
                    step(new FrameInput{Recover=true});Assert.AreEqual(HeartLocation.ToFrame,c.Heart.Location);Assert.AreEqual(WorkPhase.Ready,c.Bellows.Phase);Assert.AreEqual(13,h.Presentation.ActorFrame);Assert.IsNull(h.Presentation.Audio.Work.clip);ActorActionTests.Capture(h,output,"04-retorno-cancela");wait(2.2f);Assert.AreEqual(HeartLocation.Frame,c.Heart.Location);
                    move(c.CartPosition+new V(-.8f,0));step(new FrameInput{Transfer=true,Receiver="Carro"});wait(.26f);Assert.AreSame(c.Cart,c.Heart.Host);
                    // Position the player by ordinary input ahead of the parked cart; physics then causes a real block.
                    move(new V(.8f,c.RailB.y));move(c.RailB);step(new FrameInput{Order=true});wait(.3f);Assert.Greater(c.Cart.Position,0);ActorActionTests.Capture(h,output,"05-carro-mueve");wait(2.5f);Assert.AreEqual(WorkPhase.Blocked,c.Cart.Phase);Assert.AreEqual(3,h.Presentation.ActorCartFrame);Assert.IsFalse(h.GetComponentsInChildren<AudioSource>().Any(x=>x.clip&&x.clip.name=="work_carro"));ActorActionTests.Capture(h,output,"06-carro-bloqueado");
                    var cart=h.GetComponentsInChildren<SpriteRenderer>().First(x=>x.name=="Carro de cobertura");Assert.AreEqual(UnityPhysics.ToUnity(c.CartPosition),(Vector2)cart.transform.position);
                    step(new FrameInput{Recover=true});wait(.26f);Assert.AreEqual(HeartLocation.Frame,c.Heart.Location);Assert.AreEqual(WorkPhase.Ready,c.Cart.Phase);
                }else{
                    bool damaged=false;int budget=8000;
                    while(!s.Defeated&&budget-->0){var target=c.Enemies.First(e=>e.Alive);step(new FrameInput{Move=(target.Position-c.Player.Position).normalized,Aim=V.right});if(c.Integrity.Value<20&&!s.Defeated&&!damaged){Assert.AreEqual(14,h.Presentation.ActorFrame);ActorActionTests.Capture(h,output,"01-dano-real");damaged=true;}}
                    Assert.IsTrue(damaged);Assert.IsTrue(s.Defeated);Assert.AreEqual(15,h.Presentation.ActorFrame);ActorActionTests.Capture(h,output,"02-derrota-real");
                }
                foreach(bool mode in new[]{false,true}){ReviewProfiles.ReducedMotion=mode;h.Presentation.Tick(0);h.Session.SetPaused(false);yield return DistrictPresentationTests.Capture(h,output,mode?"reducido-gameview":"normal-gameview");h.Session.SetPaused(false);}
                File.WriteAllText(output+"/audio.json",JsonUtility.ToJson(h.Presentation.Audio.AtmosphereSnapshot(),true));File.WriteAllText(output+"/result.json","{\"passed\":true,\"realFrameInput\":true,\"audioMuted\":true,\"human\":false,\"preparedFixture\":true,\"noDamageOrProgressAPI\":true}");
                h.ReleaseForReview();Time.timeScale=scale;yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();h=null;using(var stream=new FileStream(Path.Combine(path,"writer.lock"),FileMode.Open,FileAccess.ReadWrite,FileShare.None)){}
            }finally{if(h)h.ReleaseForReview();R01Host.FixtureOverride=null;Time.timeScale=scale;AudioListener.volume=volume;ReviewProfiles.ReducedMotion=reduce;SessionState.SetBool(AtmosphereReview.Key,atmosphere);SessionState.SetBool(ActorReview.Key,actor);SessionState.SetBool(ExpansionReview.Key,exp);SessionState.SetBool(PatioReview.Key,patio);SessionState.SetBool(DistrictReview.Key,district);}
        }
    }
}
