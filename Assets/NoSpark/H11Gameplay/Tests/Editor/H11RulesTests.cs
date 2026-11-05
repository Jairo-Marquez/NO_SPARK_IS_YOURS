using System;
using System.IO;
using NoSpark.H11Gameplay;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.ViveroBeta;
using NoSpark.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NoSpark.H11Gameplay.Tests
{
    public sealed class H11RulesTests
    {
        internal static ReservoirProgress Access => new ReservoirProgress
            { intake=WaterRoute.South,crossing=WaterRoute.North,access=true };

        internal static OperationSave Save(ReservoirProgress water, bool cleared, bool pending=false)
        {
            var state=new BetaState{ExtendedCatalog=true,FoundryUnlocked=true};
            Assert.IsTrue(state.ResolveOffer(false));
            if(cleared)
            {
                Assert.IsTrue(state.PayAndOffer(7));
                if(!pending)Assert.IsTrue(state.ResolveOffer(false));
            }
            return new OperationSave
            {
                profile=new CampaignProfile{foundryRestored=true},
                run=new RunSave
                {
                    id="reservoir-fixture",operation=CampaignOperation.Reservoir,reservoir=water,economy=state.Capture(),
                    session=new SessionCheckpoint
                    {
                        room=8,phase=(int)(cleared?TrialPhase.Cleared:TrialPhase.Entry),integrity=79,maximum=100,
                        channels=new[] { new ChannelCheckpoint{effect=1,capacity=50,regen=8,charge=50},
                            new ChannelCheckpoint{trigger=1,shape=1,effect=2,capacity=50,regen=8,charge=50} }
                    }
                }
            };
        }

        [TestCase(false,false,false,SectorState.Blocked)]
        [TestCase(false,false,true,SectorState.Blocked)]
        [TestCase(true,false,false,SectorState.Blocked)]
        [TestCase(true,false,true,SectorState.Available)]
        [TestCase(true,true,true,SectorState.Restored)]
        [TestCase(true,true,false,SectorState.Restored)]
        public void MapUsesPermanentProgressAndSceneCapability(bool foundry,bool restored,bool available,SectorState expected)
        {
            var p=new CampaignProfile{foundryRestored=foundry,reservoirRestored=restored};
            Assert.AreEqual(expected,WorldFacts.Sector(p,2,available));
            Assert.AreEqual(SectorState.PendingRestoration,WorldFacts.Sector(p,0,available));
            Assert.AreEqual(SectorState.Blocked,WorldFacts.Sector(p,3,available));
        }

        [TestCase(false,false,false)]
        [TestCase(true,false,false)]
        [TestCase(false,true,false)]
        [TestCase(true,true,true)]
        public void AcumuladoraRequiresBothMilestones(bool foundry,bool reservoir,bool expected)
        {
            var p=new CampaignProfile{foundryRestored=foundry,reservoirRestored=reservoir};
            Assert.AreEqual(expected,p.Select(3));
            if(expected){Assert.AreEqual(90,p.Maximum);Assert.AreEqual(8,p.Regen);}
        }

        [TestCase(ReservoirAction.IntakeNorth,ReservoirAction.BridgeNorth,WaterRoute.North,WaterRoute.North)]
        [TestCase(ReservoirAction.IntakeNorth,ReservoirAction.BridgeSouth,WaterRoute.North,WaterRoute.South)]
        [TestCase(ReservoirAction.IntakeSouth,ReservoirAction.BridgeNorth,WaterRoute.South,WaterRoute.North)]
        [TestCase(ReservoirAction.IntakeSouth,ReservoirAction.BridgeSouth,WaterRoute.South,WaterRoute.South)]
        public void FourBranchesReachTheGateExactlyOnce(ReservoirAction a,ReservoirAction b,WaterRoute first,WaterRoute second)
        {
            ReservoirProgress p=default;
            Assert.IsTrue(p.TryApply(a,TrialPhase.Entry,false,out var intake));
            Assert.IsFalse(intake.TryApply(a,TrialPhase.Entry,false,out _));
            Assert.IsTrue(intake.TryApply(b,TrialPhase.Entry,false,out var bridge));
            Assert.IsFalse(bridge.TryApply(b,TrialPhase.Entry,false,out _));
            Assert.IsTrue(bridge.TryApply(ReservoirAction.EnterArena,TrialPhase.Entry,false,out var gate));
            Assert.IsFalse(gate.TryApply(ReservoirAction.EnterArena,TrialPhase.Entry,false,out _));
            Assert.IsTrue(Hydraulics.FirstOpen(gate,first));
            Assert.IsFalse(Hydraulics.FirstOpen(gate,first==WaterRoute.North?WaterRoute.South:WaterRoute.North));
            Assert.IsTrue(Hydraulics.SecondOpen(gate,second));
            Assert.IsFalse(Hydraulics.SecondOpen(gate,second==WaterRoute.North?WaterRoute.South:WaterRoute.North));
        }

        [TestCase(ReservoirAction.BridgeNorth,TrialPhase.Entry)]
        [TestCase(ReservoirAction.BridgeSouth,TrialPhase.Entry)]
        [TestCase(ReservoirAction.EnterArena,TrialPhase.Entry)]
        [TestCase(ReservoirAction.ChannelNorth,TrialPhase.Entry)]
        [TestCase(ReservoirAction.IntakeNorth,TrialPhase.Combat)]
        [TestCase(ReservoirAction.ChannelSouth,TrialPhase.Defeated)]
        public void RefusesWrongOrderOrCombat(ReservoirAction action,TrialPhase phase)
        {
            ReservoirProgress progress=default;
            Assert.IsFalse(progress.TryApply(action,phase,false,out var unchanged));
            Assert.IsTrue(unchanged.Empty);
        }

        [TestCase(ReservoirAction.ChannelNorth,WaterRoute.North)]
        [TestCase(ReservoirAction.ChannelSouth,WaterRoute.South)]
        public void ServiceChoiceRequiresVictoryAndResolvedOffer(ReservoirAction action,WaterRoute side)
        {
            var progress=Access;
            Assert.IsFalse(progress.TryApply(action,TrialPhase.Combat,false,out _));
            Assert.IsFalse(progress.TryApply(action,TrialPhase.Cleared,true,out _));
            Assert.IsFalse(progress.CanComplete(TrialPhase.Cleared,false));
            Assert.IsTrue(progress.TryApply(action,TrialPhase.Cleared,false,out var next));
            Assert.AreEqual(side,next.channel);
            Assert.IsFalse(next.TryApply(action,TrialPhase.Cleared,false,out _));
            Assert.IsFalse(next.CanComplete(TrialPhase.Cleared,true));
            Assert.IsTrue(next.CanComplete(TrialPhase.Cleared,false));
        }

        [TestCase(.01f,FlowPhase.Warning)]
        [TestCase(.99f,FlowPhase.Warning)]
        [TestCase(1f,FlowPhase.Active)]
        [TestCase(2.99f,FlowPhase.Active)]
        [TestCase(3f,FlowPhase.Recovery)]
        [TestCase(5.1f,FlowPhase.Recovery)]
        public void CurrentAdvertisesItsWindow(float clock,FlowPhase phase)
        {
            var field=new Rect(-1,-1,2,2);
            Assert.AreEqual(phase,Hydraulics.Phase(clock));
            float expected=phase==FlowPhase.Active?25f/32:0;
            Assert.AreEqual(expected,Hydraulics.Displacement(field,Vector2.zero,Vector2.right,clock,1).x);
            Assert.AreEqual(Vector2.zero,Hydraulics.Displacement(field,Vector2.right*2,Vector2.right,clock,1));
        }

        [TestCase(false,WaterRoute.None)]
        [TestCase(true,WaterRoute.None)]
        [TestCase(true,WaterRoute.North)]
        [TestCase(true,WaterRoute.South)]
        public void ExistingStorePreservesAttemptSeparatelyFromRestoration(bool cleared,WaterRoute service)
        {
            var progress=Access;progress.channel=service;
            var before=Save(progress,cleared);
            var serialized=OperationSaveStore.Encode(before);
            StringAssert.Contains("\"schema\":3",serialized);
            var after=OperationSaveStore.Decode(serialized);
            Assert.AreEqual(service,after.run.reservoir.channel);
            Assert.AreEqual(progress.intake,after.run.reservoir.intake);
            Assert.AreEqual(progress.crossing,after.run.reservoir.crossing);
            Assert.IsTrue(after.run.reservoir.access);
            Assert.AreEqual(before.run.economy.money,after.run.economy.money);
            Assert.IsFalse(after.profile.reservoirRestored);
            if(cleared)
            {
                Assert.IsTrue(BetaState.TryRestore(after.run.economy,out var economy));
                Assert.IsFalse(economy.PayAndOffer(7));
            }
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void RejectsInvalidOrMismatchedReservoirSnapshots(int variant)
        {
            var save=Save(Access,variant==5);
            switch(variant)
            {
                case 0:save.profile.foundryRestored=false;break;
                case 1:save.run.reservoir.intake=WaterRoute.None;break;
                case 2:save.run.h08Version=1;save.run.h08Exploration=true;break;
                case 3:save.run.reservoir.channel=WaterRoute.North;break;
                case 4:save.run.operation=CampaignOperation.Foundry;break;
                case 5:save.run.economy.paid=Array.Empty<int>();break;
            }
            Assert.IsFalse(save.Validate());
            Assert.Throws<InvalidDataException>(()=>OperationSaveStore.Encode(save));
        }

        [Test] public void ProfileAfterRestorationSurvivesWithNoRun()
        {
            var save=new OperationSave{profile=new CampaignProfile{foundryRestored=true,reservoirRestored=true,shell=3}};
            var after=OperationSaveStore.Decode(OperationSaveStore.Encode(save));
            Assert.IsNull(after.run);
            Assert.IsTrue(after.profile.reservoirRestored);
            Assert.AreEqual(3,after.profile.shell);
        }

        [Test] public void EmptyLegacyCampaignStillUsesEnvelopeTwo()
        {
            string serialized=OperationSaveStore.Encode(new OperationSave());
            StringAssert.Contains("\"schema\":2",serialized);
            Assert.IsFalse(OperationSaveStore.Decode(serialized).profile.reservoirRestored);
        }

        [TestCase(-31,true)]
        [TestCase(-30,false)]
        [TestCase(0,false)]
        [TestCase(30,false)]
        [TestCase(31,true)]
        public void RingHasARealGap(int angle,bool shoots) => Assert.AreEqual(shoots,MotherPump.FiresAt(angle));

        [Test] public void AuthoredArenaUsesThreeClearDocksAndExistingCombatContract()
        {
            var arena=AssetDatabase.LoadAssetAtPath<H11ReservoirArena>("Assets/NoSpark/H11Gameplay/Data/Embalse_Bomba_Madre.asset");
            Assert.IsNotNull(arena);
            Assert.IsTrue(arena.Validate(out string error),error);
            CollectionAssert.AreEqual(new[]{EnemyKind.BombaMadre},arena.EnemyKinds);
            Assert.AreEqual(3,H11ReservoirArena.Docks.Length);
            Assert.AreEqual(4000,MotherPump.Integrity);
            Assert.IsTrue(MotherPump.InCone(Vector2.right,Vector2.right,.31f));
            Assert.IsFalse(MotherPump.InCone(Vector2.up,Vector2.right,.31f));
            Assert.IsFalse(MotherPump.InCone(Vector2.right*5,Vector2.right,.31f));
        }
    }
}
