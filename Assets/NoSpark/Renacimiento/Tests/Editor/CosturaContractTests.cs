using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests {
 public sealed class CosturaContractTests:ReviewTestScope {
  internal static SaveData Prepared(string room=WorldGraph.CosturaDestinations,int stage=0,bool final=false){
   var d=FinalContractTests.Prepared(WorldGraph.FinalThreshold);d.Content=WorldGraph.CosturaContent;
   if(final){d=FinalContractTests.Prepared(WorldGraph.FinalQuiet,true,true,true);d.Content=WorldGraph.CosturaContent;}
   d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,WorldGraph.CosturaEntrance);
   d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,WorldGraph.CosturaGallery);
   ExpansionContractTests.Service(d,WorldGraph.CosturaClue);
   d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,WorldGraph.CosturaWorkshop);
   d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,WorldGraph.CosturaDestinations);
   if(stage>=1){ExpansionContractTests.Service(d,WorldGraph.CosturaClue);ExpansionContractTests.Service(d,WorldGraph.CosturaDistribution);ExpansionContractTests.Service(d,WorldGraph.CosturaMesa);d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,WorldGraph.CosturaScreens);}
   if(stage>=2){d.ClearedSpaces=WorldGraph.Add(d.ClearedSpaces,WorldGraph.CosturaScreens);d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,WorldGraph.CosturaAgreement);}
   if(stage>=3){ExpansionContractTests.Service(d,WorldGraph.CosturaAccord);d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,WorldGraph.CosturaGuardian);}
   if(stage>=4){d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,WorldGraph.CosturaContinuation);d.ClearedSpaces=WorldGraph.Add(d.ClearedSpaces,WorldGraph.CosturaGuardian);ExpansionContractTests.Service(d,WorldGraph.CosturaRelay);}
   d.Temporary.Space=d.Checkpoint=room;d.Temporary.EncounterCleared=WorldGraph.Has(d.ClearedSpaces,room);Assert.IsTrue(d.Valid(),"prepared "+room+" stage "+stage);return d;
  }
  internal static string Folder()=>Path.Combine(FixtureRepository.AllowedRoot,"costura-"+Guid.NewGuid().ToString("N"));
  internal static void Wait(GameSession s,int n=130){for(int i=0;i<n;i++)s.Step(.02f,default);}
  static void Cycle(GameSession s){s.Combat.Player.Position=GameSession.CosturaDesk;Assert.IsTrue(s.Interact());Wait(s,15);Assert.IsTrue(s.Interact());Wait(s);}
  [Test] public void VersionedGraphPreservesAll38SpacesAnd108Edges(){Assert.IsTrue(WorldGraph.ValidateCostura());Assert.AreEqual(46,WorldGraph.CosturaSpaces.Length);Assert.AreEqual(132,WorldGraph.CosturaConnections.Length);for(int i=0;i<38;i++)Assert.AreSame(WorldGraph.EvolutionSpaces[i],WorldGraph.CosturaSpaces[i]);for(int i=0;i<108;i++)Assert.AreSame(WorldGraph.EvolutionConnections[i],WorldGraph.CosturaConnections[i]);Assert.IsTrue(new SaveData{Content=WorldGraph.CosturaContent}.Valid());}
  [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)]
  public void ForgedPriorityDependenciesAndIdentifiersReject(int invalid){
   var d=Prepared();switch(invalid){case 0:ExpansionContractTests.Service(d,WorldGraph.CosturaMesa);break;case 1:ExpansionContractTests.Service(d,WorldGraph.CosturaRelay);break;case 2:d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,WorldGraph.CosturaGuardian);break;case 3:d.Content="r12.future";break;case 4:d=Prepared(WorldGraph.CosturaScreens,1);ExpansionContractTests.Service(d,WorldGraph.CosturaTendal);break;case 5:d.Restorations=WorldGraph.Add(d.Restorations,"candidate.trama1.fact.unknown");break;}Assert.IsFalse(d.Valid());
  }
  [Test] public void ForeignCampaignRejectedWithoutChangingBytes(){string path=Folder();using(var r=new FixtureRepository(path)){r.Commit(new SaveData{Content=WorldGraph.EvolutionContent},0);}string before=File.ReadAllText(Path.Combine(path,"r04-synthetic.json"));using(var r=new FixtureRepository(path,WorldGraph.CosturaContent))Assert.Throws<UnsupportedSnapshotException>(()=>r.Load());Assert.AreEqual(before,File.ReadAllText(Path.Combine(path,"r04-synthetic.json")));}
  [Test] public void ForeignCandidateCannotReplaceExpectedVersion(){using(var r=new FixtureRepository(Folder(),WorldGraph.CosturaContent)){var original=r.Commit(new SaveData{Content=WorldGraph.CosturaContent},0);string before=File.ReadAllText(r.PathName);var foreign=original.Copy();foreign.Content=WorldGraph.EvolutionContent;Assert.IsTrue(foreign.Valid());Assert.Throws<UnsupportedSnapshotException>(()=>r.Commit(foreign,original.Revision));Assert.AreEqual(before,File.ReadAllText(r.PathName));Assert.AreEqual(WorldGraph.CosturaContent,r.Load().Content);}}
  [TestCase(false)] [TestCase(true)]
  public void ReversiblePriorityReopensWithoutGrantingHeartFacts(bool final){
   string path=Folder();string[] baseFacts;long rev;using(var r=new FixtureRepository(path,WorldGraph.CosturaContent)){r.Commit(Prepared(final:final),0);using(var s=new GameSession(new TestPhysics(),r,costura:true)){
    baseFacts=Array.FindAll(s.State.Restorations,x=>!WorldGraph.CosturaFact(x));s.Combat.Player.Position=GameSession.CosturaCluePosition;Assert.IsTrue(s.Interact());long first=s.State.Revision;Assert.IsTrue(s.Interact());Assert.AreEqual(first,s.State.Revision,"idempotent reading");
    Cycle(s);Assert.AreEqual(1,s.State.CosturaPriority);Assert.AreEqual(HeartLocation.Frame,s.Combat.Heart.Location);long confirmed=s.State.Revision;Cycle(s);Assert.AreEqual(1,s.State.CosturaPriority);Assert.AreEqual(confirmed,s.State.Revision);s.Combat.Player.Position=GameSession.CosturaClothPosition;Assert.IsTrue(s.PrepareCosturaPriority(2));Cycle(s);Assert.AreEqual(2,s.State.CosturaPriority);s.Combat.Player.Position=GameSession.CosturaCluePosition;Assert.IsTrue(s.PrepareCosturaPriority(1));Cycle(s);Assert.AreEqual(1,s.State.CosturaPriority);rev=s.State.Revision;CollectionAssert.AreEquivalent(baseFacts,Array.FindAll(s.State.Restorations,x=>!WorldGraph.CosturaFact(x)));Assert.AreEqual(final,s.State.FinalRestored);
   }}using(var r=new FixtureRepository(path,WorldGraph.CosturaContent))using(var s=new GameSession(new TestPhysics(),r,costura:true)){Assert.AreEqual(1,s.State.CosturaPriority);Assert.AreEqual(rev,s.State.Revision);Assert.IsTrue(s.State.Valid());}
  }
  [TestCase(StorageFault.BeforeReplace)] [TestCase(StorageFault.AccessDenied)] [TestCase(StorageFault.NoSpace)] [TestCase(StorageFault.IncompleteTemporary)]
  public void FailedCyclePreservesConfirmedPriorityAndRetryWorks(StorageFault fault){using(var r=new FixtureRepository(Folder(),WorldGraph.CosturaContent)){r.Commit(Prepared(WorldGraph.CosturaDestinations,1),0);using(var s=new GameSession(new TestPhysics(),r,costura:true)){
   s.Combat.Player.Position=GameSession.CosturaClothPosition;Assert.IsTrue(s.PrepareCosturaPriority(2));string before=File.ReadAllText(r.PathName);r.Fault=fault;Cycle(s);Assert.AreEqual(1,s.State.CosturaPriority);Assert.AreEqual(before,File.ReadAllText(r.PathName));Assert.AreEqual(1,r.Load().CosturaPriority);r.Fault=StorageFault.None;s.Combat.Request(CommandKind.Recover);Wait(s);Cycle(s);Assert.AreEqual(2,s.State.CosturaPriority);
  }}}
  [TestCase(5)] [TestCase(35)] [TestCase(90)]
  public void RecoveryCancelsWorkWithoutProgress(int ticks){using(var r=new FixtureRepository(Folder(),WorldGraph.CosturaContent)){r.Commit(Prepared(),0);using(var s=new GameSession(new TestPhysics(),r,costura:true)){
   s.Combat.Player.Position=GameSession.CosturaCluePosition;s.Interact();s.Combat.Player.Position=GameSession.CosturaDesk;Assert.IsTrue(s.Interact());Wait(s,15);Assert.IsTrue(s.Interact());Wait(s,ticks);Assert.IsTrue(s.Combat.Request(CommandKind.Recover));Wait(s);Assert.AreEqual(0,s.State.CosturaPriority);Assert.IsFalse(WorldGraph.Has(s.State.Restorations,WorldGraph.CosturaDistribution));Assert.AreEqual(HeartLocation.Frame,s.Combat.Heart.Location);
  }}}
  [TestCase(NeedleKind.Close)] [TestCase(NeedleKind.Thrown)]
  public void RealNeedleExecutionRotatesTensorOnceAndStopsProjectile(NeedleKind needle){var c=new CombatWorld(new TestPhysics(),null,true,needle,PulseForm.Original,new V(-1,-2.6f),false,true,WorldGraph.CosturaScreens,true,true);try{
   Assert.IsTrue(c.CosturaRoom);for(int i=0;i<25;i++)c.Step(.02f,new FrameInput{Fire=i==0,Aim=V.right});Assert.AreEqual(1,c.ScreenOrientation);Assert.IsFalse(c.OwnProjectileActive);c.Player.Position=new V(2,0);Assert.IsFalse(c.TryRotateCostura());Assert.AreEqual(1,c.ScreenOrientation);
  }finally{c.Close();}}
  [Test] public void GrapadorBlocksOnlyOrdersAndRecoveryRemainsAvailable(){var c=new CombatWorld(new TestPhysics(),null,false,NeedleKind.Close,PulseForm.Original,new V(-6,-1.8f),false,true,WorldGraph.CosturaScreens,true,true);try{
   c.Enemies.Find(e=>e.Role==EnemyRole.Shuttle).Health=0;Assert.IsTrue(c.Request(CommandKind.Transfer,"Carro"));for(int i=0;i<1000&&c.StapledReceiver=="";i++)c.Step(.02f,default);Assert.AreEqual("Carro",c.StapledReceiver);Assert.IsFalse(c.Request(CommandKind.Order));Assert.IsTrue(c.Request(CommandKind.Recover));for(int i=0;i<20;i++)c.Step(.02f,default);Assert.AreEqual(HeartLocation.Frame,c.Heart.Location);var e=c.Enemies.Single(x=>x.Role==EnemyRole.Stapler);c.DamageEnemy(e,14,43);Assert.AreEqual("",c.StapledReceiver);Assert.IsTrue(c.Heart.PulseAvailable);
  }finally{c.Close();}}
  [TestCase(NeedleKind.Close)] [TestCase(NeedleKind.Thrown)]
  public void GuardianRequiresTwoDifferentOrientationsAndActualNeedleHits(NeedleKind needle){var c=new CombatWorld(new TestPhysics(),null,false,needle,PulseForm.Original,new V(-8,-4),false,true,WorldGraph.CosturaGuardian,true,true);try{
   var g=c.Enemies.Single(e=>e.Role==EnemyRole.LoadDistributor);Assert.AreEqual(2,g.Health);c.DamageEnemy(g,100,1);Assert.AreEqual(2,g.Health);
   for(int phase=0;phase<2;phase++){
    if(phase==1){c.Player.Position=new V(-7,-4);foreach(var e in c.Enemies)if(e.Role==EnemyRole.Stapler)e.Health=0;Assert.IsTrue(c.TryRotateCostura());}
    int budget=1000;while(g.AttackState!=3&&budget-->0)c.Step(.02f,default);Assert.Greater(budget,0);
    c.Player.Position=g.Position+(needle==NeedleKind.Close?new V(-1,0):new V(-3,0));for(int i=0;i<35;i++)c.Step(.02f,new FrameInput{Fire=i==0,Aim=V.right});Assert.AreEqual(1-phase,g.Health);c.Player.Position=new V(-8,-4);
   }Assert.IsTrue(c.Completed);Assert.AreEqual(HeartLocation.Frame,c.Heart.Location);
  }finally{c.Close();}}
  [Test] public void MapFiltersUnknownAndSecretAndDoesNotWrite(){using(var r=new FixtureRepository(Folder(),WorldGraph.CosturaContent)){r.Commit(new SaveData{Content=WorldGraph.CosturaContent},0);using(var s=new GameSession(new TestPhysics(),r,costura:true)){
   string before=FixtureRepository.Encode(s.State);Assert.IsFalse(ExplorationMapView.Known(s,WorldGraph.CosturaGuardian));Assert.IsFalse(ExplorationMapView.Known(s,WorldGraph.CosturaDestinations));foreach(var e in s.Connections.Where(x=>x.RequiredRoute==WorldGraph.SecretPath))Assert.IsTrue(ExplorationMapView.Hidden(e,s));ExplorationMapView.ReturnPath(s);Assert.AreEqual(before,FixtureRepository.Encode(s.State));
  }}}
  [TestCase(false)] [TestCase(true)]
  public void ServiceAndTesaRemainSeparateFromVictoryAndOriginalFinal(bool final){using(var r=new FixtureRepository(Folder(),WorldGraph.CosturaContent)){var d=Prepared(WorldGraph.CosturaGuardian,3,final);d.ClearedSpaces=WorldGraph.Add(d.ClearedSpaces,WorldGraph.CosturaGuardian);d.Temporary.EncounterCleared=true;r.Commit(d,0);using(var s=new GameSession(new TestPhysics(),r,costura:true)){
   Assert.IsTrue(s.Combat.Completed);Assert.IsFalse(WorldGraph.Has(s.State.Restorations,WorldGraph.CosturaRelay));CosturaContractTests.Wait(s);Assert.IsTrue(s.Travel(WorldGraph.CosturaContinuation));Cycle(s);Assert.IsTrue(WorldGraph.Has(s.State.Restorations,WorldGraph.CosturaRelay));Assert.AreEqual(final,s.State.FinalRestored);Assert.IsTrue(s.State.TesaSupportRestored);
  }}}
 }
}
