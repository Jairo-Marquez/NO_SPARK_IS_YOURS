using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.H13Gameplay
{
    public abstract class ArchiveMachine : EnemyBehaviour
    {
        protected StageASession Session {get;private set;}
        protected EnemyActor Actor {get;private set;}
        protected readonly RaycastHit2D[] Hits=new RaycastHit2D[64];
        ArchiveArt art;
        GameObject cueRoot;

        internal void UseArt(ArchiveArt value)=>art=value;

        public override void Initialize(StageASession session,EnemyActor actor)
        {
            Session=session;Actor=actor;
            if(art==null)art=new ArchiveArt();
        }

        protected SpriteRenderer Body(string key,Vector2 size,Color color,int order) =>
            art.Stamp(Session.Visuals,transform,key,Vector2.zero,size,color,order,true);

        protected Transform Cues
        {
            get
            {
                if(cueRoot)return cueRoot.transform;
                cueRoot=new GameObject(Actor.kind+" · aviso");
                cueRoot.transform.SetParent(Session.RoomRoot,false);
                return cueRoot.transform;
            }
        }

        protected SpriteRenderer Trace(Vector2 position,Vector2 size,Color color,int order) =>
            art.Stamp(Session.Visuals,Cues,"effect_projectile_trace",position,size,color,order);

        protected void TargetMark(Vector2 p,int label)
        {
            Session.Visuals.Ring("Huella "+label,Cues,p,label==1?.48f:.61f,.052f,StageVisuals.Amber,6,label==1?4:6);
            Trace(p,Vector2.one*.35f,new Color(.78f,.53f,.26f,.72f),6);
        }

        protected Vector2 DirectionTo(Vector2 p)
        {
            Vector2 delta=p-Actor.Position;
            return delta.sqrMagnitude<.0001f?Vector2.left:delta.normalized;
        }

        protected void Project(Vector2 remembered)
        {
            Session.SpawnShot(Actor.Position,DirectionTo(remembered),StageRules.U(Session.Config.enemyShotSpeed),16,
                new HitInfo(Session.NextExecution(),Team.Enemy,HitSource.EnemyProjectile,Session.Config.enemyDamage));
        }

        protected static Vector2 Turn(Vector2 vector,float angle)=>Quaternion.Euler(0,0,angle)*vector;

        protected void ConeEdges(Vector2 axis,float half,float range)
        {
            foreach(float sign in new[]{-1f,1f})
            {
                var end=ArchiveBeam.End(Actor.Position,Turn(axis,half*sign),range,Hits);
                Session.Visuals.Line("Límite del barrido",Cues,Actor.Position,end,.055f,StageVisuals.Amber,6);
            }
        }

        protected bool Sweep(float angle,Vector2 axis,float range,float width,SpriteRenderer beam,bool alreadyHit)
        {
            Vector2 start=Actor.Position;
            Vector2 end=ArchiveBeam.End(start,Turn(axis,angle),range,Hits);
            ArchiveBeam.Paint(beam,start,end,width,new Color(.92f,.63f,.89f,.88f));
            if(alreadyHit || !ArchiveBeam.Touches(start,end,Session.Player.Position,Session.Player.Radius,width,Hits) ||
                Session.Player.Invulnerable)return alreadyHit;
            Session.Player.Hit(new HitInfo(Session.NextExecution(),Team.Enemy,HitSource.EnemyProjectile,Session.Config.enemyDamage));
            return true;
        }

        protected void ClearCues()
        {
            if(!cueRoot)return;
            cueRoot.SetActive(false);
            Destroy(cueRoot);
            cueRoot=null;
        }

        protected virtual void LateUpdate(){if(Session && !Session.InCombat)ClearCues();}
        protected virtual void OnDisable()=>ClearCues();
    }
}
