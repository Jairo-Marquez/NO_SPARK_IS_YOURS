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
    public sealed class EvolutionDoorTests:ReviewTestScope
    {
        [UnityTest] public IEnumerator ContextOnlyNearDoorWithBothModesAndResolutions(){
            string output="D:/Unity/OperacionEvolucion/E07/evidencias/puertas-c02-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);
            string fixture=Path.Combine(FixtureRepository.AllowedRoot,"evolution-doors-"+Guid.NewGuid().ToString("N"));
            using(var r=new FixtureRepository(fixture))r.Commit(new SaveData{Content=WorldGraph.EvolutionContent},0);
            R01Host h=null;float time=Time.timeScale,volume=AudioListener.volume;bool reduced=ReviewProfiles.ReducedMotion;
            try{
                SessionState.SetBool(EvolutionReview.Key,true);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=fixture;
                yield return new EnterPlayMode(false);h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"");h.enabled=false;h.Input.Map.Disable();h.Session.SetPaused(false);Time.timeScale=0;AudioListener.volume=0;
                string before=JsonUtility.ToJson(h.Session.State);long tick=h.Session.Tick;
                foreach(bool mode in new[]{false,true}){
                    ReviewProfiles.ReducedMotion=mode;
                    h.Session.Combat.Player.Position=new V(0,0);h.SendMessage("Paint");h.Presentation.Tick(0);
                    Assert.AreEqual("",R04Presentation.DoorContext(h.Session));yield return DistrictPresentationTests.Capture(h,output,mode?"lejos-reducido":"lejos-normal");h.Session.SetPaused(false);
                    foreach(var edge in h.Session.Connections)if(edge.From==StableIds.Bank&&!ExplorationMapView.Hidden(edge,h.Session)){
                        h.Session.Combat.Player.Position=edge.Door;h.SendMessage("Paint");h.Presentation.Tick(0);
                        string hint=R04Presentation.DoorContext(h.Session);Assert.IsNotEmpty(hint);StringAssert.Contains(h.Session.RouteOpen(edge)?"cruzar":"Cerrado:",hint);
                        yield return DistrictPresentationTests.Capture(h,output,edge.Id+(mode?"-reducido":"-normal"));h.Session.SetPaused(false);
                    }
                    Assert.AreEqual(before,JsonUtility.ToJson(h.Session.State));Assert.AreEqual(tick,h.Session.Tick);
                }
                File.WriteAllText(output+"/result.json","{\"passed\":true,\"preparedFixture\":true,\"human\":false,\"domainUnchanged\":true}");
                h.ReleaseForReview();yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();h=null;
            }finally{if(h)h.ReleaseForReview();R01Host.FixtureOverride=null;SessionState.SetBool(EvolutionReview.Key,false);ReviewProfiles.ReducedMotion=reduced;Time.timeScale=time;AudioListener.volume=volume;}
        }
    }
}
