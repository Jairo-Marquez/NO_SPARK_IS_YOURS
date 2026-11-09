using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NoSpark.Core;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.World;
using NoSpark.H18Signals;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace NoSpark.H18Gameplay.Tests
{
    public sealed class HeartFlowTests
    {
        static IEnumerator Load()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                GardenBootstrap.CampaignScene,new LoadSceneParameters(LoadSceneMode.Single));
            // Igual que GardenFlowTests.Load: permitir terminar Awake/Start y los inicializadores de la escena.
            yield return null;yield return null;yield return null;
            var session=Object.FindAnyObjectByType<StageASession>();
            Assert.IsNotNull(session,"La escena H18 no creo StageASession tras la carga.");
            Assert.IsNotNull(session.GetComponent<OperationDirector>(),"Falta OperationDirector en la escena H18.");
            Assert.IsNotNull(session.GetComponent<TramaRefuge>(),"Falta TramaRefuge en la escena H18.");
        }
        [UnityTest] public IEnumerator TwoDistrictsFourChambersAndBothEndingsUseTheSamePersistentCampaign()
        {
            yield return new EnterPlayMode();yield return Load();
            var s=Object.FindAnyObjectByType<StageASession>();var owner=s.GetComponent<OperationDirector>();var refuge=s.GetComponent<TramaRefuge>();
            using(var temp=new GardenTestData.Temp())
            {
                temp.Store.Write(GardenTestData.Profile(15));Assert.IsTrue(owner.UseStore(temp.Store));Assert.IsTrue(owner.HeartAvailable);
                Assert.IsTrue(refuge.RequestHeart(),owner.Message);Assert.AreEqual(20,s.journey.RoomCount);int workshops=0;
                for(int room=0;room<20;room++)
                {
                    if(s.Phase==TrialPhase.Workshop){workshops++;Assert.IsTrue(owner.Continue(),owner.Message);s.ConfirmAndStart();}
                    if(!s.InCombat)
                    {
                        if(owner.State.OfferPending)Assert.IsTrue(owner.State.ResolveOffer(false));
                        if(room<16 && room%8<7 && owner.State.Route(room%8)<0)Assert.IsTrue(owner.State.ChooseRoute(room%8,0));
                        Assert.IsTrue(owner.Continue(),owner.Message);if(room==0)s.SelectLaw(EffectKind.Chispa,LayoutKind.Borde);s.ConfirmAndStart();
                    }
                    Assert.AreEqual(room,s.RoomIndex);Assert.IsTrue(s.InCombat);
                    if(room==7)Assert.AreEqual(EnemyKind.Jardinero,s.Enemies.Single(e=>e.Alive).kind);
                    if(room==15)Assert.AreEqual(EnemyKind.Campana,s.Enemies.Single(e=>e.Alive).kind);
                    if(room==16){Assert.AreEqual(EffectKind.Chispa,s.Donation.Law);Assert.AreEqual(LayoutKind.Borde,s.Donation.Layout);}
                    if(room==19){Assert.AreEqual(EnemyKind.Quietud,s.Enemies.Single(e=>e.Alive).kind);Assert.AreEqual(6000,s.Enemies.Single(e=>e.Alive).Health);}
                    if(s.Objective!=null && s.Objective.Kind!=EncounterKind.Combat)
                    {
                        for(int i=0;i<3;i++){GardenFlowTests.At(s,s.ObjectiveDefinition.interactions[i]);Assert.IsTrue(s.TryInteractObjective());}
                        GardenFlowTests.At(s,RoomLayout.Exit);s.TryAdvanceAtExit();
                    }
                    else {foreach(var enemy in s.Enemies.ToArray())if(enemy.Alive)enemy.Damage(99999);yield return new WaitForFixedUpdate();yield return null;}
                    Assert.AreEqual(TrialPhase.Cleared,s.Phase);Assert.IsTrue(owner.State.ResolveOffer(false));
                    if(room==19)break;
                    int next=(room+1)%8;if(room<16 && next<7 && owner.State.Route(next)<0)Assert.IsTrue(owner.State.ChooseRoute(next,0));
                    Assert.IsTrue(owner.Continue(),owner.Message);GardenFlowTests.At(s,RoomLayout.Exit);Assert.IsTrue(s.TryAdvanceAtExit());
                }
                Assert.AreEqual(2,workshops);Assert.IsTrue(owner.Save.profile.quietudDefeated);Assert.AreEqual(EndingChoice.None,owner.Save.profile.ending);
                Assert.IsTrue(owner.Continue());GardenFlowTests.At(s,RoomLayout.Exit);Assert.IsTrue(s.GetComponent<HeartOperation>().Interact(s));
                Assert.IsTrue(owner.ChooseEnding(EndingChoice.Circulation),owner.Message);Assert.IsTrue(owner.InRefuge);Assert.IsNull(temp.Store.Read(out _).run);
                Assert.IsTrue(owner.ChooseEnding(EndingChoice.Conservation));Assert.AreEqual(EndingChoice.Conservation,temp.Store.Read(out _).profile.ending);Assert.IsTrue(owner.Save.profile.HeartReady);
            }
            yield return new ExitPlayMode();
        }
        [UnityTest] public IEnumerator FailedEpilogueWritePreservesVictoryAndLoadingNeverReplaysTheCue()
        {
            yield return new EnterPlayMode();yield return Load();
            var s=Object.FindAnyObjectByType<StageASession>();var owner=s.GetComponent<OperationDirector>();var refuge=s.GetComponent<TramaRefuge>();
            var cues=new List<string>();System.Action<string> listener=cues.Add;H18SignalBus.OnCue+=listener;
            try
            {
                using(var temp=new GardenTestData.Temp())
                {
                    temp.Store.Write(HeartTestData.Checkpoint(19,TrialPhase.Cleared));Assert.IsTrue(owner.UseStore(temp.Store));Assert.IsTrue(refuge.RequestResume());Assert.IsTrue(owner.Continue());
                    GardenFlowTests.At(s,RoomLayout.Exit);Assert.IsTrue(s.GetComponent<HeartOperation>().Interact(s));
                    byte[] valid=File.ReadAllBytes(temp.Path);File.Delete(temp.Path+".bak");File.WriteAllText(temp.Path,"{interrupted");
                    Assert.IsFalse(owner.ChooseEnding(EndingChoice.Circulation));Assert.AreEqual(EndingChoice.None,owner.Save.profile.ending);Assert.IsNotNull(owner.Save.run);Assert.IsTrue(owner.Save.profile.quietudDefeated);Assert.IsEmpty(cues);
                    File.WriteAllBytes(temp.Path,valid);Assert.IsTrue(owner.ChooseEnding(EndingChoice.Circulation));
                    Assert.AreEqual(1,cues.Count(c=>c=="final_choice_select"));Assert.IsFalse(cues.Contains("quietud_defeated"));
                    Assert.IsTrue(owner.ChooseEnding(EndingChoice.Circulation));Assert.AreEqual(1,cues.Count(c=>c=="final_choice_select"));
                    Assert.IsTrue(owner.UseStore(temp.Store));Assert.AreEqual(1,cues.Count(c=>c=="final_choice_select"));
                }
            }
            finally{H18SignalBus.OnCue-=listener;}
            yield return new ExitPlayMode();
        }
        [UnityTest] public IEnumerator FailedVictoryCommitRetriesOnceWithoutInventingProgress()
        {
            yield return new EnterPlayMode();yield return Load();
            var s=Object.FindAnyObjectByType<StageASession>();var owner=s.GetComponent<OperationDirector>();var refuge=s.GetComponent<TramaRefuge>();
            var cues=new List<string>();System.Action<string> listener=cues.Add;H18SignalBus.OnCue+=listener;
            try
            {
                using(var temp=new GardenTestData.Temp())
                {
                    temp.Store.Write(HeartTestData.Checkpoint(18,TrialPhase.Cleared));Assert.IsTrue(owner.UseStore(temp.Store));Assert.IsTrue(refuge.RequestResume());Assert.IsTrue(owner.Continue());
                    byte[] valid=File.ReadAllBytes(temp.Path);GardenFlowTests.At(s,RoomLayout.Exit);Assert.IsTrue(s.TryAdvanceAtExit());
                    File.Delete(temp.Path+".bak");File.WriteAllText(temp.Path,"{interrupted");
                    s.Enemies.Single(e=>e.Alive).Damage(99999);
                    // El estado Cleared se establece en StageASession.FixedUpdate,
                    // no dentro de EnemyActor.Damage. Esperar el ciclo real de simulacion.
                    yield return new WaitForFixedUpdate();
                    yield return null;
                    Assert.AreEqual(TrialPhase.Cleared,s.Phase);Assert.IsFalse(owner.Save.profile.quietudDefeated);Assert.AreEqual(18,owner.Save.run.session.room);Assert.IsFalse(cues.Contains("quietud_defeated"));
                    Assert.IsTrue(owner.NeedsEncounterReceipt);Assert.IsFalse(owner.State.OfferPending);
                    Assert.IsFalse(owner.Continue(),"H25 requires a persisted receipt before continuation");
                    File.WriteAllBytes(temp.Path,valid);Assert.IsTrue(owner.RetryEncounterCommit(),owner.Message);
                    int money=owner.State.Money;Assert.IsFalse(owner.RetryEncounterCommit());Assert.AreEqual(money,owner.State.Money);
                    Assert.IsTrue(owner.State.ResolveOffer(false));Assert.IsTrue(owner.Continue(),owner.Message);
                    Assert.IsTrue(owner.Save.profile.quietudDefeated);Assert.AreEqual(1,cues.Count(c=>c=="quietud_defeated"));
                    Assert.IsTrue(owner.ReturnToRefuge());yield return null;Assert.IsTrue(owner.UseStore(temp.Store));Assert.IsTrue(refuge.RequestResume());Assert.IsTrue(owner.Continue());
                    Assert.AreEqual(1,cues.Count(c=>c=="quietud_defeated"));
                }
            }
            finally{H18SignalBus.OnCue-=listener;}
            yield return new ExitPlayMode();
        }
        [UnityTest] public IEnumerator PairTransitionClearsProjectilesAndItsClockDoesNotWaitForPosture()
        {
            yield return new EnterPlayMode();yield return Load();
            var s=Object.FindAnyObjectByType<StageASession>();var owner=s.GetComponent<OperationDirector>();var refuge=s.GetComponent<TramaRefuge>();
            using(var temp=new GardenTestData.Temp())
            {
                temp.Store.Write(HeartTestData.Checkpoint(18,TrialPhase.Cleared));Assert.IsTrue(owner.UseStore(temp.Store));Assert.IsTrue(refuge.RequestResume());Assert.IsTrue(owner.Continue());
                GardenFlowTests.At(s,RoomLayout.Exit);Assert.IsTrue(s.TryAdvanceAtExit());Assert.AreEqual(19,s.RoomIndex);s.enabled=false;
                var actor=s.Enemies.Single(e=>e.Alive);var boss=actor.GetComponent<QuietudGuardian>();
                s.SpawnShot(actor.Position,Vector2.left,5,12,new HitInfo(s.NextExecution(),Team.Enemy,HitSource.EnemyProjectile,10));
                long friendly=s.NextExecution();s.SpawnShot(s.Player.Position,Vector2.right,5,12,new HitInfo(friendly,Team.Player,HitSource.Needle,8));
                for(int i=0;i<6;i++)s.ApplyImpulse(actor,s.Player.Position);
                actor.Damage(2001);boss.AdvancePhase(.01f);Assert.AreEqual(1,boss.CurrentPhase);Assert.IsTrue(boss.Transitioning);
                var surviving=Object.FindObjectsByType<ProjectileActor>(FindObjectsSortMode.None).Where(p=>p.Active).ToArray();Assert.AreEqual(1,surviving.Length);Assert.AreEqual(friendly,surviving[0].Execution);
                boss.AdvancePhase(.5f);boss.AdvancePhase(.5f);Assert.IsFalse(boss.Transitioning);
                s.enabled=true;s.Defeat();Assert.IsTrue(owner.ReturnToRefuge());Assert.IsFalse(owner.Save.profile.quietudDefeated);
            }
            yield return new ExitPlayMode();
        }
    }
}
