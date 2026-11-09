using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

// Tests drive the real travel form synchronously, without a rendered frame boundary.
[assembly: InternalsVisibleTo("NoSpark.H14Gameplay.Tests")]
[assembly: InternalsVisibleTo("NoSpark.H21Gameplay.PlayModeTests")]
[assembly: InternalsVisibleTo("NoSpark.H21Gameplay.EditorTests")]

namespace NoSpark.StageA
{
    public static class AbilityCaster
    {
        public const float LanceHalfWidth = 1f / StageRules.PixelsPerUnit; // 2 px visible/collision width.
        public static bool Cast(StageASession session, int index)
        {
            ChannelState channel = session.Channels[index];
            if(channel.Shape==ShapeKind.Satelites && session.SatellitesActive(index))return false;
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
                case ShapeKind.Satelites:
                    session.StartSatellites(index,hit);
                    break;
                case ShapeKind.Semilla:
                case ShapeKind.Retorno:
                    session.StartTravelForm(position,session.Player.Aim,shape,hit);
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(channel.Shape));
            }
            session.Facts.Cast(index,hit.Execution);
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
    // Transient shape state; simulated with combat, cleared with the room.
    internal sealed class TravelForm
    {
        readonly StageASession session;
        readonly HitInfo hit;
        readonly bool seed;
        readonly float speed;
        readonly SpriteRenderer visual;
        readonly HashSet<EnemyActor> affected=new HashSet<EnemyActor>();
        readonly RaycastHit2D[] hits=new RaycastHit2D[64];
        Vector2 position,direction;
        float remaining,returnTime,pulseTime;
        int pulses;
        bool returning,contactOnReturn,planted;

        internal TravelForm(StageASession session,Vector2 origin,Vector2 aim,ShapeSpec spec,HitInfo hit)
        {
            this.session=session;this.hit=hit;
            seed=hit.Shape==ShapeKind.Semilla;
            speed=StageRules.U(spec.Speed);remaining=StageRules.U(spec.Range);
            position=origin;direction=aim.sqrMagnitude>.001f?aim.normalized:Vector2.right;
            visual=session.Visuals.MakeSprite(seed?"Semilla en vuelo":"Retorno · ida",session.RoomRoot,position,
                Vector2.one*.28f,AbilityCatalog.ColorFor(hit.Effect),20,true);
        }

        internal bool Tick(float dt)
        {
            if(planted)return TickArea(dt);
            if(returning)
            {
                returnTime+=dt;
                Vector2 delta=session.Player.Position-position;
                if(returnTime>=2 || delta.magnitude<=.22f)return false;
                direction=delta.normalized;
            }
            float distance=Mathf.Min(speed*dt,returning?Vector2.Distance(session.Player.Position,position):remaining);
            Collider2D contact=Contact(distance,out float travel);
            Vector2 from=position;
            position+=direction*travel;
            if(returning && travel>0)session.Facts.Return(new ReturnSegmentFact(hit.Execution,session.RoomIndex,from,position));
            visual.transform.position=position;
            if(!returning)remaining-=travel;
            if(!contact)
            {
                if(returning || remaining>.00001f)return true;
                if(seed)return false;
                Turn();
                return true;
            }
            if(!returning || !contactOnReturn)Receive(contact);
            if(seed)
            {
                planted=true;visual.name="Semilla · área";
                visual.transform.localScale=Vector3.one*StageRules.U(70);
                var color=AbilityCatalog.ColorFor(hit.Effect);color.a=.25f;visual.color=color;
                return true;
            }
            if(!returning){position-=direction*.012f;Turn();return true;}
            if(contact.GetComponent<SolidWall>())return false;
            contactOnReturn=true;
            return true;
        }

        Collider2D Contact(float distance,out float nearest)
        {
            nearest=distance;
            Collider2D first=null;
            int count=StagePhysics.Cast(position,.055f,direction,distance,hits,true);
            for(int i=0;i<count;i++)
            {
                var other=hits[i].collider;
                bool wall=other.GetComponent<SolidWall>();
                if(hits[i].distance>nearest || first && hits[i].distance==nearest && !wall)continue;
                if(!wall)
                {
                    if(returning && contactOnReturn)continue;
                    var enemy=other.GetComponent<EnemyActor>();
                    var node=other.GetComponent<ConductorNode>();
                    var valve=other.GetComponent<ResinValve>();
                    var device=other.GetComponent<EnvironmentalDevice>();
                    if(!(enemy && enemy.Alive) && !(node && node.Pair.Enabled) &&
                       !(valve && valve.Enabled) && !(device && device.Enabled))continue;
                }
                first=other;nearest=hits[i].distance;
            }
            return first;
        }

        void Receive(Collider2D contact)
        {
            var node=contact.GetComponent<ConductorNode>();if(node)node.Pair.Receive(hit);
            var valve=contact.GetComponent<ResinValve>();if(valve)valve.Receive(hit);
            var device=contact.GetComponent<EnvironmentalDevice>();if(device)device.Receive(hit);
            var enemy=contact.GetComponent<EnemyActor>();
            if(!seed && enemy && enemy.Alive)Damage(enemy);
        }

        bool TickArea(float dt)
        {
            pulseTime+=dt;
            while(pulses<3 && pulseTime+.00001f>=pulses+1)
            {
                pulses++;
                session.FlashRing(position,StageRules.U(35),AbilityCatalog.ColorFor(hit.Effect));
                foreach(var enemy in session.Enemies)
                    if(enemy.Alive && Vector2.Distance(enemy.Position,position)<=StageRules.U(35)+enemy.Radius)Damage(enemy);
            }
            return pulses<3;
        }

        void Damage(EnemyActor enemy)
        {
            bool first=affected.Add(enemy);
            session.ResolveHit(enemy,new HitInfo(hit.Execution,Team.Player,first?HitSource.Channel:HitSource.ShapeDamage,
                hit.Damage,first?hit.Effect:EffectKind.Neutro,hit.ChannelIndex,hit.Shape,origin:position));
        }

        void Turn()
        {
            returning=true;
            visual.name="Retorno · vuelta";
            visual.transform.localScale=Vector3.one*.36f;
        }

        internal void Stop()
        {
            if(visual){visual.gameObject.SetActive(false);UnityEngine.Object.Destroy(visual.gameObject);}
        }
    }
}
