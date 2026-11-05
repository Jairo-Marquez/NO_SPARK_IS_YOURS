using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NoSpark.H09Integration.Tests
{
    public sealed class H09ContractTests
    {
        internal const string FixtureJson = @"{
  ""version"":1,
  ""hotspots"":[{""id"":""h09.fundicion.nota"",""x"":-1,""y"":2,""title"":""Nota"",""requires"":""always"",""lines"":[""Paso de prueba.""]}],
  ""mechanisms"":[
    {""id"":""h09.fundicion.valvula"",""kind"":""valve"",""x"":-6,""y"":-2,""label"":""Válvula""},
    {""id"":""h09.fundicion.rele"",""kind"":""relay"",""x"":0,""y"":0,""label"":""Relé""},
    {""id"":""h09.fundicion.compuerta"",""kind"":""gate"",""x"":8,""y"":-3,""label"":""Compuerta""}]
}";

        [Test]
        public void MechanismsAreOrderedAndRepeatableWithoutChangingState()
        {
            var state = new FoundryMechanisms();
            Assert.That(state.Step, Is.EqualTo(FoundryStep.Pressure));
            Assert.That(state.TryPrepare("relay"), Is.False);
            Assert.That(state.TryPrepare("gate"), Is.False);
            Assert.That(state.TryPrepare("valve"), Is.True);
            Assert.That(state.TryPrepare("valve"), Is.False);
            Assert.That(state.TryPrepare("gate"), Is.False);
            Assert.That(state.TryPrepare("relay"), Is.True);
            Assert.That(state.TryPrepare("relay"), Is.False);
            Assert.That(state.Open, Is.False);
            Assert.That(state.TryPrepare("gate"), Is.True);
            Assert.That(state.TryPrepare("gate"), Is.False);
            Assert.That(state.Open, Is.True);
        }

        [TestCase("always")]
        [TestCase("firstRescue")]
        [TestCase("foundryRestored")]
        [TestCase("clue")]
        [TestCase("research")]
        public void AcceptsOnlyTheWorldVocabulary(string fact)
        {
            var data = FoundryCatalog.Parse(FixtureJson.Replace("always", fact));
            Assert.That(data.hotspots[0].requires, Is.EqualTo(fact));
            Assert.That(data.mechanisms, Has.Length.EqualTo(3));
        }

        [TestCase("always", "fakeRestore")]
        [TestCase("\"relay\"", "\"gate\"")]
        [TestCase("h09.fundicion.rele", "h09.fundicion.nota")]
        [TestCase("\"x\":8", "\"x\":11")]
        [TestCase("\"version\":1", "\"version\":2")]
        public void RejectsBadCatalog(string oldValue, string newValue)
        {
            Assert.Throws<InvalidOperationException>(() =>
                FoundryCatalog.Parse(FixtureJson.Replace(oldValue, newValue)));
        }

        [Test]
        public void RejectsAbsentAndMalformedCatalogs()
        {
            Assert.Throws<InvalidOperationException>(() => FoundryCatalog.Parse("{}"));
            Assert.Throws<InvalidOperationException>(() => FoundryCatalog.Parse("{malformed"));
            Assert.Throws<InvalidOperationException>(() =>
                FoundryCatalog.Parse(FixtureJson.Replace("\"mechanisms\"", "\"ignored\"")));
        }

        [Test]
        public void RealCellPackageMustBeWholeWhenEitherHalfIsInstalled()
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(H09FoundryLink.AssetPath);
            bool hasBuilder = Type.GetType(H09FoundryLink.BuilderType, false) != null;
            if (!asset && !hasBuilder) Assert.Ignore("Paquete CELULAR pendiente. Validación real al instalarlo.");
            Assert.That(asset, Is.Not.Null);
            Assert.That(hasBuilder, Is.True);
            var host = new GameObject("Contrato H09");
            try
            {
                var link = host.AddComponent<H09FoundryLink>();
                link.foundryAsset = asset;
                Assert.DoesNotThrow(() => link.Read());
                foreach (bool restored in new[] { false, true })
                {
                    var root = link.Build(host.transform, restored);
                    Assert.That(root, Is.Not.Null);
                    Assert.That(root.transform.IsChildOf(host.transform), Is.True);
                    Object.DestroyImmediate(root);
                }
            }
            finally { Object.DestroyImmediate(host); }
        }
    }
}
