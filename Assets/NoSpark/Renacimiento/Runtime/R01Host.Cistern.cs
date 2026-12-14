using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R01Host
    {
        Transform cisternNorthSolid,cisternSouthSolid;

        Transform CisternSolid(string name,Box box)
        {
            var solid=Wall(name,RoomFootprints.Center(box),RoomFootprints.Size(box));
            solid.SetParent(foundrySolids,true);
            solid.GetComponent<SpriteRenderer>().enabled=false;
            return solid;
        }

        void ConfigureCisternSolids(string room)
        {
            cisternNorthSolid=cisternSouthSolid=null;
            if (!Session.InCisternRegion) return;
            foreach(var box in WorldGraph.CisternObstacles(room))
                CisternSolid("TRAMA · pilar de aforo",box);
            if (room==WorldGraph.CisternVessels)
            {
                cisternNorthSolid=CisternSolid("TRAMA · paso norte sumergido",WorldGraph.CisternFloodBarrier(true));
                cisternSouthSolid=CisternSolid("TRAMA · paso sur sumergido",WorldGraph.CisternFloodBarrier(false));
            }
            else if (room==WorldGraph.CisternSpillway)
            {
                cisternNorthSolid=CisternSolid("TRAMA · hoja norte de Bivalva",WorldGraph.CisternHinge(true));
                cisternSouthSolid=CisternSolid("TRAMA · hoja sur de Bivalva",WorldGraph.CisternHinge(false));
            }
            RefreshCisternSolids();
        }

        void RefreshCisternSolids()
        {
            if (!cisternNorthSolid||!cisternSouthSolid) return;
            bool north=Session.State.Temporary.Space==WorldGraph.CisternVessels?
                Session.State.CisternWaterLow:Session.Combat.CisternHingeNorth;
            cisternNorthSolid.gameObject.SetActive(north);
            cisternSouthSolid.gameObject.SetActive(!north);
            Physics2D.SyncTransforms();
        }
    }
}
