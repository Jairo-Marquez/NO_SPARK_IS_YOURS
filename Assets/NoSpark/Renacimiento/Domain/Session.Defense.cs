namespace NoSpark.Renacimiento
{
    public sealed partial class SaveData
    {
        internal const string DefenseAttemptFact = "world.event.vivero.defense.attempt";
        internal const string DefenseVictoryFact = "world.event.vivero.defense.victory";
        internal const string SortingDefenseAttemptFact = "world.event.archivo.sorting.attempt";
        internal const string SortingDefenseVictoryFact = "world.event.archivo.sorting.victory";

        public bool DefenseAttemptUsed => WorldGraph.Has(Restorations, DefenseAttemptFact);
        public bool DefenseVictory => WorldGraph.Has(Restorations, DefenseVictoryFact);

        public bool SortingDefenseAttemptUsed => WorldGraph.Has(Restorations, SortingDefenseAttemptFact);
        public bool SortingDefenseVictory => WorldGraph.Has(Restorations, SortingDefenseVictoryFact);
        static bool KnownDefenseFact(string id) =>
            id is DefenseAttemptFact or DefenseVictoryFact or SortingDefenseAttemptFact or SortingDefenseVictoryFact;

        bool ValidDefenseProgress()
        {
            if (SortingDefenseVictory && !SortingDefenseAttemptUsed) return false;
            if (SortingDefenseAttemptUsed && (!ArchiveSnapshot ||
                !WorldGraph.Has(Restorations, WorldGraph.DistributionRestored) ||
                !WorldGraph.Has(ClearedSpaces, WorldGraph.DistributionRoom))) return false;
            if (!DefenseAttemptUsed) return !DefenseVictory;
            return Irrigated && WorldGraph.Has(DiscoveredSpaces, WorldGraph.Beds) &&
                WorldGraph.Has(ClearedSpaces, WorldGraph.Beds);
        }
    }

    public sealed partial class GameSession
    {
        public const float DefenseReward = 30f;
        public bool DefenseVisible => Combat.SortingDefense
            ? DistributionReady && WorldGraph.Has(State.ClearedSpaces, WorldGraph.DistributionRoom)
            : Downstream && State.Temporary.Space == WorldGraph.Beds && State.Irrigated &&
              WorldGraph.Has(State.ClearedSpaces, WorldGraph.Beds);
        public bool CurrentDefenseAttemptUsed => Combat.SortingDefense ? State.SortingDefenseAttemptUsed : State.DefenseAttemptUsed;
        public bool CurrentDefenseVictory => Combat.SortingDefense ? State.SortingDefenseVictory : State.DefenseVictory;
        public bool DefenseInteractionAvailable => DefenseVisible && !CurrentDefenseAttemptUsed && Combat.CanStartDefense &&
            V.Distance(Combat.Player.Position, Combat.DefenseTarget) < 1.35f;

        bool ActivateDefense()
        {
            var next = State.Copy();
            next.Restorations = WorldGraph.Add(next.Restorations,
                Combat.SortingDefense ? SaveData.SortingDefenseAttemptFact : SaveData.DefenseAttemptFact);
            next.Temporary.Integrity = Combat.Integrity.Value;
            if (!Commit(next)) return false;
            Combat.StartDefense();
            return true;
        }

        bool ConfirmDefenseVictory()
        {
            if (Combat.Defense != DefensePhase.Won || CurrentDefenseVictory) return true;
            float previous = Combat.Integrity.Value;
            float healed = Combat.SortingDefense ? previous : N.Min(100f, previous + DefenseReward);
            var next = State.Copy();
            next.Restorations = WorldGraph.Add(next.Restorations,
                Combat.SortingDefense ? SaveData.SortingDefenseVictoryFact : SaveData.DefenseVictoryFact);
            next.Temporary.Integrity = healed;
            PrepareRelicClear(next,true);
            if (!Commit(next,true)) return false;
            ApplyRelicClear();
            healed=next.Temporary.Integrity;
            if (!Combat.SortingDefense)
            {
                Combat.Integrity.Restore(healed);
                Combat.Player.Health = healed;
            }
            Emit("defense.victory", amount: healed - previous);
            return true;
        }
    }
}
