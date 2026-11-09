using System;
using System.Collections.Generic;
using NoSpark.Core;
using UnityEngine;

namespace NoSpark.StageA
{
    public sealed partial class StageASession
    {
        public SessionCheckpoint CaptureArcCheckpoint()
        {
            if (!InCombat || !Player || !journey || !journey.AllowsArcCheckpoint || donation.Law != EffectKind.Chispa ||
                travelForms.Count != 0 || satellitePairs.Count != 0 || devices.Count != 0 || valves.Count != 0 ||
                echoPlates.Count != 0 || bellows.Count != 0 || repeats.Count != 0 || echoPulses.Count != 0 ||
                shields.Count != 0 || bridges.Count != 0 || posture.Count != 0 || Objective != null) return null;
            var enemySnapshots = new List<ArcEnemyCheckpoint>(enemies.Count);
            foreach (var enemy in enemies)
            {
                var snapshot = enemy.CaptureArcState();
                if (snapshot == null) return null;
                enemySnapshots.Add(snapshot);
            }
            var projectiles = new List<ArcShotCheckpoint>();
            foreach (var shot in shots) if (shot.Active) projectiles.Add(shot.CaptureArcState());

            var checkpoint = CaptureCheckpointHeader();
            checkpoint.arcCombatJson = JsonUtility.ToJson(new ArcCombatCheckpoint
            {
                execution = execution, roomStarted = roomStarted, enemyDamage = roomEnemyDamage,
                networkDamage = roomNetworkDamage, suppression = suppression, arcs = totalArcs, jumps = totalJumps,
                impacts = totalImpacts, kills = totalKills, player = Player.CaptureArcState(),
                enemies = enemySnapshots.ToArray(), shots = projectiles.ToArray(),
                pairs = pairs.ConvertAll(pair => pair.CaptureArcState()).ToArray(),
                needleExecutions = history.CaptureNeedles()
            });
            return checkpoint.Validate(journey.RoomCount, true) ? checkpoint : null;
        }

        public bool RestoreArcCheckpoint(SessionCheckpoint data)
        {
            if (!IsJourney || !journey.AllowsArcCheckpoint || data == null || !Player ||
                !data.Validate(journey.RoomCount, true) || data.law != (int)EffectKind.Chispa) return false;
            var combat = data.ArcCombat;
            var scenario = Scenario(data.room);
            if (scenario.EnemyKinds.Length != combat.enemies.Length || scenario.Conductors((LayoutKind)data.layout).Length != 2 * combat.pairs.Length)
                return false;
            for (int i = 0; i < combat.enemies.Length; i++)
                if ((int)scenario.EnemyKinds[i] != combat.enemies[i].kind) return false;
            var next = new JourneyProgress(journey.RoomCount, journey.WorkshopAfterRoom, journey.ExtraWorkshops, journey.DistrictEntries);
            if (!next.RestoreCombat(data.room)) return false;
            var channels = Array.ConvertAll(data.channels, c =>
                new ChannelState((TriggerKind)c.trigger, (ShapeKind)c.shape, (EffectKind)c.effect, c.capacity, c.regen));
            var restoredDonation = new DonationState();
            if (!restoredDonation.Restore((EffectKind)data.law, (LayoutKind)data.layout, data.revision, channels, data.source)) return false;

            Progress = next;
            Channels = channels;
            donation = restoredDonation;
            Elapsed = data.elapsed;
            BuildRoom(true);
            Player.ConfigureIntegrity(data.maximum, data.integrity, data.protection);
            Player.RestoreArcState(combat.player, data.dodge);
            for (int i = 0; i < Channels.Length; i++)
                Channels[i].RestoreCharge(data.channels[i].charge, data.channels[i].remaining);
            for (int i = 0; i < combat.enemies.Length; i++) enemies[i].RestoreArcState(combat.enemies[i]);
            for (int i = 0; i < combat.pairs.Length; i++) pairs[i].RestoreArcState(combat.pairs[i]);
            foreach (var shot in combat.shots) SpawnShot(shot.position, shot.direction, shot.speed, shot.remaining, shot.Hit());
            history.RestoreNeedles(combat.needleExecutions);
            execution = combat.execution;
            roomStarted = combat.roomStarted;
            roomEnemyDamage = combat.enemyDamage;
            roomNetworkDamage = combat.networkDamage;
            suppression = combat.suppression;
            totalArcs = combat.arcs;
            totalJumps = combat.jumps;
            totalImpacts = combat.impacts;
            totalKills = combat.kills;
            PanelOpen = false;
            Paused = true;
            ResetPreview();
            Input.Flush();
            Physics2D.SyncTransforms();
            Notify("Combate suspendido · aviso, carga, posición y objetivo restaurados.");
            return true;
        }
    }
}
