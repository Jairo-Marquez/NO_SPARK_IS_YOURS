namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Audio
    {
        bool RepertoryAudioFact(Fact fact, CombatWorld world)
        {
            if (!fact.Kind.StartsWith("r17.",System.StringComparison.Ordinal) &&
                fact.Kind!="enemy.defeated" && fact.Kind!="enemy.interrupted") return false;
            var actor=world.Enemies.Find(enemy=>enemy.Id==fact.Detail);
            if (actor==null||!CombatWorld.IsRepertoryEnemy(actor.Role)) return false;
            string name="r17_"+R04Presentation.RepertoryAsset(actor.Role);
            switch (fact.Kind)
            {
                case "r17.warn":
                case "r17.vent.next":
                    CancelFoundryWarning(actor.Id);
                    bool support=FoundryExpeditionReview.RenacerR20Selected && actor.Role==EnemyRole.Bobinador && actor.LiveFollowUp;
                    APlay(name+"_aviso",support?37:49,support?.56f:.51f,fact.Kind,actor.Id,"r17.warning");
                    break;
                case "r17.strike":
                case "r17.reel":
                    CancelFoundryWarning(actor.Id);
                    APlay(name+"_accion",58,.49f,fact.Kind);
                    break;
                case "enemy.defeated":
                    CancelFoundryWarning(actor.Id);
                    APlay(name+"_caida",92,.39f,fact.Kind);
                    break;
                default:
                    CancelFoundryWarning(actor.Id);
                    break;
            }
            return true;
        }
    }
}
