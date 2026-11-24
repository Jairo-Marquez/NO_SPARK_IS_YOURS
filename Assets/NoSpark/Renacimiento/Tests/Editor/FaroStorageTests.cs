using System;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests {
 public sealed class FaroStorageTests:ReviewTestScope {
  [Test] public void UserLocationIndependentOfExecutableAndReopensSameProfile(){
   string original=ReviewRoot.Root;ReviewRoot.Release();SessionState.SetBool(FaroReview.Key,true);
   try{
    string[] args={"--faro-user-base",original,"--faro-profile","umbral-qa-faro-stable"};FaroReview.Configure(args);
    string root=ReviewRoot.Root,profile=ReviewProfiles.Create();string before=File.ReadAllText(Path.Combine(profile,"r04-synthetic.json"));ReviewProfiles.Direct();ReviewRoot.Release();
    FaroReview.Configure(args);Assert.AreEqual(root,ReviewRoot.Root);Assert.AreEqual(profile,ReviewProfiles.FindLatest());Assert.AreEqual(before,File.ReadAllText(Path.Combine(profile,"r04-synthetic.json")));
    using(var repo=new FixtureRepository(profile,WorldGraph.EvolutionContent)){Assert.AreEqual(2,repo.Load().Schema);}
   }finally{ReviewProfiles.Direct();ReviewRoot.Release();SessionState.SetBool(FaroReview.Key,false);ReviewRoot.Configure(original,true);}
  }
  [Test] public void TransferRetainsIdentityAndBackupRejectsCollisionAndPreservesSource(){
   SessionState.SetBool(UmbralReview.Key,true);
   try{
    string profile=ReviewProfiles.Create(),id=Path.GetFileName(profile),primary=Path.Combine(profile,"r04-synthetic.json");
    using(var repo=new FixtureRepository(profile,WorldGraph.EvolutionContent)){var state=repo.Load();repo.Commit(state,state.Revision);}
    string bytes=File.ReadAllText(primary),backup=File.ReadAllText(primary+".bak"),bundle=ProfileTransfer.Export(id,WorldGraph.EvolutionContent);
    Assert.Throws<IOException>(()=>ProfileTransfer.Import(Path.GetFileName(bundle),WorldGraph.EvolutionContent));
    string original=ReviewRoot.Root;ReviewProfiles.Direct();ReviewRoot.Release();
    try{
     string destination=Path.Combine(ReviewRoot.AuthorizedParent,"f04-test-"+Guid.NewGuid().ToString("N"));ReviewRoot.Configure(destination,false);
     string copy=Path.Combine(ReviewRoot.Evidence,Path.GetFileName(bundle));File.Copy(bundle,copy);
     string imported=ProfileTransfer.Import(Path.GetFileName(copy),WorldGraph.EvolutionContent);Assert.AreEqual(id,Path.GetFileName(imported));
     Assert.AreEqual(bytes,File.ReadAllText(Path.Combine(imported,"r04-synthetic.json")));Assert.AreEqual(backup,File.ReadAllText(Path.Combine(imported,"r04-synthetic.json.bak")));
     Assert.Throws<IOException>(()=>ProfileTransfer.Import(Path.GetFileName(copy),WorldGraph.EvolutionContent));
     Assert.AreEqual(bytes,File.ReadAllText(primary));Assert.AreEqual(backup,File.ReadAllText(primary+".bak"));
    }finally{ReviewRoot.Release();ReviewRoot.Configure(original,true);}
   }finally{SessionState.SetBool(UmbralReview.Key,false);}
  }
  [Test] public void TransferCorruptionFutureSchemaTraversalAndBusyWriterAreRejected(){
   SessionState.SetBool(UmbralReview.Key,true);
   try{
    string profile=ReviewProfiles.Create(),id=Path.GetFileName(profile),primary=Path.Combine(profile,"r04-synthetic.json");string before=File.ReadAllText(primary);
    using(var repo=new FixtureRepository(profile,WorldGraph.EvolutionContent))Assert.Throws<IOException>(()=>ProfileTransfer.Export(id,WorldGraph.EvolutionContent));
    string bundle=ProfileTransfer.Export(id,WorldGraph.EvolutionContent),text=File.ReadAllText(bundle);File.WriteAllText(bundle,text.Replace("\"Version\":1","\"Version\":99"));
    Assert.Throws<UnsupportedSnapshotException>(()=>ProfileTransfer.Import(Path.GetFileName(bundle),WorldGraph.EvolutionContent));
    File.WriteAllText(bundle,text.Replace("\"Checksum\":\"","\"Checksum\":\"broken"));Assert.Throws<InvalidDataException>(()=>ProfileTransfer.Import(Path.GetFileName(bundle),WorldGraph.EvolutionContent));
    Assert.Throws<ArgumentException>(()=>ProfileTransfer.Import("../outside.json",WorldGraph.EvolutionContent));Assert.Throws<ArgumentException>(()=>ProfileTransfer.Export("../outside",WorldGraph.EvolutionContent));Assert.AreEqual(before,File.ReadAllText(primary));
   }finally{SessionState.SetBool(UmbralReview.Key,false);}
  }
  [Test] public void StorageModesAndForeignIdentitiesRejectBeforeAccess(){
   Assert.IsTrue(ExpansionReview.IsEdition(FaroReview.Product));Assert.IsFalse(ExpansionReview.IsEdition("NoSparkFaro-Unknown"));
   Assert.Throws<ArgumentException>(()=>FaroReview.Configure(new[]{"--faro-portable","--faro-user-base","C:/unused"}));
   Assert.Throws<ArgumentException>(()=>FaroReview.Configure(new[]{"--faro-profile","umbral-review-travesia"}));
   Assert.Throws<ArgumentException>(()=>FaroReview.Configure(new[]{"--faro-user-base"}));
  }
 }
}
