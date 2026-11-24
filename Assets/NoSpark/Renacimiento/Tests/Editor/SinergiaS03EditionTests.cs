using System;
using NUnit.Framework;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class SinergiaS03EditionTests
    {
        [TestCase("sinergia-c-review-new",true)][TestCase("sinergia-c-qa-new",true)]
        [TestCase("despertar-review-old",false)][TestCase("editor-old",false)]
        [TestCase("f04-test-old",false)][TestCase("sinergia-b-review-old",false)]
        public void AdmissionRejectsForeignPurposeBeforeAnyStorage(string id,bool allowed)
        {string path="D:/Unity/OperacionForja/F03.1/ReviewRuns/"+id;if(allowed)Assert.DoesNotThrow(()=>SinergiaReview.ValidateCampaign(path));else Assert.Throws<ArgumentException>(()=>SinergiaReview.ValidateCampaign(path));}
        [Test] public void EditorNeverInfersCandidateFromPlayerIdentity()
        {Assert.IsFalse(SinergiaReview.PlayerCandidate);Assert.IsTrue(SinergiaReview.IsEdition("NoSparkSinergia-C-S03-20261114"));Assert.IsFalse(SinergiaReview.IsEdition("NoSparkDespertar-D05-20261113"));}
    }
}
