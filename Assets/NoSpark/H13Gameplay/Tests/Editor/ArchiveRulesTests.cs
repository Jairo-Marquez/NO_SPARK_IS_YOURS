using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.ViveroBeta;
using NoSpark.World;
using NUnit.Framework;
using UnityEngine;

namespace NoSpark.H13Gameplay.Tests
{
    public sealed class ArchiveRulesTests
    {
        [TestCase(ArchiveRoom.Gallery,"0,1",3)]
        [TestCase(ArchiveRoom.Labels,"0,1,3,2,4",31)]
        [TestCase(ArchiveRoom.Stacks,"0,1",3)]
        [TestCase(ArchiveRoom.Crossing,"0,2",5)]
        [TestCase(ArchiveRoom.Crossing,"1,2",6)]
        [TestCase(ArchiveRoom.Loom,"0,2,1,3",15)]
        [TestCase(ArchiveRoom.Collation,"0,1,3,4",27)]
        [TestCase(ArchiveRoom.Collation,"0,3,1,4",27)]
        [TestCase(ArchiveRoom.Counterweights,"0,1,2",7)]
        [TestCase(ArchiveRoom.Vault,"0,1,2",7)]
        [TestCase(ArchiveRoom.Echoes,"0,1,2",7)]
        public void SpaceRequiresItsOwnMechanismSequence(ArchiveRoom room,string order,int expectedMask)
        {
            var spec=ArchiveRoomSpec.Get(room);
            Assert.IsNotEmpty(spec.Cover);
            Assert.IsNotEmpty(spec.Controls);
            Assert.IsTrue(spec.Pulse.width>0);
            int mask=0;
            foreach(int action in order.Split(',').Select(int.Parse))
            {
                var result=ArchivePuzzle.Act(room,mask,action,true);
                Assert.IsTrue(result.Accepted,result.Message);
                mask=result.Mask;
            }
            Assert.AreEqual(expectedMask,mask);
            for(int gate=0;gate<spec.Gates.Length;gate++)
                Assert.AreEqual(room!=ArchiveRoom.Crossing || expectedMask==(gate==0?5:6),ArchivePuzzle.DoorOpen(room,gate,mask));
        }

        [TestCase(ArchiveRoom.Labels,1,2)]
        [TestCase(ArchiveRoom.Loom,1,1)]
        [TestCase(ArchiveRoom.Collation,3,2)]
        public void WrongSequenceClearsSamplesButPreservesTheClue(ArchiveRoom room,int oldMask,int action)
        {
            var result=ArchivePuzzle.Act(room,oldMask,action,false);
            Assert.IsFalse(result.Accepted);
            Assert.AreEqual(1,result.Mask);
        }

        [TestCase(ArchiveRoom.Stacks)]
        [TestCase(ArchiveRoom.Counterweights)]
        public void CoverMustReachItsAnchorAndCanRetryAfterReversal(ArchiveRoom room)
        {
            Assert.IsTrue(ArchivePuzzle.Act(room,0,0,false).ShiftCover);
            Assert.IsTrue(ArchivePuzzle.Act(room,1,0,false).ShiftCover);
            Assert.IsFalse(ArchivePuzzle.Act(room,1,1,false).Accepted);
            Assert.IsTrue(ArchivePuzzle.Act(room,1,1,true).Accepted);
        }

        [Test] public void CoverWarnsOneSecondAndRecoversBeforeAnotherRequest()
        {
            var motion=new CoverMotion();
            Assert.IsTrue(motion.Request());
            motion.Step(.99f,false,(_,__)=>true);
            Assert.AreEqual(CoverPhase.Warning,motion.Phase);
            Assert.AreEqual(0f,motion.Position);
            motion.Step(.02f,false,(_,__)=>true);
            Assert.AreEqual(CoverPhase.Moving,motion.Phase);
            motion.Step(CoverMotion.TravelTime,false,(_,__)=>true);
            Assert.AreEqual(1f,motion.Position);
            Assert.IsTrue(motion.ReachedSecond);
            Assert.AreEqual(CoverPhase.Recovery,motion.Phase);
            Assert.IsFalse(motion.Request());
            motion.Step(CoverMotion.RecoveryTime+.01f,false,(_,__)=>true);
            Assert.AreEqual(CoverPhase.Safe,motion.Phase);
            Assert.IsTrue(motion.Request());
            Assert.AreEqual(0f,motion.Destination);
        }

