using System;
using System.IO;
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
    public sealed class PulsoRepresentativeTests:ReviewTestScope
    {
        [UnityTest] public IEnumerator Patio()=>Run(StableIds.Bank);
        [UnityTest] public IEnumerator Lavadero()=>Run(WorldGraph.Passage);
        [UnityTest] public IEnumerator Fundicion()=>Run(WorldGraph.FoundryStore);
        [UnityTest] public IEnumerator Vivero()=>Run(WorldGraph.Grafts);
        [UnityTest] public IEnumerator Embalse()=>Run(WorldGraph.Weights);
        [UnityTest] public IEnumerator Archivo()=>Run(WorldGraph.Letter);
        [UnityTest] public IEnumerator Corazon()=>Run(WorldGraph.FinalQuiet);
        static IEnumerator Run(string room){
            R01Host h=null;float time=Time.timeScale,volume=AudioListener.volume;bool reduced=ReviewProfiles.ReducedMotion;
            string output="D:/Unity/OperacionPulso/P05/evidencias/"+room+"-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);
            string fixture=Path.Combine(FixtureRepository.AllowedRoot,"pulso-representative-"+Guid.NewGuid().ToString("N"));using(var r=new FixtureRepository(fixture))r.Commit(EvolutionContractTests.Prepared(room),0);
            try{
                SessionState.SetBool(PulsoReview.Key,true);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=fixture;yield return new EnterPlayMode(false);
                h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"");h.enabled=false;h.Input.Map.Disable();h.Session.SetPaused(false);Time.timeScale=0;AudioListener.volume=0;h.SendMessage("Paint");h.Presentation.Tick(0);
                Assert.IsTrue(h.Session.Pulso&&h.Session.Combat.PulsoEnabled&&h.Presentation.PulsoArtActive);Assert.AreEqual(18,h.GetComponentsInChildren<AudioSource>().Length);Assert.GreaterOrEqual(h.Presentation.PulsoDetailCount,2);
                string before=JsonUtility.ToJson(h.Session.State);long tick=h.Session.Tick;
                foreach(bool mode in new[]{false,true}){ReviewProfiles.ReducedMotion=mode;h.Presentation.Tick(0);yield return DistrictPresentationTests.Capture(h,output,mode?"reducido":"normal");h.Session.SetPaused(false);Assert.AreEqual(before,JsonUtility.ToJson(h.Session.State));Assert.AreEqual(tick,h.Session.Tick);}
                File.WriteAllText(output+"/result.json","{\"passed\":true,\"preparedFixture\":true,\"human\":false,\"domainUnchanged\":true}");h.ReleaseForReview();yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();h=null;
            }finally{if(h)h.ReleaseForReview();R01Host.FixtureOverride=null;SessionState.SetBool(PulsoReview.Key,false);ReviewProfiles.ReducedMotion=reduced;Time.timeScale=time;AudioListener.volume=volume;}
        }
    }
}
