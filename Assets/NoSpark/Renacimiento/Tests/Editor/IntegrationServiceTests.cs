using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Unity;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class IntegrationServiceTests:ReviewTestScope
    {
        [TearDown] public void ClearEdition()=>SessionState.SetBool(IntegrationReview.Key,false);
        [UnityTest] public IEnumerator HeatConfirmedCue()=>Run(3);
        [UnityTest] public IEnumerator RejectedBeforeWater()=>Run(0);
        [UnityTest] public IEnumerator IrrigationConfirmedAndReopen()=>Run(1);
        [UnityTest] public IEnumerator WriteFailureNoCelebration()=>Run(2);
        static IEnumerator Run(int mode)
        {
            R01Host h=null;FixtureRepository live=null;float scale=Time.timeScale;string space=mode==3?WorldGraph.FoundryMain:WorldGraph.Head;var d=mode==0||mode==3?ExpansionContractTests.Heated(space):PatioPresentationTests.Snapshot(2);
            if(mode==3){d.Restorations=d.Restorations.Where(x=>x!=WorldGraph.Heat&&x!=WorldGraph.TesaRepair).ToArray();d.UnlockedRoutes=d.UnlockedRoutes.Where(x=>x!=WorldGraph.FoundryShortcut).ToArray();}
            d.Temporary.Space=d.Checkpoint=space;d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,space);d.ClearedSpaces=WorldGraph.Add(d.ClearedSpaces,space);
            string output="D:/Unity/OperacionTrama/T06_5/evidencias/service-"+mode+"-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);string profile=Path.Combine(FixtureRepository.AllowedRoot,"atmosphere-service-"+Guid.NewGuid().ToString("N"));using(var r=new FixtureRepository(profile))r.Commit(d,0);
            try{
                SessionState.SetBool(IntegrationReview.Key,true);SessionState.SetBool(AtmosphereReview.Key,true);SessionState.SetBool(ActorReview.Key,true);SessionState.SetBool(DistrictReview.Key,true);SessionState.SetBool(PatioReview.Key,true);SessionState.SetBool(ExpansionReview.Key,true);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=profile;yield return new EnterPlayMode(false);
                h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"");h.enabled=false;h.Input.Map.Disable();h.Session.SetPaused(false);Time.timeScale=0;var s=h.Session;var c=s.Combat;
                Action<FrameInput> step=f=>{Assert.IsFalse(s.Paused);s.Step(.02f,f);h.SendMessage("Paint");h.Presentation.Tick(0);};
                int budget=1000;V goal=c.BellowsPosition+new V(-.5f,0);while(V.Distance(c.Player.Position,goal)>.12f&&budget-->0)step(new FrameInput{Move=(goal-c.Player.Position).normalized});Assert.Greater(budget,0);
                step(new FrameInput{Transfer=true,Receiver="Fuelle"});for(int i=0;i<15;i++)step(default);Assert.AreSame(c.Bellows,c.Heart.Host);step(new FrameInput{Order=true});
                live=(FixtureRepository)typeof(GameSession).GetField("repository",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(s);if(mode==2)live.Fault=StorageFault.BeforeReplace;
                for(int i=0;i<120;i++)step(default);
                Assert.AreEqual(mode==1,s.State.Irrigated);Assert.AreEqual(mode==1||mode==3?1:0,h.Presentation.AtmosphereCelebrations);Assert.AreEqual(mode==1||mode==3?1:0,h.Presentation.Audio.AtmosphereEvents.Count(x=>x.played&&x.clip==(mode==3?"restore_calor":"restore_riego")));if(mode==3)Assert.IsTrue(s.State.HeatRestored);
                if(mode==2){Assert.IsNotEmpty(s.Error);Assert.IsFalse(live.Load().Irrigated);}File.WriteAllText(output+"/audio.json",JsonUtility.ToJson(h.Presentation.Audio.AtmosphereSnapshot(),true));
                live.Fault=StorageFault.None;live=null;h.ReleaseForReview();Time.timeScale=scale;yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();h=null;
                if(mode==1){EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=profile;yield return new EnterPlayMode(false);h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready);h.enabled=false;h.Session.SetPaused(false);h.Presentation.Tick(0);Assert.IsTrue(h.Session.State.Irrigated);Assert.AreEqual(0,h.Presentation.AtmosphereCelebrations);Assert.AreEqual("mus_vivero_riego",h.Presentation.Audio.AtmosphereMusicId);Assert.IsFalse(h.Presentation.Audio.AtmosphereEvents.Any(x=>x.clip=="restore_riego"));h.ReleaseForReview();yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();h=null;}
                using(var l=new FileStream(Path.Combine(profile,"writer.lock"),FileMode.Open,FileAccess.ReadWrite,FileShare.None)){}File.WriteAllText(output+"/result.json","{\"passed\":true,\"mode\":"+mode+",\"realFrameInput\":true,\"preparedFixture\":true,\"human\":false,\"faultInjectionOnlyOwnSyntheticRepository\":"+(mode==2?"true":"false")+"}");
            }finally{if(live!=null)live.Fault=StorageFault.None;if(h)h.ReleaseForReview();Time.timeScale=scale;R01Host.FixtureOverride=null;SessionState.SetBool(IntegrationReview.Key,false);SessionState.SetBool(AtmosphereReview.Key,false);SessionState.SetBool(ActorReview.Key,false);SessionState.SetBool(DistrictReview.Key,false);SessionState.SetBool(PatioReview.Key,false);SessionState.SetBool(ExpansionReview.Key,false);}
        }
    }
}
