using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class ActorIntegrationPresentationTests:ReviewTestScope
    {
        [UnityTest] public IEnumerator Patio()=>ActorPresentationTests.Pair(StableIds.Bank,"integracion");
        [UnityTest] public IEnumerator Lavadero()=>ActorPresentationTests.Pair(StableIds.Beyond,"integracion");
        [UnityTest] public IEnumerator Fundicion()=>ActorPresentationTests.Pair(WorldGraph.FoundryOvens,"integracion");
        [UnityTest] public IEnumerator Vivero()=>ActorPresentationTests.Pair(WorldGraph.Beds,"integracion");
        [UnityTest] public IEnumerator Embalse()=>ActorPresentationTests.Pair(WorldGraph.Pump,"integracion");
        [Test] public void AtlasAndExplicitSelection()
        {
            foreach(string id in new[]{"miga","tesa","jun","cerrador","lanzadera","portero","marcador","campana","bomba","fuelle","carro","receptor","canal","cierre","acople","latido"}){
                var t=Resources.Load<Texture2D>("NoSpark/Renacimiento/ActorsT063/"+id);Assert.IsNotNull(t,id);int cell=id=="campana"||id=="bomba"?96:64;
                Assert.AreEqual(0,t.width%cell,id);Assert.AreEqual(0,t.height%cell,id);Assert.AreEqual(FilterMode.Point,t.filterMode);Assert.AreEqual(1,t.mipmapCount);
                int columns=id=="miga"?18:id=="tesa"?9:id=="jun"||id=="fuelle"||id=="carro"?6:id=="latido"?1:id=="receptor"||id=="canal"||id=="cierre"||id=="acople"?2:11;
                int rows=id=="miga"?8:columns==11?4:1;Assert.AreEqual(columns*cell,t.width,id);Assert.AreEqual(rows*cell,t.height,id);
            }
            var launcher=System.Type.GetType("NoSpark.Renacimiento.Editor.ActorLauncher, NoSpark.Renacimiento.Editor");Assert.IsNotNull(launcher);launcher.GetMethod("Open").Invoke(null,null);
            Assert.IsTrue(ActorReview.Selected&&DistrictReview.Selected&&PatioReview.Selected&&ExpansionReview.Selected);
            Assert.IsTrue(SessionState.GetString(ReviewStorageBootstrap.RootKey,"").Contains("trama-expansion-editor-actors-"));
            var r04=System.Type.GetType("NoSpark.Renacimiento.Editor.R04Launcher, NoSpark.Renacimiento.Editor");r04.GetMethod("PrepareNew").Invoke(null,null);
            Assert.IsFalse(ActorReview.Selected);Assert.IsFalse(DistrictReview.Selected);Assert.IsFalse(ExpansionReview.Selected);
        }
    }
}