        [Test] public void CoverReversesWithoutEnteringABlockedStepAndWaitsIfRetreatIsBlocked()
        {
            var motion=new CoverMotion();
            motion.Request();
            motion.Step(1.01f,false,(_,__)=>true);
            motion.Step(.2f,false,(_,__)=>true);
            float clear=motion.Position;
            motion.Step(.2f,false,(_,__)=>false);
            Assert.IsTrue(motion.Retreating);
            Assert.AreEqual(clear,motion.Position);
            motion.Step(.2f,false,(_,__)=>false);
            Assert.AreEqual(clear,motion.Position);
            motion.Step(.6f,false,(_,__)=>true);
            Assert.AreEqual(0f,motion.Position);
            Assert.AreEqual(CoverPhase.Recovery,motion.Phase);
            Assert.IsFalse(motion.ReachedSecond);
        }

        [Test] public void ClearedCoverRebuildsAtItsVerifiedSecondAnchor()
        {
            var motion=new CoverMotion(atSecondAnchor:true);
            Assert.AreEqual(CoverPhase.Safe,motion.Phase);
            Assert.AreEqual(1f,motion.Position);
            Assert.IsTrue(motion.ReachedSecond);
            Assert.IsTrue(motion.Request());
            Assert.AreEqual(0f,motion.Destination);
        }

        [Test] public void CoverEnvelopeChecksActorRadiusAcrossTheEntireStep()
        {
            var swept=CoverMotion.Swept(new Vector2(0,-1),new Vector2(0,1),new Vector2(.8f,1f));
            Assert.IsTrue(CoverMotion.Overlaps(swept,new Vector2(.65f,0),.31f));
            Assert.IsFalse(CoverMotion.Overlaps(swept,new Vector2(1.1f,0),.31f));
            Assert.IsFalse(CoverMotion.Overlaps(swept,new Vector2(0,2),.31f));
        }

        [Test] public void ReadAndCustodyHaveEightSpacesEachAndFourExclusive()
        {
            var read=new ArchiveProgress{wing=ArchiveWing.Reading};
            var custody=new ArchiveProgress{wing=ArchiveWing.Custody};
            var a=Enumerable.Range(0,8).Select(read.TemplateAt).ToArray();
            var b=Enumerable.Range(0,8).Select(custody.TemplateAt).ToArray();
            Assert.AreEqual(8,a.Distinct().Count());
            Assert.AreEqual(8,b.Distinct().Count());
            CollectionAssert.AreEquivalent(new[]{ArchiveRoom.Loom,ArchiveRoom.Collation},a.Except(b));
            CollectionAssert.AreEquivalent(new[]{ArchiveRoom.Counterweights,ArchiveRoom.Vault},b.Except(a));
            Assert.AreEqual(ArchiveRoom.Guardian,a[7]);
            Assert.AreEqual(ArchiveRoom.Guardian,b[7]);
            Assert.AreEqual(ArchiveRoomSpec.Count,a.Union(b).Count());
        }

        [TestCase(false,false,false,SectorState.Blocked)]
        [TestCase(true,false,false,SectorState.Blocked)]
        [TestCase(true,false,true,SectorState.Available)]
        [TestCase(true,true,false,SectorState.Restored)]
        [TestCase(true,true,true,SectorState.Restored)]
        public void ArchiveMapUsesSceneCapabilityAndConfirmedFlag(bool foundry,bool archive,bool capability,SectorState expected)
        {
            var profile=new CampaignProfile{foundryRestored=foundry,archiveRestored=archive};
            Assert.AreEqual(expected,WorldFacts.Sector(profile,3,false,capability));
            Assert.AreEqual(SectorState.PendingRestoration,WorldFacts.Sector(profile,0));
            Assert.IsFalse(profile.reservoirRestored);
        }

