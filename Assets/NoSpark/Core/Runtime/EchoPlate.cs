using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.StageA
{
    // Non-blocking swept observation: the original projectile keeps its exact trajectory.
    public sealed class EchoPlate : MonoBehaviour
    {
        StageASession session;SpriteRenderer marker;HitInfo original;Vector2 direction;
        float speed,range,remaining;int phase;
        readonly HashSet<long> seen=new HashSet<long>();
        public Vector2 Position=>transform.position;
        public int Recorded {get;private set;}
        public int Copies {get;private set;}
        public int EnemyCopies {get;private set;}
        public int Phase=>phase;public float Remaining=>remaining;
        public void Initialize(StageASession owner,Vector2 position)
        {
            session=owner;transform.localPosition=position;
            marker=owner.Visuals.MakeSprite("Placa Eco · original",transform,Vector2.zero,Vector2.one*.3f,StageVisuals.Copper,6);
            owner.Visuals.Ring("Eco doble contorno",transform,Vector2.zero,.36f,.04f,StageVisuals.Cyan,5,4);
            owner.Visuals.Ring("Eco doble contorno",transform,Vector2.zero,.46f,.04f,StageVisuals.Cyan,5,4);
        }
        public bool Observe(Vector2 from,Vector2 to,Vector2 aim,float velocity,float distance,HitInfo hit)
        {
            if(!session.InCombat || phase!=0 || !hit.CanCharge || seen.Contains(hit.Execution) ||
                StageRules.SegmentDistance(Position,from,to)>.36f+.055f)return false;
            seen.Add(hit.Execution);original=hit;direction=aim;speed=velocity;range=distance;remaining=1;phase=1;Recorded++;
            marker.color=Color.white;
            session.Visuals.Line("Eco · aviso dirección 1 s",transform,Vector2.zero,direction*1.1f,.035f,StageVisuals.Cyan,5);
            return true;
        }
        public void Tick(float dt)
        {
            if(phase==0 || !session.InCombat)return;
            remaining=Mathf.Max(0,remaining-dt);if(remaining>0)return;
            if(phase==1)
            {
                // New terminal provenance: cannot record, charge, react, mark or activate a channel.
                session.SpawnShot(Position,direction,speed,range,new HitInfo(session.NextExecution(),original.Faction,HitSource.EchoCopy,original.Damage,donatedDevice:true,origin:Position));
                Copies++;if(original.Faction==Team.Enemy)EnemyCopies++;phase=2;remaining=2;marker.color=StageVisuals.Copper;
            }
            else phase=0;
        }
    }
}
