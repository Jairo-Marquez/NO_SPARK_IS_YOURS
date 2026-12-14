namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Audio
    {
        static string CisternMusic(GameSession session,string fallback)
        {
            if (!session.InCisternRegion) return fallback;
            if (session.State.CisternReopened) return "r22_caudal";
            return session.Calm||session.Combat.Completed?"r22_calices":"r22_aforos";
        }

        bool CisternAudioFact(Fact fact)
        {
            switch(fact.Kind)
            {
                case "cistern.warning": APlay("r22_aviso",38,.53f,fact.Kind,fact.Detail,"cistern"); return true;
                case "cistern.attack":
                    CancelFoundryWarning(fact.Detail,"cistern");
                    APlay("r22_onda",42,.57f,fact.Kind);
                    return true;
                case "cistern.ebb": APlay("r22_reflujo",50,.44f,fact.Kind); return true;
                case "cistern.opening": APlay("r22_apertura",54,.48f,fact.Kind); return true;
                case "cistern.level": APlay("r22_nivel",45,.59f,fact.Kind); return true;
                case "cistern.rescued": APlay("r22_respuesta",50,.48f,fact.Kind); return true;
                case "cistern.restored": APlay("r22_respuesta",58,.63f,fact.Kind); return true;
                case "enemy.defeated" when fact.Detail.StartsWith("cistern.",System.StringComparison.Ordinal):
                    CancelFoundryWarning(fact.Detail,"cistern");
                    return false;
                default: return false;
            }
        }
    }
}
