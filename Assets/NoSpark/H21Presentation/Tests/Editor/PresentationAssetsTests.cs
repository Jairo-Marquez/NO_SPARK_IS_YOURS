using NUnit.Framework;
using UnityEngine;
using NoSpark.H21Presentation;
using NoSpark.H21Audio;
namespace NoSpark.H21PresentationTests
{
    public sealed class PresentationAssetsTests
    {
        [TestCase("research.vivero.01")][TestCase("research.fundicion.01")]
        [TestCase("research.embalse.01")][TestCase("research.archivo.01")]
        [TestCase("contract.circuito_publico")][TestCase("contract.horno_abierto")]
        [TestCase("contract.paso_invierno")][TestCase("contract.mensaje_retorno")]
        [TestCase("protocol.guardia")][TestCase("protocol.precision")]
        public void KnownActivitiesHaveIconAndPanel(string id)
        {
            Assert.IsTrue(H21CardView.KnownActivity(id));
            Assert.IsNotNull(H21CardView.Load(H21CardView.Key(id)));
            Assert.IsNotNull(H21CardView.Load(H21CardView.Key(id)+"_panel"));
        }
        [Test] public void UnknownActivityDoesNotCreateFakeAvailability()
        {Assert.IsFalse(H21CardView.KnownActivity("research.vivero.09"));Assert.IsNull(H21CardView.Key("research.vivero.09"));Assert.AreEqual("Estado sin confirmar",H21CardView.PhaseLabel("fake"));}
        [TestCase("h21.research.clue")][TestCase("h21.research.chamber")]
        [TestCase("h21.contract.progress")][TestCase("h21.contract.complete")]
        [TestCase("h21.protocol.select")][TestCase("h21.ui.save_error")]
        public void CuesResolveOnlyToTheirOwnAsset(string cue)
        {
            Assert.IsTrue(H21CueAssets.ResourceFor(cue).StartsWith("NoSpark/H21Audio/h21_"));
            Assert.IsNotNull(H21CueAssets.Resolve(cue));
        }
        [Test] public void ResolverDoesNotAliasOldRestorationEvents()
        {Assert.IsNull(H21CueAssets.ResourceFor("vivero_restored"));Assert.IsNull(H21CueAssets.Resolve("unknown"));}
    }
}
