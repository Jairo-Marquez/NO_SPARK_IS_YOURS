using System;
using NoSpark.StageA;

namespace NoSpark.Core
{
    // The route's single state machine. No clock, Unity lifecycle or scene loads.
    public sealed class JourneyProgress
    {
        readonly bool[] resolved;
        readonly int workshopAfter;
        readonly int[] extraWorkshops, entries;
        public int RoomIndex { get; private set; }
        public int RoomCount => resolved.Length;
        public int ResolvedCount { get; private set; }
        public TrialPhase Phase { get; private set; }
        public JourneyProgress(int roomCount, int workshopAfterRoom, int[] extraWorkshops = null, int[] entries = null)
        {
            if (roomCount < 2 || workshopAfterRoom < 0 || workshopAfterRoom >= roomCount - 1)
                throw new ArgumentOutOfRangeException(nameof(workshopAfterRoom));
            resolved = new bool[roomCount]; workshopAfter = workshopAfterRoom;
            this.extraWorkshops=extraWorkshops ?? new int[0]; this.entries=entries ?? new int[0]; Restart();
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
            else if (RoomIndex == workshopAfter || Array.IndexOf(extraWorkshops,RoomIndex)>=0) Phase = TrialPhase.Workshop;
            else { RoomIndex++; Phase = Array.IndexOf(entries,RoomIndex)>=0 ? TrialPhase.Entry : TrialPhase.Combat; }
            return true;
        }
        public bool TryDefeat()
        {
            if (Phase != TrialPhase.Combat) return false;
            Phase = TrialPhase.Defeated; return true;
        }
        public bool Restore(int room, TrialPhase phase)
        {
            if(room<0 || room>=resolved.Length || (phase!=TrialPhase.Entry && phase!=TrialPhase.Workshop && phase!=TrialPhase.Cleared))return false;
            if(phase==TrialPhase.Entry && room!=0 && Array.IndexOf(entries,room)<0)return false;
            if(phase==TrialPhase.Workshop && room!=workshopAfter && Array.IndexOf(extraWorkshops,room)<0)return false;
            Array.Clear(resolved,0,resolved.Length);RoomIndex=room;Phase=phase;ResolvedCount=phase==TrialPhase.Entry?room:room+1;
            for(int i=0;i<ResolvedCount;i++)resolved[i]=true;return true;
        }
        internal bool RestoreCombat(int room)
        {
            if (!Restore(room, TrialPhase.Cleared)) return false;
            resolved[room] = false;
            ResolvedCount = room;
            Phase = TrialPhase.Combat;
            return true;
        }
        public void Restart()
        {
            Array.Clear(resolved, 0, resolved.Length);
            RoomIndex = ResolvedCount = 0; Phase = TrialPhase.Entry;
        }
    }
}
