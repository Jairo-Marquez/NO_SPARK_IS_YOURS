using System;
using System.Collections.Generic;

namespace NoSpark.Renacimiento
{
    public static partial class WorldGraph
    {
        public const string DownstreamContent = "r08.2-vivero";
        public const string GraftPass = "world.route.vivero.injertos";

        public static bool DownstreamSpace(string id) => ViveroSpace(id) || id == Grafts;
        public static bool DownstreamGate(string id) => id == CanalFlow || id == Irrigation || id == GraftPass;
        public static bool DownstreamValidSpace(string id) => ExpeditionValidSpace(id) || DownstreamSpace(id);

        static SpaceDefinition[] downstreamSpaces;
        static Connection[] downstreamConnections;
        public static SpaceDefinition[] DownstreamSpaces => downstreamSpaces ?? (downstreamSpaces = BuildDownstreamSpaces());
        public static Connection[] DownstreamConnections => downstreamConnections ?? (downstreamConnections = BuildDownstreamConnections());

        static SpaceDefinition[] BuildDownstreamSpaces()
        {
            var nodes = new List<SpaceDefinition>(ExpeditionSpaces);
            foreach (string id in new[] { Delivery, Beds, Head, Grafts }) nodes.Add(Find(id));
            return nodes.ToArray();
        }

        static Connection[] BuildDownstreamConnections()
        {
            var edges = new List<Connection>(ExpeditionConnections);
            var east = new V(11.7f,0);
            var west = -east;
            var south = new V(0,-5.7f);
            AddExpansionEdge(edges, "canal.vivero", Canal, Delivery, east, west, CanalFlow);
            AddExpansionEdge(edges, "vivero.bancales", Delivery, Beds, east, west);
            AddExpansionEdge(edges, "vivero.cabecera", Beds, Head, east, west);
            AddExpansionEdge(edges, "vivero.injertos", Delivery, Grafts, new V(6,5.7f), west);
            // The Taller leaves to the south and arrives at the north side of Paso.
            AddExpansionEdge(edges, "injertos.servicio", Grafts, Passage, new V(0,-5.7f), new V(0,3.6f), GraftPass);
            AddExpansionEdge(edges, "vivero.retorno", Head, Delivery, south, south, Irrigation);
            return edges.ToArray();
        }

        public static bool ValidateDownstream() => ValidateExpedition() &&
            ValidateFoundryGraph(DownstreamSpaces, DownstreamConnections, true, downstream:true);

        // North and south portals can have a horizontal offset. The boundary, rather than
        // the sign of the point vector, determines the normal facing into the room.
        public static V DoorInward(Connection reverse)
        {
            if (reverse.Inward.sqrMagnitude > 0) return reverse.Inward;
            if (Math.Abs(reverse.Door.y) >= (FoundryLayout(reverse.From) != null ? 5.65f : 3.55f))
                return new V(0, -Math.Sign(reverse.Door.y));
            return new V(-Math.Sign(reverse.Door.x), 0);
        }

        public static V DoorArrival(Connection reverse) => reverse.Door + DoorInward(reverse) * .76f;
    }
}
