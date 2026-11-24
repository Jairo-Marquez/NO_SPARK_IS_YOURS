using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Unity;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class IntegrationPresentationTests:ReviewTestScope
    {
        [TearDown] public void ClearEdition()=>SessionState.SetBool(IntegrationReview.Key,false);
        [UnityTest] public IEnumerator Campana()=>Pair(WorldGraph.FoundryMain,"guardian-campana");
        [UnityTest] public IEnumerator Bomba()=>Pair(WorldGraph.Pump,"guardian-bomba");
        [UnityTest] public IEnumerator Mapa()=>Pair(StableIds.Bank,"map");
        [UnityTest] public IEnumerator Patio()=>Pair(StableIds.Bank,"integracion");
        [UnityTest] public IEnumerator Lavadero()=>Pair(StableIds.Beyond,"integracion");
        [UnityTest] public IEnumerator Fundicion()=>Pair(WorldGraph.FoundryOvens,"integracion");
        [UnityTest] public IEnumerator Vivero()=>Pair(WorldGraph.Beds,"integracion");
        [UnityTest] public IEnumerator Embalse()=>Pair(WorldGraph.Pump,"integracion");
        [UnityTest] public IEnumerator TesaStates()=>Pair(StableIds.Bank,"tesa",true);
        [UnityTest] public IEnumerator JunStates()=>Pair(WorldGraph.Delivery,"jun",true);
        internal static IEnumerator Pair(string space,string label,bool states=false)
        {
            bool old=AtmosphereReview.Selected,oldActor=ActorReview.Selected,patio=PatioReview.Selected,dis=DistrictReview.Selected,exp=ExpansionReview.Selected,reduce=ReviewProfiles.ReducedMotion;float time=Time.timeScale,volume=AudioListener.volume;R01Host h=null;
            string output="D:/Unity/OperacionTrama/T06_5/evidencias/pair-"+label+"-"+space+"-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);
            var measures=new List<Measure>();
            try{
                foreach(int stage in states?new[]{0,1,2,3}:new[]{1}){
                    var d=PatioPresentationTests.Snapshot(stage==3?2:stage==0?0:1);if(stage==2)d=PatioPresentationTests.Snapshot(2);if(stage==3)ExpansionContractTests.Service(d,WorldGraph.Irrigation);
                    if(WorldGraph.ExpansionSpace(space)&&stage==0)d=ExpansionContractTests.Heated(space);
                    if(label.StartsWith("guardian",StringComparison.Ordinal)&&space==WorldGraph.FoundryMain){d.Restorations=d.Restorations.Where(x=>x!=WorldGraph.Heat&&x!=WorldGraph.TesaRepair).ToArray();d.UnlockedRoutes=d.UnlockedRoutes.Where(x=>x!=WorldGraph.FoundryShortcut).ToArray();d.ClearedSpaces=d.ClearedSpaces.Where(x=>x!=WorldGraph.FoundryMain).ToArray();}
                    d.Temporary.Space=d.Checkpoint=space;d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,space);Assert.IsTrue(d.Valid());
                    string profile=Path.Combine(FixtureRepository.AllowedRoot,"actors-pair-"+Guid.NewGuid().ToString("N"));using(var repo=new FixtureRepository(profile))repo.Commit(d,0);
                    SessionState.SetBool(ExpansionReview.Key,true);SessionState.SetBool(IntegrationReview.Key,false);SessionState.SetBool(PatioReview.Key,false);SessionState.SetBool(DistrictReview.Key,false);SessionState.SetBool(ActorReview.Key,false);SessionState.SetBool(AtmosphereReview.Key,false);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=profile;
                    yield return new EnterPlayMode(false);h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"no host");h.enabled=false;h.Input.Map.Disable();h.Session.SetPaused(false);Time.timeScale=0;AudioListener.volume=0;
                    string solids=string.Join("|",h.GetComponentsInChildren<BoxCollider2D>().Select(x=>x.name+x.transform.position+x.size+x.transform.lossyScale+x.enabled).OrderBy(x=>x));
                    string state=JsonUtility.ToJson(h.Session.State);long tick=h.Session.Tick;var pos=h.Session.Combat.Player.Position;
                    for(int branch=0;branch<2;branch++){
                        SessionState.SetBool(IntegrationReview.Key,branch==1);
                        if(branch==1){
                            // Audio review choice is immutable per presentation. Reconstruct only the view over the same frozen authority.
                            h.Presentation.Dispose();yield return null;
                            var white=(Sprite)typeof(R01Host).GetField("sprite",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(h);
                            var material=(Material)typeof(R01Host).GetField("material",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(h);
                            var replacement=new R04Presentation(h,white,material);typeof(R01Host).GetProperty("Presentation").SetValue(h,replacement);
                        }else h.Presentation.Rebuild();
                        yield return null;h.Presentation.Tick(1);if(label=="map")typeof(R04Presentation).GetMethod("SetMap",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(h.Presentation,new object[]{true});
                        Assert.AreEqual(branch==1,h.Presentation.ActorsActive);Assert.AreEqual(branch==1,h.Presentation.Integrated);Assert.AreEqual(branch==1,h.Presentation.Audio.Atmospheric);File.WriteAllText(output+"/s"+stage+"-branch"+branch+"-audio.json",JsonUtility.ToJson(h.Presentation.Audio.AtmosphereSnapshot(),true));Assert.AreEqual(solids,string.Join("|",h.GetComponentsInChildren<BoxCollider2D>().Select(x=>x.name+x.transform.position+x.size+x.transform.lossyScale+x.enabled).OrderBy(x=>x)));
                        var body=h.GetComponentsInChildren<SpriteRenderer>().First(x=>x.name=="Protagonista · píxel nativo");Assert.AreEqual(Vector3.one,body.transform.localScale);Assert.AreEqual(48,body.sprite.pixelsPerUnit);Assert.AreEqual(new Vector2(.5f,.22f),body.sprite.pivot/body.sprite.rect.size);
                        var watch=System.Diagnostics.Stopwatch.StartNew();for(int i=0;i<100;i++)h.Presentation.Tick(0);watch.Stop();var sprites=h.GetComponentsInChildren<SpriteRenderer>();measures.Add(new Measure{stage=stage,branch=branch,audioSources=h.GetComponentsInChildren<AudioSource>().Length,activeSources=h.GetComponentsInChildren<AudioSource>().Count(x=>x.isPlaying),sourceClipBytes=h.GetComponentsInChildren<AudioSource>().Where(x=>x.clip).Select(x=>x.clip).Distinct().Sum(x=>UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(x)),allEditorAudioClips=Resources.FindObjectsOfTypeAll<AudioClip>().Length,sprites=sprites.Length,textureBytes=sprites.Where(x=>x.sprite).Select(x=>x.sprite.texture).Distinct().Sum(x=>UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(x)),tick100Ms=watch.Elapsed.TotalMilliseconds});
                        foreach(bool mode in new[]{false,true}){
                            ReviewProfiles.ReducedMotion=mode;h.Presentation.Tick(0);h.Session.SetPaused(false);yield return DistrictPresentationTests.Capture(h,output,"s"+stage+"-"+(branch==0?"referencia":"t065")+(mode?"-reducido":"-normal"));h.Session.SetPaused(false);
                            Assert.AreEqual(state,JsonUtility.ToJson(h.Session.State));Assert.AreEqual(tick,h.Session.Tick);Assert.AreEqual(pos,h.Session.Combat.Player.Position);
                        }
                    }
                    h.ReleaseForReview();Time.timeScale=time;yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();h=null;using(var stream=new FileStream(Path.Combine(profile,"writer.lock"),FileMode.Open,FileAccess.ReadWrite,FileShare.None)){}
                }
                File.WriteAllText(output+"/result.json",JsonUtility.ToJson(new Report{space=space,label=label,measures=measures.ToArray()},true));
            }finally{SessionState.SetBool(IntegrationReview.Key,false);if(h)h.ReleaseForReview();Time.timeScale=time;AudioListener.volume=volume;R01Host.FixtureOverride=null;ReviewProfiles.ReducedMotion=reduce;SessionState.SetBool(ActorReview.Key,oldActor);SessionState.SetBool(AtmosphereReview.Key,old);SessionState.SetBool(DistrictReview.Key,dis);SessionState.SetBool(PatioReview.Key,patio);SessionState.SetBool(ExpansionReview.Key,exp);}
        }
        [Serializable] sealed class Measure {public int stage,branch,sprites,audioSources,activeSources,allEditorAudioClips;public long textureBytes,sourceClipBytes;public double tick100Ms;}
        [Serializable] sealed class Report {public string space,label;public bool passed=true,preparedFixture=true,human=false,audioMuted=true,geometryScalePivotsPreserved=true,presentationDoesNotMutateSession=true;public Measure[] measures;}
    }
}
