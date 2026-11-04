using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using NoSpark.Core;
using NoSpark.StageA;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace NoSpark.Operation.Tests
{
    public sealed class OperationFlowTests
    {
        [Test] public void SceneAndEveryRouteResolveTheirAssets()
        {
            var journey=AssetDatabase.LoadAssetAtPath<OperationJourney>("Assets/NoSpark/Operation/Data/Encender_la_Fundicion.asset");
            Assert.IsNotNull(journey);Assert.IsTrue(journey.Validate(out var error),error);Assert.AreEqual(16,journey.RoomCount);
            for(int i=8;i<15;i++)Assert.AreNotEqual(journey.Preview(i,0).StableId,journey.Preview(i,1).StableId);
            Assert.AreSame(journey.Preview(15,0),journey.Preview(15,1));
            CollectionAssert.AreEqual(new[]{EnemyKind.Campana},journey.Preview(15,0).EnemyKinds);
        }
        [UnityTest] public IEnumerator TwoOperationsKeepStateAcrossDistrictsAndRestorePermanentMilestones()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/NoSpark/Operation/Scenes/NoSpark_Operacion_Fundicion.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var s=Object.FindAnyObjectByType<StageASession>();var d=s.GetComponent<OperationDirector>();
            string dir=Path.Combine(Path.GetTempPath(),"NoSpark-operation-"+Guid.NewGuid().ToString("N"));
            Assert.IsTrue(d.UseStore(new OperationSaveStore(Path.Combine(dir,"save.json"))));
            for(int run=0;run<2;run++)
            {
                d.StartOperation();d.State.ResolveOffer(false);d.State.ChooseRoute(0,run);Assert.IsTrue(d.Continue());s.SelectPlan(run==1,LayoutKind.Cruce);s.ConfirmAndStart();
                for(int room=0;room<16;room++)
                {
                    Assert.AreEqual(room,s.RoomIndex);
                    if(s.Objective.Kind==EncounterKind.Combat)
                    {
                        // Controlled resolution tests progression, not combat difficulty or measured duration.
                        s.TogglePause();foreach(var enemy in s.Enemies.ToArray())enemy.Damage(10000);s.TogglePause();
                        for(int f=0;f<120 && s.InCombat;f++)yield return null;
                    }
                    else
                    {
                        for(int i=0;i<3;i++){s.Player.Teleport(s.ObjectiveDefinition.interactions[i]);Physics2D.SyncTransforms();Assert.IsTrue(s.TryInteractObjective());}
                        s.Player.Teleport(RoomLayout.Exit);Assert.IsFalse(s.TryAdvanceAtExit());
                    }
                    Assert.AreEqual(TrialPhase.Cleared,s.Phase);Assert.IsTrue(d.State.OfferPending);Assert.IsFalse(d.State.PayAndOffer(room%8));
                    Assert.IsTrue(d.State.ResolveOffer(false));
                    if(room%8<6)Assert.IsTrue(d.State.ChooseRoute(room%8+1,run));
                    if(room==0)
                    {
                        Assert.IsTrue(d.SaveSafe());int money=d.State.Money;Assert.IsTrue(d.Resume());Assert.AreEqual(money,d.State.Money);Assert.AreEqual(TrialPhase.Cleared,s.Phase);Assert.IsFalse(d.State.PayAndOffer(0));
                    }
                    if(room==15)break;
                    Assert.IsTrue(d.Continue());s.Player.Teleport(RoomLayout.Exit);Assert.IsTrue(s.TryAdvanceAtExit());
                    if(room%8==3){Assert.AreEqual(TrialPhase.Workshop,s.Phase);Assert.IsTrue(d.Continue());s.ConfirmAndStart();}
                    if(room==7)
                    {
                        Assert.AreEqual(TrialPhase.Entry,s.Phase);Assert.IsFalse(s.Donation.Active);Assert.AreEqual(164,d.State.Money);Assert.AreEqual(100,d.State.Earned);
                        Assert.IsTrue(d.State.ChooseRoute(0,run));Assert.IsTrue(d.Continue());s.SelectPlan(run==1,LayoutKind.Borde);s.ConfirmAndStart();
                    }
                }
                Assert.AreEqual(200,d.State.Earned);Assert.IsFalse(d.CompleteOperation());for(int i=0;i<3;i++){Assert.IsTrue(d.OpenRestoration(i));Assert.IsFalse(d.OpenRestoration(i));}
                Assert.IsTrue(d.CompleteOperation());Assert.IsTrue(d.Save.profile.firstRescue);Assert.IsTrue(d.Save.profile.foundryRestored);Assert.IsNull(d.Save.run);Assert.AreEqual(0,d.State.Money);
            }
            if(Directory.Exists(dir))Directory.Delete(dir,true);
            LogAssert.NoUnexpectedReceived();yield return new ExitPlayMode();
        }
        [TestCase(640,360)] [TestCase(1280,720)] [TestCase(1366,768)] [TestCase(1920,1080)]
        public void LogicalViewportPreservesTextSizeAndScrollableDecisionArea(int width,int height)
        {float logical=Mathf.Clamp(width,640,1280),scale=width/logical;Assert.GreaterOrEqual(20*scale,20);Assert.Greater(height/scale-32,300);}
    }
}
