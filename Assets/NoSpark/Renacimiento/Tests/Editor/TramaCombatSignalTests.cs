using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class TramaCombatSignalTests:ReviewTestScope
    {
        [UnityTest] public IEnumerator RealWarningAndAudioLifecycleInSample()
        {
            bool foundry=SessionState.GetBool("NoSpark.Vinculo.V07",false),trama=SessionState.GetBool(TramaReview.Key,false);float scale=Time.timeScale;R01Host h=null;
            string output="D:/Unity/OperacionTrama/T01/evidencias/aviso-real-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);
            string profile=Path.Combine(FixtureRepository.AllowedRoot,"trama-warning-"+Guid.NewGuid().ToString("N"));
            using(var r=new FixtureRepository(profile))r.Commit(TramaPresentationTests.Snapshot(false,false),0);
            try{
                SessionState.SetBool("NoSpark.Vinculo.V07",true);SessionState.SetBool(TramaReview.Key,true);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=profile;
                yield return new EnterPlayMode(false);h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"No host");h.enabled=false;h.Input.Map.Disable();h.Session.SetPaused(false);Time.timeScale=0;
                var c=h.Session.Combat;var e=c.Enemies[0];int steps=0;
                while(e.AttackState!=1&&steps++<450)h.Session.Step(.02f,new FrameInput{Move=(e.Position-c.Player.Position).normalized,Aim=e.Position-c.Player.Position});
                Assert.AreEqual(1,e.AttackState,"Existing enemy must actually announce, not a visual-only fixture");Assert.IsFalse(c.Defeated);
                h.SendMessage("Paint");yield return null;h.Presentation.Tick(1);
                Assert.IsFalse(h.Presentation.TramaHeatVisible);Assert.IsTrue(h.Presentation.TramaSampleActive);
                bool warning=false;foreach(var audio in h.GetComponentsInChildren<AudioSource>())if(audio.clip&&audio.clip.name=="peligro")warning=true;Assert.IsTrue(warning,"Danger cue must follow real enemy.warning");
                yield return TramaPresentationTests.Capture(h,output,"trama-aviso-portero");
                int prior=h.Presentation.Audio.AcceptedCues;h.Presentation.Audio.SetPaused(true);h.Presentation.Audio.Cue("NoSpark/Renacimiento/Trama/impacto");Assert.AreEqual(prior,h.Presentation.Audio.AcceptedCues);Assert.Greater(h.Presentation.Audio.SuppressedCues,0);
                h.Presentation.Audio.SetPaused(false);h.Presentation.Audio.Context(WorldGraph.FoundryStore);Assert.AreEqual("amb_foundry",h.Presentation.Audio.Ambient.clip.name);h.Presentation.Audio.Context(WorldGraph.FoundryOvens);Assert.AreEqual("hornos",h.Presentation.Audio.Ambient.clip.name);
                File.WriteAllText(output+"/resultado.json","{\"passed\":true,\"source\":\"Prepared initial room, real FrameInput movement until enemy AttackState=1 and actual warning Fact; no enemy/health/progress mutation\",\"human\":false,\"audioPauseSuppressionAndContext\":true,\"steps\":"+steps+"}");
                h.ReleaseForReview();Time.timeScale=scale;yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();
                var editHost=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsFalse(editHost&&editHost.Ready);
            }finally{if(h)h.ReleaseForReview();Time.timeScale=scale;SessionState.SetBool("NoSpark.Vinculo.V07",foundry);SessionState.SetBool(TramaReview.Key,trama);R01Host.FixtureOverride=null;}
        }
    }
}
