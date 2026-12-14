using System;
using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Audio
    {
        const string DiscoveryCue = "sector_discovery";
        const string FoundrySoundPath = "NoSpark/Renacimiento/Audio/P10/";
        readonly bool foundryMix = FoundryExpeditionReview.RoomPlanSelected && FoundryExpeditionReview.Selected;
        readonly Dictionary<AudioSource,(string actor,string warning)> foundryWarnings =
            new Dictionary<AudioSource,(string,string)>();
        readonly List<AudioSource> cancelledWarnings = new List<AudioSource>(6);
        readonly Dictionary<string,(V position,float stride)> foundrySoot =
            new Dictionary<string,(V,float)>();
        float foundryDuck;
        long foundryLastShotTick = long.MinValue;

        void ResetFoundryMix()
        {
            foundryWarnings.Clear();
            foundrySoot.Clear();
            foundryDuck = dangerLeft = 0;
            foundryLastShotTick = long.MinValue;
        }

        void CancelFoundryWarning(string actor, string warning = null)
        {
            cancelledWarnings.Clear();
            foreach (var pair in foundryWarnings)
                if ((actor == null || pair.Value.actor == actor) &&
                    (warning == null || pair.Value.warning == warning))
                    cancelledWarnings.Add(pair.Key);

            foreach (var source in cancelledWarnings)
            {
                if (source.clip && source.isPlaying)
                    ATrace("cancelled.warning", source.clip.name, 0, source.priority, false);
                source.Stop();
                source.clip = null;
                admittedGains.Remove(source);
                foundryWarnings.Remove(source);
            }
        }

        float FoundryEffectGain(float gain, int priority)
        {
            float duck = priority <= 78 ? 1 : 1 - .44f * foundryDuck;
            return Mathf.Min(.58f, gain * ReviewProfiles.Master * ReviewProfiles.Effects * duck);
        }

        void ApplyFoundryVoiceBudget()
        {
            // Keep the six-shot pool and reserve most of its headroom for actual danger.
            float protectedGain = 0, ordinaryGain = 0;
            foreach (var source in voices)
            {
                if (!source.isPlaying || !admittedGains.TryGetValue(source, out float admitted)) continue;
                float gain = FoundryEffectGain(admitted, source.priority);
                if (source.priority <= 78) protectedGain += gain;
                else ordinaryGain += gain;
            }
            float heartGain = heartCue.isPlaying ? FoundryEffectGain(heartCueGain, heartCue.priority) : 0;
            ordinaryGain += heartGain;

            const float poolBudget = 1.05f;
            float protectedScale = protectedGain > .89f ? .89f / protectedGain : 1;
            float remaining = poolBudget - protectedGain * protectedScale;
            float ordinaryScale = ordinaryGain > remaining ? remaining / ordinaryGain : 1;
            foreach (var source in voices)
                if (source.clip && admittedGains.TryGetValue(source, out float admitted))
                    source.volume = FoundryEffectGain(admitted, source.priority) *
                        (source.priority <= 78 ? protectedScale : ordinaryScale);
            if (heartCue.clip)
                heartCue.volume = FoundryEffectGain(heartCueGain, heartCue.priority) * ordinaryScale;
        }

        void TickFoundryDuck(float dt)
        {
            foundryDuck = Mathf.MoveTowards(foundryDuck, dangerLeft > 0 ? 1 : 0,
                dt * (dangerLeft > 0 ? 10f : 1.7f));
        }

        static bool IsCampanaMusic(string clip) =>
            clip == "mus_campana" || clip == "mus_campana_2" || clip == "mus_campana_3";

        string FoundryGuardianMusic(string desired, Combatant bell)
        {
            if (desired != "mus_campana" || bell == null) return desired;
            return bell.PatternStep >= 2 ? "mus_campana_3" : bell.PatternStep == 1 ? "mus_campana_2" : desired;
        }

        bool FoundryFact(Fact f, CombatWorld combat, Combatant enemy)
        {
            if (enemy?.Role == EnemyRole.Compas && CompasAudio(f)) return true;
            if (FoundryExpeditionReview.RenacerR07Selected && FoundryIdentityFact(f, combat, enemy)) return true;
            string id, warning = null;
            int priority;
            float gain;
            switch (f.Kind)
            {
                case "sector.introduction" when FoundryExpeditionReview.RenacerR05Selected:
                case "sector.discovered" when FoundryExpeditionReview.RenacerR05Selected:
                    id = SectorDiscoveryVariant.CueFor(WorldGraph.C08Sector(f.Space), f.Kind=="sector.introduction");
                    (priority, gain) = (128, .36f);
                    break;
                case "sector.discovered":
                    (id, priority, gain) = (DiscoveryCue, 115, .44f);
                    break;
                case "enemy.warning" when enemy != null && enemy == combat.RedesignedCampana:
                    ATrace("corredor.confirmed-by-specific-fact", f.Detail, 0, 30, false);
                    return true;
                case "projectile.emitted" when f.Detail == "Player":
                    if (f.Tick == foundryLastShotTick)
                    {
                        ATrace("coalesced.volley", f.Kind, 0, 108, false);
                        return true;
                    }
                    foundryLastShotTick = f.Tick;
                    (id, priority, gain) = ("needle_thrown_release", 108, .46f);
                    break;
                case "projectile.bounce" when f.Amount > 0:
                    (id, priority, gain) = ("cart_block", 93, .47f);
                    break;
                case "renacer.fan.warning":
                case "renacer.ring.warning":
                    (id, priority, gain, warning) = (f.Kind == "renacer.fan.warning" ? "cruceta_warning" : "guardavia_warning", 31, .56f, "renacer.volley");
                    break;
                case "renacer.volley":
                    CancelFoundryWarning(f.Detail, "renacer.volley");
                    (id, priority, gain) = ("cruceta_execute", 77, .41f);
                    break;
                case "renacer.arrival":
                    (id, priority, gain) = ("machine_stop", 94, .37f);
                    break;
                case "enemy.warning" when combat.RenacerOvens && enemy?.Role == EnemyRole.SlagBellows:
                case "enemy.steam.floor.warning" when combat.RenacerOvens:
                    (id, priority, gain, warning) = ("fuelle_warning", 24, .56f, "renacer.steam");
                    break;
                case "enemy.steam" when combat.RenacerOvens:
                case "enemy.steam.floor" when combat.RenacerOvens:
                    CancelFoundryWarning(f.Detail, "renacer.steam");
                    (id, priority, gain) = ("fuelle_work", 70, .46f);
                    break;
                case "soot.warning":
                    (id, priority, gain, warning) = ("soot_warning", 39, .54f, "pinza");
                    break;
                case "soot.strike":
                    CancelFoundryWarning(f.Detail, "pinza");
                    (id, priority, gain) = ("soot_strike", 90, .48f);
                    break;
                case "nest.warning":
                    (id, priority, gain, warning) = ("nest_warning", 42, .51f, "compuerta");
                    break;
                case "picket.spawned":
                    CancelFoundryWarning(null, "compuerta");
                    (id, priority, gain) = ("picket_spawn", 104, .36f);
                    break;
                case "picket.warning":
                    (id, priority, gain, warning) = ("picket_warning", 25, .56f, "espoleta");
                    break;
                case "picket.detonated":
                    CancelFoundryWarning(f.Detail, "espoleta");
                    (id, priority, gain) = ("picket_detonate", 68, .51f);
                    break;
                case "campana.corridor.warning":
                    id = f.Amount == 2 ? "campana_secondary" : "campana_warning";
                    warning = f.Amount == 2 ? "corredor.2" : "corredor.1";
                    (priority, gain) = (f.Amount == 2 ? 26 : 30, .54f);
                    break;
                case "campana.corridor.hit":
                    CancelFoundryWarning(f.Detail, f.Amount == 2 ? "corredor.2" : "corredor.1");
                    (id, priority, gain) = ("campana_execute", 72, .47f);
                    break;
                case "campana.steam.warning":
                    (id, priority, gain, warning) = ("campana_steam_warning", 28, .52f, "vapor");
                    break;
                case "campana.steam.active":
                    CancelFoundryWarning(f.Detail, "vapor");
                    (id, priority, gain) = ("campana_steam", 74, .39f);
                    break;
                case "enemy.damage" when enemy != null && enemy == combat.RedesignedCampana:
                    CancelFoundryWarning(f.Detail);
                    (id, priority, gain) = ("campana_cierre", 56, .56f);
                    break;
                case "enemy.damage":
                    (id, priority, gain) = ("impact", 102, .40f);
                    break;
                case "defense.wave":
                    (id, priority, gain) = ("defense_wave", 89, .44f);
                    break;
                case "defense.warning":
                    (id, priority, gain, warning) = ("defense_warning", 27, .55f, "distribuidor");
                    break;
                case "defense.hit":
                    CancelFoundryWarning(f.Detail, "distribuidor");
                    (id, priority, gain) = ("defense_hit", 85, .49f);
                    break;
                case "defense.victory":
                case "defense.lost":
                    CancelFoundryWarning(null, "distribuidor");
                    (id, priority, gain) = (f.Kind == "defense.victory" ? "restore_riego" : "defense_lost", 67, .56f);
                    break;
                case "restoration.confirmed":
                    id = f.Detail == WorldGraph.Air ? "restore_aire" :
                        f.Detail == WorldGraph.Heat || f.Detail == WorldGraph.Draft || f.Detail == WorldGraph.Circuit ? "restore_calor" :
                        f.Detail == WorldGraph.Water ? "restore_agua" :
                        f.Detail == WorldGraph.Irrigation ? "restore_riego" :
                        f.Detail == StableIds.Lighting ? "ui_confirm" : null;
                    (priority, gain) = (74, .49f);
                    break;
                case "enemy.defeated":
                case "enemy.interrupted":
                    CancelFoundryWarning(f.Detail);
                    return false;
                default:
                    return false;
            }

            ATrace("fact.consumed", f.Kind + "/" + f.Detail, 0, priority, false);
            if (id != null) APlay(id, priority, gain, f.Kind, f.Detail, warning);
            return true;
        }

        void TrackFoundryWarning(AudioSource source, string actor, string warning)
        {
            foundryWarnings.Remove(source);
            if (warning != null) foundryWarnings[source] = (actor, warning);
        }

        void TickFoundrySoot(CombatWorld combat)
        {
            if (combat.Defeated) return;
            foreach (var enemy in combat.Enemies)
            {
                if (!enemy.Alive || enemy.Role != EnemyRole.SootRondador) continue;
                if (!foundrySoot.TryGetValue(enemy.Id, out var former))
                    former = (enemy.Position, 0);
                float step = V.Distance(former.position, enemy.Position);
                float stride = enemy.AttackState == 0 ? former.stride + step : 0;
                if (step > .001f && stride >= .84f)
                {
                    APlay("soot_move", 130, .25f, "soot.movement");
                    stride %= .84f;
                }
                foundrySoot[enemy.Id] = (enemy.Position, stride);
            }
        }
    }
}

