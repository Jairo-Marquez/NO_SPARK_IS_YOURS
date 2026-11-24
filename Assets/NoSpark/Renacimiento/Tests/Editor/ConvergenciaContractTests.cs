using System;
using NUnit.Framework;
using UnityEngine;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests {
 public sealed class ConvergenciaContractTests:ReviewTestScope {
  [Test] public void EditionSelectsCompleteAdventureWithoutPrefixAdmission(){Assert.IsTrue(ExpansionReview.IsEdition(ConvergenciaReview.Product));Assert.IsFalse(ExpansionReview.IsEdition(ConvergenciaReview.Product+"-foreign"));}
  [TestCase("mus_campana")][TestCase("mus_bomba")]
  public void DevelopedGuardianMusicRetainsFullPhrases(string id){var c=Resources.Load<AudioClip>("NoSpark/Renacimiento/Convergencia/Audio/"+id);Assert.IsNotNull(c);Assert.AreEqual(112,c.length,.01);Assert.AreEqual(22050,c.frequency);Assert.AreEqual(1,c.channels);}
  [Test] public void NewEditionRejectsForeignIdentityBeforeAccess(){Assert.Throws<ArgumentException>(()=>ConvergenciaReview.Configure(new[]{"--convergencia-profile","umbral-review-costura-direccion"},null,false));Assert.Throws<ArgumentException>(()=>ConvergenciaReview.Configure(Array.Empty<string>(),"D:/foreign/umbral-qa-costura-untouched",false));}
  [Test] public void ArchiveInstructionsLeadIntoPlayableFinalWithoutRequiringCostura(){
   var data=CosturaCoreContractTests.BeforeEntry();data.Temporary.Space=data.Checkpoint=WorldGraph.EchoAntechamber;data.Revision=0;
   var repo=new NoSpark.Renacimiento.Persistence.FixtureRepository(CosturaContractTests.Folder(),WorldGraph.CosturaContent);repo.Commit(data,0);
   using(var session=new GameSession(new TestPhysics(),repo,costura:true)){StringAssert.DoesNotContain("etapa posterior",session.Objective);StringAssert.Contains("Corazón",session.Objective);Assert.AreEqual(0,session.State.CosturaPriority);Assert.IsFalse(session.State.FinalRestored);Assert.IsTrue(WorldGraph.ValidateCostura());}
  }
 }
}
