using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Unity;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class NavigationTests:ReviewTestScope
    {
        [TearDown] public void Clear(){SessionState.SetBool(NavigationReview.Key,false);SessionState.SetBool(IntegrationReview.Key,false);}
        [Test] public void InitialDiscoveryAndSecrets()
        {
            using(var r=new FixtureRepository(Path.Combine(FixtureRepository.AllowedRoot,"new"))){r.Commit(new SaveData{Content=WorldGraph.ExpansionContent},0);using(var s=new GameSession(new TestPhysics(),r,expansion:true)){
                Assert.AreEqual(21,s.Spaces.Length);Assert.AreEqual(62,s.Connections.Length);Assert.IsTrue(ExplorationMapView.Visited(s,StableIds.Bank));Assert.IsTrue(ExplorationMapView.Known(s,StableIds.Encounter));Assert.IsFalse(ExplorationMapView.Visited(s,StableIds.Encounter));Assert.IsFalse(ExplorationMapView.Known(s,WorldGraph.Pump));
                foreach(var e in s.Connections.Where(e=>e.RequiredRoute==WorldGraph.SecretPath||e.RequiredRoute==WorldGraph.WaterPost))Assert.IsTrue(ExplorationMapView.Hidden(e,s));
                Assert.AreEqual(1,ExplorationMapView.ReturnPath(s).Count);Assert.AreEqual("Sala conocida\nsin visitar",ExplorationMapView.Label(s,StableIds.Encounter));
            }}
        }
        [Test] public void RecoveredReturnUsesActualOpenEdges()
        {
            var d=PatioPresentationTests.Snapshot(2);d.Temporary.Space=d.Checkpoint=WorldGraph.Distributor;foreach(var n in WorldGraph.ExpandedSpaces)d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,n.Id);Assert.IsTrue(d.Valid());
            using(var r=new FixtureRepository(Path.Combine(FixtureRepository.AllowedRoot,"restored"))){r.Commit(d,0);using(var s=new GameSession(new TestPhysics(),r,expansion:true)){
                string before=JsonUtility.ToJson(s.State);var p=ExplorationMapView.ReturnPath(s);Assert.AreEqual(WorldGraph.Distributor,p.First());Assert.AreEqual(StableIds.Bank,p.Last());Assert.AreEqual(2,p.Count);
                for(int i=0;i+1<p.Count;i++)Assert.IsTrue(s.Connections.Any(e=>e.From==p[i]&&e.To==p[i+1]&&s.RouteOpen(e)));
                Assert.AreEqual(before,JsonUtility.ToJson(s.State));Assert.AreEqual(21,Enumerable.Range(0,21).Select(ExplorationMapView.Slot).Distinct().Count());
            }}
        }
        [Test] public void EditionAdmissionBeforeStorage(){SessionState.SetBool(NavigationReview.Key,true);Assert.IsTrue(IntegrationReview.Selected);NavigationReview.ValidateCampaign("D:/synthetic/trama-expansion-qa-t066-new");Assert.Throws<ArgumentException>(()=>IntegrationReview.ValidateCampaign("D:/synthetic/trama-expansion-review-t065-human"));Assert.IsTrue(ExpansionReview.IsEdition(NavigationReview.Product));}
        [UnityTest] public IEnumerator PatioArt()=>Pair(StableIds.Bank,0,false);
        [UnityTest] public IEnumerator PatioRecoveredArt()=>Pair(StableIds.Bank,2,false);
        [UnityTest] public IEnumerator MapPatio()=>Pair(StableIds.Bank,0,true);
        [UnityTest] public IEnumerator MapLavadero()=>Pair(WorldGraph.Regulator,1,true);
        [UnityTest] public IEnumerator MapFoundry()=>Pair(WorldGraph.FoundryEntry,1,true);
        [UnityTest] public IEnumerator MapVivero()=>Pair(WorldGraph.Delivery,1,true);
        [UnityTest] public IEnumerator MapEmbalse()=>Pair(WorldGraph.Rim,1,true);
        [UnityTest] public IEnumerator MapReturn()=>Pair(WorldGraph.Distributor,2,true);
        [Test] public void NarrativeOrientationReadsRealStateAndOpenRouteWithoutWriting()
        {
            using(var repository=new FixtureRepository(CosturaContractTests.Folder(),WorldGraph.CosturaContent)){repository.Commit(new SaveData{Content=WorldGraph.CosturaContent},0);using(var session=new GameSession(new TestPhysics(),repository,costura:true)){string before=FixtureRepository.Encode(session.State);var orientation=session.Orientation;Assert.AreEqual(StableIds.Encounter,orientation.Main.Destination);Assert.IsTrue(orientation.Main.RouteAvailable);Assert.IsFalse(orientation.Main.KnownRouteAvailable);Assert.AreEqual(before,FixtureRepository.Encode(session.State));}}
        }
        [Test] public void FaroFullCampaignUsesThe50RoomGraphAndKeepsOptionalCosturaGoalAfterDiscovery()
        {
            string folder=TesituraContractTests.Folder();using(var repository=new FixtureRepository(folder,WorldGraph.TesituraContent)){var d=TesituraContractTests.Prepared(WorldGraph.CosturaEntrance);repository.Commit(d,0);using(var session=new GameSession(new TestPhysics(),repository,foundryCampaign:true,expansion:true,tesitura:true)){Assert.AreEqual(50,session.Spaces.Length);Assert.AreEqual(144,session.Connections.Length);Assert.IsNotNull(session.Orientation.Optional);Assert.AreEqual(WorldGraph.CosturaEntrance,session.Orientation.Optional.Destination);}}
        }
        static string Geometry(R01Host h)=>string.Join("|",h.GetComponentsInChildren<BoxCollider2D>().Select(x=>x.name+x.transform.position+x.size+x.transform.lossyScale+x.enabled).OrderBy(x=>x));
        static IEnumerator Pair(string space,int stage,bool map)
        {
            R01Host h=null;float time=Time.timeScale,volume=AudioListener.volume;bool reduced=ReviewProfiles.ReducedMotion;
            string output="D:/Unity/OperacionTrama/T06_6/evidencias/"+(map?"map-":"art-")+space+"-"+stage+"-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);
            var d=PatioPresentationTests.Snapshot(stage);d.Temporary.Space=d.Checkpoint=space;d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,space);if(stage==2)foreach(var n in WorldGraph.ExpandedSpaces)d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,n.Id);Assert.IsTrue(d.Valid());
            string path=Path.Combine(FixtureRepository.AllowedRoot,"navigation-"+Guid.NewGuid().ToString("N"));using(var repo=new FixtureRepository(path))repo.Commit(d,0);
            try{
                SessionState.SetBool(IntegrationReview.Key,true);SessionState.SetBool(NavigationReview.Key,false);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=path;yield return new EnterPlayMode(false);h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"");h.enabled=false;h.Input.Map.Disable();h.Session.SetPaused(false);Time.timeScale=0;AudioListener.volume=0;
                string geometry=Geometry(h),snapshot=JsonUtility.ToJson(h.Session.State),camera=h.View.transform.position+"/"+h.View.orthographicSize;var position=h.Session.Combat.Player.Position;long tick=h.Session.Tick;
                for(int branch=0;branch<2;branch++){
                    if(branch==1){SessionState.SetBool(NavigationReview.Key,true);h.Presentation.Dispose();yield return null;var white=(Sprite)typeof(R01Host).GetField("sprite",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(h);var mat=(Material)typeof(R01Host).GetField("material",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(h);typeof(R01Host).GetProperty("Presentation").SetValue(h,new R04Presentation(h,white,mat));}
                    if(map)typeof(R04Presentation).GetMethod("SetMap",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(h.Presentation,new object[]{true});
                    Assert.AreEqual(branch==1,h.Presentation.NavigationActive);Assert.AreEqual(18,h.GetComponentsInChildren<AudioSource>().Length);Assert.AreEqual(geometry,Geometry(h));Assert.AreEqual(camera.Split('/')[0],h.View.transform.position.ToString());
                    foreach(bool mode in new[]{false,true}){ReviewProfiles.ReducedMotion=mode;h.Session.SetPaused(false);h.Presentation.Tick(0);yield return DistrictPresentationTests.Capture(h,output,(branch==0?"t065":"t066")+(mode?"-reducido":"-normal"));h.Session.SetPaused(false);if(branch==1)foreach(int width in new[]{1350,1000}){string suffix=(mode?"-reducido":"-normal")+"-"+width+".json";var before=JsonUtility.FromJson<CaptureMeta>(File.ReadAllText(output+"/t065"+suffix));var after=JsonUtility.FromJson<CaptureMeta>(File.ReadAllText(output+"/t066"+suffix));Assert.AreEqual(before.ortho,after.ortho);Assert.AreEqual(before.position,after.position);Assert.AreEqual(before.tick,after.tick);}Assert.AreEqual(snapshot,JsonUtility.ToJson(h.Session.State));Assert.AreEqual(tick,h.Session.Tick);Assert.AreEqual(position,h.Session.Combat.Player.Position);}
                }
                File.WriteAllText(output+"/projection.json",JsonUtility.ToJson(new Projection{space=space,stage=stage,known=h.Session.Spaces.Where(n=>ExplorationMapView.Known(h.Session,n.Id)).Select(n=>n.Id).ToArray(),outgoing=h.Session.Connections.Where(e=>e.From==space&&!ExplorationMapView.Hidden(e,h.Session)).Select(e=>e.Id+"|"+WorldGraph.Direction(e)+"|"+h.Session.DiscoveryLabel(e.To)+"|"+h.Session.RouteOpen(e)).ToArray(),returnHint=h.Presentation.NavigationReturnHint},true));
                File.WriteAllText(output+"/result.json","{\"passed\":true,\"preparedFixture\":true,\"sameGeometryCameraState\":true,\"human\":false}");h.ReleaseForReview();Time.timeScale=time;yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();h=null;using(var l=new FileStream(Path.Combine(path,"writer.lock"),FileMode.Open,FileAccess.ReadWrite,FileShare.None)){}
            }finally{if(h)h.ReleaseForReview();R01Host.FixtureOverride=null;Time.timeScale=time;AudioListener.volume=volume;ReviewProfiles.ReducedMotion=reduced;SessionState.SetBool(NavigationReview.Key,false);SessionState.SetBool(IntegrationReview.Key,false);}
        }
        [Serializable] sealed class CaptureMeta {public float ortho;public long tick;public V position;}
        [Serializable] sealed class Projection {public string space,returnHint;public int stage;public string[] known,outgoing;}
    }
}
