using System;
using System.IO;
using NUnit.Framework;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Tests
{
    // Arranged independent fixtures; not full route or natural player defeat evidence.
    public sealed class V07RecoveryTests:ReviewTestScope
    {
        static SaveData Initial(){var d=new SaveData{Content=WorldGraph.FoundryContent};d.Restorations=new[]{StableIds.Lighting,WorldGraph.Air};d.UnlockedRoutes=new[]{WorldGraph.East,WorldGraph.Shortcuts};d.DiscoveredSpaces=new[]{StableIds.Bank,WorldGraph.FoundryStore};d.Temporary.Space=d.Checkpoint=WorldGraph.FoundryStore;return d;}
        [Test] public void DefeatAndAbandonReconstructPartialEncounterButKeepConfirmedServices(){
            string folder=Path.Combine(FixtureRepository.AllowedRoot,"v07-death-"+Guid.NewGuid().ToString("N"));
            using(var r=new FixtureRepository(folder)){r.Commit(Initial(),0);using(var s=new GameSession(new TestPhysics(),r,foundryCampaign:true)){
                s.Combat.Enemies[0].Health-=14;for(int i=0;i<6&&!s.Defeated;i++){s.Combat.DamagePlayer(25);s.Step(.7f,default);}Assert.IsTrue(s.Defeated);Assert.IsTrue(s.Retry());Assert.IsTrue(s.State.AirRestored);Assert.AreEqual(56,s.Combat.Enemies[0].Health);Assert.IsFalse(s.State.Temporary.EncounterCleared);
            }}
            using(var r=new FixtureRepository(folder))using(var s=new GameSession(new TestPhysics(),r,foundryCampaign:true)){Assert.IsTrue(s.State.Valid()&&s.State.AirRestored);Assert.AreEqual(56,s.Combat.Enemies[0].Health);Assert.AreEqual(HeartLocation.Frame,s.Combat.Heart.Location);}
        }
        [Test] public void FailedEncounterCommitCanRetryWithoutFalseClearedSnapshot(){
            using(var r=new FixtureRepository(Path.Combine(FixtureRepository.AllowedRoot,"v07-clear-fail-"+Guid.NewGuid().ToString("N")))){r.Commit(Initial(),0);
            using(var s=new GameSession(new TestPhysics(),r,foundryCampaign:true)){
                foreach(var e in s.Combat.Enemies)e.Health=0;r.Fault=StorageFault.BeforeReplace;s.Step(.01f,default);Assert.IsFalse(WorldGraph.Has(s.State.ClearedSpaces,WorldGraph.FoundryStore));Assert.IsFalse(WorldGraph.Has(r.Load().ClearedSpaces,WorldGraph.FoundryStore));
                r.Fault=StorageFault.None;s.Step(.01f,default);Assert.IsTrue(WorldGraph.Has(s.State.ClearedSpaces,WorldGraph.FoundryStore));long rev=s.State.Revision;s.Step(1,default);Assert.AreEqual(rev,s.State.Revision);
            }}
        }
    }
}
