using System;
using System.IO;
using System.Linq;
using NoSpark.H14Gameplay;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.ViveroBeta;
using NoSpark.World;
using NUnit.Framework;
using UnityEngine;
using Object=UnityEngine.Object;

namespace NoSpark.H16Gameplay.Tests
{
    public sealed class ReturnSnapshotTests
    {
        [TestCase(false,false,false)]
        [TestCase(true,false,false)]
        [TestCase(true,true,false)]
        [TestCase(true,false,true)]
        [TestCase(true,true,true)]
        public void ValidServicesRoundTripIndependentlyOfReadState(bool foundry,bool reservoir,bool archive)
        {
            var save=new OperationSave{profile=new CampaignProfile{foundryRestored=foundry,
                reservoirRestored=reservoir,archiveRestored=archive}};
            string before=OperationSaveStore.Encode(save);
            var snapshot=CampaignReturnSnapshot.Capture(save,true,true,foundry,foundry);
            Assert.AreEqual(foundry?ReturnServiceState.Restored:ReturnServiceState.Pending,snapshot.Services[0].State);
            Assert.AreEqual(reservoir?ReturnServiceState.Restored:foundry?ReturnServiceState.Pending:ReturnServiceState.Locked,snapshot.Services[1].State);
            Assert.AreEqual(archive?ReturnServiceState.Restored:foundry?ReturnServiceState.Pending:ReturnServiceState.Locked,snapshot.Services[2].State);
            Assert.IsFalse(snapshot.HasAttempt);
            Assert.IsFalse(snapshot.CanResume);
            Assert.AreEqual("attempt_empty",snapshot.AttemptIcon);
            Assert.AreEqual(CampaignGuide.Next(save.profile,foundry,foundry),snapshot.Next);
            Assert.AreEqual(before,OperationSaveStore.Encode(save));
            var reloaded=OperationSaveStore.Decode(before);
            reloaded.profile.worldSeen=new[]{"world.record.kiln","world.record.service.reservoir",
                "world.record.service.archive",WorldFacts.ArchiveRecordId};
            var after=CampaignReturnSnapshot.Capture(reloaded,true,true,foundry,foundry);
            CollectionAssert.AreEqual(snapshot.Services.Select(s=>s.Text),after.Services.Select(s=>s.Text));
            Assert.AreEqual(snapshot.Next,after.Next);
            Assert.AreEqual(SectorState.PendingRestoration,WorldFacts.Sector(reloaded.profile,0,true,true));
            Assert.AreEqual(SectorState.Blocked,WorldFacts.Sector(reloaded.profile,4,true,true));
        }

        [TestCase(false,false)]
        [TestCase(true,false)]
        [TestCase(false,true)]
        [TestCase(true,true)]
        public void AvailabilityComesFromEachRealOperation(bool reservoir,bool archive)
        {
            var save=new OperationSave{profile=new CampaignProfile{foundryRestored=true}};
            var snapshot=CampaignReturnSnapshot.Capture(save,true,true,reservoir,archive);
            Assert.AreEqual(reservoir?ReturnServiceState.Pending:ReturnServiceState.Locked,snapshot.Services[1].State);
            Assert.AreEqual(archive?ReturnServiceState.Pending:ReturnServiceState.Locked,snapshot.Services[2].State);
            Assert.AreEqual(reservoir,snapshot.Next.Contains("Devolver el agua"));
            Assert.AreEqual(archive,snapshot.Next.Contains("Recuperar el Archivo"));
        }

        [Test]
        public void CompletedServicesRemainRestoredWhenContentIsUnavailable()
        {
            var save=new OperationSave{profile=new CampaignProfile{foundryRestored=true,reservoirRestored=true,archiveRestored=true}};
            var snapshot=CampaignReturnSnapshot.Capture(save,true,false,false,false);
            Assert.IsTrue(snapshot.Services.All(s=>s.State==ReturnServiceState.Restored));
            Assert.IsFalse(snapshot.Next.Contains("Objetivos disponibles"));
        }

        [Test]
        public void MissingFoundryEntryDoesNotAdvertiseAPlayableMission()
        {
            var snapshot=CampaignReturnSnapshot.Capture(new OperationSave(),true,false,false,false);
            Assert.AreEqual(ReturnServiceState.Locked,snapshot.Services[0].State);
            StringAssert.Contains("no está disponible",snapshot.Next);
        }

