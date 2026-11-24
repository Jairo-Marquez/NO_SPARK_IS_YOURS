using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class C05TesaArtTests
    {
        [Test]
        public void C05UsesTramaFoundryAtlasesAndKeepsOverlayDimensions()
        {
            var miga=Resources.Load<Texture2D>("NoSpark/Renacimiento/TramaC03/miga");
            var tesa=Resources.Load<Texture2D>("NoSpark/Renacimiento/TramaC03/tesa");
            var detail=Resources.Load<Texture2D>("NoSpark/Renacimiento/PatioTesaC05/taller-detalle");
            var workshopTesa=Resources.Load<Texture2D>("NoSpark/Renacimiento/PatioTesaC05/tesa");
            var light=Resources.Load<Texture2D>("NoSpark/Renacimiento/PatioTesaC05/luz-banco");
            Assert.IsNotNull(miga);Assert.IsNotNull(tesa);Assert.IsNotNull(detail);
            Assert.IsNotNull(workshopTesa);Assert.IsNotNull(light);
            Assert.AreEqual(1088,miga.width);Assert.AreEqual(512,miga.height);
            Assert.AreEqual(576,tesa.width);Assert.AreEqual(64,tesa.height);
            Assert.AreEqual(495,detail.width);Assert.AreEqual(238,detail.height);
            Assert.AreEqual(tesa.width,workshopTesa.width);Assert.AreEqual(tesa.height,workshopTesa.height);
            Assert.AreEqual(510,light.width);Assert.AreEqual(320,light.height);
            Assert.IsTrue(File.Exists("Assets/NoSpark/Renacimiento/ArtSources/PatioTesaC05/taller-detalle.svg"));
            Assert.IsTrue(File.Exists("Assets/NoSpark/Renacimiento/ArtSources/PatioTesaC05/tesa.svg"));
        }
    }
}
