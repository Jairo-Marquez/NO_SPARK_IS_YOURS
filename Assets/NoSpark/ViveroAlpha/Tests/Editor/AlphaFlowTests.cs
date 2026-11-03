using System.Collections;using NUnit.Framework;using UnityEngine;using UnityEngine.TestTools;using UnityEditor.SceneManagement;using UnityEngine.SceneManagement;using NoSpark.StageA;
namespace NoSpark.ViveroAlpha.Tests {
 public sealed class AlphaFlowTests {
  [UnityTest]public IEnumerator FullDistrictFlowWithControlledCombatAndRealObjectiveInteractions(){
   yield return new EnterPlayMode();yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/NoSpark/ViveroAlpha/Scenes/NoSpark_Vivero_Alpha.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
   var s=Object.FindAnyObjectByType<StageASession>();Assert.IsNotNull(s.Input);s.ConfirmAndStart();
   for(int room=0;room<8;room++){
    Assert.AreEqual(room,s.RoomIndex);
    if(s.Objective.Kind==NoSpark.Core.EncounterKind.Combat){
     foreach(var e in s.Enemies)s.ResolveHit(e,new HitInfo(s.NextExecution(),Team.Player,HitSource.Needle,10000));
     for(int frame=0;frame<120 && s.InCombat;frame++)yield return null;
     Assert.AreEqual(TrialPhase.Cleared,s.Phase);
    }else for(int i=0;i<3;i++){s.Player.Teleport(s.ObjectiveDefinition.interactions[i]);Physics2D.SyncTransforms();Assert.IsTrue(s.TryInteractObjective());}
    s.Player.Teleport(RoomLayout.Exit);Assert.IsTrue(s.TryAdvanceAtExit());
    if(room==3){Assert.AreEqual(TrialPhase.Workshop,s.Phase);Assert.AreEqual(40,s.GetComponent<AlphaDirector>().Wallet.Money);s.ConfirmAndStart();}
   }
   Assert.AreEqual(TrialPhase.Finished,s.Phase);Assert.AreEqual(100,s.GetComponent<AlphaDirector>().Wallet.Earned);s.NewTrial();yield return null;
   Assert.AreEqual(0,s.GetComponent<AlphaDirector>().Wallet.Money);Assert.AreEqual(TrialPhase.Entry,s.Phase);LogAssert.NoUnexpectedReceived();yield return new ExitPlayMode();
  }
 }
}
