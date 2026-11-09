using System;
using System.Linq;
using NUnit.Framework;
using NoSpark.Core;
using NoSpark.Operation;

namespace NoSpark.H29Gameplay.Tests
{
    public sealed class H25H29GameplayContractTests
    {
        [Test] public void RescueOnlyPublishesRealUniqueClosuresAndRequiresExit()
        {
            var objective=new EncounterState(EncounterKind.Rescue);
            CampaignGameplaySnapshot.ObjectiveCounts(objective,out int count,out int total,out bool ready,out bool confirmed);
            Assert.AreEqual(0,count);Assert.AreEqual(3,total);Assert.IsFalse(ready);Assert.IsFalse(confirmed);
            Assert.IsTrue(objective.TryActivate(0));Assert.IsFalse(objective.TryActivate(0));
            Assert.IsTrue(objective.TryActivate(1));Assert.IsTrue(objective.TryActivate(2));
            CampaignGameplaySnapshot.ObjectiveCounts(objective,out count,out total,out ready,out confirmed);
            Assert.AreEqual(3,count);Assert.IsTrue(ready);Assert.IsFalse(confirmed);
            Assert.IsFalse(objective.TryExtract(false));Assert.IsTrue(objective.TryExtract(true));
            CampaignGameplaySnapshot.ObjectiveCounts(objective,out count,out total,out ready,out confirmed);
            Assert.IsTrue(confirmed);Assert.IsFalse(objective.TryExtract(true));
        }
        [Test] public void DisconnectNeverCountsRepeatedSwitchAndRequiresExplicitExtraction()
        {
            var objective=new EncounterState(EncounterKind.Disconnect);
            Assert.IsTrue(objective.TryActivate(2));Assert.IsFalse(objective.TryActivate(2));
            Assert.IsTrue(objective.TryActivate(0));Assert.IsTrue(objective.TryActivate(1));
            CampaignGameplaySnapshot.ObjectiveCounts(objective,out int count,out int total,out bool ready,out bool confirmed);
            Assert.AreEqual(3,count);Assert.AreEqual(3,total);Assert.IsTrue(ready);Assert.IsFalse(confirmed);
        }
        [Test] public void CombatAndAbsentObjectiveDoNotFabricateProgress()
        {
            CampaignGameplaySnapshot.ObjectiveCounts(null,out int count,out int total,out bool ready,out bool confirmed);
            Assert.AreEqual(0,count);Assert.AreEqual(0,total);Assert.IsFalse(ready);Assert.IsFalse(confirmed);
            CampaignGameplaySnapshot.ObjectiveCounts(new EncounterState(EncounterKind.Combat),out count,out total,out ready,out confirmed);
            Assert.AreEqual(0,count);Assert.AreEqual(0,total);Assert.IsFalse(ready);Assert.IsFalse(confirmed);
        }
        [Test] public void SnapshotHasNoPublicWritableFieldsOrProperties()
        {
            Assert.AreEqual(1,OperationDirector.CampaignContractVersion);
            Assert.IsTrue(typeof(CampaignGameplaySnapshot).GetFields().All(f=>f.IsInitOnly));
            Assert.IsTrue(typeof(CampaignGameplaySnapshot).GetProperties().All(p=>!p.CanWrite));
        }
        [Test] public void EqualityChangesOnSaveErrorWithoutInventingCompletion()
        {
            var a=new CampaignGameplaySnapshot("foundry","vivero","combat","Lucha","",1,0,0,0,false,false,false,false,"no_error_reported");
            var b=new CampaignGameplaySnapshot("foundry","vivero","combat","Lucha","",1,0,0,0,false,false,false,false,"write_failed");
            Assert.IsTrue(a.Same(a));Assert.IsFalse(a.Same(b));Assert.IsFalse(b.rewardPending);
            var cue=new CampaignGameplayCue("encounter.confirmed","encounter:run:1");
            Assert.AreEqual("encounter:run:1",cue.uniqueKey);
        }
        [Test] public void ExistingProfileEnvelopeRemainsReadableWithoutNewSaveFields()
        {
            var save=new OperationSave();
            var encoded=OperationSaveStore.Encode(save);
            var decoded=OperationSaveStore.Decode(encoded);
            Assert.AreEqual(save.profile.id,decoded.profile.id);
            Assert.IsNull(decoded.run);Assert.IsNull(decoded.h21Attempt);
        }
    }
}