        [TestCase(-1,ArchiveWing.Reading,false)]
        [TestCase(0,ArchiveWing.Reading,true)]
        [TestCase(2,ArchiveWing.Custody,false)]
        [TestCase(3,ArchiveWing.Reading,false)]
        [TestCase(3,ArchiveWing.Custody,false)]
        [TestCase(5,ArchiveWing.Reading,true)]
        [TestCase(5,ArchiveWing.Custody,false)]
        [TestCase(7,ArchiveWing.Custody,false)]
        public void CheckpointRoundTripRestoresRoomFragmentsAndOffer(int slot,ArchiveWing wing,bool pending)
        {
            var before=ArchiveTestSaves.Make(slot,wing,pending);
            var serialized=OperationSaveStore.Encode(before);
            StringAssert.Contains("\"schema\":5",serialized);
            var after=OperationSaveStore.Decode(serialized);
            Assert.AreEqual(before.run.archive.fragments,after.run.archive.fragments);
            Assert.AreEqual(before.run.archive.wing,after.run.archive.wing);
            Assert.AreEqual(before.run.archive.roomMask,after.run.archive.roomMask);
            Assert.AreEqual(pending,after.run.economy.offerPending);
            Assert.IsFalse(after.profile.archiveRestored);
            if(slot<0)return;
            Assert.IsTrue(BetaState.TryRestore(after.run.economy,out var economy));
            Assert.IsFalse(economy.PayAndOffer(slot));
            Assert.AreEqual(before.run.economy.money,after.run.economy.money);
        }

        [TestCase(ArchiveWing.Reading)]
        [TestCase(ArchiveWing.Custody)]
        public void WorkshopKeepsChosenWingAndDoesNotAddAReceipt(ArchiveWing wing)
        {
            var save=ArchiveTestSaves.Make(3,wing);
            save.run.session.phase=(int)TrialPhase.Workshop;
            save.run.economy.atWorkshop=true;
            var loaded=OperationSaveStore.Decode(OperationSaveStore.Encode(save));
            Assert.AreEqual(wing,loaded.run.archive.wing);
            Assert.AreEqual(4,loaded.run.economy.paid.Length);
            Assert.IsTrue(loaded.run.economy.atWorkshop);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void RejectsCrossOperationAndPrematureMilestones(int invalid)
        {
            var save=ArchiveTestSaves.Make(5,ArchiveWing.Custody);
            switch(invalid)
            {
                case 0:save.profile.foundryRestored=false;break;
                case 1:save.run.archive.recordOpened=true;break;
                case 2:save.run.archive.roomMask=27;break;
                case 3:save.run.economy.paid=new[]{0,1,2,3,4};break;
                case 4:save.run.archive.wing=ArchiveWing.Undecided;break;
                case 5:save.run.operation=CampaignOperation.Foundry;break;
            }
            Assert.Throws<InvalidDataException>(()=>OperationSaveStore.Encode(save));
        }

        [Test] public void AnOpenedRecordIsStillAResumableAttemptBeforeConfirmation()
        {
            var save=ArchiveTestSaves.Make(7,ArchiveWing.Reading);
            save.run.archive.recordOpened=true;
            var load=OperationSaveStore.Decode(OperationSaveStore.Encode(save));
            Assert.IsTrue(load.run.archive.recordOpened);
            Assert.IsFalse(load.profile.archiveRestored);
            save.run.economy.offerPending=true;
            Assert.Throws<InvalidDataException>(()=>OperationSaveStore.Encode(save));
        }

        [Test] public void ConfirmedProfileRoundTripsWithoutCreatingAnAttempt()
        {
            var save=new OperationSave{profile=new CampaignProfile{foundryRestored=true,archiveRestored=true}};
            var load=OperationSaveStore.Decode(OperationSaveStore.Encode(save));
            Assert.IsTrue(load.profile.archiveRestored);
            Assert.IsFalse(load.profile.reservoirRestored);
            Assert.IsNull(load.run);
        }

        [TestCase(ShapeKind.Semilla)]
        [TestCase(ShapeKind.Retorno)]
        public void ArchiveCheckpointKeepsReservoirShapeOnlyAfterTheReservoirMilestone(ShapeKind shape)
        {
            var save=ArchiveTestSaves.Make(6,ArchiveWing.Reading);
            save.run.economy.equipped[1].value=(int)shape;
            save.run.session.channels[0].shape=(int)shape;
            Assert.Throws<InvalidDataException>(()=>OperationSaveStore.Encode(save));
            save.profile.reservoirRestored=true;
            var load=OperationSaveStore.Decode(OperationSaveStore.Encode(save));
            Assert.AreEqual((int)shape,load.run.economy.equipped[1].value);
            Assert.AreEqual((int)shape,load.run.session.channels[0].shape);
            Assert.IsFalse(load.profile.archiveRestored);
        }

        [Test] public void H12EnvelopeWithoutH13FieldsStillDecodes()
        {
            var save=ArchiveTestSaves.Make(-1,ArchiveWing.Reading);
            save.run.operation=CampaignOperation.Reservoir;
            save.run.livingRoute=new LivingRoute{plan=1,seed=273};
            save.run.reservoir=new ReservoirProgress{intake=WaterRoute.North,crossing=WaterRoute.South,access=true};
            save.profile.reservoirRestored=true;
            save.run.economy.equipped[1].value=(int)ShapeKind.Semilla;
            save.run.session.channels[0].shape=(int)ShapeKind.Semilla;
            var envelope=JsonUtility.FromJson<LegacyEnvelope>(OperationSaveStore.Encode(save));
            var document=JsonUtility.FromJson<LegacyDocument>(envelope.payload);
            document.profileJson=document.profileJson.Replace(",\"archiveRestored\":false","");
            document.runJson=Regex.Replace(document.runJson,",\"archive\":\\{[^}]*\\}","");
            StringAssert.DoesNotContain("\"archiveRestored\"",document.profileJson);
            StringAssert.DoesNotContain("\"archive\"",document.runJson);
            envelope.payload=JsonUtility.ToJson(document);
            using(var hash=SHA256.Create())
                envelope.sha256=BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(envelope.payload))).Replace("-","").ToLowerInvariant();
            var decoded=OperationSaveStore.Decode(JsonUtility.ToJson(envelope));
            Assert.AreEqual(4,envelope.schema);
            Assert.AreEqual(CampaignOperation.Reservoir,decoded.run.operation);
            Assert.AreEqual(273,decoded.run.livingRoute.seed);
            Assert.IsTrue(decoded.run.archive.Empty);
            Assert.AreEqual((int)ShapeKind.Semilla,decoded.run.session.channels[0].shape);
        }

