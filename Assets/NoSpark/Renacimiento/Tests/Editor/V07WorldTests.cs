using System;
using System.IO;
using NUnit.Framework;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class V07WorldTests:ReviewTestScope
    {
        [Test] public void GraphSeparatesHistoricalFiveFromElevenAndHasReturnEdges()
        {
            Assert.IsTrue(WorldGraph.Validate());Assert.IsTrue(WorldGraph.ValidateFoundry());
            Assert.AreEqual(5,WorldGraph.Spaces.Length);Assert.AreEqual(12,WorldGraph.Connections.Length);
            Assert.AreEqual(11,WorldGraph.SpacesFor(true).Length);Assert.AreEqual(28,WorldGraph.ConnectionsFor(true).Length);
            Assert.IsNull(WorldGraph.Edge(StableIds.Beyond,WorldGraph.FoundryEntry));
            Assert.AreEqual(WorldGraph.Shortcuts,WorldGraph.Edge(StableIds.Beyond,WorldGraph.FoundryEntry,true).RequiredRoute);
            foreach(var c in WorldGraph.ConnectionsFor(true))Assert.IsNotNull(WorldGraph.Edge(c.To,c.From,true));
        }
        [Test] public void OldContentCannotContainNewServiceOrSpace()
        {
            var d=new SaveData();Assert.IsTrue(d.Valid());d.Restorations=new[]{WorldGraph.Heat};Assert.IsFalse(d.Valid());
            d=new SaveData();d.DiscoveredSpaces=new[]{StableIds.Bank,WorldGraph.FoundryEntry};Assert.IsFalse(d.Valid());
            d=new SaveData{Content=WorldGraph.FoundryContent};Assert.IsTrue(d.Valid());
            d.Restorations=new[]{WorldGraph.Heat};Assert.IsFalse(d.Valid(),"Heat cannot precede air/circuit/boss");
        }
        [Test] public void NewCampaignReopensWithSameEnvelopeAndRejectsForeignComposition()
        {
            string path=Path.Combine(FixtureRepository.AllowedRoot,"v07-content-"+Guid.NewGuid().ToString("N"));
            using(var r=new FixtureRepository(path))r.Commit(new SaveData{Content=WorldGraph.FoundryContent},0);
            using(var r=new FixtureRepository(path))using(var s=new GameSession(new TestPhysics(),r,foundryCampaign:true)){
                Assert.IsTrue(s.FoundryCampaign&&s.VinculoNarrative&&s.VinculoAdventure);Assert.AreEqual(11,s.Spaces.Length);Assert.AreEqual(2,s.State.Schema);Assert.AreEqual(1,s.State.Revision);
                Assert.IsFalse(s.Travel(WorldGraph.FoundryEntry));Assert.IsFalse(s.Select(NeedleKind.Thrown,PulseForm.Fan));
            }
            using(var r=new FixtureRepository(path))Assert.Throws<InvalidOperationException>(()=>new GameSession(new TestPhysics(),r));
        }
        [Test] public void CampaignAdmissionDoesNotAccessOrCreateStorage()
        {
            string id="vinculo-v07-qa-"+Guid.NewGuid().ToString("N"),root=Path.Combine(ReviewRoot.AuthorizedParent,id);
            Assert.DoesNotThrow(()=>FoundryReview.ValidateCampaign(root));Assert.IsFalse(Directory.Exists(root));
            Assert.Throws<ArgumentException>(()=>FoundryReview.ValidateCampaign("vinculo-v05-qa-new"));
            Assert.Throws<ArgumentException>(()=>VinculoReview.ValidateCampaign(root,VinculoReview.NarrativeProduct));
        }
        [Test] public void SixAuthoredLayoutsAreDistinctAndKeepEntryClear()
        {
            var signatures=new System.Collections.Generic.HashSet<string>();int count=0;
            foreach(var s in WorldGraph.SpacesFor(true)){
                var r=WorldGraph.FoundryLayout(s.Id);if(r==null)continue;count++;string signature="";
                foreach(var b in r.Solids){Assert.IsFalse(b.Contains(r.Entry,.5f));signature+=b.xMin+","+b.yMin+","+b.xMax+","+b.yMax+";";}
                Assert.IsTrue(signatures.Add(signature));
            }
            Assert.AreEqual(6,count);
        }
    }
}
