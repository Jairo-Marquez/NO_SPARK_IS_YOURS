using System;
using System.IO;
using NUnit.Framework;
using NoSpark.Renacimiento.Unity;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class V06EditionTests
    {
        [TestCase(VinculoReview.Product,false)]
        [TestCase(VinculoReview.NarrativeProduct,true)]
        public void ExactIdentityAndMatchingLabel(string product,bool narrative)
        {
            Assert.IsTrue(VinculoReview.IsEdition(product));
            Assert.AreEqual(narrative,VinculoReview.IsNarrativeEdition(product));
            StringAssert.Contains(narrative?"V05":"V03",VinculoReview.PlayerLabel(product));
            Assert.IsFalse(SinergiaReview.IsEdition(product));
            Assert.IsFalse(VinculoReview.NarrativePlayer,"Editor selection must remain explicit");
        }
        [TestCase(null)] [TestCase("NoSparkVinculo-V05-V02-foreign")]
        [TestCase("nosparkvinculo-V05-V02-20261114")] [TestCase("NoSparkSinergia-C-S03-20261114")]
        public void ForeignIdentityNeverActivatesNarrative(string product)
        {
            Assert.IsFalse(VinculoReview.IsEdition(product));Assert.IsFalse(VinculoReview.IsNarrativeEdition(product));
            Assert.AreEqual("",VinculoReview.PlayerLabel(product));
            Assert.Throws<ArgumentException>(()=>VinculoReview.ValidateCampaign("vinculo-v05-qa-new",product));
        }
        [TestCase(false,false)] [TestCase(false,true)] [TestCase(true,false)] [TestCase(true,true)]
        public void AdmissionIsEditionSpecificBeforeStorage(bool narrative,bool qa)
        {
            string product=narrative?VinculoReview.NarrativeProduct:VinculoReview.Product;
            string id=(narrative?"vinculo-v05-":"vinculo-v03-")+(qa?"qa-":"review-")+Guid.NewGuid().ToString("N");
            string own=Path.Combine(ReviewRoot.AuthorizedParent,id);
            Assert.IsFalse(Directory.Exists(own));
            Assert.DoesNotThrow(()=>VinculoReview.ValidateCampaign(own,product));
            Assert.AreEqual(qa,VinculoReview.IsQaCampaign(own,product));
            Assert.Throws<ArgumentException>(()=>VinculoReview.ValidateCampaign(own,narrative?VinculoReview.Product:VinculoReview.NarrativeProduct));
            Assert.IsFalse(Directory.Exists(own),"Admission itself must never touch storage");
        }
        [TestCase("vinculo-v02-editor-new")] [TestCase("vinculo-v05-editor-new")]
        [TestCase("f04-test-new")] [TestCase("sinergia-c-review-new")] [TestCase("")]
        public void V05RejectsOtherCampaignFamilies(string id)
        {Assert.Throws<ArgumentException>(()=>VinculoReview.ValidateCampaign(id,VinculoReview.NarrativeProduct));}
    }
}
