using System;
using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.StageA
{
    public enum DevicePhase { Ready, Warning, Active, Cooling, Off }
    public sealed class EnvironmentalCycle
    {
        readonly HashSet<long> seen=new HashSet<long>();
        public EffectKind Law {get;}
        public DevicePhase Phase {get;private set;}=DevicePhase.Ready;
        public float Remaining {get;private set;}
        public int TotalPulses {get;private set;}
        float pulse=.5f;
        public EnvironmentalCycle(EffectKind law)
        {if(law!=EffectKind.Brasa && law!=EffectKind.Escarcha)throw new ArgumentOutOfRangeException(nameof(law));Law=law;Remaining=law==EffectKind.Escarcha?6:0;}
        public bool Receive(HitInfo hit)
        {if(Law!=EffectKind.Brasa || Phase!=DevicePhase.Ready || !hit.CanCharge || !seen.Add(hit.Execution))return false;Phase=DevicePhase.Warning;Remaining=.8f;return true;}
        public int Tick(float dt)
        {
            if(dt<0 || float.IsNaN(dt) || float.IsInfinity(dt))throw new ArgumentOutOfRangeException(nameof(dt));
            int pulses=0;
            while(dt>.000001f && Phase!=DevicePhase.Off)
            {
                if(Phase==DevicePhase.Ready && Law==EffectKind.Brasa)break;
                float step=Math.Min(dt,Remaining);if(Phase==DevicePhase.Active && Law==EffectKind.Brasa)step=Math.Min(step,pulse);
                Remaining=Math.Max(0,Remaining-step);dt-=step;
                if(Phase==DevicePhase.Active && Law==EffectKind.Brasa){pulse-=step;if(pulse<=.00001f){pulses++;TotalPulses++;pulse=.5f;}}
                if(Remaining>.00001f)continue;
                if(Phase==DevicePhase.Ready || Phase==DevicePhase.Cooling && Law==EffectKind.Escarcha){Phase=DevicePhase.Warning;Remaining=.8f;}
                else if(Phase==DevicePhase.Warning){Phase=DevicePhase.Active;Remaining=2;pulse=.5f;}
                else if(Phase==DevicePhase.Active){Phase=DevicePhase.Cooling;Remaining=Law==EffectKind.Brasa?3:3.2f;}
                else {Phase=DevicePhase.Ready;Remaining=0;}
            }
            return pulses;
        }
        public void Stop(){Phase=DevicePhase.Off;Remaining=0;}
    }
    public sealed class EnvironmentalDevice : MonoBehaviour
    {
        StageASession s;SpriteRenderer marker;public EnvironmentalCycle Cycle {get;private set;}
        public Vector2 Position=>transform.position;
        public float Radius=>StageRules.U(45);
        public bool Enabled=>Cycle!=null && Cycle.Phase!=DevicePhase.Off;
        public void Initialize(StageASession owner,Vector2 position,EffectKind law)
        {
            s=owner;transform.localPosition=position;Cycle=new EnvironmentalCycle(law);
            var collider=gameObject.AddComponent<CircleCollider2D>();collider.isTrigger=true;collider.radius=.3f;
            marker=s.Visuals.MakeSprite("Aparato",transform,Vector2.zero,Vector2.one*.5f,StageVisuals.Copper,6);
            s.Visuals.Ring(law==EffectKind.Brasa?"Rejilla · triángulo":"Ventilación · hexágono",transform,Vector2.zero,Radius,.055f,AbilityCatalog.ColorFor(law),1,law==EffectKind.Brasa?3:6);
        }
        public void Receive(HitInfo hit){if(s.InCombat)Cycle.Receive(hit);}
        public bool Contains(Vector2 point,float radius)=>Cycle.Phase==DevicePhase.Active && Vector2.Distance(Position,point)<Radius+radius;
        public void Tick(float dt)
        {
            int pulses=Cycle.Tick(dt);
            for(int i=0;i<pulses;i++)
            {
                foreach(var e in s.Enemies)if(e.Alive && Vector2.Distance(Position,e.Position)<Radius+e.Radius)e.Damage(6);
                if(Vector2.Distance(Position,s.Player.Position)<Radius+s.Player.Radius)s.Player.Hit(new HitInfo(s.NextExecution(),Team.Environment,HitSource.EnvironmentPulse,6,donatedDevice:true));
            }
            marker.color=Cycle.Phase==DevicePhase.Warning?Color.white:Cycle.Phase==DevicePhase.Active?AbilityCatalog.ColorFor(Cycle.Law):StageVisuals.Copper;
        }
        public void Stop(){Cycle.Stop();}
    }
}
