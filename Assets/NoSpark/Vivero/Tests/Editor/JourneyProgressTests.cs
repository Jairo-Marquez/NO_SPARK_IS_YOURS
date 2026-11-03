using System;
using NoSpark.Core;
using NoSpark.StageA;
using NUnit.Framework;

namespace NoSpark.Vivero.Tests
{
    public sealed class JourneyProgressTests
    {
        static JourneyProgress New() => new JourneyProgress(4, 1);
        static void ClearAndAdvance(JourneyProgress state)
        { Assert.IsTrue(state.TryResolve()); Assert.IsTrue(state.TryAdvance()); }

        [Test] public void StartsSafeAndCannotSkipTheEntryConfirmation()
        {
            var s = New(); Assert.AreEqual(TrialPhase.Entry, s.Phase);
            Assert.IsFalse(s.TryAdvance()); Assert.IsFalse(s.TryResolve()); Assert.IsFalse(s.TryDefeat());
            Assert.AreEqual(0, s.ResolvedCount); Assert.AreEqual(0, s.RoomIndex);
            Assert.IsTrue(s.TryConfirm()); Assert.AreEqual(TrialPhase.Combat, s.Phase);
            Assert.IsFalse(s.TryConfirm()); Assert.IsFalse(s.TryAdvance());
        }
        [Test] public void ClearingIsIdempotentAndDoesNotAutomaticallyMoveRooms()
        {
            var s = New(); s.TryConfirm();
            Assert.IsTrue(s.TryResolve()); Assert.IsFalse(s.TryResolve());
            Assert.AreEqual(1, s.ResolvedCount); Assert.AreEqual(0, s.RoomIndex);
            Assert.IsTrue(s.IsResolved(0)); Assert.IsFalse(s.IsResolved(-1)); Assert.IsFalse(s.IsResolved(4));
            Assert.AreEqual(TrialPhase.Cleared, s.Phase); Assert.IsFalse(s.TryConfirm());
        }
        [Test] public void WorkshopAppearsExactlyAfterSecondExitAndConfirmationAdvancesOnce()
        {
            var s = New(); s.TryConfirm(); ClearAndAdvance(s);
            Assert.AreEqual(1, s.RoomIndex); Assert.AreEqual(TrialPhase.Combat, s.Phase);
            ClearAndAdvance(s); Assert.AreEqual(TrialPhase.Workshop, s.Phase);
            Assert.AreEqual(1, s.RoomIndex); Assert.IsFalse(s.TryAdvance()); Assert.IsFalse(s.TryResolve());
            Assert.IsTrue(s.TryConfirm()); Assert.IsFalse(s.TryConfirm());
            Assert.AreEqual(2, s.RoomIndex); Assert.AreEqual(2, s.ResolvedCount);
            ClearAndAdvance(s); Assert.AreEqual(TrialPhase.Combat, s.Phase); Assert.AreEqual(3, s.RoomIndex);
        }
        [Test] public void FinishRequiresAllFourEncountersAndTheFinalExit()
        {
            var s = New(); s.TryConfirm(); ClearAndAdvance(s); ClearAndAdvance(s); s.TryConfirm(); ClearAndAdvance(s);
            Assert.AreEqual(TrialPhase.Combat, s.Phase); Assert.AreEqual(3, s.ResolvedCount);
            s.TryResolve(); Assert.AreEqual(TrialPhase.Cleared, s.Phase);
            Assert.IsTrue(s.TryAdvance()); Assert.AreEqual(TrialPhase.Finished, s.Phase);
            Assert.AreEqual(4, s.ResolvedCount); Assert.IsFalse(s.TryResolve()); Assert.IsFalse(s.TryAdvance());
            Assert.IsFalse(s.TryConfirm()); Assert.IsFalse(s.TryDefeat());
        }
        [Test] public void DefeatBlocksProgressUntilRestart()
        {
            var s = New(); s.TryConfirm(); Assert.IsTrue(s.TryDefeat()); Assert.IsFalse(s.TryDefeat());
            Assert.IsFalse(s.TryConfirm()); Assert.IsFalse(s.TryResolve()); Assert.IsFalse(s.TryAdvance());
            Assert.AreEqual(TrialPhase.Defeated, s.Phase); Assert.AreEqual(0, s.ResolvedCount);
            s.Restart(); Assert.IsTrue(s.TryConfirm());
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)]
        public void RestartClearsProgressFromEveryReachablePhase(int step)
        {
            var s = New();
            if (step >= 1) s.TryConfirm();
            if (step >= 2) s.TryResolve();
            if (step >= 3) { s.TryAdvance(); ClearAndAdvance(s); }
            if (step >= 4) { s.TryConfirm(); ClearAndAdvance(s); s.TryResolve(); s.TryAdvance(); }
            if (step == 5) { s.Restart(); s.TryConfirm(); s.TryDefeat(); }
            s.Restart(); Assert.AreEqual(TrialPhase.Entry, s.Phase); Assert.AreEqual(0, s.RoomIndex);
            Assert.AreEqual(0, s.ResolvedCount);
            for (int i = 0; i < 4; i++) Assert.IsFalse(s.IsResolved(i));
        }
        [TestCase(1, 0)] [TestCase(4, -1)] [TestCase(4, 3)] [TestCase(4, 4)]
        public void RejectsRoutesWithoutAnInteriorWorkshop(int rooms, int workshop)
        { Assert.Throws<ArgumentOutOfRangeException>(() => new JourneyProgress(rooms, workshop)); }
    }
}
