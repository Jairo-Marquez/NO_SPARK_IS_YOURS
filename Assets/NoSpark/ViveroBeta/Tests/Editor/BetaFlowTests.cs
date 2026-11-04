using System.Collections;
using System.Linq;
using NoSpark.Core;
using NoSpark.StageA;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NoSpark.ViveroBeta.Tests
{
    public sealed class BetaFlowTests
    {
        const string Path="Assets/NoSpark/ViveroBeta/Scenes/NoSpark_Vivero_Beta.unity";
        [UnityTest] public IEnumerator TwoExpeditionsHaveDifferentRoutesBuildsAndDonationConsequences()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Path,new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var s=Object.FindAnyObjectByType<StageASession>();var d=s.GetComponent<BetaDirector>();
            var asset=UnityEditor.AssetDatabase.LoadAssetAtPath<BetaJourney>("Assets/NoSpark/ViveroBeta/Data/Vivero_Beta.asset");
            Assert.AreNotSame(asset,s.journey);
            for(int run=0;run<2;run++)
            {
                if(run>0){s.NewTrial();yield return null;}
                Assert.IsTrue(d.Overlay);Assert.AreEqual(0,d.State.Money);
                Assert.IsTrue(d.State.TakePiece(run));Assert.IsTrue(d.State.ChooseRoute(0,run));Assert.IsTrue(d.CloseDecisions());
                s.SelectPlan(run==1,LayoutKind.Cruce);s.ConfirmAndStart();
                Assert.AreEqual(run==1,s.Channels[0].Sealed);Assert.AreEqual(run==1?12:18,s.Channels[0].Cost);
                Assert.AreEqual(run==1,s.Pairs[0].Enabled);
                if(run==0)s.Player.Hit(new HitInfo(s.NextExecution(),Team.Enemy,HitSource.EnemyMelee,25));
                for(int room=0;room<8;room++)
                {
                    Assert.AreEqual(room,s.RoomIndex);
                    Assert.AreSame(((BetaJourney)s.journey).Preview(room,room==7?0:run),s.Scenario(room));
                    if(s.Objective.Kind==EncounterKind.Combat)
                    {
                        s.TogglePause();foreach(var enemy in s.Enemies.ToArray())s.ResolveHit(enemy,new HitInfo(s.NextExecution(),Team.Player,HitSource.Needle,10000));s.TogglePause();
                        for(int f=0;f<120 && s.InCombat;f++)yield return null;
                    }
                    else
                    {
                        for(int i=0;i<3;i++){s.Player.Teleport(s.ObjectiveDefinition.interactions[i]);Physics2D.SyncTransforms();Assert.IsTrue(s.TryInteractObjective());}
                        s.Player.Teleport(RoomLayout.Exit);
                        Assert.IsFalse(s.TryAdvanceAtExit(),"La extracción debe detenerse en la recompensa antes de avanzar.");
                    }
                    Assert.AreEqual(TrialPhase.Cleared,s.Phase);Assert.IsTrue(d.Overlay);Assert.IsTrue(d.State.OfferPending);
                    if(run==0 && room==7)Assert.AreEqual(85,s.Player.Integrity.Value,.001f,"Costura firme debe curar 10 al resolver el guardián.");
                    Assert.IsFalse(s.TryAdvanceAtExit());
                    if(d.State.RelicOffer)
                    {
                        Assert.IsTrue(d.State.TakeRelic(run==0?0:1,0));Assert.IsTrue(d.Apply());
                        Assert.AreEqual(run==0?65:40,s.Channels[0].Capacity);Assert.AreEqual(run==0?6:9,s.Channels[1].Regen);
                    }
                    else if(room==0)
                    {
                        Assert.IsTrue(d.State.TakePiece(0));int reserve=d.State.Reserve.Count-1;
                        Assert.IsTrue(d.State.Equip(reserve,run,false));Assert.IsTrue(d.Apply());
                        Assert.AreEqual(ShapeKind.Abanico,s.Channels[run].Shape);
                    }
                    else Assert.IsTrue(d.State.ResolveOffer(false));
                    if(room<6)Assert.IsTrue(d.State.ChooseRoute(room+1,run));
                    Assert.IsTrue(d.CloseDecisions());s.Player.Teleport(RoomLayout.Exit);Assert.IsTrue(s.TryAdvanceAtExit());
                    if(room==3)
                    {
                        Assert.AreEqual(TrialPhase.Workshop,s.Phase);Assert.IsTrue(d.State.AtWorkshop);
                        if(run==0){Assert.AreEqual(SupportRelic.Stitch,d.State.ShopRelic);Assert.IsTrue(d.State.BuyRelic(1));Assert.IsTrue(d.State.Has(SupportRelic.Stitch));}
                        Assert.IsTrue(d.CloseDecisions());s.ConfirmAndStart();Assert.IsFalse(d.State.AtWorkshop);
                    }
                }
                Assert.AreEqual(TrialPhase.Finished,s.Phase);Assert.AreEqual(100,d.State.Earned);Assert.IsFalse(s.Donation.Active);
                yield return null;Assert.AreEqual(0,d.State.Money);Assert.IsTrue(d.State.Ended);Assert.IsNull(asset.Director);
            }
            LogAssert.NoUnexpectedReceived();yield return new ExitPlayMode();
        }
        [UnityTest] public IEnumerator InsulatorChangesOnlyDamageFromDonatedInfrastructure()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Path,new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var s=Object.FindAnyObjectByType<StageASession>();var d=s.GetComponent<BetaDirector>();
            d.State.ResolveOffer(false);d.State.PayAndOffer(2);Assert.IsTrue(d.State.TakeRelic(2,0));
            d.State.ChooseRoute(0,0);Assert.IsTrue(d.CloseDecisions());s.SelectPlan(true,LayoutKind.Cruce);s.ConfirmAndStart();s.TogglePause();
            s.Player.Hit(new HitInfo(s.NextExecution(),Team.Environment,HitSource.Arc,18,donatedDevice:true));
            Assert.AreEqual(89.2f,s.Player.Integrity.Value,.001f);s.Player.Integrity.Tick(1);
            s.Player.Hit(new HitInfo(s.NextExecution(),Team.Environment,HitSource.Arc,18));
            Assert.AreEqual(71.2f,s.Player.Integrity.Value,.001f);s.Player.Integrity.Tick(1);
            s.Player.Hit(new HitInfo(s.NextExecution(),Team.Enemy,HitSource.EnemyMelee,10));
            Assert.AreEqual(61.2f,s.Player.Integrity.Value,.001f);
            LogAssert.NoUnexpectedReceived();yield return new ExitPlayMode();
        }
    }
}
