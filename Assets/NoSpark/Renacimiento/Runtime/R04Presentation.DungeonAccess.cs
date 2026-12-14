using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        const string DungeonArt = "NoSpark/Renacimiento/RenacerAccesos/";
        readonly List<(Connection edge, SpriteRenderer lamp)> dungeonSignals =
            new List<(Connection, SpriteRenderer)>(2);

        void BuildDungeonAccessArt()
        {
            dungeonSignals.Clear();
            var session=host.Session;
            if(!session.DungeonAccessEdition)return;
            foreach(var edge in session.Connections)
            {
                if(edge.From!=session.State.Temporary.Space||session.DungeonAccessName(edge)==null)continue;
                string resource=edge.Id switch
                {
                    "patio.entrada" => "lavadero",
                    "patio.canal" => "canal",
                    "vivero.bancales" => "bancales",
                    _ => null
                };
                if(resource==null)continue; // The three authored R-11 gates remain in place.
                V normal=WorldGraph.DoorInward(edge);
                V position=edge.Door+normal*.13f+new V(0,.22f);
                bool facesLeft=normal.x>0;
                if (resource != "bancales" || !PatioP1cActive)
                {
                    var frame=Image(session.DoorDestination(edge),DungeonArt+resource,position,
                        new V(1.86f,2.76f),12);
                    frame.flipX=facesLeft;
                }
                V bracket=position+new V(facesLeft?.34f:-.34f,.90f);
                var lamp=Image("Testigo del acceso",DungeonArt+"testigo",bracket,new V(.25f,.38f),13);
                dungeonSignals.Add((edge,lamp));
            }
            TickDungeonAccessArt();
        }

        void TickDungeonAccessArt()
        {
            foreach(var entry in dungeonSignals)
            {
                bool open=host.Session.RouteOpen(entry.edge);
                float light=ReviewProfiles.ReducedMotion ? .91f : .87f+Mathf.Sin(clock*2.4f)*.11f;
                entry.lamp.color=open ? new Color(1,.86f,.53f,light) : new Color(.52f,.50f,.47f,.76f);
            }
        }
    }
}
