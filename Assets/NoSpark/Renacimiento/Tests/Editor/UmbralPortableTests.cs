using System;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests {
 public sealed class UmbralPortableTests:ReviewTestScope {
  [Test] public void CompactProfileNamesSupportLongPortableBaseAndContinueLatest(){
   string original=ReviewRoot.Root;ReviewRoot.Release();SessionState.SetBool(UmbralReview.Key,true);
   try{
    string parent=Path.Combine(original,new string('x',30),"UmbralData","ReviewRuns");ReviewRoot.UsePortableParent(parent);ReviewRoot.Configure(Path.Combine(parent,"umbral-qa-portable"),false);
    string first=ReviewProfiles.Create(),second=ReviewProfiles.Create();Assert.AreNotEqual(first,second);Assert.AreEqual(30,Path.GetFileName(second).Length);Assert.Less(Path.Combine(second,"r04-synthetic.json.tmp-"+new string('0',32)).Length,260);Assert.AreEqual(second,ReviewProfiles.FindLatest());
    using(var repo=new FixtureRepository(second,WorldGraph.EvolutionContent)){var d=repo.Load();Assert.AreEqual(WorldGraph.EvolutionContent,d.Content);Assert.AreEqual(2,d.Schema);Assert.AreEqual(1,d.Revision);}
   }finally{ReviewProfiles.Direct();ReviewRoot.Release();SessionState.SetBool(UmbralReview.Key,false);ReviewRoot.Configure(original,true);}
  }
 }
}
