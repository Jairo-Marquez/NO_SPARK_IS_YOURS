using System;
using System.Collections;
using System.IO;
using System.Linq;
using NoSpark.H08Expedition;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.ViveroBeta;
using NoSpark.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace NoSpark.H14Gameplay.Tests
{
    public sealed class CampaignTests
    {
        const string Scene="Assets/NoSpark/H13Gameplay/Scenes/NoSpark_H13_El_Archivo_Recuerda.unity";
        const string IntroSkipped="world.intro.skip";

        [TestCase(false,false,false,0)]
        [TestCase(true,false,false,1)]
        [TestCase(true,true,false,2)]
        [TestCase(true,false,true,2)]
        [TestCase(true,true,true,3)]
        public void JournalUsesOnlyPermanentFacts(bool foundry,bool reservoir,bool archive,int count)
        {
            var profile=new CampaignProfile{foundryRestored=foundry,reservoirRestored=reservoir,archiveRestored=archive};
            Assert.AreEqual(count,CampaignGuide.Journal(profile).Count());
            Assert.AreEqual(SectorState.PendingRestoration,WorldFacts.Sector(profile,0,true,true));
            Assert.AreEqual(SectorState.Blocked,WorldFacts.Sector(profile,4,true,true));
            Assert.AreEqual(archive?SectorState.Restored:foundry?SectorState.Available:SectorState.Blocked,
                WorldFacts.Sector(profile,3,true,true));
        }

        [Test] public void JournalDoesNotRevealTheArchiveRecordUntilRead()
        {
            var profile=new CampaignProfile{foundryRestored=true,archiveRestored=true,viveroClue=true};
            Assert.IsFalse(CampaignGuide.Journal(profile).Any(l=>l.Contains("Quietud")));
            profile.worldSeen=new[]{"world.record.archive.quietud"};
            StringAssert.Contains("motivo concreto sigue abierto",CampaignGuide.Journal(profile).Last());
            StringAssert.Contains("Devolver el agua",CampaignGuide.Next(profile,true,true));
        }

        [TestCase(CampaignOperation.Foundry,2)]
        [TestCase(CampaignOperation.Reservoir,4)]
        [TestCase(CampaignOperation.Archive,5)]
        public void PublishedCheckpointEnvelopesRoundTrip(CampaignOperation operation,int envelope)
        {
            var save=Checkpoint(operation);
            string encoded=OperationSaveStore.Encode(save);
            StringAssert.Contains("\"schema\":"+envelope,encoded);
            var restored=OperationSaveStore.Decode(encoded);
            Assert.AreEqual(save.run.id,restored.run.id);
            Assert.AreEqual(save.run.session.room,restored.run.session.room);
            Assert.AreEqual(save.run.economy.money,restored.run.economy.money);
            Assert.AreEqual(save.run.livingRoute.seed,restored.run.livingRoute.seed);
            Assert.AreEqual(save.run.archive.wing,restored.run.archive.wing);
            Assert.IsFalse(restored.profile.archiveRestored);
            Assert.IsFalse(restored.profile.reservoirRestored);
            if(operation==CampaignOperation.Archive)
            {
                Assert.IsTrue(restored.run.archive.recordOpened);
                StringAssert.Contains("retorno pendiente",CampaignGuide.Checkpoint(restored.run));
            }
        }

        [UnityTest]
        public IEnumerator NewProfileStartsAtPhysicalRefugeAndCanLeaveAndResumeFromThere()
        {
            yield return new EnterPlayMode();
            yield return Load();
            var session=Object.FindAnyObjectByType<StageASession>();
            var owner=session.GetComponent<OperationDirector>();
            var refuge=session.GetComponent<TramaRefuge>();
            var connector=session.GetComponent<H08ExpeditionController>();
            using(var temp=new TestStore())
            {
                temp.Store.Write(new OperationSave{profile=new CampaignProfile{worldSeen=new[]{IntroSkipped}}});
                Assert.IsTrue(owner.UseStore(temp.Store));
                refuge.SuspendPresentation();refuge.RestorePresentation();
                yield return null;
                Assert.IsTrue(refuge.Active);
                Assert.IsTrue(owner.RequireReplacementConfirmation);
                Assert.IsFalse(owner.ReservoirAvailable);
                Assert.IsFalse(owner.ArchiveAvailable);
                Assert.AreEqual(TramaRefuge.Arrival,session.Player.Position);
                Assert.IsTrue(refuge.RequestNewAttempt(),owner.Message);
                Assert.IsTrue(connector.Active);
                Assert.IsTrue(temp.Store.Read(out _).run.h08Exploration);
                Assert.IsTrue(connector.ReturnToRefuge());
                yield return null;
                byte[] prior=File.ReadAllBytes(temp.Path);
                Assert.IsFalse(refuge.RequestNewAttempt());
                CollectionAssert.AreEqual(prior,File.ReadAllBytes(temp.Path));
                Assert.IsTrue(refuge.RequestResume(),owner.Message);
                Assert.IsTrue(connector.Active);
                Assert.IsFalse(temp.Store.Read(out _).profile.foundryRestored);
            }
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator H12AndH13ResumeAndReplacementNeedsLiveConsentEvenAfterWriteFailure()
        {
            yield return new EnterPlayMode();
            using(var temp=new TestStore())
            {
                foreach(var operation in new[]{CampaignOperation.Reservoir,CampaignOperation.Archive})
                {
                    temp.Store.Write(Checkpoint(operation));
                    yield return Load();
                    var session=Object.FindAnyObjectByType<StageASession>();
                    var owner=session.GetComponent<OperationDirector>();
                    var refuge=session.GetComponent<TramaRefuge>();
                    Assert.IsTrue(owner.UseStore(new OperationSaveStore(temp.Path)));
                    var pending=owner.Save.run;
                    byte[] before=File.ReadAllBytes(temp.Path);
                    var review=new ReplacementReview();
                    review.Begin(pending);
                    Assert.AreSame(pending,review.Pending);
                    review.Cancel();
                    Assert.IsFalse(review.Confirm(owner,refuge.RequestArchive));
                    Assert.IsFalse(refuge.RequestArchive());
                    Assert.IsFalse(owner.ConfirmReplacement(Checkpoint(operation).run,refuge.RequestArchive));
                    CollectionAssert.AreEqual(before,File.ReadAllBytes(temp.Path));
                    Assert.AreSame(pending,owner.Save.run);

                    // Confirmation tries to write, then fails because neither disk copy is valid.
                    File.Delete(temp.Path+".bak");
                    File.WriteAllText(temp.Path,"{escritura interrumpida");
                    Assert.IsFalse(owner.ConfirmReplacement(pending,refuge.RequestArchive));
                    Assert.AreSame(pending,owner.Save.run);
                    Assert.IsTrue(owner.InRefuge);
                    Assert.IsTrue(refuge.Active);
                    Assert.IsFalse(owner.Save.profile.archiveRestored);
                    Assert.IsFalse(owner.Save.profile.reservoirRestored);
                    StringAssert.Contains("No se pudo guardar",owner.Message);
                    File.WriteAllBytes(temp.Path,before);

                    Assert.IsTrue(refuge.RequestResume(),owner.Message);
                    Assert.AreEqual(operation,owner.ActiveOperation);
                    Assert.AreEqual(pending.session.room,session.RoomIndex);
                    Assert.AreEqual(pending.id,owner.Save.run.id);
                    Assert.AreEqual(pending.economy.money,owner.State.Money);
                    Assert.AreEqual(pending.livingRoute.seed,owner.RoutePlan.seed);
                    Assert.AreEqual(pending.archive.wing,owner.ArchiveState.wing);
                    CollectionAssert.AreEqual(before,File.ReadAllBytes(temp.Path));
                    Assert.IsTrue(owner.ReturnToRefuge());
                    yield return null;
                    Assert.IsTrue(owner.ConfirmReplacement(owner.Save.run,refuge.RequestArchive));
                    Assert.AreNotEqual(pending.id,temp.Store.Read(out _).run.id);
                    Assert.IsFalse(owner.Save.profile.archiveRestored);
                }
            }
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator EachConfirmedServicePersistsAndAnInterruptedWriteCannotAnnounceRestoration()
        {
            yield return new EnterPlayMode();
            using(var temp=new TestStore())
            {
                foreach(var operation in new[]{CampaignOperation.Foundry,CampaignOperation.Reservoir,CampaignOperation.Archive})
                {
                    temp.Store.Write(Checkpoint(operation));
                    yield return Load();
                    var session=Object.FindAnyObjectByType<StageASession>();
                    var owner=session.GetComponent<OperationDirector>();
                    var refuge=session.GetComponent<TramaRefuge>();
                    Assert.IsTrue(owner.UseStore(temp.Store));
                    Assert.IsTrue(refuge.RequestResume(),owner.Message);
                    if(operation==CampaignOperation.Archive)
                    {
                        Assert.IsTrue(owner.Continue());
                        session.Player.Teleport(RoomLayout.Exit);Physics2D.SyncTransforms();
                    }
                    byte[] valid=File.ReadAllBytes(temp.Path);
                    File.Delete(temp.Path+".bak");
                    File.WriteAllText(temp.Path,"{escritura interrumpida");
                    Assert.IsFalse(Complete(owner,operation));
                    Assert.IsFalse(CampaignGuide.Restored(owner.Save.profile,operation));
                    Assert.IsNotNull(owner.Save.run);
                    Assert.IsNull(owner.TakeRestorationNotice());
                    File.WriteAllBytes(temp.Path,valid);

                    Assert.IsTrue(Complete(owner,operation),owner.Message);
                    Assert.IsTrue(CampaignGuide.Restored(temp.Store.Read(out _).profile,operation));
                    Assert.IsNull(temp.Store.Read(out _).run);
                    // The real refuge consumes the notice once on arrival.
                    yield return null;
                    Assert.IsTrue(refuge.Active);
                    Assert.IsNull(owner.TakeRestorationNotice());
                    AssertService(session,operation);
                    yield return Load();
                    session=Object.FindAnyObjectByType<StageASession>();
                    owner=session.GetComponent<OperationDirector>();
                    refuge=session.GetComponent<TramaRefuge>();
                    Assert.IsTrue(owner.UseStore(new OperationSaveStore(temp.Path)));
                    refuge.SuspendPresentation();refuge.RestorePresentation();
                    yield return null;
                    Assert.IsTrue(CampaignGuide.Restored(owner.Save.profile,operation));
                    Assert.IsNull(owner.TakeRestorationNotice());
                    AssertService(session,operation);
                }
            }
            yield return new ExitPlayMode();
        }

        static bool Complete(OperationDirector director,CampaignOperation operation)
        {
            switch(operation)
            {
                case CampaignOperation.Foundry:return director.CompleteOperation();
                case CampaignOperation.Reservoir:return director.CompleteReservoir();
                default:return director.CompleteArchive();
            }
        }

        static void AssertService(StageASession session,CampaignOperation operation)
        {
            var sprites=session.GetComponentsInChildren<SpriteRenderer>();
            if(operation==CampaignOperation.Foundry)
            {
                var oven=sprites.Single(r=>r.name=="Horno: encendido / apagado");
                Assert.Greater(oven.color.r,.5f);
            }
            else
            {
                string marker=operation==CampaignOperation.Reservoir?"Canaleta del Embalse · agua":"Proyector del Archivo · activo";
                Assert.IsTrue(sprites.Any(r=>r.name==marker));
                if(operation==CampaignOperation.Archive)
                    Assert.IsTrue(sprites.Any(r=>r.name=="Proyección del registro recuperado"));
            }
        }

        internal static IEnumerator Load()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Scene,new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
        }

        internal static OperationSave Checkpoint(CampaignOperation operation)
        {
            var state=new BetaState{ExtendedCatalog=true,FoundryUnlocked=operation!=CampaignOperation.Foundry};
            state.ResolveOffer(false);
            int[] slots=operation==CampaignOperation.Reservoir?new[]{0,1,2,3,7}:Enumerable.Range(0,8).ToArray();
            foreach(int slot in slots){state.PayAndOffer(slot);state.ResolveOffer(false);}
            var run=new RunSave
            {
                id=Guid.NewGuid().ToString("N"),operation=operation,economy=state.Capture(),
                session=new SessionCheckpoint{room=operation==CampaignOperation.Reservoir?12:15,
                    phase=(int)TrialPhase.Cleared,maximum=100,integrity=94,channels=new[]{
                        new ChannelCheckpoint{effect=1,capacity=50,regen=8,charge=50},
                        new ChannelCheckpoint{trigger=1,shape=1,effect=2,capacity=50,regen=8,charge=50}}}
            };
            if(operation==CampaignOperation.Foundry)run.restoration=new[]{true,true,true};
            if(operation==CampaignOperation.Reservoir)
            {
                run.livingRoute=new LivingRoute{seed=1921,plan=2};
                run.reservoir=new ReservoirProgress{access=true,intake=WaterRoute.North,crossing=WaterRoute.South,channel=WaterRoute.North};
            }
            if(operation==CampaignOperation.Archive)
            {
                run.archive=new ArchiveProgress{wing=ArchiveWing.Custody,fragments=7,roomMask=0,recordOpened=true};
            }
            return new OperationSave{run=run,profile=new CampaignProfile{foundryRestored=operation!=CampaignOperation.Foundry,
                worldSeen=new[]{IntroSkipped},worldVersion=1}};
        }

        internal sealed class TestStore : IDisposable
        {
            readonly string folder=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"nospark-h14-"+Guid.NewGuid().ToString("N"));
            public string Path=>System.IO.Path.Combine(folder,"campaign.json");
            public OperationSaveStore Store=>new OperationSaveStore(Path);
            public void Dispose(){if(Directory.Exists(folder))Directory.Delete(folder,true);}
        }
    }
}
