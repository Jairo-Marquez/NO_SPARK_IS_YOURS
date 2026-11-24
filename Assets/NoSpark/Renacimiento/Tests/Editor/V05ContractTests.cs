using System;
using System.IO;
using NUnit.Framework;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Tests
{
    // Deliberately arranged domain fixtures; not integrated routes or human play.
    public sealed class V05ContractTests:ReviewTestScope
    {
        static string Folder()=>Path.Combine(FixtureRepository.AllowedRoot,"v02-unit-"+Guid.NewGuid().ToString("N"));
        static void Prepare(GameSession s){s.Combat.Player.Position=VinculoMechanism.LatchPosition;Assert.IsTrue(s.Interact());s.Combat.Player.Position=VinculoMechanism.ClosurePosition;Assert.IsTrue(s.Interact());}
        static void Work(GameSession s){s.Combat.Player.Position=new V(-2.7f,1.25f);Assert.IsTrue(s.Combat.Request(CommandKind.Transfer,"Fuelle"));s.Step(.26f,default);Assert.IsTrue(s.Combat.Request(CommandKind.Order));}
        [Test] public void OneEncounterWithoutFalseVictoryOrResidualThreats()
        {
            using(var r=new FixtureRepository(Folder()))using(var s=new GameSession(new TestPhysics(),r,vinculoNarrative:true)){
                Assert.AreEqual(VinculoStage.Need,s.AdventureStage);Assert.IsFalse(s.RouteCompleted);Assert.IsTrue(s.Objective.Contains("Tesa"));
                Assert.IsTrue(s.Travel(StableIds.Encounter));Assert.AreEqual(3,s.Combat.Enemies.Count);Assert.AreEqual(VinculoStage.Entrance,s.AdventureStage);
                WorldTests.Clear(s);Assert.AreEqual(VinculoStage.Lighting,s.AdventureStage);Assert.IsTrue(s.RestoreService());Assert.AreEqual(VinculoStage.Gallery,s.AdventureStage);
                Assert.IsTrue(s.Travel(StableIds.Beyond));Assert.IsTrue(s.Travel(WorldGraph.Regulator));int victories=0;s.Changed+=f=>{if(f.Kind=="encounter.complete")victories++;};
                Assert.IsTrue(s.Calm&&s.EnvironmentalWork);Assert.IsEmpty(s.Combat.Enemies);Assert.IsTrue(s.Combat.Completed);s.Step(2,default);
                Assert.AreEqual(0,victories);Assert.IsFalse(WorldGraph.Has(s.State.ClearedSpaces,WorldGraph.Regulator));Assert.IsFalse(s.State.Temporary.EncounterCleared);
                Assert.AreEqual(5,WorldGraph.Spaces.Length);Assert.AreEqual(12,WorldGraph.Connections.Length);Assert.IsFalse(s.RestoreService());}
        }
        [Test] public void PreviousCompositionsKeepTheirSecondEncounterAndOldCompletion()
        {
            foreach(int kind in new[]{0,1,2,3})using(var r=new FixtureRepository(Folder()))using(var s=new GameSession(new TestPhysics(),r,despertar:kind>0,sinergia:kind>1,vinculo:kind>2)){
                s.Travel(StableIds.Encounter);WorldTests.Clear(s);s.RestoreService();s.Travel(StableIds.Beyond);s.Travel(WorldGraph.Regulator);
                Assert.IsFalse(s.Calm);Assert.AreEqual(kind==0?2:3,s.Combat.Enemies.Count);Assert.IsFalse(s.EnvironmentalWork||s.VinculoAdventure);Assert.IsFalse(s.AvailableRouteRestored);}
        }
        [Test] public void OptionalConversationAndFourDiscoveriesDoNotGateClosure()
        {
            string folder=Folder();long revision;
            using(var r=new FixtureRepository(folder))using(var s=new GameSession(new TestPhysics(),r,vinculoNarrative:true)){
                WorldTests.ToRegulator(s);Assert.AreEqual(VinculoStage.Panel,s.AdventureStage);Prepare(s);Assert.AreEqual(VinculoStage.Prepared,s.AdventureStage);Work(s);s.Step(1.76f,default);s.Step(2.1f,default);
                Assert.IsTrue(s.State.AirRestored);Assert.AreEqual(VinculoStage.Return,s.AdventureStage);Assert.IsFalse(s.RouteCompleted);Assert.IsTrue(s.Travel(StableIds.Beyond));Assert.IsTrue(s.Travel(StableIds.Encounter));Assert.IsTrue(s.Travel(StableIds.Bank));
                Assert.AreEqual(4,s.State.DiscoveredSpaces.Length);Assert.AreEqual(VinculoStage.Complete,s.AdventureStage);Assert.IsTrue(s.RouteCompleted);Assert.AreEqual(TesaPose.Mending,s.TesaState);Assert.IsFalse(s.TesaResponding);
                Assert.IsTrue(s.Travel(StableIds.Encounter));Assert.IsFalse(s.RouteCompleted);Assert.IsTrue(s.Travel(StableIds.Bank));Assert.IsTrue(s.RouteCompleted);revision=s.State.Revision;}
            using(var r=new FixtureRepository(folder))using(var s=new GameSession(new TestPhysics(),r,vinculoNarrative:true)){Assert.IsTrue(s.RouteCompleted&&s.State.Valid());Assert.AreEqual(revision,s.State.Revision);Assert.AreEqual(2,s.State.Schema);Assert.IsFalse(s.TesaResponding);}
            using(var r=new FixtureRepository(folder))using(var s=new GameSession(new TestPhysics(),r,vinculo:true)){Assert.IsFalse(s.RouteCompleted,"V01 still requires real discovery of all five spaces");}
        }
        [Test] public void CalmStillAcceptsAuthoritativeMachineCommandsAndKeepsRuleA()
        {
            using(var r=new FixtureRepository(Folder()))using(var s=new GameSession(new TestPhysics(),r,vinculoNarrative:true)){
                WorldTests.ToRegulator(s);s.Combat.Player.Position=new V(-2.7f,1.25f);
                Assert.AreEqual(Rejection.None,s.Execute(new Command(CommandKind.Transfer,s.Id,s.Generation,1,"Fuelle")));s.Step(.26f,default);
                Assert.AreEqual(Rejection.None,s.Execute(new Command(CommandKind.Order,s.Id,s.Generation,2)));s.Step(.4f,default);Assert.IsTrue(s.RegulatorMechanism.Open);Assert.IsFalse(s.Combat.Request(CommandKind.Pulse));
                s.Step(.01f,new FrameInput{Recover=true});s.Step(.4f,default);Assert.IsFalse(s.RegulatorMechanism.Open||s.State.AirRestored);Assert.AreEqual(HeartLocation.Frame,s.Combat.Heart.Location);}
        }
        [Test] public void ClosureDuringExploratoryWorkNeedsNewEligibleCycle()
        {
            using(var r=new FixtureRepository(Folder()))using(var s=new GameSession(new TestPhysics(),r,vinculoNarrative:true)){
                WorldTests.ToRegulator(s);Work(s);s.Step(.4f,default);s.Combat.Player.Position=VinculoMechanism.LatchPosition;Assert.IsTrue(s.Interact());Assert.AreEqual(VinculoStage.Closure,s.AdventureStage);
                s.Combat.Player.Position=VinculoMechanism.ClosurePosition;Assert.IsTrue(s.Interact());s.Step(1.4f,default);Assert.IsFalse(s.State.AirRestored||s.ServicePrimed);Assert.IsTrue(s.Objective.Contains("otro ciclo"));
                s.Step(.01f,new FrameInput{Recover=true});s.Step(2.2f,default);Work(s);s.Step(1.76f,default);Assert.IsTrue(s.State.AirRestored);Assert.IsFalse(WorldGraph.Has(s.State.ClearedSpaces,WorldGraph.Regulator));}
        }
        [Test] public void FailedWriteDoesNotProjectBenefitAndRetryIsTransactional()
        {
            using(var r=new FixtureRepository(Folder()))using(var s=new GameSession(new TestPhysics(),r,vinculoNarrative:true)){
                WorldTests.ToRegulator(s);Prepare(s);Work(s);r.Fault=StorageFault.BeforeReplace;s.Step(1.76f,default);
                Assert.IsTrue(s.ServicePrimed);Assert.IsFalse(s.State.AirRestored||r.Load().AirRestored||s.RegulatorMechanism.Restored);Assert.AreEqual(VinculoStage.Prepared,s.AdventureStage);
                r.Fault=StorageFault.None;Assert.IsTrue(s.RestoreService());long revision=s.State.Revision;Assert.IsTrue(s.RestoreService());Assert.AreEqual(revision,s.State.Revision);Assert.IsTrue(s.RegulatorMechanism.Open&&s.RegulatorMechanism.ReturnOpen);}
        }
        [Test] public void LeavingBeforeCommitReconstructsTemporaryMechanism()
        {
            using(var r=new FixtureRepository(Folder()))using(var s=new GameSession(new TestPhysics(),r,vinculoNarrative:true)){
                WorldTests.ToRegulator(s);Prepare(s);Assert.IsTrue(s.Travel(StableIds.Beyond));Assert.IsTrue(s.Travel(WorldGraph.Regulator));
                Assert.IsFalse(s.RegulatorMechanism.Prepared||s.RegulatorMechanism.ReturnOpen||s.State.AirRestored);Assert.AreEqual(HeartLocation.Frame,s.Combat.Heart.Location);Assert.IsEmpty(s.Combat.Enemies);}
        }
        [Test] public void EntryDefeatRetryPreservesThreatsAndOptionalPreparation()
        {
            using(var r=new FixtureRepository(Folder()))using(var s=new GameSession(new TestPhysics(),r,vinculoNarrative:true)){
                Assert.IsTrue(s.Select(NeedleKind.Close,PulseForm.Original));Assert.IsFalse(s.Select(NeedleKind.Close,PulseForm.Fan));Assert.IsTrue(s.Travel(StableIds.Encounter));
                for(int i=0;i<8&&!s.Defeated;i++){s.Combat.DamagePlayer(25);s.Step(.66f,default);}Assert.IsTrue(s.Defeated);Assert.IsTrue(s.Retry());
                Assert.AreEqual(VinculoStage.Entrance,s.AdventureStage);Assert.AreEqual(3,s.Combat.Enemies.Count);Assert.AreEqual(NeedleKind.Close,s.Combat.Needle.Kind);Assert.AreEqual(HeartLocation.Frame,s.Combat.Heart.Location);Assert.IsFalse(s.State.Restored||s.State.AirRestored);}
        }
    }
}
