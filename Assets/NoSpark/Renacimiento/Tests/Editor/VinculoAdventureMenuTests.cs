using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Unity;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Tests
{
    // Arranged presentation/menu fixture, never counted as a complete route.
    public sealed class VinculoAdventureMenuTests:ReviewTestScope
    {
        [UnityTest] public IEnumerator NewContinueAndRealInterfaceFixture()
        {
            bool old=SessionState.GetBool("NoSpark.Vinculo.V02",false),oldV=SessionState.GetBool("NoSpark.Vinculo.V01",false);R01Host h=null;
            string output="D:/Unity/OperacionVinculo/V02/evidencias/interface-fixture-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);
            try{
                SessionState.SetBool("NoSpark.Vinculo.V02",true);SessionState.SetBool("NoSpark.Vinculo.V01",true);R01Host.FixtureOverride=null;ReviewProfiles.Direct();
                EditorSceneManager.OpenScene(R04Menu.ScenePath,OpenSceneMode.Single);yield return new EnterPlayMode(false);
                var menu=UnityEngine.Object.FindAnyObjectByType<R04Menu>();Assert.IsTrue(menu.StartNew());yield return null;
                h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"host absent");h.enabled=false;var s=h.Session;Assert.IsTrue(s.VinculoAdventure);s.SetPaused(false);string first=h.FixturePath;
                Assert.AreEqual(s.Objective,h.Presentation.VisibleObjective);s.Combat.Player.Position=GameSession.TesaPosition+new V(-.6f,0);Assert.IsTrue(s.Interact());
                yield return Capture(h,output,"00-necesidad-dialogo");
                // This is an explicitly arranged fixture; independent integrated routes supply movement/combat evidence.
                h.enabled=false;WorldTests.ToRegulator(s);s.Combat.Player.Position=VinculoMechanism.LatchPosition;Assert.IsTrue(s.Interact());s.Combat.Player.Position=VinculoMechanism.ClosurePosition;Assert.IsTrue(s.Interact());
                s.Combat.Player.Position=new V(-2.7f,1.25f);Assert.IsTrue(s.Combat.Request(CommandKind.Transfer,"Fuelle"));s.Step(.26f,default);Assert.IsTrue(s.Combat.Request(CommandKind.Order));s.Step(1.76f,default);s.Step(2.1f,default);
                Assert.IsTrue(s.State.AirRestored);
                // Continuity closure: capture the corrected post-commit label on the actual regulator GUI.
                s.Combat.Player.Position=VinculoMechanism.ClosurePosition;h.SendMessage("Rebuild");h.SendMessage("Paint");
                Assert.IsTrue(s.VinculoInteractionAvailable&&s.RegulatorMechanism.Prepared);
                yield return Capture(h,output,"02-regulador-restaurado-texto");
                Assert.IsTrue(s.Travel(StableIds.Beyond));Assert.IsTrue(s.Travel(StableIds.Encounter));Assert.IsTrue(s.Travel(StableIds.Bank));h.SendMessage("Rebuild");h.SendMessage("Paint");
                Assert.IsTrue(s.RouteCompleted);Assert.AreEqual(4,s.State.DiscoveredSpaces.Length);Assert.AreEqual("Tarea principal completada",h.Presentation.CompletionTitle);
                s.Combat.Player.Position=GameSession.TesaPosition+new V(-.6f,0);Assert.IsTrue(s.Interact());yield return Capture(h,output,"01-beneficio-cierre-dialogo");h.enabled=false;
                long revision=s.State.Revision;h.ReturnToMenu();yield return null;menu=UnityEngine.Object.FindAnyObjectByType<R04Menu>();Assert.IsTrue(menu.Continue());yield return null;
                h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready);Assert.AreEqual(first,h.FixturePath);Assert.AreEqual(revision,h.Session.State.Revision);Assert.IsTrue(h.Session.RouteCompleted);Assert.AreEqual(TesaPose.Mending,h.Session.TesaState);Assert.IsFalse(h.Session.TesaResponding);
                h.ReturnToMenu();yield return null;menu=UnityEngine.Object.FindAnyObjectByType<R04Menu>();Assert.IsTrue(menu.StartNew());yield return null;h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready);Assert.AreNotEqual(first,h.FixturePath);Assert.IsFalse(h.Session.State.AirRestored);Assert.AreEqual(VinculoStage.Need,h.Session.AdventureStage);
                h.ReleaseForReview();yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();using(var r=new FixtureRepository(first))Assert.IsTrue(r.Load().AirRestored);
                using(var lease=new FileStream(Path.Combine(first,"writer.lock"),FileMode.Open,FileAccess.ReadWrite,FileShare.None)){}
                File.WriteAllText(output+"/result.json","{\"passed\":true,\"fixture\":true,\"human\":false,\"newContinueNew\":true,\"fourDiscoveries\":true,\"writerReleased\":true,\"renderSource\":\"GameView desktop ReadScreenPixel includes real OnGUI; inspect images\"}");
            }finally{if(h)h.ReleaseForReview();R01Host.FixtureOverride=null;SessionState.SetBool("NoSpark.Vinculo.V02",old);SessionState.SetBool("NoSpark.Vinculo.V01",oldV);}
        }
        static IEnumerator Capture(R01Host h,string output,string name)
        {
            var type=typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView");var window=EditorWindow.GetWindow(type);window.Focus();h.Input.Map.Disable();h.enabled=true;
            for(int i=0;i<8;i++){h.Session.SetPaused(false);window.Repaint();yield return null;}
            yield return new WaitForSecondsRealtime(1.15f);h.Session.SetPaused(false);window.Repaint();yield return null;
            Rect rect=window.position;var texture=new Texture2D((int)rect.width,(int)rect.height,TextureFormat.RGB24,false);
            try{texture.SetPixels(UnityEditorInternal.InternalEditorUtility.ReadScreenPixel(rect.position,(int)rect.width,(int)rect.height));texture.Apply();File.WriteAllBytes(output+"/"+name+".png",texture.EncodeToPNG());}
            finally{UnityEngine.Object.DestroyImmediate(texture);h.enabled=false;h.Input.Map.Enable();}
        }
    }
}
