using System;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Audio
    {
        static bool IsCustodioMusic(string id) => id=="r18_amarre" || id=="r18_arrastre";

        bool CustodioAudioFact(Fact fact)
        {
            if (fact.Detail!=CombatWorld.CustodioId ||
                !fact.Kind.StartsWith("custodio.",StringComparison.Ordinal)) return false;
            switch (fact.Kind)
            {
                case "custodio.rope.warning":
                    APlay("r18_tensar",42,.58f,fact.Kind,fact.Detail,"r18");
                    break;
                case "custodio.haul.warning":
                    APlay("r18_travesia",FoundryExpeditionReview.RenacerR20Selected?31:42,.58f,fact.Kind,fact.Detail,"r18");
                    break;
                case "custodio.rope.strike":
                    CancelFoundryWarning(fact.Detail);
                    APlay("r18_latigazo",55,.55f,fact.Kind);
                    break;
                case "custodio.haul.start":
                    CancelFoundryWarning(fact.Detail);
                    APlay("r18_rodadura",61,.56f,fact.Kind,fact.Detail,"r18");
                    break;
                case "custodio.arrive":
                    CancelFoundryWarning(fact.Detail);
                    APlay("r18_madera",92,.39f,fact.Kind);
                    break;
                case "custodio.release":
                    CancelFoundryWarning(fact.Detail);
                    APlay("r18_contrapeso",43,.60f,fact.Kind);
                    break;
                case "custodio.fallen":
                    CancelFoundryWarning(fact.Detail);
                    APlay("r18_caida",48,.62f,fact.Kind);
                    break;
            }
            return true;
        }
    }
}
