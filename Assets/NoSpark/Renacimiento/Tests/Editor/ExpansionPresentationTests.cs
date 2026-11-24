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
    public sealed class ExpansionPresentationTests:ReviewTestScope
    {
        [UnityTest] public IEnumerator IrrigatedJunModesAndMap(){
            bool old=SessionState.GetBool(ExpansionReview.Key,false),foundry=SessionState.GetBool("NoSpark.Vinculo.V07",false),reduced=ReviewProfiles.ReducedMotion;R01Host h=null;float scale=Time.timeScale;
            string output="D:/Unity/OperacionTrama/ExpansionViveroEmbalse/evidencias/modes-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);
            var d=ExpansionContractTests.Heated(WorldGraph.Delivery);
            foreach(string room in new[]{WorldGraph.Gates,WorldGraph.Bridge,WorldGraph.Pump,WorldGraph.Head})d.ClearedSpaces=WorldGraph.Add(d.ClearedSpaces,room);
            foreach(string id in new[]{WorldGraph.Conduit,WorldGraph.Gate,WorldGraph.Crossing,WorldGraph.Water,WorldGraph.Irrigation})ExpansionContractTests.Service(d,id);
            d.DiscoveredSpaces=Array.ConvertAll(WorldGraph.ExpandedSpaces,s=>s.Id);Assert.IsTrue(d.Valid());
            string profile=Path.Combine(FixtureRepository.AllowedRoot,"expansion-modes-"+Guid.NewGuid().ToString("N"));using(var r=new FixtureRepository(profile))r.Commit(d,0);
            try{
                SessionState.SetBool(ExpansionReview.Key,true);SessionState.SetBool("NoSpark.Vinculo.V07",true);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=profile;yield return new EnterPlayMode(false);
                h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"No host");h.enabled=false;h.Input.Map.Disable();h.Session.SetPaused(false);Time.timeScale=0;
                foreach(var mode in new[]{false,true}){
                    ReviewProfiles.ReducedMotion=mode;yield return null;h.Session.SetPaused(false);h.Presentation.Tick(1);yield return TramaPresentationTests.Capture(h,output,mode?"reducido":"normal");h.Session.SetPaused(false);
                    var jun=Array.Find(h.GetComponentsInChildren<SpriteRenderer>(),x=>x.name=="TRAMA · Jun, cuidador de semillas");Assert.IsNotNull(jun);
                    var sprites=new System.Collections.Generic.HashSet<Sprite>();for(int i=0;i<30;i++){yield return null;h.Presentation.Tick(.15f);sprites.Add(jun.sprite);}if(mode)Assert.AreEqual(1,sprites.Count);else Assert.Greater(sprites.Count,1);
                }
                var map=typeof(R04Presentation).GetMethod("SetMap",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);map.Invoke(h.Presentation,new object[]{true});yield return TramaPresentationTests.Capture(h,output,"mapa-21");map.Invoke(h.Presentation,new object[]{false});
                Assert.IsTrue(h.Session.State.Irrigated);Assert.AreEqual(21,h.Session.Spaces.Length);Assert.AreEqual(1,UnityEngine.Object.FindObjectsByType<R01Host>(FindObjectsSortMode.None).Length);
                h.ReleaseForReview();Time.timeScale=scale;yield return new ExitPlayMode();
                File.WriteAllText(output+"/result.json","{\"passed\":true,\"preparedFixture\":true,\"human\":false,\"modesAndMap\":true,\"resolutions\":[[1350,689],[1000,600]]}");
            }finally{if(h)h.ReleaseForReview();Time.timeScale=scale;ReviewProfiles.ReducedMotion=reduced;SessionState.SetBool(ExpansionReview.Key,old);SessionState.SetBool("NoSpark.Vinculo.V07",foundry);R01Host.FixtureOverride=null;}
        }
        [UnityTest] public IEnumerator GateColliderFollowsCommittedState(){
            bool old=SessionState.GetBool(ExpansionReview.Key,false),foundry=SessionState.GetBool("NoSpark.Vinculo.V07",false);R01Host h=null;
            var d=ExpansionContractTests.Heated(WorldGraph.Gates);ExpansionContractTests.Service(d,WorldGraph.Conduit);d.ClearedSpaces=WorldGraph.Add(d.ClearedSpaces,WorldGraph.Gates);
            string profile=Path.Combine(FixtureRepository.AllowedRoot,"expansion-solid-"+Guid.NewGuid().ToString("N"));using(var r=new FixtureRepository(profile))r.Commit(d,0);
            try{
                SessionState.SetBool(ExpansionReview.Key,true);SessionState.SetBool("NoSpark.Vinculo.V07",true);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=profile;yield return new EnterPlayMode(false);
                h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"No host");h.enabled=false;h.Session.SetPaused(false);
                Transform cart=null;foreach(var tag in h.GetComponentsInChildren<SolidTag>())if(tag.name=="Carro")cart=tag.transform;var physics=new UnityPhysics(cart);
                Assert.IsTrue(physics.SolidEntry(new V(8,0),new V(11,0),.32f).HasValue);
                h.Session.Combat.Player.Position=GameSession.ExpansionControl;Assert.IsTrue(h.Session.Interact());h.Session.Combat.Player.Position=GameSession.ExpansionLatch;Assert.IsTrue(h.Session.Interact());h.Session.Step(1,default);
                Assert.IsFalse(h.Session.ExpansionBarrierClosed);Assert.IsFalse(physics.SolidEntry(new V(8,0),new V(11,0),.32f).HasValue);h.ReleaseForReview();yield return new ExitPlayMode();
            }finally{if(h)h.ReleaseForReview();SessionState.SetBool(ExpansionReview.Key,old);SessionState.SetBool("NoSpark.Vinculo.V07",foundry);R01Host.FixtureOverride=null;}
        }
    }
}
