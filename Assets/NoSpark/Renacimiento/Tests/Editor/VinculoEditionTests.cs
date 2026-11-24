using System;
using NUnit.Framework;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class VinculoEditionTests
    {
        [TestCase("NoSparkVinculo-V03-V02-20261114",true)]
        [TestCase("NoSparkVinculo-V03-V02-foreign",false)]
        [TestCase("NoSparkSinergia-C-S03-20261114",false)]
        [TestCase("NoSparkDespertar",false)]
        [TestCase(null,false)]
        public void ExactEdition(string product,bool expected)=>Assert.AreEqual(expected,VinculoReview.IsEdition(product));
        [TestCase("vinculo-v03-review-own",true)]
        [TestCase("vinculo-v03-qa-own",true)]
        [TestCase("vinculo-v02-editor-own",false)]
        [TestCase("vinculo-v01-editor-own",false)]
        [TestCase("sinergia-c-review-own",false)]
        [TestCase("despertar-review-own",false)]
        [TestCase("f04-test-own",false)]
        [TestCase("",false)]
        public void AdmissionBeforeAnyStorage(string id,bool accepted)
        {
            string path="D:/Unity/OperacionForja/F03.1/ReviewRuns/"+id;
            if(accepted)Assert.DoesNotThrow(()=>VinculoReview.ValidateCampaign(path));
            else Assert.Throws<ArgumentException>(()=>VinculoReview.ValidateCampaign(path));
        }
        [Test] public void EditorRemainsExplicitAndPreviousIdentitiesIndependent()
        {
            Assert.IsFalse(VinculoReview.PlayerCandidate);Assert.IsFalse(SinergiaReview.PlayerCandidate);
            Assert.IsFalse(SinergiaReview.IsEdition(VinculoReview.Product));
            Assert.DoesNotThrow(()=>SinergiaReview.ValidateCampaign("sinergia-c-review-own"));
            Assert.DoesNotThrow(()=>ReviewStorageBootstrap.ValidateDespertarCampaign("despertar-review-own"));
        }
    }
}
