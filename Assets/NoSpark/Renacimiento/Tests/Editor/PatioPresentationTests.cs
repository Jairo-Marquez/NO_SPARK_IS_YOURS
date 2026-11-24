using System;
using System.IO;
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
    public sealed class PatioPresentationTests:ReviewTestScope
    {
        public static SaveData Snapshot(int stage)
        {
            var d=stage==0?new SaveData{Content=WorldGraph.ExpansionContent}:ExpansionContractTests.Heated(StableIds.Bank);
            if(stage>=2){foreach(string s in new[]{WorldGraph.Gates,WorldGraph.Bridge,WorldGraph.Pump,WorldGraph.Head})d.ClearedSpaces=WorldGraph.Add(d.ClearedSpaces,s);foreach(string s in new[]{WorldGraph.Conduit,WorldGraph.Gate,WorldGraph.Crossing,WorldGraph.Water})ExpansionContractTests.Service(d,s);}
            Assert.IsTrue(d.Valid());return d;
        }
        [UnityTest] public IEnumerator InitialPair()=>Pair(0);
        [UnityTest] public IEnumerator AirHeatPair()=>Pair(1);
        [UnityTest] public IEnumerator WaterBeforeLocalIrrigationPair()=>Pair(2);
        [Test] public void OwnEditionAndResources()
        {
            Assert.IsTrue(ExpansionReview.IsEdition(PatioReview.Product));
            PatioReview.ValidateCampaign(Path.Combine(ReviewRoot.AuthorizedParent,"trama-expansion-qa-patio-test"));
            Assert.Throws<ArgumentException>(()=>PatioReview.ValidateCampaign(Path.Combine(ReviewRoot.AuthorizedParent,"trama-expansion-qa-other")));
            foreach(string id in new[]{"suelo","galeria","bordes","taller","luz","aire","calor","agua","pieza","umbral"}){
                var sprite=Resources.Load<Sprite>("NoSpark/Renacimiento/PatioT061/"+id);Assert.IsNotNull(sprite,id);Assert.AreEqual(64,sprite.pixelsPerUnit);Assert.AreEqual(new Vector2(.5f,.5f),new Vector2(sprite.pivot.x/sprite.rect.width,sprite.pivot.y/sprite.rect.height));
            }
        }
        static string Solids(R01Host h){var list=new List<string>();foreach(var c in h.GetComponentsInChildren<BoxCollider2D>())list.Add(c.name+":"+c.transform.position+":"+c.size+":"+c.transform.lossyScale+":"+c.enabled);list.Sort(StringComparer.Ordinal);return string.Join("|",list);}
        static IEnumerator Pair(int stage)
        {
            bool old=SessionState.GetBool(PatioReview.Key,false),exp=SessionState.GetBool(ExpansionReview.Key,false);bool reduced=ReviewProfiles.ReducedMotion;float scale=Time.timeScale;R01Host h=null;
            string output="D:/Unity/OperacionTrama/T06_1/evidencias/pair-"+stage+"-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);string geometry=null,view=null,transforms=null;
            try{
                for(int branch=0;branch<2;branch++){
                    SessionState.SetBool(ExpansionReview.Key,true);SessionState.SetBool(PatioReview.Key,branch==1);
                    string path=Path.Combine(FixtureRepository.AllowedRoot,"patio-pair-"+Guid.NewGuid().ToString("N"));using(var r=new FixtureRepository(path))r.Commit(Snapshot(stage),0);
                    EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=path;yield return new EnterPlayMode(false);
                    h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"no host");h.enabled=false;h.Input.Map.Disable();h.Session.SetPaused(false);Time.timeScale=0;
                    string current=Solids(h),camera=h.View.transform.position+"/"+h.View.orthographicSize;
                    var character=Array.Find(h.GetComponentsInChildren<SpriteRenderer>(),x=>x.name=="Protagonista · píxel nativo");
                    var tesa=Array.Find(h.GetComponentsInChildren<SpriteRenderer>(),x=>x.name=="Tesa · cerámica y cobre dañados");
                    string actors=character.transform.localScale+"/"+tesa.transform.localScale+"/"+character.sprite.pixelsPerUnit+"/"+tesa.sprite.pixelsPerUnit;
                    if(geometry==null){geometry=current;view=camera;transforms=actors;}else{Assert.AreEqual(geometry,current);Assert.AreEqual(view,camera);Assert.AreEqual(transforms,actors);}
                    Assert.AreEqual(branch==1,h.Presentation.PatioActive);
                    if(branch==1){Assert.AreEqual(stage>0,h.Presentation.PatioAirVisible);Assert.AreEqual(stage>0,h.Presentation.PatioHeatVisible);Assert.AreEqual(stage>=2,h.Presentation.PatioWaterVisible);if(stage==2)Assert.IsFalse(h.Session.State.Irrigated);}
                    string state=JsonUtility.ToJson(h.Session.State);long tick=h.Session.Tick;V p=h.Session.Combat.Player.Position;
                    for(int i=0;i<80;i++)h.Presentation.Tick(0);Assert.AreEqual(state,JsonUtility.ToJson(h.Session.State));Assert.AreEqual(tick,h.Session.Tick);Assert.AreEqual(p,h.Session.Combat.Player.Position);
                    foreach(bool mode in new[]{false,true}){
                        ReviewProfiles.ReducedMotion=mode;yield return null;h.Session.SetPaused(false);h.Presentation.Tick(1);
                        yield return TramaPresentationTests.Capture(h,output,(branch==0?"anterior":"patio")+(mode?"-reducido":"-normal"));
                        h.Session.SetPaused(false);Assert.AreEqual(state,JsonUtility.ToJson(h.Session.State));Assert.AreEqual(tick,h.Session.Tick);Assert.AreEqual(p,h.Session.Combat.Player.Position);
                    }
                    h.ReleaseForReview();Time.timeScale=scale;yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();using(var lease=new FileStream(Path.Combine(path,"writer.lock"),FileMode.Open,FileAccess.ReadWrite,FileShare.None)){}
                }
                File.WriteAllText(output+"/result.json","{\"passed\":true,\"preparedFixture\":true,\"sameStateCameraScalesColliders\":true,\"doesNotMutateSession\":true,\"human\":false}");
            }finally{if(h)h.ReleaseForReview();Time.timeScale=scale;ReviewProfiles.ReducedMotion=reduced;R01Host.FixtureOverride=null;SessionState.SetBool(PatioReview.Key,old);SessionState.SetBool(ExpansionReview.Key,exp);}
        }
    }
}
