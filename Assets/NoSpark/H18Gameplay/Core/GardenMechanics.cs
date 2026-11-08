using NoSpark.Core;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.StageA
{
    public interface IDistrictDonationContinuity {bool CarryDonationAcrossDistrict {get;}}

    // New Core extension compiled through an asmref. Core has no dependency on H18's campaign assembly.
    public sealed class PostureClock
    {
        public int Units {get;private set;}
        public float Stun {get;private set;}
        public float Protected {get;private set;}
        public bool BlockedThisStep {get;private set;}
        public bool Add(int units)
        {
            if(units<=0 || Protected>.00001f || Stun>.00001f)return false;
            Units+=units;if(Units<6)return false;
            Units=0;Stun=.7f;Protected=5;return true;
        }
        public bool Tick(float dt)
        {bool stopped=Stun>.00001f;BlockedThisStep=stopped;Stun=Mathf.Max(0,Stun-dt);Protected=Mathf.Max(0,Protected-dt);return stopped;}
    }

    public sealed class OrbitPair
    {
        readonly StageASession s;readonly HitInfo hit;
        readonly HashSet<EnemyActor>[] touched={new HashSet<EnemyActor>(),new HashSet<EnemyActor>()};
        readonly HashSet<EnemyActor> affected=new HashSet<EnemyActor>();
        readonly SpriteRenderer[] sprites=new SpriteRenderer[2];
        readonly RaycastHit2D[] contacts=new RaycastHit2D[64];
        Vector2 center;float age;
        public int Channel {get;}
        public bool Alive=>age<3;
        public OrbitPair(StageASession s,int channel,HitInfo hit)
        {
            this.s=s;this.hit=hit;Channel=channel;center=s.Player.Position;
            for(int i=0;i<2;i++)sprites[i]=s.Visuals.MakeSprite("Satélite "+(i+1),s.RoomRoot,center,
                Vector2.one*.22f,AbilityCatalog.ColorFor(hit.Effect),20,true);
        }
        public bool Tick(float dt)
        {
            float step=Mathf.Min(dt,3-age);if(step<=0)return false;
            Vector2 destination=s.Player.Position;int steps=Mathf.Max(1,Mathf.CeilToInt(step*120));
            for(int n=0;n<steps;n++)
            {
                float start=age+step*n/steps,end=age+step*(n+1)/steps;
                for(int i=0;i<2;i++)
                {
                    Vector2 a=Vector2.Lerp(center,destination,(float)n/steps)+Offset(start,i);
                    Vector2 b=Vector2.Lerp(center,destination,(float)(n+1)/steps)+Offset(end,i);
                    foreach(var e in s.Enemies)if(e.Alive && !touched[i].Contains(e) && StageRules.SegmentDistance(e.Position,a,b)<=e.Radius+.11f)
                    {
                        touched[i].Add(e);bool first=affected.Add(e);
                        s.ResolveHit(e,new HitInfo(hit.Execution,Team.Player,first?HitSource.Channel:HitSource.ShapeDamage,8,
                            first?hit.Effect:EffectKind.Neutro,Channel,ShapeKind.Satelites,origin:b));
                    }
                    int count=StagePhysics.Cast(a,.11f,(b-a).normalized,Vector2.Distance(a,b),contacts,true);
                    for(int k=0;k<count;k++)
                    {
                        var c=contacts[k].collider;
                        var node=c.GetComponent<ConductorNode>();if(node)node.Pair.Receive(hit);
                        var valve=c.GetComponent<ResinValve>();if(valve)valve.Receive(hit);
                        var device=c.GetComponent<EnvironmentalDevice>();if(device)device.Receive(hit);
                    }
                    sprites[i].transform.position=b;
                }
            }
            age+=step;center=destination;return Alive;
        }
        static Vector2 Offset(float time,int sphere)
        {float a=time*Mathf.PI*2+sphere*Mathf.PI;return new Vector2(Mathf.Cos(a),Mathf.Sin(a))*StageRules.U(40);}
        public void Stop(){foreach(var p in sprites)if(p){p.gameObject.SetActive(false);UnityEngine.Object.Destroy(p.gameObject);}}
    }

}
