using System;
using System.Collections;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace NoSpark.Renacimiento.Unity {
 public sealed partial class R04Menu {
  bool faroLoading;static long faroLoadStart;static int faroLoadFrame;
  void BeginFaroLoad(){
   faroLoading=true;faroLoadStart=Stopwatch.GetTimestamp();faroLoadFrame=Time.frameCount;FaroStartup.Mark("transition.request");UmbralMeasurements.MenuTransitionRequested();
   SceneManager.sceneLoaded-=FaroLoaded;SceneManager.sceneLoaded+=FaroLoaded;
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"--faro-sync-loads")>=0)SceneManager.LoadScene(R01Host.ScenePath,LoadSceneMode.Single);
   else StartCoroutine(FaroLoad());
  }
  IEnumerator FaroLoad(){yield return new WaitForEndOfFrame();FaroStartup.Mark("transition.visibleFrameSubmitted");SceneManager.LoadSceneAsync(R01Host.ScenePath,LoadSceneMode.Single);}
  static void FaroLoaded(Scene scene,LoadSceneMode mode){if(scene.path!=R01Host.ScenePath)return;SceneManager.sceneLoaded-=FaroLoaded;TravesiaProfile.Interval("transition.menuToWorld",faroLoadStart,faroLoadFrame);FaroStartup.Mark("transition.worldSceneLoaded");}
 }
}
