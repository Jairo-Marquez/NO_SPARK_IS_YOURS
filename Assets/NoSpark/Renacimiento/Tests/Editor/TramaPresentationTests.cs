using System;
using System.Collections;
using System.Collections.Generic;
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
    // Prepared synthetic states, NOT a traversal, a human session or an art acceptance.
    public sealed class TramaPresentationTests:ReviewTestScope
    {
        const string Output="D:/Unity/OperacionTrama/T01/evidencias";
        [UnityTest] public IEnumerator PatioBeforePair()=>Pair(true,false);
        [UnityTest] public IEnumerator PatioAfterPair()=>Pair(true,true);
        [UnityTest] public IEnumerator OvensBeforePair()=>Pair(false,false);
        [UnityTest] public IEnumerator OvensAfterPair()=>Pair(false,true);
        [UnityTest] public IEnumerator OvensClosePair()=>Pair(false,false,NeedleKind.Close);
        [Test] public void SelectionCannotEscapeV07AndResourcesAreLoadable()
        {
            bool a=SessionState.GetBool("NoSpark.Vinculo.V07",false),b=SessionState.GetBool(TramaReview.Key,false);
            try{
                SessionState.SetBool(TramaReview.Key,true);SessionState.SetBool("NoSpark.Vinculo.V07",false);Assert.IsFalse(TramaReview.Selected);
                SessionState.SetBool("NoSpark.Vinculo.V07",true);Assert.IsTrue(TramaReview.Selected);
                Assert.IsFalse(TramaReview.SampleSpace(WorldGraph.FoundryStore));
                foreach(string id in new[]{"patio","hornos","arquitectura"})Assert.IsNotNull(Resources.Load<Texture2D>("NoSpark/Renacimiento/Trama/"+id));
                foreach(string id in new[]{"patio","hornos","impacto","bloqueo","peligro","maquina","restauracion"}){
                    var clip=Resources.Load<AudioClip>("NoSpark/Renacimiento/Trama/"+id);Assert.IsNotNull(clip);Assert.AreEqual(48000,clip.frequency);Assert.AreEqual(1,clip.channels);
                }
            }finally{SessionState.SetBool("NoSpark.Vinculo.V07",a);SessionState.SetBool(TramaReview.Key,b);}
        }
        internal static SaveData Snapshot(bool patio,bool heat)
        {
            var d=new SaveData{Content=WorldGraph.FoundryContent};
            d.Temporary.Space=patio?StableIds.Bank:WorldGraph.FoundryOvens;
            d.Checkpoint=d.Temporary.Space;d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,d.Temporary.Space);
            d.Restorations=new[]{StableIds.Lighting,WorldGraph.Air};d.UnlockedRoutes=new[]{WorldGraph.East,WorldGraph.Shortcuts};
            if(heat){
                d.Restorations=new[]{StableIds.Lighting,WorldGraph.Air,WorldGraph.Draft,WorldGraph.Circuit,WorldGraph.Heat,WorldGraph.TesaRepair};
                d.UnlockedRoutes=new[]{WorldGraph.East,WorldGraph.Shortcuts,WorldGraph.OvenRoute,WorldGraph.MainRoute,WorldGraph.InternalShortcut,WorldGraph.FoundryShortcut};
                d.ClearedSpaces=new[]{WorldGraph.FoundryOvens,WorldGraph.FoundryRegulation,WorldGraph.FoundryMain};
            }
            Assert.IsTrue(d.Valid());return d;
        }
        static IEnumerator Pair(bool patio,bool heat,NeedleKind kind=NeedleKind.Thrown)
        {
            bool oldFoundry=SessionState.GetBool("NoSpark.Vinculo.V07",false),oldTrama=SessionState.GetBool(TramaReview.Key,false),reduced=ReviewProfiles.ReducedMotion;
            float scale=Time.timeScale;R01Host h=null;string collision=null;var measurements=new List<Measure>();
            string id=(patio?"patio":"hornos")+(heat?"-despues":"-antes")+"-"+kind;
            string output=Output+"/pareja-"+id+"-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);
            try{
                for(int branch=0;branch<2;branch++){
                    bool candidate=branch==1;string label=candidate?"trama":"v07";
                    string profile=Path.Combine(FixtureRepository.AllowedRoot,"trama-pair-"+Guid.NewGuid().ToString("N"));
                    var snapshot=Snapshot(patio,heat);snapshot.Equipment.Needle=(int)kind;
                    using(var r=new FixtureRepository(profile))r.Commit(snapshot,0);
                    SessionState.SetBool("NoSpark.Vinculo.V07",true);SessionState.SetBool(TramaReview.Key,candidate);
                    EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=profile;
                    yield return new EnterPlayMode(false);h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"No host");h.enabled=false;h.Input.Map.Disable();h.Session.SetPaused(false);Time.timeScale=0;
                    Assert.AreEqual(1,UnityEngine.Object.FindObjectsByType<R01Host>(FindObjectsSortMode.None).Length);
                    Assert.AreEqual(candidate,h.Presentation.TramaEnabled);Assert.AreEqual(11,h.Session.Spaces.Length);Assert.AreEqual(28,h.Session.Connections.Length);
                    string solids=Solids(h);if(collision==null)collision=solids;else Assert.AreEqual(collision,solids,"Presentation changed physical geometry");
                    string state=JsonUtility.ToJson(h.Session.State);var player=h.Session.Combat.Player.Position;long tick=h.Session.Tick;
                    if(candidate){Assert.IsTrue(h.Presentation.TramaSampleActive);Assert.AreEqual(heat,h.Presentation.TramaHeatVisible);Assert.Greater(h.Presentation.TramaDecorationCount,4);Assert.AreEqual(patio?"patio":"hornos",h.Presentation.Audio.Ambient.clip.name);}
                    var sw=System.Diagnostics.Stopwatch.StartNew();for(int i=0;i<150;i++)h.Presentation.Tick(0);sw.Stop();
                    measurements.Add(new Measure{branch=label,space=id,managedTick150Ms=sw.Elapsed.TotalMilliseconds,sprites=h.GetComponentsInChildren<SpriteRenderer>().Length,colliders=h.GetComponentsInChildren<Collider2D>().Length});
                    Assert.AreEqual(state,JsonUtility.ToJson(h.Session.State));Assert.AreEqual(player,h.Session.Combat.Player.Position);Assert.AreEqual(tick,h.Session.Tick);
                    // Discard initial transition in a controlled presentation tick, simulation remains frozen.
                    yield return null;h.Presentation.Tick(1);
                    ReviewProfiles.ReducedMotion=false;yield return Capture(h,output,label+"-normal");
                    ReviewProfiles.ReducedMotion=true;yield return Capture(h,output,label+"-reducido");
                    if(candidate&&patio&&heat){
                        var method=typeof(R04Presentation).GetMethod("SetMap",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
                        method.Invoke(h.Presentation,new object[]{true});yield return Capture(h,output,"trama-mapa");method.Invoke(h.Presentation,new object[]{false});h.Session.SetPaused(false);
                    }
                    if(candidate&&!patio&&!heat){
                        // Live existing enemy/needle phases from ordinary FrameInput in a prepared room.
                        {
                            h.Session.Step(.02f,new FrameInput{Aim=V.right,Fire=true});
                            yield return null;h.Presentation.Tick(0);
                            Assert.AreEqual(NeedlePhase.Preparation,h.Session.Combat.Needle.Phase);
                            yield return Capture(h,output,"trama-"+kind+"-preparacion");
                        }
                    }
                    h.ReleaseForReview();Time.timeScale=scale;yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();
                    using(var lease=new FileStream(Path.Combine(profile,"writer.lock"),FileMode.Open,FileAccess.ReadWrite,FileShare.None)){}
                    R01Host.FixtureOverride=null;h=null;
                }
                File.WriteAllText(output+"/resultado.json",JsonUtility.ToJson(new PairReport{utc=DateTime.UtcNow.ToString("O"),id=id,measurements=measurements.ToArray()},true));
            }finally{
                if(h)h.ReleaseForReview();Time.timeScale=scale;ReviewProfiles.ReducedMotion=reduced;SessionState.SetBool("NoSpark.Vinculo.V07",oldFoundry);SessionState.SetBool(TramaReview.Key,oldTrama);R01Host.FixtureOverride=null;
            }
        }
        static string Solids(R01Host h)
        {
            var a=new List<string>();foreach(var c in h.GetComponentsInChildren<BoxCollider2D>())a.Add(c.name+":"+c.transform.position+":"+c.size+":"+c.transform.lossyScale);a.Sort(StringComparer.Ordinal);return string.Join("|",a);
        }
        internal static IEnumerator Capture(R01Host h,string output,string name)
        {
            var assembly=typeof(UnityEditor.Editor).Assembly;var type=assembly.GetType("UnityEditor.GameView");var window=EditorWindow.GetWindow(type);window.Focus();h.enabled=true;
            var flags=System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Static;
            var sizeType=assembly.GetType("UnityEditor.GameViewSize");var sizesType=assembly.GetType("UnityEditor.GameViewSizes");
            var singleton=typeof(ScriptableSingleton<>).MakeGenericType(sizesType);var sizes=singleton.GetProperty("instance",flags).GetValue(null);
            var group=sizesType.GetProperty("currentGroup",flags).GetValue(sizes);var gt=group.GetType();
            var selected=type.GetProperty("selectedSizeIndex",flags);int previous=(int)selected.GetValue(window);
            foreach(int width in new[]{1350,1000}){
                int height=width==1350?689:600;object fixedKind=Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"),"FixedResolution");
                var size=Activator.CreateInstance(sizeType,new object[]{fixedKind,width,height,"TRAMA temporary evidence"});gt.GetMethod("AddCustomSize").Invoke(group,new[]{size});
                int index=(int)gt.GetMethod("GetTotalCount").Invoke(group,null)-1;
                try{
                    selected.SetValue(window,index);type.GetMethod("SizeSelectionCallback",flags).Invoke(window,new object[]{index,null});
                    for(int i=0;i<12;i++){window.Repaint();yield return null;}
                    int resizeWait=0;while((Screen.width!=width||Screen.height!=height)&&resizeWait++<90){window.Repaint();yield return new WaitForSecondsRealtime(.02f);}
                    Assert.AreEqual(width,Screen.width);Assert.AreEqual(height,Screen.height);
                    string file=output+"/"+name+"-"+width+".png";ScreenCapture.CaptureScreenshot(file);
                    int limit=0;while(!File.Exists(file)&&limit++<120){window.Repaint();yield return null;}
                    Assert.IsTrue(File.Exists(file),"GameView screen capture did not complete");
                    yield return new WaitForSecondsRealtime(.15f);
                    var texture=new Texture2D(2,2);try{
                        Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(file)));Assert.AreEqual(width,texture.width);Assert.AreEqual(height,texture.height);
                        var colors=new HashSet<Color32>(texture.GetPixels32());Assert.Greater(colors.Count,20,"Blank GameView image is not evidence");
                    }finally{UnityEngine.Object.DestroyImmediate(texture);}
                    var rect=window.position;
                    File.WriteAllText(output+"/"+name+"-"+width+".json",JsonUtility.ToJson(new CaptureReport{utc=DateTime.UtcNow.ToString("O"),screenWidth=Screen.width,screenHeight=Screen.height,windowWidth=(int)rect.width,windowHeight=(int)rect.height,reduced=ReviewProfiles.ReducedMotion,heat=h.Session.State.HeatRestored,space=h.Session.State.Temporary.Space,playerX=h.Session.Combat.Player.Position.x,playerY=h.Session.Combat.Player.Position.y,orthographicSize=h.View.orthographicSize},true));
                }finally{selected.SetValue(window,previous);gt.GetMethod("RemoveCustomSize").Invoke(group,new object[]{index});}
            }
            h.enabled=false;
        }
        [Serializable] sealed class Measure {public string branch,space;public double managedTick150Ms;public int sprites,colliders;}
        [Serializable] sealed class PairReport {public string utc,id;public bool preparedFixture=true,human=false,geometryEqual=true,presentationDoesNotMutateState=true,writerReleased=true;public Measure[] measurements;}
        [Serializable] sealed class CaptureReport {public string utc,space;public string source="Real Editor GameView ScreenCapture at fixed target resolution, includes OnGUI; synthetic state; Time.timeScale=0 during paired capture; temporary size removed after capture";public int screenWidth,screenHeight,windowWidth,windowHeight;public bool reduced,heat;public float playerX,playerY,orthographicSize;}
    }
}
