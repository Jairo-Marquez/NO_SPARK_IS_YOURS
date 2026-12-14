namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Audio
    {
        static string ViveroMusic(GameSession session,string current)
        {
            if (!session.ViveroEdition || !WorldGraph.DownstreamSpace(session.State.Temporary.Space))
                return current;
            if (session.Combat.Sembradora?.Alive==true)
                return "r19_bancales";
            if (session.Combat.StaggeredHead && !session.Combat.Completed)
                return "r19_cabecera";
            return session.State.Irrigated?"r19_regado":"r19_seco";
        }

        bool ViveroAudioFact(Fact fact,CombatWorld combat)
        {
            if (!atmosphereHost.Session.ViveroEdition || !WorldGraph.DownstreamSpace(fact.Space))
                return false;
            var cue=fact.Kind switch
            {
                "vivero.seed.warning" => "r19_cesto",
                "vivero.seed.strike" => "r19_capsula",
                "vivero.head.second" => "r19_contracaudal",
                "vivero.inspect" => "r19_inspeccion",
                "restoration.confirmed" when fact.Detail==WorldGraph.Irrigation => "r19_apertura",
                "enemy.defeated" when fact.Detail==CombatWorld.SembradoraId => "r19_cesto_cae",
                _ => null
            };
            if (cue==null) return false;
            int priority=FoundryExpeditionReview.RenacerR20Selected && fact.Kind=="vivero.head.second"?32:44;
            APlay(cue,priority,.56f,fact.Kind);
            return true;
        }
    }
}
