using System;
using NoSpark.StageA;

namespace NoSpark.Core
{
    // The route's single state machine. No clock, Unity lifecycle or scene loads.
    public sealed class JourneyProgress
    {
        readonly bool[] resolved;
        readonly int workshopAfter;
        public int RoomIndex { get; private set; }
        public int RoomCount => resolved.Length;
        public int ResolvedCount { get; private set; }
        public TrialPhase Phase { get; private set; }
        public JourneyProgress(int roomCount, int workshopAfterRoom)
        {
            if (roomCount < 2 || workshopAfterRoom < 0 || workshopAfterRoom >= roomCount - 1)
                throw new ArgumentOutOfRangeException(nameof(workshopAfterRoom));
            resolved = new bool[roomCount]; workshopAfter = workshopAfterRoom; Restart();
        }
        public bool IsResolved(int index) => index >= 0 && index < resolved.Length && resolved[index];
        public bool TryConfirm()
        {
            if (Phase == TrialPhase.Entry) { Phase = TrialPhase.Combat; return true; }
            if (Phase != TrialPhase.Workshop) return false;
            RoomIndex++; Phase = TrialPhase.Combat; return true;
        }
        public bool TryResolve()
        {
            if (Phase != TrialPhase.Combat || resolved[RoomIndex]) return false;
            resolved[RoomIndex] = true; ResolvedCount++; Phase = TrialPhase.Cleared; return true;
        }
        public bool TryAdvance()
        {
            if (Phase != TrialPhase.Cleared) return false;
            if (RoomIndex == resolved.Length - 1) Phase = TrialPhase.Finished;
            else if (RoomIndex == workshopAfter) Phase = TrialPhase.Workshop;
            else { RoomIndex++; Phase = TrialPhase.Combat; }
            return true;
        }
        public bool TryDefeat()
        {
            if (Phase != TrialPhase.Combat) return false;
            Phase = TrialPhase.Defeated; return true;
        }
        public void Restart()
        {
            Array.Clear(resolved, 0, resolved.Length);
            RoomIndex = ResolvedCount = 0; Phase = TrialPhase.Entry;
        }
    }
}
