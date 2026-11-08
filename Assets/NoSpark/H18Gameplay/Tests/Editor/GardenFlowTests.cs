using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NoSpark.Core;
using NoSpark.H18Signals;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace NoSpark.H18Gameplay.Tests
{
    public sealed class GardenFlowTests
    {
        [UnityTest]
        public IEnumerator FullAuthoredJourneyUsesTwoDistrictsAndKeepsRestorationSeparateFromPassingThrough()
        {
            yield return new EnterPlayMode();yield return Load();
            var s=Object.FindAnyObjectByType<StageASession>();var owner=s.GetComponent<OperationDirector>();
            var refuge=s.GetComponent<TramaRefuge>();
            using(var temp=new GardenTestData.Temp())
            {
                temp.Store.Write(GardenTestData.Profile(0));Assert.IsTrue(owner.UseStore(temp.Store));
                Assert.IsTrue(owner.ViveroAvailable);Assert.IsFalse(owner.ReservoirAvailable);Assert.IsFalse(owner.ArchiveAvailable);
                Assert.IsTrue(refuge.RequestVivero(),owner.Message);
                Assert.AreEqual(CampaignOperation.Vivero,owner.ActiveOperation);
                Assert.AreEqual(16,s.journey.RoomCount);
                int workshops=0,guardians=0;
                for(int room=0;room<16;room++)
                {
                    if(s.Phase==TrialPhase.Workshop)
                    {
                        workshops++;
                        if(owner.State.Route(4)<0)Assert.IsTrue(owner.State.ChooseRoute(4,0));
                        Assert.IsTrue(owner.Continue(),owner.Message);s.ConfirmAndStart();
                    }
                    if(!s.InCombat)
                    {
                        if(owner.State.OfferPending)Assert.IsTrue(owner.State.ResolveOffer(false));
                        if(room%8<7 && owner.State.Route(room%8)<0)Assert.IsTrue(owner.State.ChooseRoute(room%8,room%2));
                        Assert.IsTrue(owner.Continue(),owner.Message);
                        if(room==0)s.SelectLaw(EffectKind.Chispa,LayoutKind.Borde);
                        s.ConfirmAndStart();
                    }
                    Assert.AreEqual(room,s.RoomIndex);Assert.IsTrue(s.InCombat);
                    if(room==8)
                    {
                        Assert.AreEqual(EffectKind.Chispa,s.Donation.Law);Assert.AreEqual(LayoutKind.Borde,s.Donation.Layout);
                        Assert.IsTrue(s.Channels[s.Donation.SourceChannel].Sealed);Assert.IsFalse(s.Donation.RevisionUsed);
                    }
                    if(room%8==7){guardians++;Assert.AreEqual(room==7?EnemyKind.Campana:EnemyKind.Jardinero,s.Enemies.Single(e=>e.Alive).kind);}
                    // Controlled encounter acceleration. This verifies wiring, not the manual guardian fight.
                    if(s.Objective!=null && s.Objective.Kind!=EncounterKind.Combat)
                    {
                        for(int i=0;i<3;i++){At(s,s.ObjectiveDefinition.interactions[i]);Assert.IsTrue(s.TryInteractObjective());}
                        At(s,RoomLayout.Exit);s.TryAdvanceAtExit();
                    }
                    else
                    {
                        foreach(var e in s.Enemies.ToArray())if(e.Alive)e.Damage(99999);
                        yield return new WaitForFixedUpdate();yield return null;
                    }
                    Assert.AreEqual(TrialPhase.Cleared,s.Phase);
                    Assert.IsTrue(owner.State.ResolveOffer(false));
                    Assert.IsFalse(owner.Save.profile.viveroRestored);
                    Assert.IsFalse(owner.Save.profile.foundryRestored);
                    if(room==15)break;
                    int next=(room+1)%8;
                    if(next<7 && owner.State.Route(next)<0)Assert.IsTrue(owner.State.ChooseRoute(next,next%2));
                    Assert.IsTrue(owner.Continue(),owner.Message);At(s,RoomLayout.Exit);Assert.IsTrue(s.TryAdvanceAtExit());
                }
                Assert.AreEqual(2,workshops);Assert.AreEqual(2,guardians);
                Assert.IsTrue(owner.Continue(),owner.Message);
                var garden=s.GetComponent<GardenOperation>();At(s,RoomLayout.Exit);
                Assert.IsTrue(garden.Interact(s));Assert.IsFalse(owner.Save.profile.viveroRestored);
                At(s,GardenOperation.Depot);Assert.IsTrue(garden.Interact(s));
                Assert.IsTrue(owner.Garden.depotReleased);Assert.IsFalse(owner.Save.profile.viveroRestored);
                At(s,RoomLayout.Exit);Assert.IsTrue(garden.Interact(s));
                Assert.IsTrue(temp.Store.Read(out _).profile.viveroRestored);
                Assert.IsFalse(temp.Store.Read(out _).profile.foundryRestored);
                Assert.IsNull(temp.Store.Read(out _).run);
            }
            yield return new ExitPlayMode();
        }
        [UnityTest]
        public IEnumerator DepotAndRestorationWritesRollbackAndSignalsNeverReplayOnReload()
        {
            yield return new EnterPlayMode();yield return Load();
            var s=Object.FindAnyObjectByType<StageASession>();var owner=s.GetComponent<OperationDirector>();var refuge=s.GetComponent<TramaRefuge>();
            var cues=new List<string>();System.Action<string> listener=cues.Add;H18SignalBus.OnCue+=listener;
            try
            {
                using(var temp=new GardenTestData.Temp())
                {
                    var initial=GardenTestData.Checkpoint(15);initial.profile.foundryRestored=true;initial.profile.reservoirRestored=true;initial.profile.archiveRestored=true;
                    temp.Store.Write(initial);Assert.IsTrue(owner.UseStore(temp.Store));
                    Assert.IsTrue(refuge.RequestResume(),owner.Message);Assert.IsTrue(owner.Continue(),owner.Message);
                    byte[] valid=File.ReadAllBytes(temp.Path);File.Delete(temp.Path+".bak");File.WriteAllText(temp.Path,"{interrupted");
                    At(s,GardenOperation.Depot);Assert.IsFalse(owner.ReleaseViveroDepot());
                    Assert.IsFalse(owner.Garden.depotReleased);Assert.IsFalse(owner.Save.profile.viveroRestored);
                    Assert.IsEmpty(cues);File.WriteAllBytes(temp.Path,valid);
                    Assert.IsTrue(owner.ReleaseViveroDepot());Assert.IsFalse(owner.ReleaseViveroDepot());
                    Assert.AreEqual(1,cues.Count(c=>c=="vivero_depot_unlock"));
                    Assert.IsFalse(owner.Save.profile.viveroRestored);Assert.IsTrue(owner.ReturnToRefuge());yield return null;
                    Assert.IsTrue(owner.UseStore(temp.Store));Assert.IsTrue(refuge.RequestResume());Assert.IsTrue(owner.Continue());
                    Assert.IsTrue(owner.Garden.depotReleased);
                    At(s,RoomLayout.Exit);valid=File.ReadAllBytes(temp.Path);File.Delete(temp.Path+".bak");File.WriteAllText(temp.Path,"{interrupted");
                    Assert.IsFalse(owner.CompleteVivero());Assert.IsFalse(owner.Save.profile.viveroRestored);Assert.IsNotNull(owner.Save.run);
                    Assert.IsFalse(cues.Contains("vivero_restored"));Assert.IsNull(owner.TakeRestorationNotice());
                    File.WriteAllBytes(temp.Path,valid);Assert.IsTrue(owner.CompleteVivero());Assert.IsFalse(owner.CompleteVivero());
                    Assert.AreEqual(1,cues.Count(c=>c=="vivero_restored"));Assert.AreEqual(1,cues.Count(c=>c=="heart_ready"));
                    yield return null;
                    Assert.IsTrue(owner.UseStore(temp.Store));Assert.IsTrue(owner.Save.profile.viveroRestored);Assert.IsNull(owner.TakeRestorationNotice());
                    Assert.AreEqual(1,cues.Count(c=>c=="vivero_restored"));
                }
            }
            finally{H18SignalBus.OnCue-=listener;}
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ReplacementNeedsLiveConsentAndWriteFailurePreservesTheAttempt()
        {
            yield return new EnterPlayMode();yield return Load();
            var owner=Object.FindAnyObjectByType<OperationDirector>();var refuge=owner.GetComponent<TramaRefuge>();
            using(var temp=new GardenTestData.Temp())
            {
                temp.Store.Write(GardenTestData.Checkpoint(8));Assert.IsTrue(owner.UseStore(temp.Store));
                var expected=owner.Save.run;byte[] before=File.ReadAllBytes(temp.Path);string checkpoint=JsonUtility.ToJson(expected);
                Assert.IsFalse(refuge.RequestVivero());Assert.AreSame(expected,owner.Save.run);
                Assert.IsFalse(owner.ConfirmReplacement(GardenTestData.Checkpoint(8).run,refuge.RequestVivero));
                CollectionAssert.AreEqual(before,File.ReadAllBytes(temp.Path));
                File.Delete(temp.Path+".bak");File.WriteAllText(temp.Path,"{interrupted");
                Assert.IsFalse(owner.ConfirmReplacement(expected,refuge.RequestVivero));
                Assert.AreSame(expected,owner.Save.run);Assert.AreEqual(checkpoint,JsonUtility.ToJson(owner.Save.run));
                Assert.IsTrue(owner.InRefuge);File.WriteAllBytes(temp.Path,before);
                Assert.IsTrue(refuge.RequestResume(),owner.Message);Assert.AreEqual(expected.id,owner.Save.run.id);
                Assert.IsTrue(owner.ReturnToRefuge());
            }
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator SatellitesHaveExactlyTwoHitsAndDoNotRefreshOrSpendWhileAlive()
        {
            yield return new EnterPlayMode();yield return Load();
            var s=Object.FindAnyObjectByType<StageASession>();var owner=s.GetComponent<OperationDirector>();var refuge=s.GetComponent<TramaRefuge>();
            using(var temp=new GardenTestData.Temp())
            {
                var save=GardenTestData.Checkpoint(8);save.profile.viveroRestored=true;save.run.economy.viveroUnlocked=true;
                temp.Store.Write(save);Assert.IsTrue(owner.UseStore(temp.Store));Assert.IsTrue(refuge.RequestResume());Assert.IsTrue(owner.Continue());s.ConfirmAndStart();
                s.enabled=false;
                var target=s.Enemies.First();foreach(var e in s.Enemies.Skip(1))e.Damage(99999);
                At(s,new Vector2(-6,0));target.GetComponent<Rigidbody2D>().position=s.Player.Position+Vector2.right*StageRules.U(40);Physics2D.SyncTransforms();
                float before=target.Health;
                var pair=new OrbitPair(s,0,new HitInfo(s.NextExecution(),Team.Player,HitSource.Channel,8,EffectKind.Neutro,0,ShapeKind.Satelites));
                for(int i=0;i<310;i++)pair.Tick(.01f);
                Assert.AreEqual(16,before-target.Health,.001f);pair.Stop();
                s.Channels[0]=new ChannelState(TriggerKind.Manual,ShapeKind.Satelites,EffectKind.Neutro);
                Assert.IsTrue(AbilityCaster.Cast(s,0));s.Channels[0].Tick(3);
                float charge=s.Channels[0].Charge;
                Assert.IsFalse(AbilityCaster.Cast(s,0));Assert.AreEqual(charge,s.Channels[0].Charge);
                s.enabled=true;s.Defeat();Assert.IsTrue(owner.ReturnToRefuge());
            }
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ImpulseFractureConsumesOnlyFrostAndAddsOneWallCollision()
        {
            yield return new EnterPlayMode();yield return Load();
            var s=Object.FindAnyObjectByType<StageASession>();var owner=s.GetComponent<OperationDirector>();var refuge=s.GetComponent<TramaRefuge>();
            using(var temp=new GardenTestData.Temp())
            {
                temp.Store.Write(GardenTestData.Checkpoint(8));Assert.IsTrue(owner.UseStore(temp.Store));Assert.IsTrue(refuge.RequestResume());Assert.IsTrue(owner.Continue());s.ConfirmAndStart();
                s.enabled=false;var target=s.Enemies.First();
                target.GetComponent<Rigidbody2D>().position=new Vector2(8.7f,0);Physics2D.SyncTransforms();
                target.ApplyFrost();target.ApplyResin();float resin=target.Status.ResinRemaining,before=target.Health;
                s.ResolveHit(target,new HitInfo(s.NextExecution(),Team.Player,HitSource.Channel,8,EffectKind.Impulso,origin:new Vector2(7,0)));
                Assert.AreEqual(24,before-target.Health,.001f); // Direct 8 + fracture 8 + one wall 8.
                Assert.AreEqual(0,target.Status.FrostRemaining);Assert.AreEqual(resin,target.Status.ResinRemaining,.001f);
                Assert.Less(target.Position.x,9.5f);s.enabled=true;s.Defeat();Assert.IsTrue(owner.ReturnToRefuge());
            }
            yield return new ExitPlayMode();
        }
        [UnityTest]
        public IEnumerator PostureKeepsStatusAndBurnTimersRunning()
        {
            yield return new EnterPlayMode();yield return Load();
            var s=Object.FindAnyObjectByType<StageASession>();var owner=s.GetComponent<OperationDirector>();var refuge=s.GetComponent<TramaRefuge>();
            using(var temp=new GardenTestData.Temp())
            {
                temp.Store.Write(GardenTestData.Checkpoint(8));Assert.IsTrue(owner.UseStore(temp.Store));Assert.IsTrue(refuge.RequestResume());Assert.IsTrue(owner.Continue());s.ConfirmAndStart();
                Assert.IsTrue(s.TrySpawnEnemy(EnemyKind.Jardinero,new Vector2(4,0)));
                var target=s.Enemies.Last();target.ApplyFrost();target.ApplyResin();target.ApplyBurn();target.Mark();
                float initialHealth=target.Health;
                for(int i=0;i<6;i++)s.ApplyImpulse(target,s.Player.Position);
                float started=s.Elapsed;
                for(int frame=0;frame<240 && s.Elapsed-started<1.04f;frame++)yield return new WaitForFixedUpdate();
                float elapsed=s.Elapsed-started;Assert.GreaterOrEqual(elapsed,1.04f);
                Assert.AreEqual(2-elapsed,target.Status.FrostRemaining,.04f);
                Assert.AreEqual(4-elapsed,target.Status.ResinRemaining,.04f);
                Assert.AreEqual(3,initialHealth-target.Health,.001f);Assert.IsTrue(target.Marked);
                for(int frame=0;frame<360 && s.Elapsed-started<3.1f;frame++)yield return new WaitForFixedUpdate();
                Assert.GreaterOrEqual(s.Elapsed-started,3.1f);Assert.IsFalse(target.Marked);
                s.Defeat();Assert.IsTrue(owner.ReturnToRefuge());
            }
            yield return new ExitPlayMode();
        }
        public static void At(StageASession s,Vector2 position){s.Player.Teleport(position);Physics2D.SyncTransforms();}
        static IEnumerator Load()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(GardenBootstrap.CampaignScene,new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;yield return null;yield return null;
        }
    }
}
