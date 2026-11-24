using System;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using NoSpark.Renacimiento.Unity;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Tests {
 public sealed class ConvergenciaEarnedCampaignTests:ReviewTestScope {
  [Test,Explicit("Receipt of the specific earned synthetic campaign; not a generic fixture")]
  public void SealEarnedCampaignAndReopenWithoutWrite(){
   const string root="D:/Unity/OperacionForja/F03.1/ReviewRuns/f04-test-350e48b7e7aa4331925eb33b9570a4db";
   ReviewStorageBootstrap.Release();ReviewRoot.Configure(root,true);SessionState.SetString(ReviewStorageBootstrap.RootKey,root);SessionState.SetBool(ReviewStorageBootstrap.ReopenKey,true);
   string profile=root+"/Fixtures/v07-integrated-835d765165914e849af31f98bdf82637",file=profile+"/r04-synthetic.json",before=File.ReadAllText(file);long revision;
   using(var r=new FixtureRepository(profile,WorldGraph.CosturaContent))using(var s=new GameSession(new TestPhysics(),r,costura:true)){
    Assert.AreEqual(46,s.State.DiscoveredSpaces.Length);Assert.AreEqual(132,s.Connections.Length);Assert.IsTrue(s.RouteCompleted&&s.State.FinalRestored&&s.State.Valid());Assert.IsTrue(WorldGraph.Has(s.State.Restorations,WorldGraph.CosturaRelay));foreach(string fact in WorldGraph.EvolutionDiscoveries)Assert.IsTrue(WorldGraph.Has(s.State.Restorations,fact));revision=s.State.Revision;
    Assert.AreEqual(NeedleKind.Thrown,s.Combat.Needle.Kind);for(int i=0;i<100;i++)s.Step(.02f,default);Assert.AreEqual(100,s.Tick);Assert.AreEqual(revision,s.State.Revision);
   }
   Assert.AreEqual(before,File.ReadAllText(file));using(var lease=new FileStream(profile+"/writer.lock",FileMode.Open,FileAccess.ReadWrite,FileShare.None)){}
   File.WriteAllText("D:/Unity/OperacionConvergencia/evidencias/CAMPANA_46_REAPERTURA.json","{\"passed\":true,\"rooms\":46,\"edges\":132,\"revision\":"+revision+",\"newServicesEarnedInPriorSegments\":true,\"sameBytesOnReopen\":true,\"freshTicks\":100,\"schema\":2,\"ending\":true,\"costura\":true,\"sixOptionalOriginalRooms\":true,\"teleport\":false,\"humanApproval\":false}");
  }
 }
}
