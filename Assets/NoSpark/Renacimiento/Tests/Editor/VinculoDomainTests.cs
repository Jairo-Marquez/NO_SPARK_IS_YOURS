using System;
using System.IO;
using NUnit.Framework;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Tests
{
    // Unit/session fixtures. These intentionally arrange positions and clear threats, never full routes.
    public sealed class VinculoDomainTests:ReviewTestScope
    {
        static string Folder()=>Path.Combine(FixtureRepository.AllowedRoot,"v01-unit-"+Guid.NewGuid().ToString("N"));
        static void ToRegulator(GameSession s)=>WorldTests.ToRegulator(s);
        static void Work(GameSession s){s.Combat.Player.Position=new V(-2.7f,1.25f);Assert.IsTrue(s.Combat.Request(CommandKind.Transfer,"Fuelle"));s.Step(.26f,default);Assert.IsTrue(s.Combat.Request(CommandKind.Order));}
        static void Prepare(GameSession s){s.Combat.Player.Position=VinculoMechanism.LatchPosition;Assert.IsTrue(s.Interact());s.Combat.Player.Position=VinculoMechanism.ClosurePosition;Assert.IsTrue(s.Interact());Assert.IsTrue(s.RegulatorMechanism.Prepared);}
        [Test] public void ExplicitCandidateLeavesReferencesAndEquipmentIndependent()
        {
            using(var r=new FixtureRepository(Folder()))using(var s=new GameSession(new TestPhysics(),r,vinculo:true)){
                Assert.IsTrue(s.Vinculo&&s.Despertar&&s.SinergiaVentilation);Assert.IsTrue(s.Select(NeedleKind.Close,PulseForm.Original));Assert.IsFalse(s.Select(NeedleKind.Thrown,PulseForm.Fan));
                Assert.IsTrue(s.Select(NeedleKind.Thrown,PulseForm.Original));Assert.AreEqual(NeedleKind.Thrown,s.Combat.Needle.Kind);}
            using(var r=new FixtureRepository(Folder()))using(var s=new GameSession(new TestPhysics(),r)){Assert.IsFalse(s.Vinculo);Assert.IsTrue(s.Select(NeedleKind.Close,PulseForm.Fan));Assert.IsFalse(s.TesaPresent);}
        }
        [Test] public void TesaAttentionIsNonModalAndMovementCancelsIt()
        {
            using(var r=new FixtureRepository(Folder()))using(var s=new GameSession(new TestPhysics(),r,vinculo:true)){
                Assert.AreEqual(TesaPose.Stopped,s.TesaState);s.Combat.Player.Position=GameSession.TesaPosition;Assert.IsTrue(s.AtDoor);Assert.IsTrue(s.Interact());Assert.AreEqual(TesaPose.Attention,s.TesaState);
                Assert.IsFalse(s.Paused);s.Step(.02f,new FrameInput{Move=V.right});Assert.AreEqual(TesaPose.Stopped,s.TesaState);Assert.Greater(s.Combat.Player.Position.x,GameSession.TesaPosition.x);}
        }
        [Test] public void BowlHasOneInitialBeatAndTwoImperfectRestoredBeats()
        {
            string f=Folder();using(var r=new FixtureRepository(f))using(var s=new GameSession(new TestPhysics(),r,vinculo:true)){
                int beats=0;s.Changed+=x=>{if(x.Kind=="tesa.bowl")beats++;};s.Step(.3f,default);s.Step(1,default);Assert.AreEqual(1,beats);
                ToRegulator(s);Prepare(s);Work(s);s.Step(1.76f,default);s.Step(2.1f,default);Assert.IsTrue(s.Travel(StableIds.Beyond));Assert.IsTrue(s.Travel(StableIds.Encounter));Assert.IsTrue(s.Travel(StableIds.Bank));
                beats=0;s.Step(.3f,default);Assert.AreEqual(1,beats);s.Step(.4f,default);Assert.AreEqual(1,beats);s.Step(.4f,default);Assert.AreEqual(2,beats);Assert.AreEqual(TesaPose.Mending,s.TesaState);}
        }
        [Test] public void FirstCycleCannotRestoreAndClosureCannotBeUsedFromOutside()
        {
            using(var r=new FixtureRepository(Folder()))using(var s=new GameSession(new TestPhysics(),r,vinculo:true)){
                ToRegulator(s);Assert.IsFalse(s.RestoreService());Assert.IsFalse(s.RegulatorMechanism.Prepare(new V(-1.5f,1.25f),true));
                Work(s);s.Step(1.76f,default);Assert.IsFalse(s.State.AirRestored);Assert.IsFalse(s.ServicePrimed);Assert.IsFalse(s.RestoreService());}
        }
        [Test] public void LatchMustPrecedeClosureAndCombatSafetyRemainsRequired()
        {
            using(var r=new FixtureRepository(Folder()))using(var s=new GameSession(new TestPhysics(),r,vinculo:true)){
                ToRegulator(s);s.Combat.Player.Position=VinculoMechanism.ClosurePosition;Assert.IsFalse(s.Interact());Assert.IsFalse(s.RegulatorMechanism.Prepared);
                Assert.IsFalse(s.RegulatorMechanism.ReleaseLatch(new V(-1.4f,2.85f)));Prepare(s);Assert.IsTrue(s.RegulatorMechanism.ReturnOpen);}
        }
        [Test] public void PreparingDuringFirstWorkDoesNotRetroactivelyAuthorizeIt()
        {
            using(var r=new FixtureRepository(Folder()))using(var s=new GameSession(new TestPhysics(),r,vinculo:true)){
                ToRegulator(s);Work(s);s.Step(.4f,default);Prepare(s);s.Step(1.4f,default);Assert.IsFalse(s.State.AirRestored);}
        }
        [Test] public void InterruptedStartupKeepsCooldownAndDoesNotCommit()
        {
            using(var r=new FixtureRepository(Folder()))using(var s=new GameSession(new TestPhysics(),r,vinculo:true)){
                ToRegulator(s);Prepare(s);Work(s);s.Step(.5f,default);s.Step(.01f,new FrameInput{Recover=true});Assert.IsFalse(s.Combat.Bellows.Busy);Assert.Greater(s.Combat.Heart.Cooldown,0);
                Assert.IsFalse(s.Combat.Request(CommandKind.Order));s.Step(2.2f,default);Assert.IsFalse(s.State.AirRestored);Assert.IsFalse(s.ServicePrimed);}
        }
        [Test] public void FailedCommitNeverProjectsRestorationAndRetryIsIdempotent()
        {
            using(var r=new FixtureRepository(Folder()))using(var s=new GameSession(new TestPhysics(),r,vinculo:true)){
                ToRegulator(s);Prepare(s);Work(s);r.Fault=StorageFault.BeforeReplace;s.Step(1.76f,default);Assert.IsTrue(s.ServicePrimed);Assert.IsFalse(s.State.AirRestored);Assert.IsFalse(s.RegulatorMechanism.Restored);Assert.IsFalse(r.Load().AirRestored);
                r.Fault=StorageFault.None;Assert.IsTrue(s.RestoreService());long rev=s.State.Revision;Assert.IsTrue(s.RestoreService());Assert.AreEqual(rev,s.State.Revision);Assert.IsTrue(s.RegulatorMechanism.Open&&s.RegulatorMechanism.ReturnOpen);Assert.IsTrue(s.State.Valid());}
        }
        [Test] public void BeforeCommitReconstructionResetsTemporaryMechanism()
        {
            string f=Folder();using(var r=new FixtureRepository(f))using(var s=new GameSession(new TestPhysics(),r,vinculo:true)){ToRegulator(s);Prepare(s);}
            using(var r=new FixtureRepository(f))using(var s=new GameSession(new TestPhysics(),r,vinculo:true)){Assert.IsFalse(s.RegulatorMechanism.Prepared||s.RegulatorMechanism.ReturnOpen||s.State.AirRestored);Assert.AreEqual(HeartLocation.Frame,s.Combat.Heart.Location);Assert.IsTrue(s.Combat.Completed);}
        }
        [Test] public void AfterCommitReopenRebuildsPanelAndTesaWithoutNarrativeSaveFlags()
        {
            string f=Folder();long revision;using(var r=new FixtureRepository(f))using(var s=new GameSession(new TestPhysics(),r,vinculo:true)){ToRegulator(s);Prepare(s);Work(s);s.Step(1.76f,default);s.Step(2.1f,default);revision=s.State.Revision;}
            using(var r=new FixtureRepository(f))using(var s=new GameSession(new TestPhysics(),r,vinculo:true)){
                Assert.IsTrue(s.RegulatorMechanism.Open&&s.RegulatorMechanism.Restored);Assert.AreEqual(revision,s.State.Revision);Assert.AreEqual(2,s.State.Schema);
                Assert.IsTrue(s.Travel(StableIds.Beyond));Assert.IsTrue(s.Travel(WorldGraph.Passage));Assert.IsTrue(s.Travel(StableIds.Bank));Assert.AreEqual(TesaPose.Mending,s.TesaState);Assert.IsTrue(s.Travel(StableIds.Encounter));Assert.IsTrue(s.Travel(StableIds.Bank));Assert.AreEqual(TesaPose.Mending,s.TesaState);}
            using(var fs=new FileStream(Path.Combine(f,"r04-synthetic.json"),FileMode.Open,FileAccess.ReadWrite,FileShare.None)){} // own fixture only
        }
        [Test] public void DefeatRetryResetsPanelAndPreservesPriorLighting()
        {
            using(var r=new FixtureRepository(Folder()))using(var s=new GameSession(new TestPhysics(),r,vinculo:true)){
                Assert.IsTrue(s.Travel(StableIds.Encounter));WorldTests.Clear(s);Assert.IsTrue(s.RestoreService());Assert.IsTrue(s.Travel(StableIds.Beyond));Assert.IsTrue(s.Travel(WorldGraph.Regulator));
                Assert.IsFalse(s.Combat.Completed);Assert.IsFalse(s.RegulatorMechanism.Prepare(VinculoMechanism.ClosurePosition,false));
                for(int i=0;i<8&&!s.Defeated;i++){s.Combat.DamagePlayer(25);s.Step(.66f,default);}Assert.IsTrue(s.Defeated);Assert.IsTrue(s.Retry());Assert.IsTrue(s.State.Restored);Assert.IsFalse(s.RegulatorMechanism.Prepared);Assert.AreEqual(HeartLocation.Frame,s.Combat.Heart.Location);}
        }
    }
}
