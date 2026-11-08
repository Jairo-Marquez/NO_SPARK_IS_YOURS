using System.Collections.Generic;
using System.IO;
using NoSpark.Core;
using NoSpark.StageA;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NoSpark.H18Gameplay.Tests
{
    public sealed class BellowsLayoutTests
    {
        static IEnumerable<TestCaseData> Cases()
        {
            string path=Path.Combine(Application.dataPath,"NoSpark/H18Gameplay/Docs/BELLOWS_CASES.tsv");
            var rows=File.ReadAllLines(path);
            for(int i=1;i<rows.Length;i++)
            {
                var c=rows[i].Split('\t');
                yield return new TestCaseData(c[4],c[5],int.Parse(c[3]))
                    .SetName("Bellows_"+c[0]+"_branch"+c[1]+"_room"+c[2]+"_layout"+c[3]);
            }
        }
        [Test] public void All72LayoutsAreAuthoredAndListed()
        {
            // Guardian profiles are shared by the two branches: 68 unique keys, 72 route cases.
            Assert.AreEqual(68,BellowsLayouts.AuthoredCount);
            int count=0;foreach(var c in Cases())count++;Assert.AreEqual(72,count);
        }
        [TestCaseSource(nameof(Cases))]
        public void TwoBellowsKeepClearOfAuthoredWallsAndInteractions(string profilePath,string objectivePath,int layout)
        {
            var scenario=AssetDatabase.LoadAssetAtPath<ComparisonScenario>(profilePath);
            var objective=AssetDatabase.LoadAssetAtPath<EncounterDefinition>(objectivePath);
            Assert.IsNotNull(scenario);Assert.IsNotNull(objective);
            var lanes=BellowsLayouts.Resolve(scenario,(LayoutKind)layout,scenario.Conductors((LayoutKind)layout),scenario.Cover,objective);
            Assert.AreEqual(2,lanes.Count);
            var root=new GameObject("H18 test · temporary geometry");
            try
            {
                Wall(root.transform,new Vector2(-9.7f,0),new Vector2(.4f,8.2f));
                Wall(root.transform,new Vector2(9.7f,0),new Vector2(.4f,8.2f));
                Wall(root.transform,new Vector2(0,3.9f),new Vector2(19.8f,.4f));
                Wall(root.transform,new Vector2(0,-3.9f),new Vector2(19.8f,.4f));
                foreach(var cover in scenario.Cover)Wall(root.transform,cover.center,cover.size);
                Physics2D.SyncTransforms();
                foreach(var lane in lanes)
                {
                    float angle=Mathf.Atan2(lane.Direction.y,lane.Direction.x)*Mathf.Rad2Deg;
                    var center=(lane.Origin+lane.End)*.5f;
                    var box=new Vector2(StageRules.U(110)+.1f,StageRules.U(40)+.1f);
                    Assert.IsEmpty(Physics2D.OverlapBoxAll(center,box,angle,1<<30),"Corridor intersects an authored wall/cover.");
                    foreach(var point in objective.interactions??new Vector2[0])Assert.GreaterOrEqual(StageRules.SegmentDistance(point,lane.Origin,lane.End),1.3f);
                    foreach(var point in new[]{RoomLayout.Spawn,RoomLayout.Relay,RoomLayout.Exit,ImpulseBellows.DepotClearance})
                        Assert.GreaterOrEqual(StageRules.SegmentDistance(point,lane.Origin,lane.End),1.3f);
                }
                Assert.IsFalse(lanes[0].Bounds(.2f).Overlaps(lanes[1].Bounds(.2f)));
            }
            finally {Object.DestroyImmediate(root);Physics2D.SyncTransforms();}
        }
        static void Wall(Transform root,Vector2 point,Vector2 size)
        {
            var go=new GameObject("authored wall"){layer=30};go.transform.SetParent(root,false);go.transform.position=point;
            go.AddComponent<BoxCollider2D>().size=size;
        }
    }
}
