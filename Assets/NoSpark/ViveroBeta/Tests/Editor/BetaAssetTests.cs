using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using NoSpark.StageA;

namespace NoSpark.ViveroBeta.Tests
{
    public sealed class BetaAssetTests
    {
        [Test] public void BranchesAreDifferentAssetsAndGuardianIsShared()
        {
            var route=AssetDatabase.LoadAssetAtPath<BetaJourney>("Assets/NoSpark/ViveroBeta/Data/Vivero_Beta.asset");
            Assert.IsNotNull(route);Assert.IsTrue(route.Validate(out string error),error);
            for(int i=0;i<7;i++){Assert.AreNotSame(route.Preview(i,0),route.Preview(i,1));Assert.AreNotEqual(route.Preview(i,0).StableId,route.Preview(i,1).StableId);}
            Assert.AreSame(route.Preview(7,0),route.Preview(7,1));Assert.AreEqual(8,route.RoomCount);Assert.AreEqual(3,route.WorkshopAfterRoom);
        }
        [Test] public void RuntimeJourneyDoesNotWriteChoiceIntoImportedAsset()
        {
            var asset=AssetDatabase.LoadAssetAtPath<BetaJourney>("Assets/NoSpark/ViveroBeta/Data/Vivero_Beta.asset");
            var runtime=asset.CreateRuntime();try{Assert.AreNotSame(asset,runtime);Assert.IsNull(asset.Director);}finally{Object.DestroyImmediate(runtime);}
        }
        [Test] public void ProvenanceDistinguishesNeutralLocalAndDonatedArcs()
        {
            var local=new HitInfo(1,Team.Environment,HitSource.Arc,18);
            var donated=new HitInfo(2,Team.Environment,HitSource.Arc,18,donatedDevice:true);
            Assert.IsFalse(local.DonatedDevice);Assert.IsTrue(donated.DonatedDevice);Assert.IsFalse(donated.DirectPlayer);
        }
    }
}