        [Serializable] sealed class LegacyEnvelope{public int schema;public string payload,sha256;}
        [Serializable] sealed class LegacyDocument
        {
            public int modelSchema;
            public string profileJson,runJson;
            public float textScale,damageHelp,enemyTempo;
            public bool reduceFlashes;
        }
    }

    internal static class ArchiveTestSaves
    {
        internal static OperationSave Make(int slot,ArchiveWing wing,bool pending=false)
        {
            var state=new BetaState{ExtendedCatalog=true,FoundryUnlocked=true};
            state.ResolveOffer(false);
            var progress=new ArchiveProgress();
            int[] masks={3,31,3,wing==ArchiveWing.Reading?5:6,wing==ArchiveWing.Reading?15:7,
                wing==ArchiveWing.Reading?27:7,7,0};
            for(int i=0;i<=slot;i++)
            {
                progress=progress.Commit(8+i,masks[i]);
                Assert.IsTrue(state.PayAndOffer(i));
                if(i<slot || !pending)Assert.IsTrue(state.ResolveOffer(false));
            }
            return new OperationSave
            {
                profile=new CampaignProfile{foundryRestored=true},
                run=new RunSave
                {
                    id="h13-checkpoint",
                    operation=CampaignOperation.Archive,
                    archive=progress,
                    economy=state.Capture(),
                    session=new SessionCheckpoint
                    {
                        room=slot<0?8:8+slot,phase=(int)(slot<0?TrialPhase.Entry:TrialPhase.Cleared),
                        maximum=100,integrity=100,channels=new[]{
                            new ChannelCheckpoint{effect=1,capacity=50,charge=50,regen=8},
                            new ChannelCheckpoint{trigger=1,shape=1,effect=2,capacity=50,charge=50,regen=8}}
                    }
                }
            };
        }
    }
}
