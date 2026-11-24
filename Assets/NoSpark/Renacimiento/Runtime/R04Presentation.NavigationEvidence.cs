using System;
using System.IO;
using System.Linq;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        // Called only from the existing opt-in synthetic QA observer, never from the direction launcher.
        internal void NavigationEvidence(string folder)
        {
            if(!navigation)return;var s=host.Session;EcosEvidence(folder);
            File.AppendAllText(Path.Combine(folder,"navigation-map.jsonl"),JsonUtility.ToJson(new NavigationEvidenceRow{utc=DateTime.UtcNow.ToString("O"),tick=s.Tick,space=s.State.Temporary.Space,objective=s.Objective,returnHint=NavigationReturnHint,mapOpen=map,reduced=ReviewProfiles.ReducedMotion,nodes=s.Spaces.Where(n=>ExplorationMapView.Known(s,n.Id)).Select(n=>n.Id+"|"+ExplorationMapView.Label(s,n.Id)+"|visited="+ExplorationMapView.Visited(s,n.Id)).ToArray(),edges=s.Connections.Where(e=>(ExplorationMapView.Visited(s,e.From)||ExplorationMapView.Visited(s,e.To))&&ExplorationMapView.Known(s,e.From)&&ExplorationMapView.Known(s,e.To)&&!ExplorationMapView.Hidden(e,s)).Select(e=>e.Id+"|"+e.From+"|"+e.To+"|open="+s.RouteOpen(e)).ToArray(),doors=s.Connections.Where(e=>e.From==s.State.Temporary.Space&&!ExplorationMapView.Hidden(e,s)).Select(e=>e.Id+"|"+WorldGraph.Direction(e)+"|"+s.DiscoveryLabel(e.To)+"|open="+s.RouteOpen(e)).ToArray()})+"\n");
        }
        [Serializable] sealed class NavigationEvidenceRow {public string utc,space,objective,returnHint;public long tick;public bool mapOpen,reduced;public string[] nodes,edges,doors;}
    }
}
