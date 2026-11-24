using System;
using System.IO;
using NUnit.Framework;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class V05NarrativeTests:ReviewTestScope
    {
        static string Folder()=>Path.Combine(FixtureRepository.AllowedRoot,"v05-unit-"+Guid.NewGuid().ToString("N"));
        [Test] public void ReadingSurvivesMovementAndTimeWithinExistingRadius()
        {
            using(var r=new FixtureRepository(Folder()))using(var s=new GameSession(new TestPhysics(),r,vinculoNarrative:true)){
                s.Combat.Player.Position=GameSession.TesaPosition;long rev=s.State.Revision;
                Assert.IsTrue(s.Interact());Assert.IsTrue(s.TesaReading);Assert.AreEqual(TesaPose.Stopped,s.TesaState);
                s.Step(.04f,new FrameInput{Move=V.right});Assert.IsTrue(s.TesaReading);s.Step(9,default);Assert.IsTrue(s.TesaReading);
                Assert.AreEqual(rev,s.State.Revision);Assert.IsFalse(s.Paused);
                s.Combat.Player.Position=GameSession.TesaPosition+new V(1.06f,0);s.Step(.01f,default);Assert.IsFalse(s.TesaReading);Assert.IsFalse(s.VinculoInteractionAvailable);
                s.Combat.Player.Position=GameSession.TesaPosition;Assert.IsTrue(s.Interact());Assert.IsTrue(s.TesaReading);Assert.AreEqual(rev,s.State.Revision);
            }
        }
        [Test] public void PauseAndTravelKeepReadingTransient()
        {
            using(var r=new FixtureRepository(Folder()))using(var s=new GameSession(new TestPhysics(),r,vinculoNarrative:true)){
                s.Combat.Player.Position=GameSession.TesaPosition;s.Interact();s.SetPaused(true);s.Step(5,new FrameInput{Move=V.right});Assert.IsTrue(s.TesaReading);s.SetPaused(false);
                Assert.IsTrue(s.Travel(StableIds.Encounter));Assert.IsFalse(s.TesaReading);
                WorldTests.Clear(s);s.Step(2.1f,default); // Explicit domain fixture: unresolved combat normally prevents travel.
                Assert.IsTrue(s.Travel(StableIds.Bank));Assert.IsFalse(s.TesaReading);
            }
        }
        [Test] public void V01V02KeepOriginalAttentionAndTexts()
        {
            foreach(bool adventure in new[]{false,true})using(var r=new FixtureRepository(Folder()))using(var s=new GameSession(new TestPhysics(),r,vinculo:true,vinculoAdventure:adventure)){
                Assert.IsFalse(s.VinculoNarrative);s.Combat.Player.Position=GameSession.TesaPosition;s.Interact();Assert.AreEqual(TesaPose.Attention,s.TesaState);
                Assert.AreEqual("La tela sigue húmeda. Sin aire no puedo terminarla. El conducto viene del Lavadero.",s.TesaText);
                s.Step(.02f,new FrameInput{Move=V.right});Assert.IsFalse(s.TesaReading);Assert.AreEqual(TesaPose.Stopped,s.TesaState);
            }
        }
        [Test] public void BothToolsAndDefaultCompositionStayIndependent()
        {
            using(var r=new FixtureRepository(Folder()))using(var s=new GameSession(new TestPhysics(),r,vinculoNarrative:true)){
                Assert.IsTrue(s.VinculoAdventure&&s.Vinculo&&s.Despertar&&s.SinergiaVentilation);
                Assert.AreEqual("Devuelve aire al Patio para que Tesa continúe su remiendo.",s.Objective);
                Assert.IsTrue(s.TesaText.StartsWith("Quiero terminar este remiendo."));
                foreach(var kind in new[]{NeedleKind.Close,NeedleKind.Thrown})Assert.IsTrue(s.Select(kind,PulseForm.Original));
                Assert.IsFalse(s.Select(NeedleKind.Close,PulseForm.Fan));
            }
            using(var r=new FixtureRepository(Folder()))using(var s=new GameSession(new TestPhysics(),r)){Assert.IsFalse(s.Vinculo||s.VinculoNarrative||s.VinculoAdventure);Assert.IsFalse(s.TesaPresent);}
        }
        [Test] public void ConfirmedTaskRebuildsWithoutReadingFlagAndWithoutReward()
        {
            string folder=Folder();long rev;
            using(var r=new FixtureRepository(folder))using(var s=new GameSession(new TestPhysics(),r,vinculoNarrative:true)){
                // Explicit domain fixture, not an integrated route.
                WorldTests.ToRegulator(s);s.Combat.Player.Position=VinculoMechanism.LatchPosition;s.Interact();s.Combat.Player.Position=VinculoMechanism.ClosurePosition;s.Interact();
                s.Combat.Player.Position=new V(-2.7f,1.25f);s.Combat.Request(CommandKind.Transfer,"Fuelle");s.Step(.26f,default);s.Combat.Request(CommandKind.Order);s.Step(1.76f,default);s.Step(2.1f,default);
                Assert.IsTrue(s.State.AirRestored);Assert.IsFalse(s.Objective.Contains("otro ciclo"));
                s.Travel(StableIds.Beyond);s.Travel(StableIds.Encounter);s.Travel(StableIds.Bank);Assert.IsTrue(s.RouteCompleted);Assert.AreEqual(4,s.State.DiscoveredSpaces.Length);
                s.Combat.Player.Position=GameSession.TesaPosition;rev=s.State.Revision;
                for(int i=0;i<3;i++){Assert.IsTrue(s.Interact());s.Step(.05f,new FrameInput{Move=V.right});Assert.IsTrue(s.TesaReading);Assert.AreEqual(TesaPose.Mending,s.TesaState);}
                Assert.AreEqual("Ya llega aire. Puedo seguir con el remiendo. Déjame esta esquina.",s.TesaText);Assert.AreEqual(rev,s.State.Revision);
            }
            using(var r=new FixtureRepository(folder))using(var s=new GameSession(new TestPhysics(),r,vinculoNarrative:true)){Assert.IsTrue(s.RouteCompleted);Assert.AreEqual(TesaPose.Mending,s.TesaState);Assert.IsFalse(s.TesaReading);Assert.AreEqual(rev,s.State.Revision);Assert.AreEqual(2,s.State.Schema);}
        }
    }
}
