using System;
using System.IO;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        void EcosEvidence(string folder){
            var s=host.Session;if(!s.Ecos)return;
            File.WriteAllText(Path.Combine(folder,"ecos-live.json"),JsonUtility.ToJson(new EcosEvidenceRow{utc=DateTime.UtcNow.ToString("o"),tick=s.Tick,generation=s.Generation,space=s.State.Temporary.Space,armed=s.EcosArmed,verification=s.EcosVerification,restorations=s.State.Restorations,discovered=s.State.DiscoveredSpaces,archive=s.State.ArchiveRestored,objective=s.Objective}));
        }
        [Serializable] sealed class EcosEvidenceRow {public string utc,space,objective;public long tick;public int generation;public bool armed,archive;public float verification;public string[] restorations,discovered;}
    }
}
