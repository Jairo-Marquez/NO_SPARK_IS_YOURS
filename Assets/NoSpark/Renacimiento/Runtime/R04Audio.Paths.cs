namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Audio
    {
        static string PathsMusic(GameSession s,string fallback)
        {
            if(!s.InPathsRegion) return fallback;
            var room=s.State.Temporary.Space;
            if(WorldGraph.PathsGardenSpace(room))
                return room==WorldGraph.PathsSeedroom&&!s.Combat.Completed?"r23_semillero":"r23_hondonada";
            if(room==WorldGraph.PathsBoss&&!s.Combat.Completed) return "r23_deslinde";
            return WorldGraph.PathsDungeon(room)&&!s.Combat.Completed?"r23_cortes":"r23_mojones";
        }

        bool PathsAudioFact(Fact fact)
        {
            switch(fact.Kind)
            {
                case "paths.shown": APlay("r23_aviso",42,.67f,fact.Kind,fact.Detail,"paths"); return true;
                case "paths.charge":
                case "paths.attack":
                    CancelFoundryWarning(fact.Detail,"paths");
                    APlay(fact.Kind=="paths.charge"?"r23_carga":"r23_golpe",47,.55f,fact.Kind);
                    return true;
                case "paths.marker": APlay("r23_tope",50,.58f,fact.Kind); return true;
                case "paths.shutter": APlay("r23_postigo",44,.58f,fact.Kind); return true;
                case "paths.shortcut": APlay("r23_postigo",44,.63f,fact.Kind); return true;
                case "paths.plants": APlay("r23_plantones",52,.59f,fact.Kind); return true;
                case "enemy.defeated" when fact.Detail.StartsWith("paths.",System.StringComparison.Ordinal):
                    CancelFoundryWarning(fact.Detail,"paths");
                    return false;
                default: return false;
            }
        }
    }
}
