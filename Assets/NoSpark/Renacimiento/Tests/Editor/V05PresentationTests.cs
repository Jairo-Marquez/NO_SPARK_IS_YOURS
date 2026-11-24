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
    public sealed class V05PresentationTests:ReviewTestScope
    {
        [Serializable] sealed class Shot {public string name,source="Real GameView window pixels, including OnGUI; arranged fixture; no human";public int screenWidth,screenHeight,imageWidth,imageHeight;public bool v05,reduced,air,reading;public long tick;public int frame;}
        [UnityTest] public IEnumerator ActualGuiComparisonsAndNewContinue()
        {
            bool oldN=SessionState.GetBool("NoSpark.Vinculo.V05",false),oldA=SessionState.GetBool("NoSpark.Vinculo.V02",false),oldV=SessionState.GetBool("NoSpark.Vinculo.V01",false),oldReduced=ReviewProfiles.ReducedMotion;
            float oldVolume=AudioListener.volume;R01Host h=null;EditorWindow view=null;
            string output="D:/Unity/OperacionVinculo/V05/evidencias/gui-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);
            var shots=new List<Shot>();string first=null;
            try{
                SessionState.SetBool("NoSpark.Vinculo.V02",true);SessionState.SetBool("NoSpark.Vinculo.V01",true);
                EditorSceneManager.OpenScene(R04Menu.ScenePath,OpenSceneMode.Single);yield return new EnterPlayMode(false);
                var type=typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView");view=(EditorWindow)ScriptableObject.CreateInstance(type);view.ShowUtility();view.position=new Rect(0,20,1350,710);
                var sizeIndex=type.GetProperty("selectedSizeIndex",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic);sizeIndex?.SetValue(view,0);
                // Two distinct fresh fixtures. V02 is rendered by its unchanged composition; V05 by its explicit flag.
                foreach(bool candidate in new[]{false,true}){
                    SessionState.SetBool("NoSpark.Vinculo.V05",candidate);ReviewProfiles.ReducedMotion=false;AudioListener.volume=0;
                    var menu=UnityEngine.Object.FindAnyObjectByType<R04Menu>();Assert.IsTrue(menu.StartNew());yield return null;
                    h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"no host");h.enabled=false;var s=h.Session;s.SetPaused(false);Assert.AreEqual(candidate,s.VinculoNarrative);
                    string prefix=candidate?"v05":"v02-reference";first=h.FixturePath;
                    s.Combat.Player.Position=GameSession.TesaPosition+new V(-.55f,0);h.SendMessage("Paint");
                    foreach(int width in new[]{1350,1000}){
                        view.position=new Rect(0,20,width,width==1350?710:621);yield return Capture(h,view,output,prefix+"-"+width+"-01-identidad-tarea",shots);
                    }
                    Assert.IsTrue(s.Interact());s.Step(.04f,new FrameInput{Move=V.right});
                    if(candidate){s.Step(5,default);Assert.IsTrue(s.TesaReading);Assert.AreEqual(TesaPose.Stopped,s.TesaState);}
                    foreach(int width in new[]{1350,1000}){
                        view.position=new Rect(0,20,width,width==1350?710:621);yield return Capture(h,view,output,prefix+"-"+width+"-02-lectura-movimiento",shots);
                    }
                    if(candidate){
                        s.SetPaused(true);Assert.IsFalse(h.Presentation.NarrativeReadingVisible);s.SetPaused(false);
                        var setMap=typeof(R04Presentation).GetMethod("SetMap",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                        setMap.Invoke(h.Presentation,new object[]{true});Assert.IsTrue(s.Paused&&h.Presentation.Modal);Assert.IsFalse(h.Presentation.NarrativeReadingVisible);
                        setMap.Invoke(h.Presentation,new object[]{false});Assert.IsFalse(s.Paused||h.Presentation.Modal);Assert.IsTrue(h.Presentation.NarrativeReadingVisible);
                        s.Combat.Player.Position=GameSession.TesaPosition+new V(-1.1f,0);s.Step(.01f,default);Assert.IsFalse(s.TesaReading);
                        s.Combat.Player.Position=GameSession.TesaPosition+new V(-.5f,0);Assert.IsTrue(s.Interact());
                    }
                    ReviewProfiles.ReducedMotion=true;yield return Capture(h,view,output,prefix+"-03-reducido-antes-sin-audio",shots);
                    h.enabled=false;WorldTests.ToRegulator(s);s.Combat.Player.Position=VinculoMechanism.LatchPosition;s.Interact();s.Combat.Player.Position=VinculoMechanism.ClosurePosition;s.Interact();
                    s.Combat.Player.Position=new V(-2.7f,1.25f);Assert.IsTrue(s.Combat.Request(CommandKind.Transfer,"Fuelle"));s.Step(.26f,default);Assert.IsTrue(s.Combat.Request(CommandKind.Order));s.Step(1.76f,default);s.Step(2.1f,default);Assert.IsTrue(s.State.AirRestored);
                    Assert.IsTrue(s.Travel(StableIds.Beyond));h.SendMessage("Rebuild");h.SendMessage("Paint");yield return Capture(h,view,output,prefix+"-04-tejido-conducto-restaurado",shots);
                    Assert.IsTrue(s.Travel(StableIds.Encounter));Assert.IsTrue(s.Travel(StableIds.Bank));h.SendMessage("Rebuild");h.SendMessage("Paint");Assert.IsTrue(s.RouteCompleted);Assert.AreEqual(4,s.State.DiscoveredSpaces.Length);
                    foreach(int width in new[]{1350,1000}){
                        ReviewProfiles.ReducedMotion=false;view.position=new Rect(0,20,width,width==1350?710:621);yield return Capture(h,view,output,prefix+"-"+width+"-05-regreso-sin-conversar",shots);
                    }
                    ReviewProfiles.ReducedMotion=true;yield return Capture(h,view,output,prefix+"-06-reducido-despues-sin-audio",shots);
                    s.Combat.Player.Position=GameSession.TesaPosition+new V(-.55f,0);Assert.IsTrue(s.Interact());ReviewProfiles.ReducedMotion=false;
                    foreach(int width in new[]{1350,1000}){
                        view.position=new Rect(0,20,width,width==1350?710:621);yield return Capture(h,view,output,prefix+"-"+width+"-07-final-dialogo",shots);
                    }
                    long revision=s.State.Revision;h.ReturnToMenu();yield return null;
                    menu=UnityEngine.Object.FindAnyObjectByType<R04Menu>();Assert.IsTrue(menu.Continue());yield return null;
                    h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready);Assert.AreEqual(first,h.FixturePath);Assert.AreEqual(candidate,h.Session.VinculoNarrative);Assert.IsTrue(h.Session.RouteCompleted);Assert.IsFalse(h.Session.TesaReading);Assert.AreEqual(revision,h.Session.State.Revision);
                    h.ReturnToMenu();yield return null;h=null;
                }
                var finalMenu=UnityEngine.Object.FindAnyObjectByType<R04Menu>();Assert.IsTrue(finalMenu.StartNew());yield return null;
                h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready&&h.Session.VinculoNarrative);Assert.AreNotEqual(first,h.FixturePath);Assert.IsFalse(h.Session.State.AirRestored);
                h.ReleaseForReview();yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();
                using(var r=new FixtureRepository(first))Assert.IsTrue(r.Load().AirRestored);
                using(var lease=new FileStream(Path.Combine(first,"writer.lock"),FileMode.Open,FileAccess.ReadWrite,FileShare.None)){}
                File.WriteAllText(output+"/result.json","{\"passed\":true,\"fixture\":true,\"human\":false,\"newContinueNew\":true,\"noConversationClosureFourPlaces\":true,\"audioMuted\":true,\"writerReleased\":true}");
            }finally{
                File.WriteAllText(output+"/shots.json",JsonUtility.ToJson(new ShotList{shots=shots.ToArray()},true));
                if(view)view.Close();if(h)h.ReleaseForReview();R01Host.FixtureOverride=null;AudioListener.volume=oldVolume;ReviewProfiles.ReducedMotion=oldReduced;
                SessionState.SetBool("NoSpark.Vinculo.V05",oldN);SessionState.SetBool("NoSpark.Vinculo.V02",oldA);SessionState.SetBool("NoSpark.Vinculo.V01",oldV);
            }
        }
        [Serializable] sealed class ShotList {public Shot[] shots;}
        static IEnumerator Capture(R01Host h,EditorWindow view,string output,string name,List<Shot> shots)
        {
            h.Input.Map.Disable();h.enabled=true;view.Focus();
            for(int i=0;i<10;i++){h.Session.SetPaused(false);view.Repaint();yield return null;}
            yield return new WaitForSecondsRealtime(1.15f);h.Session.SetPaused(false);view.Repaint();yield return null;
            var r=view.position;int w=(int)r.width,hh=(int)r.height;var t=new Texture2D(w,hh,TextureFormat.RGB24,false);
            try{
                t.SetPixels(UnityEditorInternal.InternalEditorUtility.ReadScreenPixel(r.position,w,hh));t.Apply();File.WriteAllBytes(output+"/"+name+".png",t.EncodeToPNG());
                if(h.Session.VinculoNarrative&&ReviewProfiles.ReducedMotion){var pixels=t.GetPixels();for(int i=0;i<pixels.Length;i++){float l=.2126f*pixels[i].r+.7152f*pixels[i].g+.0722f*pixels[i].b;pixels[i]=new Color(l,l,l);}t.SetPixels(pixels);t.Apply();File.WriteAllBytes(output+"/"+name+"-grises.png",t.EncodeToPNG());}
                shots.Add(new Shot{name=name,screenWidth=Screen.width,screenHeight=Screen.height,imageWidth=w,imageHeight=hh,v05=h.Session.VinculoNarrative,reduced=ReviewProfiles.ReducedMotion,air=h.Session.State.AirRestored,reading=h.Session.TesaReading,tick=h.Session.Tick,frame=h.Presentation.NarrativeTaskFrame});
            }finally{UnityEngine.Object.DestroyImmediate(t);h.enabled=false;h.Input.Map.Enable();}
        }
    }
}
