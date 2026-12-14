using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R01Host
    {
        Transform seedNorthSolid,seedSouthSolid;

        void ConfigurePathsSolids(string room)
        {
            seedNorthSolid=seedSouthSolid=null;
            if(!Session.InPathsRegion) return;
            foreach(var box in WorldGraph.PathsObstacles(room))
                CisternSolid("TRAMA · mojón de piedra",box);
            if(room!=WorldGraph.PathsSeedroom) return;
            seedNorthSolid=CisternSolid("TRAMA · contraventana norte",WorldGraph.SeedShutter(true));
            seedSouthSolid=CisternSolid("TRAMA · contraventana sur",WorldGraph.SeedShutter(false));
            RefreshPathsShutters();
        }

        void RefreshPathsShutters()
        {
            if(!seedNorthSolid||!seedSouthSolid) return;
            bool secured=Session.State.PathsPlantsSafe,north=Session.Combat.SeedNorthClosed;
            seedNorthSolid.gameObject.SetActive(!secured&&north);
            seedSouthSolid.gameObject.SetActive(!secured&&!north);
            Physics2D.SyncTransforms();
        }
    }
}
