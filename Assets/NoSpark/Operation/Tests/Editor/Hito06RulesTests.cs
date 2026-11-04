using NUnit.Framework;
using NoSpark.StageA;
using UnityEngine;
namespace NoSpark.Operation.Tests
{
    public sealed class Hito06RulesTests
    {
        [Test] public void EveryHelpEntryHasTwoLevelsAndUniqueIdentity()
        {var keys=new System.Collections.Generic.HashSet<string>();foreach(var e in PlayerLanguage.Entries){Assert.That(keys.Add(e.Key));Assert.That(e.Name,Is.Not.Empty);Assert.That(e.Short,Is.Not.Empty);Assert.That(e.Detail,Is.Not.Empty);}}
        [Test] public void EmberRequiresDirectValidImpactAndDoesNotChain()
        {var c=new EnvironmentalCycle(EffectKind.Brasa);Assert.IsFalse(c.Receive(new HitInfo(1,Team.Environment,HitSource.EnvironmentPulse,6)));Assert.IsTrue(c.Receive(new HitInfo(2,Team.Player,HitSource.Needle,8)));Assert.IsFalse(c.Receive(new HitInfo(2,Team.Player,HitSource.Needle,8)));Assert.AreEqual(DevicePhase.Warning,c.Phase);}
        [Test] public void EmberWarningThenFourPulsesThenThreeSecondRecovery()
        {var c=new EnvironmentalCycle(EffectKind.Brasa);c.Receive(new HitInfo(1,Team.Player,HitSource.Needle,8));Assert.AreEqual(0,c.Tick(.8f));Assert.AreEqual(DevicePhase.Active,c.Phase);Assert.AreEqual(4,c.Tick(2));Assert.AreEqual(DevicePhase.Cooling,c.Phase);c.Tick(3);Assert.AreEqual(DevicePhase.Ready,c.Phase);Assert.IsFalse(c.Receive(new HitInfo(1,Team.Player,HitSource.Needle,8)));}
        [Test] public void FrostPeriodIsSixSecondsAndCannotBeChargedByImpacts()
        {var c=new EnvironmentalCycle(EffectKind.Escarcha);Assert.IsFalse(c.Receive(new HitInfo(1,Team.Player,HitSource.Needle,8)));c.Tick(6);Assert.AreEqual(DevicePhase.Warning,c.Phase);c.Tick(.8f);Assert.AreEqual(DevicePhase.Active,c.Phase);c.Tick(2);Assert.AreEqual(DevicePhase.Cooling,c.Phase);c.Tick(3.2f);Assert.AreEqual(DevicePhase.Warning,c.Phase);}
        [TestCase(EffectKind.Escarcha)] [TestCase(EffectKind.Brasa)] public void DonationCanSealRecoverAndKeepRevisionAtomic(EffectKind effect)
        {var channels=new[]{new ChannelState(TriggerKind.Manual,ShapeKind.Dardo,effect),new ChannelState(TriggerKind.Paso,ShapeKind.Halo,EffectKind.Chispa)};var d=new DonationState();Assert.IsTrue(d.TryConfirm(effect,LayoutKind.Cruce,channels,false,out _));Assert.IsTrue(channels[0].Sealed);Assert.IsTrue(d.TryConfirm(effect,LayoutKind.Borde,channels,true,out _));Assert.IsFalse(d.TryConfirm(effect,LayoutKind.Cruce,channels,true,out _));Assert.AreEqual(LayoutKind.Borde,d.Layout);d.Recover(channels);Assert.IsFalse(channels[0].Sealed);Assert.AreEqual(effect,channels[0].Effect);}
        [Test] public void PausedCycleDoesNotAdvanceAndStopCannotDamage()
        {var c=new EnvironmentalCycle(EffectKind.Brasa);c.Receive(new HitInfo(1,Team.Player,HitSource.Needle,8));c.Tick(0);Assert.AreEqual(.8f,c.Remaining);c.Stop();Assert.AreEqual(0,c.Tick(10));Assert.IsFalse(c.Receive(new HitInfo(2,Team.Player,HitSource.Needle,8)));}
        [Test] public void EnvironmentalFrostDoesNotLingerOrStack()
        {var status=new StatusEffects{EnvironmentalFrost=true};Assert.AreEqual(.25f,status.Slow);status.EnvironmentalFrost=false;Assert.AreEqual(0,status.Slow);status.Frost();status.EnvironmentalFrost=true;Assert.AreEqual(.25f,status.Slow);}
        [Test] public void ExistingDiskV2ProfileRoundTripKeepsResearchFlagsAndNoPhantomRun()
        {var save=new OperationSave();save.profile.viveroClue=true;save.profile.viveroResearch=true;var read=OperationSaveStore.Decode(OperationSaveStore.Encode(save));Assert.IsNull(read.run);Assert.IsTrue(read.profile.viveroClue);Assert.IsTrue(read.profile.viveroResearch);Assert.IsFalse(read.profile.foundryResearch);}
    }
}
