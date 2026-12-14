using System;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Audio
    {
        static string AtrioMusic(GameSession s,string standard)
        {
            if(s.Ending==StoryEnding.Fight)return "r25_alzador";
            if(!s.InAtrio)return standard;
            return s.State.Temporary.Space switch
            {
                WorldGraph.AtrioBoss when !s.Combat.Completed=>"r25_alzador",
                WorldGraph.AtrioGuides or WorldGraph.AtrioPit or WorldGraph.AtrioWells when !s.Combat.Completed=>"r25_izado",
                WorldGraph.AtrioUpper=>"r25_relevo",
                WorldGraph.AtrioPorch or WorldGraph.AtrioTable or WorldGraph.AtrioSeals=>"r25_portico",
                _=>"r25_plaza"
            };
        }

        bool AtrioAudioFact(Fact fact)
        {
            switch(fact.Kind)
            {
                case "towers.beat":
                    switch(fact.Detail)
                    {
                        case "Call": APlay("r25_leva",58,.49f,fact.Kind);break;
                        case "Shadow":
                        case "SweepWarning": APlay("r25_sombra",36,.55f,fact.Kind,"garra","torres");break;
                        case "Strike":
                        case "Sweep":
                            CancelFoundryWarning("garra","torres");
                            APlay(fact.Detail=="Strike"?"r25_peso":"r25_rastra",40,.54f,fact.Kind);break;
                        case "Open": APlay("r22_apertura",50,.47f,fact.Kind);break;
                        case "Lift": APlay("r25_leva",46,.49f,fact.Kind);break;
                    }
                    return true;
                case "towers.link":
                    APlay("r26_relevo",48,.54f,fact.Kind);
                    return true;
                case "towers.relay":
                    APlay(fact.Detail switch {"hilo"=>"tela","ficha"=>"r25_copia","rueda"=>"r25_leva",_=>"r25_peso"},55,.46f,fact.Kind);
                    return true;
                case "atrio.weight.warn":APlay("r25_sombra",40,.53f,fact.Kind,fact.Detail,"atrio.peso");return true;
                case "atrio.weight.land":
                    CancelFoundryWarning(fact.Amount==0?"norte":"sur","atrio.peso");
                    APlay("r25_peso",45,.62f,fact.Kind);return true;
                case "atrio.weight.sweep":APlay("r25_rastra",48,.55f,fact.Kind);return true;
                case "atrio.weight.lift":
                case "atrio.pozos":APlay("r25_leva",46,.48f,fact.Kind);return true;
                case "atrio.enemy.warn":APlay("r25_sombra",49,.36f,fact.Kind,fact.Detail,"atrio.actor");return true;
                case "atrio.enemy.strike":
                    CancelFoundryWarning(fact.Detail,"atrio.actor");
                    APlay("r25_rastra",50,.40f,fact.Kind);return true;
                case "atrio.mampara":APlay("r25_mampara",50,.59f,fact.Kind);return true;
                case "atrio.lastre":APlay("r25_lastre",52,.45f,fact.Kind);return true;
                case "atrio.relevo":
                case "atrio.llegadas":
                case "atrio.matriz":
                case "atrio.mara":
                case "atrio.sira":APlay("r25_copia",52,.57f,fact.Kind);return true;
                case "refugios.confirmado":APlay("r26_relevo",52,.55f,fact.Kind);return true;
                case "enemy.defeated" when fact.Detail.StartsWith("atrio.",StringComparison.Ordinal) ||
                    fact.Detail.StartsWith("refugios.",StringComparison.Ordinal):
                    CancelFoundryWarning(fact.Detail,"atrio.actor");return false;
                default:return false;
            }
        }
    }
}
