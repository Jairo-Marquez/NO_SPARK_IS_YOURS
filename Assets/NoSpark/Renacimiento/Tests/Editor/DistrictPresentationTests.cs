using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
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
    public sealed class DistrictSampleTests:ReviewTestScope
    {
        [UnityTest] public IEnumerator Lavadero()=>DistrictPresentationTests.Pair(StableIds.Beyond,true);
        [UnityTest] public IEnumerator Fundicion()=>DistrictPresentationTests.Pair(WorldGraph.FoundryOvens,true);
        [UnityTest] public IEnumerator Vivero()=>DistrictPresentationTests.Pair(WorldGraph.Beds,true);
        [UnityTest] public IEnumerator Embalse()=>DistrictPresentationTests.Pair(WorldGraph.Pump,true);
    }
    public sealed class DistrictPresentationTests:ReviewTestScope
    {
        [UnityTest] public IEnumerator LavEntrada()=>Pair(StableIds.Encounter,false);
        [UnityTest] public IEnumerator LavVentilacion()=>Pair(WorldGraph.Regulator,false);
        [UnityTest] public IEnumerator LavPaso()=>Pair(WorldGraph.Passage,false);
        [UnityTest] public IEnumerator FunEntrada()=>Pair(WorldGraph.FoundryEntry,false);
        [UnityTest] public IEnumerator FunAlmacen()=>Pair(WorldGraph.FoundryStore,false);
        [UnityTest] public IEnumerator FunPresion()=>Pair(WorldGraph.FoundryPressure,false);
        [UnityTest] public IEnumerator FunRegulacion()=>Pair(WorldGraph.FoundryRegulation,false);
        [UnityTest] public IEnumerator FunCampana()=>Pair(WorldGraph.FoundryMain,false);
        [UnityTest] public IEnumerator VivSobres()=>Pair(WorldGraph.Delivery,false);
        [UnityTest] public IEnumerator VivCabecera()=>Pair(WorldGraph.Head,false);
        [UnityTest] public IEnumerator EmbCornisa()=>Pair(WorldGraph.Rim,false);
        [UnityTest] public IEnumerator EmbCompuertas()=>Pair(WorldGraph.Gates,false);
        [UnityTest] public IEnumerator EmbAliviadero()=>Pair(WorldGraph.Spillway,false);
        [UnityTest] public IEnumerator EmbGaleria()=>Pair(WorldGraph.Gallery,false);
        [UnityTest] public IEnumerator EmbPasarela()=>Pair(WorldGraph.Bridge,false);
        [UnityTest] public IEnumerator EmbDistribuidor()=>Pair(WorldGraph.Distributor,false);
        [Test] public void SelectionAndImportedResources()
        {
            Assert.AreEqual(20,WorldGraph.ExpandedSpaces.Count(x=>DistrictReview.Resource(x.Id)!=null));
            Assert.IsNull(DistrictReview.Resource(StableIds.Bank));
            foreach(var s in WorldGraph.ExpandedSpaces){string id=DistrictReview.Resource(s.Id);if(id==null)continue;
                foreach(string suffix in new[]{"suelo","arquitectura","servicio"}){var sprite=Resources.Load<Sprite>("NoSpark/Renacimiento/DistrictsT062/"+id+"-"+suffix);Assert.IsNotNull(sprite,id+suffix);Assert.AreEqual(32,sprite.pixelsPerUnit);Assert.AreEqual(new Vector2(.5f,.5f),sprite.pivot/sprite.rect.size);}
            }
            bool old=DistrictReview.Selected;try{SessionState.SetBool(DistrictReview.Key,true);Assert.IsTrue(DistrictReview.Selected);Type.GetType("NoSpark.Renacimiento.Editor.R04Launcher, NoSpark.Renacimiento.Editor").GetMethod("PrepareNew").Invoke(null,null);Assert.IsFalse(DistrictReview.Selected);Assert.IsFalse(PatioReview.Selected);Assert.IsFalse(ExpansionReview.Selected);}finally{SessionState.SetBool(DistrictReview.Key,old);}
        }
        static string Solids(R01Host h)=>string.Join("|",h.GetComponentsInChildren<BoxCollider2D>().Select(c=>c.name+":"+c.transform.position+":"+c.size+":"+c.transform.lossyScale+":"+c.enabled).OrderBy(s=>s,StringComparer.Ordinal));
        static string Actors(R01Host h)=>string.Join("|",h.GetComponentsInChildren<SpriteRenderer>().Where(x=>x.name=="Protagonista · píxel nativo"||x.name.StartsWith("V07 ·")&&!x.name.Contains("horno")&&!x.name.Contains("cerámica")&&!x.name.Contains("conducción")||x.name=="TRAMA · Jun, cuidador de semillas").Select(x=>x.name+":"+x.transform.position+":"+x.transform.localScale+":"+x.sprite.pixelsPerUnit).OrderBy(x=>x,StringComparer.Ordinal));
        internal static IEnumerator Pair(string space,bool restored)
        {
            bool old=DistrictReview.Selected,patio=PatioReview.Selected,exp=ExpansionReview.Selected,trama=TramaReview.Selected,reduced=ReviewProfiles.ReducedMotion;float scale=Time.timeScale;R01Host h=null;
            string output="D:/Unity/OperacionTrama/T06_2/evidencias/pair-"+DistrictReview.Resource(space)+"-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);
            var measures=new List<Measure>();var stages=restored?(WorldGraph.ViveroSpace(space)?new[]{0,2,3}:new[]{0,3}):new[]{0};
            try{
                foreach(int stage in stages){
                    var d=PatioPresentationTests.Snapshot(stage==0?0:2);if(stage==3)ExpansionContractTests.Service(d,WorldGraph.Irrigation);
                    if(stage==0){
                        if(WorldGraph.ExpansionSpace(space)||space==WorldGraph.Passage)d=ExpansionContractTests.Heated(space);
                        else if(WorldGraph.FoundryLayout(space)!=null){d=ExpansionContractTests.Heated(space);d.Restorations=d.Restorations.Where(x=>x!=WorldGraph.Heat&&x!=WorldGraph.TesaRepair).ToArray();d.UnlockedRoutes=d.UnlockedRoutes.Where(x=>x!=WorldGraph.FoundryShortcut).ToArray();d.ClearedSpaces=d.ClearedSpaces.Where(x=>x!=WorldGraph.FoundryMain).ToArray();}
                        else if(space!=StableIds.Encounter){d.Restorations=new[]{StableIds.Lighting};d.UnlockedRoutes=new[]{WorldGraph.East};}
                    }
                    d.Temporary.Space=d.Checkpoint=space;d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,space);d.Equipment.Needle=(stage%2==0)?(int)NeedleKind.Close:(int)NeedleKind.Thrown;Assert.IsTrue(d.Valid(),space+" stage "+stage);
                    string profile=Path.Combine(FixtureRepository.AllowedRoot,"district-pair-"+Guid.NewGuid().ToString("N"));using(var r=new FixtureRepository(profile))r.Commit(d,0);
                    SessionState.SetBool(ExpansionReview.Key,true);SessionState.SetBool(PatioReview.Key,true);SessionState.SetBool(DistrictReview.Key,false);
                    EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=profile;yield return new EnterPlayMode(false);
                    h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"no host");h.enabled=false;h.Input.Map.Disable();h.Session.SetPaused(false);Time.timeScale=0;ReviewProfiles.ReducedMotion=true;h.Presentation.Tick(0);
                    string solids=Solids(h),actors=Actors(h),view=h.View.transform.position+"/"+h.View.orthographicSize,state=JsonUtility.ToJson(h.Session.State);long tick=h.Session.Tick;V position=h.Session.Combat.Player.Position;
                    for(int branch=0;branch<2;branch++){
                        ReviewProfiles.ReducedMotion=true;SessionState.SetBool(DistrictReview.Key,branch==1);h.Presentation.Rebuild();yield return null;typeof(R04Presentation).GetField("clock",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(h.Presentation,0f);h.Presentation.Tick(1);h.Session.SetPaused(false);
                        Assert.AreEqual(branch==1,h.Presentation.DistrictActive);Assert.AreEqual(solids,Solids(h));Assert.AreEqual(actors,Actors(h));Assert.AreEqual(view.Split('/')[0],h.View.transform.position.ToString());
                        if(branch==1){string kit=DistrictReview.Kit(DistrictReview.Resource(space));Assert.AreEqual(kit=="lavadero"?d.AirRestored:kit=="fundicion"?d.HeatRestored:kit=="vivero"?d.Irrigated:d.WaterRestored,h.Presentation.DistrictServiceVisible);}
                        if(branch==1)foreach(var v in h.GetComponentsInChildren<SpriteRenderer>())if(v.name.StartsWith("T06.2 ·",StringComparison.Ordinal))Assert.Less(v.sortingOrder,4,"Environment must stay below existing attack warnings/projectiles/heart/machines");
                        var sw=Stopwatch.StartNew();for(int i=0;i<100;i++)h.Presentation.Tick(0);sw.Stop();
                        var sprites=h.GetComponentsInChildren<SpriteRenderer>();var textures=sprites.Where(x=>x.sprite!=null).Select(x=>x.sprite.texture).Distinct();
                        measures.Add(new Measure{space=space,stage=stage,branch=branch,tick100Ms=sw.Elapsed.TotalMilliseconds,sprites=sprites.Length,visibleSprites=sprites.Count(x=>x.enabled),textureBytes=textures.Sum(x=>UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(x)),managedBytes=GC.GetTotalMemory(false),workingSet=Process.GetCurrentProcess().WorkingSet64});
                        foreach(bool mode in new[]{false,true}){
                            ReviewProfiles.ReducedMotion=mode;yield return null;h.Presentation.Tick(1);h.Session.SetPaused(false);
                            yield return Capture(h,output,"s"+stage+"-"+(branch==0?"anterior":"t062")+(mode?"-reducido":"-normal"));
                            if(branch==1)foreach(int width in new[]{1350,1000}){string prefix="s"+stage+"-",suffix=(mode?"-reducido":"-normal")+"-"+width+".json";var before=JsonUtility.FromJson<CaptureReport>(File.ReadAllText(output+"/"+prefix+"anterior"+suffix));var after=JsonUtility.FromJson<CaptureReport>(File.ReadAllText(output+"/"+prefix+"t062"+suffix));Assert.AreEqual(before.ortho,after.ortho);Assert.AreEqual(before.tick,after.tick);Assert.AreEqual(before.position,after.position);}
                            h.Session.SetPaused(false);Assert.AreEqual(state,JsonUtility.ToJson(h.Session.State));Assert.AreEqual(tick,h.Session.Tick);Assert.AreEqual(position,h.Session.Combat.Player.Position);
                        }
                    }
                    if(space==WorldGraph.Pump&&stage==3){typeof(R04Presentation).GetMethod("SetMap",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(h.Presentation,new object[]{true});yield return Capture(h,output,"mapa-restaurado");typeof(R04Presentation).GetMethod("SetMap",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(h.Presentation,new object[]{false});}
                    h.ReleaseForReview();Time.timeScale=scale;yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();h=null;using(var lease=new FileStream(Path.Combine(profile,"writer.lock"),FileMode.Open,FileAccess.ReadWrite,FileShare.None)){}
                }
                File.WriteAllText(output+"/result.json",JsonUtility.ToJson(new Report{space=space,restored=restored,measures=measures.ToArray()},true));
            }finally{if(h)h.ReleaseForReview();Time.timeScale=scale;R01Host.FixtureOverride=null;ReviewProfiles.ReducedMotion=reduced;SessionState.SetBool(DistrictReview.Key,old);SessionState.SetBool(PatioReview.Key,patio);SessionState.SetBool(ExpansionReview.Key,exp);SessionState.SetBool(TramaReview.Key,trama);}
        }
        internal static IEnumerator Capture(R01Host h,string output,string name)
        {
            // Real GameView ScreenCapture (OnGUI included), not Camera.Render. Freeze only this controlled fixture.
            var a=typeof(UnityEditor.Editor).Assembly;var type=a.GetType("UnityEditor.GameView");var window=EditorWindow.GetWindow(type);window.Focus();h.enabled=true;
            var flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
            var sizeType=a.GetType("UnityEditor.GameViewSize");var sizesType=a.GetType("UnityEditor.GameViewSizes");var singleton=typeof(ScriptableSingleton<>).MakeGenericType(sizesType);var sizes=singleton.GetProperty("instance",flags).GetValue(null);var group=sizesType.GetProperty("currentGroup",flags).GetValue(sizes);var gt=group.GetType();var selected=type.GetProperty("selectedSizeIndex",flags);int previous=(int)selected.GetValue(window);
            foreach(int width in new[]{1350,1000}){
                int height=width==1350?689:600;object fixedKind=Enum.Parse(a.GetType("UnityEditor.GameViewSizeType"),"FixedResolution");var size=Activator.CreateInstance(sizeType,new object[]{fixedKind,width,height,"T06.2 temporary evidence"});gt.GetMethod("AddCustomSize").Invoke(group,new[]{size});int index=(int)gt.GetMethod("GetTotalCount").Invoke(group,null)-1;int focusPauses=0;
                try{
                    selected.SetValue(window,index);type.GetMethod("SizeSelectionCallback",flags).Invoke(window,new object[]{index,null});
                    for(int i=0;i<12;i++){if(h.Session.Paused)focusPauses++;h.Session.SetPaused(false);window.Repaint();yield return null;}
                    int wait=0;while((Screen.width!=width||Screen.height!=height)&&wait++<120){h.Session.SetPaused(false);window.Repaint();yield return new WaitForSecondsRealtime(.02f);}
                    Assert.AreEqual(width,Screen.width);Assert.AreEqual(height,Screen.height);h.Session.SetPaused(false);window.Repaint();yield return null;
                    string file=output+"/"+name+"-"+width+".png";Assert.IsFalse(File.Exists(file));ScreenCapture.CaptureScreenshot(file);int limit=0;while(!File.Exists(file)&&limit++<120){h.Session.SetPaused(false);window.Repaint();yield return null;}
                    yield return new WaitForSecondsRealtime(.15f);var texture=new Texture2D(2,2);try{Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(file)));Assert.AreEqual(width,texture.width);Assert.AreEqual(height,texture.height);Assert.Greater(new HashSet<Color32>(texture.GetPixels32()).Count,20);}finally{UnityEngine.Object.DestroyImmediate(texture);}
                    File.WriteAllText(output+"/"+name+"-"+width+".json",JsonUtility.ToJson(new CaptureReport{utc=DateTime.UtcNow.ToString("O"),width=Screen.width,height=Screen.height,space=h.Session.State.Temporary.Space,tick=h.Session.Tick,position=h.Session.Combat.Player.Position,ortho=h.View.orthographicSize,reduced=ReviewProfiles.ReducedMotion,water=h.Session.State.WaterRestored,irrigated=h.Session.State.Irrigated,focusPauses=focusPauses},true));
                }finally{selected.SetValue(window,previous);gt.GetMethod("RemoveCustomSize").Invoke(group,new object[]{index});}
            }h.enabled=false;
        }
        [Serializable] sealed class Measure {public string space;public int stage,branch,sprites,visibleSprites;public long textureBytes,managedBytes,workingSet;public double tick100Ms;}
        [Serializable] sealed class Report {public string space;public bool passed=true,restored,preparedFixture=true,human=false,sameStateCameraScaleCollisions=true,presentationDoesNotMutateState=true;public Measure[] measures;}
        [Serializable] sealed class CaptureReport {public string utc,space;public string source="Real Editor GameView ScreenCapture, OnGUI, prepared fixture, frozen simulation, not Camera.Render";public int width,height,focusPauses;public long tick;public V position;public float ortho;public bool reduced,water,irrigated;}
    }
}
