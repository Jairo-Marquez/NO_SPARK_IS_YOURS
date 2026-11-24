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
    public sealed class ActorEnemyPresentationTests:ReviewTestScope
    {
        [UnityTest] public IEnumerator CloserShuttle()=>ActorPresentationTests.Pair(WorldGraph.Beds,"amenaza-bancales");
        [UnityTest] public IEnumerator Porter()=>ActorPresentationTests.Pair(WorldGraph.Gates,"amenaza-portero");
        [UnityTest] public IEnumerator Marker()=>ActorPresentationTests.Pair(WorldGraph.Head,"amenaza-marcador");
    }
    public sealed class ActorGuardianPresentationTests:ReviewTestScope
    {
        [UnityTest] public IEnumerator Campana()=>ActorPresentationTests.Pair(WorldGraph.FoundryMain,"guardian-campana");
        [UnityTest] public IEnumerator Bomba()=>ActorPresentationTests.Pair(WorldGraph.Pump,"guardian-bomba");
    }
    public sealed class ActorSilhouetteTests:ReviewTestScope
    {
        [UnityTest] public IEnumerator Patio()=>ActorPresentationTests.Pair(StableIds.Bank,"silueta");
        [UnityTest] public IEnumerator Lavadero()=>ActorPresentationTests.Pair(StableIds.Beyond,"silueta");
        [UnityTest] public IEnumerator Fundicion()=>ActorPresentationTests.Pair(WorldGraph.FoundryOvens,"silueta");
        [UnityTest] public IEnumerator Vivero()=>ActorPresentationTests.Pair(WorldGraph.Beds,"silueta");
        [UnityTest] public IEnumerator Embalse()=>ActorPresentationTests.Pair(WorldGraph.Pump,"silueta");
    }
    public sealed class ActorPresentationTests:ReviewTestScope
    {
        [UnityTest] public IEnumerator TesaStates()=>Pair(StableIds.Bank,"tesa",true);
        [UnityTest] public IEnumerator JunStates()=>Pair(WorldGraph.Delivery,"jun",true);
        internal static IEnumerator Pair(string space,string label,bool states=false)
        {
            bool old=ActorReview.Selected,patio=PatioReview.Selected,dis=DistrictReview.Selected,exp=ExpansionReview.Selected,reduce=ReviewProfiles.ReducedMotion;float time=Time.timeScale,volume=AudioListener.volume;R01Host h=null;
            string output="D:/Unity/OperacionTrama/T06_3/evidencias/pair-"+label+"-"+space+"-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);
            var measures=new List<Measure>();
            try{
                foreach(int stage in states?new[]{0,1,2,3}:new[]{1}){
                    var d=PatioPresentationTests.Snapshot(stage==3?2:stage==0?0:1);if(stage==2)d=PatioPresentationTests.Snapshot(2);if(stage==3)ExpansionContractTests.Service(d,WorldGraph.Irrigation);
                    if(WorldGraph.ExpansionSpace(space)&&stage==0)d=ExpansionContractTests.Heated(space);
                    if(label.StartsWith("guardian",StringComparison.Ordinal)&&space==WorldGraph.FoundryMain){d.Restorations=d.Restorations.Where(x=>x!=WorldGraph.Heat&&x!=WorldGraph.TesaRepair).ToArray();d.UnlockedRoutes=d.UnlockedRoutes.Where(x=>x!=WorldGraph.FoundryShortcut).ToArray();d.ClearedSpaces=d.ClearedSpaces.Where(x=>x!=WorldGraph.FoundryMain).ToArray();}
                    d.Temporary.Space=d.Checkpoint=space;d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,space);Assert.IsTrue(d.Valid());
                    string profile=Path.Combine(FixtureRepository.AllowedRoot,"actors-pair-"+Guid.NewGuid().ToString("N"));using(var repo=new FixtureRepository(profile))repo.Commit(d,0);
                    SessionState.SetBool(ExpansionReview.Key,true);SessionState.SetBool(PatioReview.Key,true);SessionState.SetBool(DistrictReview.Key,true);SessionState.SetBool(ActorReview.Key,false);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=profile;
                    yield return new EnterPlayMode(false);h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"no host");h.enabled=false;h.Input.Map.Disable();h.Session.SetPaused(false);Time.timeScale=0;AudioListener.volume=0;
                    string solids=string.Join("|",h.GetComponentsInChildren<BoxCollider2D>().Select(x=>x.name+x.transform.position+x.size+x.transform.lossyScale+x.enabled).OrderBy(x=>x));
                    string state=JsonUtility.ToJson(h.Session.State);long tick=h.Session.Tick;var pos=h.Session.Combat.Player.Position;
                    for(int branch=0;branch<2;branch++){
                        SessionState.SetBool(ActorReview.Key,branch==1);h.Presentation.Rebuild();yield return null;h.Presentation.Tick(1);
                        Assert.AreEqual(branch==1,h.Presentation.ActorsActive);Assert.AreEqual(solids,string.Join("|",h.GetComponentsInChildren<BoxCollider2D>().Select(x=>x.name+x.transform.position+x.size+x.transform.lossyScale+x.enabled).OrderBy(x=>x)));
                        var body=h.GetComponentsInChildren<SpriteRenderer>().First(x=>x.name=="Protagonista · píxel nativo");Assert.AreEqual(Vector3.one,body.transform.localScale);Assert.AreEqual(48,body.sprite.pixelsPerUnit);Assert.AreEqual(new Vector2(.5f,.22f),body.sprite.pivot/body.sprite.rect.size);
                        var watch=System.Diagnostics.Stopwatch.StartNew();for(int i=0;i<100;i++)h.Presentation.Tick(0);watch.Stop();var sprites=h.GetComponentsInChildren<SpriteRenderer>();measures.Add(new Measure{stage=stage,branch=branch,sprites=sprites.Length,textureBytes=sprites.Where(x=>x.sprite).Select(x=>x.sprite.texture).Distinct().Sum(x=>UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(x)),tick100Ms=watch.Elapsed.TotalMilliseconds});
                        foreach(bool mode in new[]{false,true}){
                            ReviewProfiles.ReducedMotion=mode;h.Presentation.Tick(0);h.Session.SetPaused(false);yield return DistrictPresentationTests.Capture(h,output,"s"+stage+"-"+(branch==0?"referencia":"t063")+(mode?"-reducido":"-normal"));h.Session.SetPaused(false);
                            Assert.AreEqual(state,JsonUtility.ToJson(h.Session.State));Assert.AreEqual(tick,h.Session.Tick);Assert.AreEqual(pos,h.Session.Combat.Player.Position);
                        }
                    }
                    h.ReleaseForReview();Time.timeScale=time;yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();h=null;using(var stream=new FileStream(Path.Combine(profile,"writer.lock"),FileMode.Open,FileAccess.ReadWrite,FileShare.None)){}
                }
                File.WriteAllText(output+"/result.json",JsonUtility.ToJson(new Report{space=space,label=label,measures=measures.ToArray()},true));
            }finally{if(h)h.ReleaseForReview();Time.timeScale=time;AudioListener.volume=volume;R01Host.FixtureOverride=null;ReviewProfiles.ReducedMotion=reduce;SessionState.SetBool(ActorReview.Key,old);SessionState.SetBool(DistrictReview.Key,dis);SessionState.SetBool(PatioReview.Key,patio);SessionState.SetBool(ExpansionReview.Key,exp);}
        }
        [Serializable] sealed class Measure {public int stage,branch,sprites;public long textureBytes;public double tick100Ms;}
        [Serializable] sealed class Report {public string space,label;public bool passed=true,preparedFixture=true,human=false,audioMuted=true,geometryScalePivotsPreserved=true,presentationDoesNotMutateSession=true;public Measure[] measures;}
    }
}
