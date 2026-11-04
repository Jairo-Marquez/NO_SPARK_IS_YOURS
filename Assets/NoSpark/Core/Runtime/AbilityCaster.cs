using System;
using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.StageA
{
    public static class AbilityCaster
    {
        public const float LanceHalfWidth = 1f / StageRules.PixelsPerUnit; // 2 px visible/collision width.
        public static bool Cast(StageASession session, int index)
        {
            ChannelState channel = session.Channels[index];
            ShapeSpec shape = AbilityCatalog.Shape(channel.Shape);
            if (!channel.TrySpend())
            { session.Notify(channel.Remaining > 0 ? $"Canal {(index == 0 ? "A" : "B")}: recargando." : $"Canal {(index == 0 ? "A" : "B")}: falta carga."); return false; }
            Vector2 position = session.Player.Position;
            var hit = new HitInfo(session.NextExecution(), Team.Player, HitSource.Channel, shape.Damage, channel.EffectiveEffect, index, channel.Shape, origin:position);
            switch (channel.Shape)
            {
                case ShapeKind.Dardo:
                    session.SpawnShot(position, session.Player.Aim, StageRules.U(shape.Speed), StageRules.U(shape.Range), hit);
                    break;
                case ShapeKind.Abanico:
                    for (int i = -1; i <= 1; i++)
                        session.SpawnShot(position, Quaternion.Euler(0, 0, i * 15) * session.Player.Aim,
                            StageRules.U(shape.Speed), StageRules.U(shape.Range), hit);
                    break;
                case ShapeKind.Halo:
                    Halo(session, position, StageRules.U(shape.Range), hit);
                    break;
                case ShapeKind.Lanza:
                    Lance(session, position, session.Player.Aim, StageRules.U(shape.Range), hit);
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(channel.Shape));
            }
            return true;
        }
        static void Halo(StageASession session, Vector2 position, float radius, HitInfo hit)
        {
            session.FlashRing(position, radius, AbilityCatalog.ColorFor(hit.Effect));
            // One sweep, stable spawn order, one collision per target for this execution.
            foreach (var enemy in session.Enemies)
                if (enemy.Alive && Vector2.Distance(position, enemy.Position) <= radius + enemy.Radius) session.ResolveHit(enemy, hit);
            foreach (var pair in session.Pairs)
                if (Vector2.Distance(position, pair.A) <= radius + .32f || Vector2.Distance(position, pair.B) <= radius + .32f) pair.Receive(hit);
            foreach(var device in session.Devices)if(Vector2.Distance(position,device.Position)<=radius+.3f)device.Receive(hit);
            foreach (var valve in session.Valves)
                if (Vector2.Distance(position, valve.Position) <= radius + .32f) valve.Receive(hit);
        }
        static void Lance(StageASession session, Vector2 origin, Vector2 direction, float length, HitInfo hit)
        {
            var contacts = new RaycastHit2D[64];
            int count = StagePhysics.Cast(origin, LanceHalfWidth, direction, length, contacts, true);
            float wall = length;
            for (int i = 0; i < count; i++)
                if (contacts[i].collider.GetComponent<SolidWall>()) wall = Mathf.Min(wall, contacts[i].distance);
            Array.Sort(contacts, 0, count, Comparer<RaycastHit2D>.Create((a, b) =>
            {
                int distance = a.distance.CompareTo(b.distance);
                if (distance != 0) return distance;
                var ea = a.collider.GetComponent<EnemyActor>(); var eb = b.collider.GetComponent<EnemyActor>();
                return (ea ? ea.SpawnIndex : int.MaxValue).CompareTo(eb ? eb.SpawnIndex : int.MaxValue);
            }));
            var touched = new HashSet<EnemyActor>(); int pierced = 0;
            for (int i = 0; i < count; i++)
            {
                if (contacts[i].distance >= wall - .00001f) break;
                var collider = contacts[i].collider;
                var enemy = collider.GetComponent<EnemyActor>();
                if (enemy && enemy.Alive && touched.Add(enemy))
                {
                    session.ResolveHit(enemy, hit);
                    if (++pierced == 4) { wall = contacts[i].distance; break; }
                }
                var device=collider.GetComponent<EnvironmentalDevice>();if(device)device.Receive(hit);
                var node = collider.GetComponent<ConductorNode>(); if (node) node.Pair.Receive(hit);
                var valve = collider.GetComponent<ResinValve>(); if (valve) valve.Receive(hit);
            }
            session.FlashBeam(origin, origin + direction * wall, LanceHalfWidth * 2, AbilityCatalog.ColorFor(hit.Effect));
        }
    }
}
