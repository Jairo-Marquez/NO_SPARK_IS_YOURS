namespace NoSpark.Core
{
    // No frame clock, health mutation, rewards or persistent progression.
    public sealed class EncounterState
    {
        readonly bool[] active = new bool[3];
        public EncounterKind Kind { get; }
        public int Count { get; private set; }
        public bool Extracted { get; private set; }
        public bool Ready => Kind != EncounterKind.Combat && Count == 3;
        public bool CoverOffline => Kind == EncounterKind.Disconnect && active[0];
        public bool InstallationOffline => Kind == EncounterKind.Disconnect && active[1];
        public bool CoreOffline => Kind == EncounterKind.Disconnect && active[2];
        public EncounterState(EncounterKind kind) { Kind = kind; }
        public bool Activated(int index) => index >= 0 && index < 3 && active[index];
        public bool TryActivate(int index)
        {
            if (Kind == EncounterKind.Combat || Extracted || index < 0 || index >= 3 || active[index]) return false;
            active[index] = true; Count++; return true;
        }
        public bool TryExtract(bool atExit)
        {
            if (!atExit || !Ready || Extracted) return false;
            Extracted = true; return true;
        }
    }
}
