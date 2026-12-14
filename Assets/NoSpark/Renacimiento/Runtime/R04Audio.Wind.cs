namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Audio
    {
        static string WindMusic(GameSession session,string current)
        {
            if (!session.InWindRegion) return current;
            if (session.State.SignalRestored) return "r21_restaurado";
            return session.Calm||session.Combat.Completed?"r21_ladera":"r21_telar";
        }

        bool WindAudioFact(Fact fact)
        {
            switch(fact.Kind)
            {
                case "wind.warning": APlay("r21_warning",30,.54f,fact.Kind,fact.Detail,"wind"); return true;
                case "wind.attack":
                    CancelFoundryWarning(fact.Detail,"wind");
                    APlay("r21_attack",36,.58f,fact.Kind); return true;
                case "wind.opening": APlay("r21_opening",59,.49f,fact.Kind); return true;
                case "wind.phase": APlay("r21_phase",26,.60f,fact.Kind); return true;
                case "wind.restored": APlay("r21_repair",30,.56f,fact.Kind); return true;
                case "enemy.defeated" when fact.Detail.StartsWith("wind.",System.StringComparison.Ordinal):
                    CancelFoundryWarning(fact.Detail,"wind");
                    return false;
                default: return false;
            }
        }
    }
}
