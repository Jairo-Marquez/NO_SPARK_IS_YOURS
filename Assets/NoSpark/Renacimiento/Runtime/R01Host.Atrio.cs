using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R01Host
    {
        void ConfigureAtrioSolids(string room)
        {
            physics.BindAtrioObstacles(null);
            if(!Session.InAtrio)return;
            foreach(var box in WorldGraph.AtrioObstacles(room))
                CisternSolid("TRAMA · apoyo de caliza",box);
            if(room!=WorldGraph.AtrioWells&&room!=WorldGraph.AtrioBoss)return;
            var moving=new Transform[2];
            for(int i=0;i<2;i++)
                moving[i]=CisternSolid("TRAMA · cuerpo de contrapeso",new Box(V.zero,new V(1,1)));
            physics.BindAtrioObstacles(moving);
            for(int i=0;i<2;i++)
                physics.SetAtrioObstacle(i,room==WorldGraph.AtrioWells?Session.Combat.AtrioWellPosition(i):V.zero,
                    room==WorldGraph.AtrioWells?CombatWorld.AtrioWellSize:V.zero);
        }
    }

    public sealed partial class UnityPhysics
    {
        Transform[] atrioObstacles;
        internal void BindAtrioObstacles(Transform[] current)=>atrioObstacles=current;

        public void SetAtrioObstacle(int index,V center,V size)
        {
            if(atrioObstacles==null||!atrioObstacles[index])return;
            var t=atrioObstacles[index];
            bool enabled=size.x>0&&size.y>0;
            if(enabled)
            {
                t.position=ToUnity(center);
                t.localScale=new Vector3(size.x,size.y,1);
            }
            t.gameObject.SetActive(enabled);
            Physics2D.SyncTransforms();
        }
    }
}
