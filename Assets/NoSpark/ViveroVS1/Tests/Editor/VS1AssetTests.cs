using NoSpark.Core;
using NoSpark.StageA;
using NoSpark.Vivero;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NoSpark.ViveroVS1.Tests
{
    public sealed class VS1AssetTests
    {
        const string Root="Assets/NoSpark/ViveroVS1/";
        public static ViveroExpedition Load() => AssetDatabase.LoadAssetAtPath<ViveroExpedition>(Root+"Data/Vivero_VS1.asset");
        [Test] public void ProfilesHaveDifferentObjectivesAndVS0DoesNotOptIn()
        {
            var p=Load();Assert.IsNotNull(p); Assert.IsTrue(p.Validate(out string error),error);
            Assert.AreEqual(EncounterKind.Rescue,p.GetEncounter(1).kind); Assert.AreEqual(EncounterKind.Disconnect,p.GetEncounter(2).kind);
            var vs0=AssetDatabase.LoadAssetAtPath<ViveroJourney>("Assets/NoSpark/Vivero/Data/Vivero_VS0.asset");
            Assert.IsTrue(vs0.Validate(out error),error);
            for(int i=0;i<4;i++) Assert.IsNull(vs0.GetEncounter(i));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(Root+"Scenes/NoSpark_Vivero_VS1.unity"));
        }
        [Test] public void PilotSpritesHaveCorrectScaleAndImportSettings()
        {
            var kit=Load().kit; Assert.IsTrue(kit.Valid);int total=0;
            foreach(var array in new[] {kit.floors,kit.walls,kit.plants,kit.pipes,kit.conductors,kit.corners}) foreach(var s in array)
            {
                total++;Assert.AreEqual(32,s.rect.width);Assert.AreEqual(32,s.rect.height);Assert.AreEqual(32,s.pixelsPerUnit);
                var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(s));
                Assert.AreEqual(TextureImporterType.Sprite,importer.textureType);Assert.AreEqual(SpriteImportMode.Single,importer.spriteImportMode);
                Assert.AreEqual(FilterMode.Point,importer.filterMode);Assert.IsFalse(importer.mipmapEnabled);Assert.AreEqual(TextureImporterCompression.Uncompressed,importer.textureCompression);
            }
            Assert.AreEqual(16, total);

var bounds = kit.floors[0].bounds.size;
Assert.AreEqual(1f, bounds.x, 0.0001f);
Assert.AreEqual(1f, bounds.y, 0.0001f);
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void BadObjectiveAuthoringIsRejected(int fault)
        {
            var p=Load();var d=Object.Instantiate(p.GetEncounter(2));
            try
            {
                if(fault==0)d.interactions=new Vector2[2];
                if(fault==1)d.removableCover=99;
                if(fault==2)d.interactions[0]=p.GetRoom(2).Cover[0].center;
                Assert.IsFalse(d.Validate(p.GetRoom(2),out _));
            }
            finally {Object.DestroyImmediate(d);}
        }
    }
}
