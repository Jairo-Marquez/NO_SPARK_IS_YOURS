using NoSpark.Core;
using NUnit.Framework;

namespace NoSpark.ViveroVS1.Tests
{
    public sealed class EncounterRuleTests
    {
        [TestCase(EncounterKind.Rescue)] [TestCase(EncounterKind.Disconnect)]
        public void NeedsThreeDifferentActionsAndAnExplicitExit(EncounterKind kind)
        {
            var state = new EncounterState(kind);
            Assert.IsFalse(state.TryExtract(true)); Assert.IsFalse(state.TryActivate(-1)); Assert.IsFalse(state.TryActivate(3));
            Assert.IsTrue(state.TryActivate(0)); Assert.IsFalse(state.TryActivate(0));
            Assert.IsTrue(state.TryActivate(2)); Assert.IsFalse(state.Ready); Assert.IsFalse(state.TryExtract(true));
            Assert.IsTrue(state.TryActivate(1)); Assert.IsTrue(state.Ready); Assert.AreEqual(3,state.Count);
            Assert.IsFalse(state.TryExtract(false)); Assert.IsTrue(state.TryExtract(true));
            Assert.IsFalse(state.TryExtract(true)); Assert.IsFalse(state.TryActivate(0));
        }
        [Test] public void CombatCannotBeWonByInteracting()
        {
            var s = new EncounterState(EncounterKind.Combat);
            for (int i=0;i<3;i++) Assert.IsFalse(s.TryActivate(i));
            Assert.IsFalse(s.Ready); Assert.IsFalse(s.TryExtract(true));
        }
        [TestCase(0,1,2)] [TestCase(0,2,1)] [TestCase(1,0,2)]
        [TestCase(1,2,0)] [TestCase(2,0,1)] [TestCase(2,1,0)]
        public void DisconnectAllowsAnyOrderAndEachSwitchHasItsOwnEffect(int a,int b,int c)
        {
            var s = new EncounterState(EncounterKind.Disconnect);
            foreach (int index in new[] {a,b,c})
            {
                Assert.IsTrue(s.TryActivate(index));
                Assert.AreEqual(s.Activated(0),s.CoverOffline); Assert.AreEqual(s.Activated(1),s.InstallationOffline); Assert.AreEqual(s.Activated(2),s.CoreOffline);
            }
            Assert.IsTrue(s.TryExtract(true));
        }
        [Test] public void NewEncounterDoesNotReuseClosuresOrSwitches()
        {
            var old = new EncounterState(EncounterKind.Rescue); old.TryActivate(0); old.TryActivate(1);old.TryActivate(2); old.TryExtract(true);
            var fresh = new EncounterState(EncounterKind.Rescue);
            Assert.AreEqual(0,fresh.Count); Assert.IsFalse(fresh.Ready); Assert.IsFalse(fresh.Extracted);
            for(int i=0;i<3;i++) Assert.IsFalse(fresh.Activated(i));
        }
    }
}
