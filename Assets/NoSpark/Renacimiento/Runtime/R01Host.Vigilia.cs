using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed class VigiliaMirrorTag:MonoBehaviour {}

    public sealed partial class R01Host
    {
        readonly Transform[] vigiliaMirrors=new Transform[2];

        void ConfigureVigiliaSolids(string room)
        {
            for(int i=0;i<vigiliaMirrors.Length;i++)vigiliaMirrors[i]=null;
            if(!Session.InVigilia)return;
            foreach(var box in WorldGraph.VigiliaObstacles(room))
                CisternSolid("TRAMA · pila de Vigilia",box);
            if(!WorldGraph.VigiliaHasMirrors(room))return;
            for(int i=0;i<vigiliaMirrors.Length;i++)
            {
                var solid=Wall("TRAMA · deflector físico de Vigilia",WorldGraph.VigiliaMirrorCenter(i),WorldGraph.VigiliaMirrorSize);
                solid.SetParent(foundrySolids,true);
                solid.GetComponent<SpriteRenderer>().enabled=false;
                solid.gameObject.AddComponent<VigiliaMirrorTag>();
                vigiliaMirrors[i]=solid;
            }
            MoveVigiliaMirrors();
        }

        void MoveVigiliaMirrors()
        {
            for(int i=0;i<vigiliaMirrors.Length;i++)
            {
                var side=vigiliaMirrors[i];
                if(!side)continue;
                var axis=WorldGraph.VigiliaMirrorAxis(i,Session.Combat.VigiliaMirrorAimed(i));
                side.rotation=Quaternion.Euler(0,0,Mathf.Atan2(axis.y,axis.x)*Mathf.Rad2Deg);
            }
            Physics2D.SyncTransforms();
        }
    }

    public sealed partial class UnityPhysics
    {
        public bool IsVigiliaMirror(object surface)=>surface is Collider2D hit&&hit&&hit.GetComponent<VigiliaMirrorTag>();
    }
}