        [TestCase(CampaignOperation.Foundry,false,2)]
        [TestCase(CampaignOperation.Foundry,true,2)]
        [TestCase(CampaignOperation.Reservoir,false,4)]
        [TestCase(CampaignOperation.Reservoir,true,4)]
        [TestCase(CampaignOperation.Archive,false,5)]
        [TestCase(CampaignOperation.Archive,true,5)]
        public void ExistingCheckpointsRetainIdentityEconomyRouteAndSchema(CampaignOperation operation,bool destination,int schema)
        {
            var save=ReturnTestData.Checkpoint(operation,destination);
            Assert.IsTrue(save.Validate());
            var run=save.run;
            var session=run.session;
            string encoded=OperationSaveStore.Encode(save);
            StringAssert.Contains("\"schema\":"+schema,encoded);
            for(int i=0;i<3;i++)
            {
                var snapshot=CampaignReturnSnapshot.Capture(save,true,true,true,true);
                Assert.IsTrue(snapshot.CanResume);
                Assert.AreEqual("attempt_suspended",snapshot.AttemptIcon);
                Assert.AreEqual("Intento suspendido · "+CampaignGuide.Checkpoint(run),snapshot.Attempt);
                Assert.AreSame(run,save.run);
                Assert.AreSame(session,save.run.session);
                Assert.AreEqual(encoded,OperationSaveStore.Encode(save));
            }
            var reloaded=OperationSaveStore.Decode(encoded);
            Assert.AreEqual(encoded,OperationSaveStore.Encode(reloaded));
            Assert.AreEqual("Intento suspendido · "+CampaignGuide.Checkpoint(run),CampaignReturnSnapshot.Capture(reloaded,true,true,true,true).Attempt);
            Assert.IsFalse(CampaignGuide.Restored(save.profile,operation));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void UnusableSaveNeverLooksLikeAnEmptyOrRestoredCampaign(bool attempt)
        {
            var save=attempt?ReturnTestData.Checkpoint(CampaignOperation.Reservoir,true):new OperationSave();
            save.profile.foundryRestored=true;
            string before=JsonUtility.ToJson(save);
            var snapshot=CampaignReturnSnapshot.Capture(save,false,true,true,true);
            Assert.IsFalse(snapshot.Verified);
            Assert.IsFalse(snapshot.CanResume);
            Assert.AreEqual(attempt,snapshot.HasAttempt);
            Assert.IsTrue(snapshot.Services.All(s=>s.State==ReturnServiceState.Unverified));
            Assert.AreEqual("service_locked",snapshot.AttemptIcon);
            Assert.AreEqual(CampaignReturnSnapshot.Recovery,snapshot.Next);
            Assert.AreEqual(before,JsonUtility.ToJson(save));
        }

        [Test]
        public void MissingDataIsReportedWithoutRepairingIt()
        {
            Assert.IsFalse(CampaignReturnSnapshot.Capture(null,true,true,true,true).Verified);
            var save=new OperationSave{profile=null};
            Assert.IsFalse(CampaignReturnSnapshot.Capture(save,true,true,true,true).Verified);
            Assert.IsNull(save.profile);
            save=new OperationSave{run=new RunSave{session=null}};
            Assert.IsFalse(CampaignReturnSnapshot.Capture(save,true,true,true,true).Verified);
            Assert.IsNull(save.run.session);
        }

        [Test]
        public void SnapshotRetainsValuesAndTheNextCaptureUsesNewData()
        {
            var save=ReturnTestData.Checkpoint(CampaignOperation.Foundry,false);
            var previous=CampaignReturnSnapshot.Capture(save,true,true,false,false);
            string checkpoint=previous.Attempt;
            save.profile.foundryRestored=true; save.run=null;
            var current=CampaignReturnSnapshot.Capture(save,true,true,true,true);
            Assert.AreEqual(ReturnServiceState.Pending,previous.Services[0].State);
            Assert.AreEqual(checkpoint,previous.Attempt);
            Assert.IsTrue(previous.HasAttempt);
            Assert.AreEqual(ReturnServiceState.Restored,current.Services[0].State);
            Assert.IsFalse(current.HasAttempt);
        }

        [Test]
        public void ReadingFromDirectorPreservesDiskMessageAndLiveConsent()
        {
            var host=new GameObject("H16 read-only snapshot");
            try
            {
                using(var temp=new ReturnTestData.Store())
                {
                    temp.Value.Write(ReturnTestData.Checkpoint(CampaignOperation.Reservoir,true));
                    var owner=host.AddComponent<OperationDirector>();
                    Assert.IsTrue(owner.UseStore(temp.Value));
                    var run=owner.Save.run;
                    var review=new ReplacementReview(); review.Begin(run);
                    owner.Message="No se pudo guardar; conserva la sesión abierta. Prueba H16.";
                    string message=owner.Message;
                    byte[] disk=File.ReadAllBytes(temp.Path);
                    string before=JsonUtility.ToJson(owner.Save);
                    for(int i=0;i<5;i++)CampaignReturnSnapshot.From(owner,true);
                    Assert.AreEqual(message,owner.Message);
                    Assert.AreSame(run,review.Pending);
                    Assert.AreEqual(before,JsonUtility.ToJson(owner.Save));
                    CollectionAssert.AreEqual(disk,File.ReadAllBytes(temp.Path));
                    Assert.IsNull(owner.TakeRestorationNotice());
                    bool called=false;
                    review.Cancel();
                    Assert.IsFalse(review.Confirm(owner,()=>{called=true;return true;}));
                    Assert.IsFalse(called);
                    CollectionAssert.AreEqual(disk,File.ReadAllBytes(temp.Path));
                }
            }
            finally{Object.DestroyImmediate(host);}
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void MissingOrFailedOptionalResourcesKeepTextForEveryContractId(int failure)
        {
            int calls=0;
            var icons=new CampaignReturnIcons(path=>
            {
                calls++;
                StringAssert.StartsWith(CampaignReturnIcons.ResourceRoot,path);
                if(failure==1)throw new UnityException("simulated missing importer");
                if(failure==2)throw new ArgumentException("simulated resource failure");
                return null;
            });
            foreach(string id in CampaignReturnIcons.Contract)
            {Assert.IsNull(icons.Get(id)); Assert.IsNull(icons.Get(id));}
            Assert.AreEqual(7,calls);
            Assert.IsNull(icons.Get(null)); Assert.IsNull(icons.Get("../unexpected"));
            Assert.AreEqual(7,calls);
            foreach(int mask in new[]{0,1,3,5,7})
            {
                var save=new OperationSave{profile=new CampaignProfile{foundryRestored=(mask&1)!=0,
                    reservoirRestored=(mask&2)!=0,archiveRestored=(mask&4)!=0}};
                var snapshot=CampaignReturnSnapshot.Capture(save,true,true,(mask&1)!=0,(mask&1)!=0);
                foreach(var service in snapshot.Services)Assert.IsNotEmpty(service.Text);
                Assert.IsNotEmpty(snapshot.Attempt); Assert.IsNotEmpty(snapshot.Next);
            }
        }
    }

    internal static class ReturnTestData
    {
        internal const string Scene="Assets/NoSpark/H13Gameplay/Scenes/NoSpark_H13_El_Archivo_Recuerda.unity";

        // Valid published checkpoints. Destination fixtures resolve rewards through BetaState.
        // They test persistence/return contracts, not playing or beating a guardian.
        internal static OperationSave Checkpoint(CampaignOperation operation,bool destination)
        {
            bool unlocked=operation!=CampaignOperation.Foundry;
            var state=new BetaState{ExtendedCatalog=true,FoundryUnlocked=unlocked};
            if(destination)
            {
                state.ResolveOffer(false);
                var slots=operation==CampaignOperation.Reservoir?new[]{0,1,2,3,7}:Enumerable.Range(0,8).ToArray();
                foreach(int slot in slots){state.PayAndOffer(slot);state.ResolveOffer(false);}
            }
            var run=new RunSave
            {
                id="h16-"+operation+"-"+destination,operation=operation,economy=state.Capture(),
                session=new SessionCheckpoint{room=destination?(operation==CampaignOperation.Reservoir?12:15):0,
                    phase=(int)(destination?TrialPhase.Cleared:TrialPhase.Entry),maximum=100,integrity=94,
                    channels=new[]{new ChannelCheckpoint{effect=1,capacity=50,regen=8,charge=50},
                        new ChannelCheckpoint{trigger=1,shape=1,effect=2,capacity=50,regen=8,charge=50}}}
            };
            if(operation==CampaignOperation.Reservoir)
            {
                run.livingRoute=new LivingRoute{seed=1921,plan=2};
                if(destination)run.reservoir=new ReservoirProgress{access=true,intake=WaterRoute.North,
                    crossing=WaterRoute.South,channel=WaterRoute.North};
            }
            if(operation==CampaignOperation.Foundry && destination)run.restoration=new[]{true,true,true};
            if(operation==CampaignOperation.Archive && destination)
                run.archive=new ArchiveProgress{wing=ArchiveWing.Custody,fragments=7,recordOpened=true};
            return new OperationSave{run=run,profile=new CampaignProfile{foundryRestored=unlocked,
                worldSeen=new[]{"world.intro.skip"},worldVersion=1}};
        }

        internal sealed class Store : IDisposable
        {
            readonly string root=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"nospark-h16-"+Guid.NewGuid().ToString("N"));
            internal string Path=>System.IO.Path.Combine(root,"campaign.json");
            internal OperationSaveStore Value=>new OperationSaveStore(Path);
            public void Dispose(){if(Directory.Exists(root))Directory.Delete(root,true);}
        }
    }
}
