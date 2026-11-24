using System;
using System.IO;
using NUnit.Framework;
using NoSpark.Renacimiento.Unity;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class V06CompositionTests:ReviewTestScope
    {
        [TestCase(VinculoReview.Product,false)]
        [TestCase(VinculoReview.NarrativeProduct,true)]
        public void ExistingAuthoritiesReopenSameEditionWithSchemaAndChecksum(string product,bool narrative)
        {
            string folder=Path.Combine(FixtureRepository.AllowedRoot,"v06-composition-"+Guid.NewGuid().ToString("N"));
            long revision;
            using(var repo=new FixtureRepository(folder))using(var s=new GameSession(new TestPhysics(),repo,despertar:true,sinergia:true,vinculo:VinculoReview.IsEdition(product),vinculoAdventure:VinculoReview.IsEdition(product),vinculoNarrative:VinculoReview.IsNarrativeEdition(product))){
                Assert.AreEqual(narrative,s.VinculoNarrative);Assert.IsTrue(s.VinculoAdventure&&s.Vinculo);
                Assert.AreEqual(narrative,s.TesaText.StartsWith("Quiero terminar este remiendo."));
                Assert.IsTrue(s.Select(NeedleKind.Close,PulseForm.Original));revision=s.State.Revision;
                Assert.AreEqual(2,s.State.Schema);
            }
            using(var repo=new FixtureRepository(folder))using(var s=new GameSession(new TestPhysics(),repo,despertar:true,sinergia:true,vinculo:true,vinculoAdventure:true,vinculoNarrative:VinculoReview.IsNarrativeEdition(product))){
                Assert.IsFalse(repo.Recovered,"Valid checksum should load primary without recovery");
                Assert.AreEqual(revision,s.State.Revision);Assert.AreEqual(NeedleKind.Close,s.Combat.Needle.Kind);
                Assert.AreEqual(narrative,s.VinculoNarrative);Assert.AreEqual(2,s.State.Schema);
            }
        }
    }
}
