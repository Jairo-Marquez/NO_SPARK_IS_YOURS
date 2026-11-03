using NUnit.Framework;using UnityEditor;using UnityEngine;using NoSpark.StageA;using NoSpark.Core;
namespace NoSpark.ViveroAlpha.Tests {
 public sealed class AlphaTests {
  [Test]public void SevenMainRoomsThenGuardianAndWorkshopAfterFour(){var a=AssetDatabase.LoadAssetAtPath<AlphaJourney>("Assets/NoSpark/ViveroAlpha/Data/Vivero_Alpha.asset");Assert.IsTrue(a.Validate(out string e),e);Assert.AreEqual(8,a.RoomCount);Assert.AreEqual(3,a.WorkshopAfterRoom);Assert.AreEqual(EnemyKind.Jardinero,a.GetRoom(7).EnemyKinds[0]);}
  [Test]public void RewardsPayOnceAndDoNotPayPerEnemy(){var w=new AlphaWallet();Assert.IsTrue(w.Pay(0,false));Assert.IsFalse(w.Pay(0,false));Assert.AreEqual(10,w.Money);w.Pay(7,true);Assert.AreEqual(40,w.Money);Assert.IsTrue(w.BuyHeal());Assert.AreEqual(15,w.Money);Assert.IsFalse(w.BuyHeal());w.End();Assert.AreEqual(0,w.Money);Assert.AreEqual(40,w.Earned);}
  [Test]public void CannotBuyUnaffordableHeal(){Assert.IsFalse(new AlphaWallet().BuyHeal());}
  [Test]public void HealClampsAndDoesNotResurrect(){var h=new IntegrityState(100);h.TryDamage(25);h.Heal(30);Assert.AreEqual(100,h.Value);for(int i=0;i<4;i++){h.Tick(1);h.TryDamage(25);}h.Heal(30);Assert.AreEqual(0,h.Value);}
  [Test]public void FullProgressionRequiresEightResolutions(){var s=new JourneyProgress(8,3);s.TryConfirm();for(int i=0;i<8;i++){Assert.AreEqual(i,s.RoomIndex);Assert.IsTrue(s.TryResolve());s.TryAdvance();if(i==3){Assert.AreEqual(TrialPhase.Workshop,s.Phase);s.TryConfirm();}}Assert.AreEqual(TrialPhase.Finished,s.Phase);Assert.AreEqual(8,s.ResolvedCount);}
  [Test]public void NewKindsPreserveSerializedIdentities(){Assert.AreEqual(0,(int)EnemyKind.Podador);Assert.AreEqual(1,(int)EnemyKind.Artillero);Assert.AreEqual(2,(int)EnemyKind.Corredor);}
  [Test]public void GuardianHealthMatchesGdd(){var go=new GameObject();try{var e=go.AddComponent<EnemyActor>();e.kind=EnemyKind.Jardinero;var brain=go.AddComponent<AlphaEnemy>();var config=ScriptableObject.CreateInstance<StageAConfig>();try{Assert.AreEqual(3500,brain.MaximumHealth(config));Assert.IsTrue(brain.IsGuardian);}finally{Object.DestroyImmediate(config);}}finally{Object.DestroyImmediate(go);}}
 }
}
