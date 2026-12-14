using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Audio
    {
        const string DoubleEchoAudioPath = "NoSpark/Renacimiento/RenacerR13/";

        bool DoubleEchoAudio(Fact fact)
        {
            if (fact.Kind == "echo.paired")
                APlay("r13_eco_enlace",78,.43f,fact.Kind);
            else if (fact.Kind == "echo.double.pulsed")
                APlay("r13_eco_pulso",59,.54f,fact.Kind);
            else return false;
            return true;
        }

        static string FoundryIdentityAmbience(string space, string district) =>
            WorldGraph.ArrivalRoom(space) || WorldGraph.RescueInterior(space) ? "galeria" :
            space==WorldGraph.RescueRefuge ? "abrigo" :
            WorldGraph.FirstDeliverySpace(space) ? "taller" :
            WorldGraph.RefugeSpace(space) ? "r26_ambiente" :
            WorldGraph.AtrioSpace(space) ? "r25_ambiente" :
            WorldGraph.VigiliaSpace(space) ? "r24_ambiente" :
            WorldGraph.PathsSpace(space) ? "r23_ambiente" :
            WorldGraph.CisternSpace(space) ? "r22_ambiente" :
            WorldGraph.WindSpace(space) ? "r21_ambiente" :
            FoundryExpeditionReview.RenacerR16Selected && space==WorldGraph.FoundryRegulation ? "r16_regulacion" :
            FoundryExpeditionReview.RenacerTurnosSelected && space==WorldGraph.EchoTurns ? "r15_turnos" :
            FoundryExpeditionReview.RenacerR11Selected && CombatWorld.InReparto(space)
                ? WorldGraph.DispatchSpace(space)||space==WorldGraph.ReturnSluice ? "r11_cauce" : "r11_tablones" :
            FoundryExpeditionReview.RenacerR10Selected && CombatWorld.IsCasaRoom(space) ? "r10_archivo" :
            FoundryExpeditionReview.RenacerR07Selected && space == WorldGraph.FoundryEntry
                ? "r07_umbral" : "amb_" + district;

        bool RepartoAudioFact(Fact fact)
        {
            string cue = fact.Kind switch
            {
                "archive.delivery.closed" => "r11_sobre",
                "archive.distribution.ready" => "r11_mesa",
                "archive.dispatch.delivered" => "r11_baliza",
                "encounter.complete" when fact.Space==WorldGraph.ReturnSluice && atmosphereHost.Session.ReturnGateInstalled
                    => "r11_agua_sube",
                "archive.campaign.completed" => "r11_cierre",
                _ => null
            };
            if(cue==null) return false;
            APlay(cue,64,.60f,fact.Kind);
            return true;
        }

        bool CompasAudio(Fact fact)
        {
            string cue = fact.Kind switch
            {
                "r12.travel" => "r12_traslado",
                "r12.plant" => "r12_aviso",
                "r12.sweep" => "r12_barrido",
                "r12.recover" => "r12_recuperacion",
                _ => null
            };
            if (fact.Kind == "enemy.defeated") CancelFoundryWarning(fact.Detail,"r12.compas");
            if (cue == null) return false;
            string warning = fact.Kind == "r12.plant" ? "r12.compas" : null;
            if (fact.Kind == "r12.sweep") CancelFoundryWarning(fact.Detail,"r12.compas");
            APlay(cue,warning == null ? 63 : 37,warning == null ? .57f : .72f,fact.Kind,fact.Detail,warning);
            return true;
        }

        bool FoundryIdentityFact(Fact f, CombatWorld combat, Combatant enemy)
        {
            string cue = null, warning = null;
            int priority = 73;
            if (f.Space == WorldGraph.FoundryStore && enemy?.Role == EnemyRole.RollingScreen)
            {
                if (f.Kind == "enemy.warning") (cue, warning, priority) = ("r07_biombo", "r07.push", 40);
                else if (f.Kind == "r03a.screen.push")
                {
                    CancelFoundryWarning(f.Detail, "r07.push");
                    cue = "r07_empuje";
                }
                else if (f.Kind == "enemy.opening")
                {
                    CancelFoundryWarning(f.Detail, "r07.push");
                    cue = "r07_abre";
                }
            }
            else if (f.Space == WorldGraph.FoundryRegulation)
            {
                if (f.Kind == "enemy.warning" && enemy != null)
                {
                    cue = enemy.Role switch
                    {
                        EnemyRole.Marker => "r07_marca",
                        EnemyRole.Shuttle => "r07_tiro",
                        EnemyRole.CinderPress => "r07_prensa",
                        _ => null
                    };
                    (warning, priority) = ("r07.regulation", 38);
                }
                else if (f.Kind == "r04.press.charge" || f.Kind == "enemy.zone")
                {
                    CancelFoundryWarning(f.Detail, "r07.regulation");
                    cue = f.Kind == "r04.press.charge" ? "r07_mordaza" : "r07_sello";
                }
                else if (f.Kind == "enemy.opening" && enemy?.Role == EnemyRole.CinderPress)
                {
                    CancelFoundryWarning(f.Detail, "r07.regulation");
                    cue = combat.RegulationEncounter ? "r16_liberacion" : "r07_abre";
                }
            }
            else if (f.Space == WorldGraph.FoundryMain && combat.RedesignedCampana != null)
            {
                if (f.Kind == "campana.corridor.warning")
                {
                    cue = f.Amount == 2 ? "r07_campana_dos" : "r07_campana_uno";
                    warning = f.Amount == 2 ? "corredor.2" : "corredor.1";
                    priority = f.Amount == 2 ? 26 : 30;
                }
                else if (f.Kind == "campana.steam.warning")
                    (cue, warning, priority) = ("r07_vapor", "vapor", 28);
                else if (f.Kind == "guardian.opening")
                    (cue, priority) = ("r07_abre", 72);
            }

            if (cue == null) return false;
            ATrace("fact.consumed", f.Kind + "/" + f.Detail, 0, priority, false);
            APlay(cue, priority, warning == null ? .39f : .53f, f.Kind, f.Detail, warning);
            return true;
        }
    }
}
