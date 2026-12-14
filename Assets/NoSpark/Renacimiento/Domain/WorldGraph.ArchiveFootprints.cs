using System;
using System.Collections.Generic;
using System.Linq;

namespace NoSpark.Renacimiento
{
    public static partial class WorldGraph
    {
        static readonly RoomFootprint readingChamberFootprint = new RoomFootprint(new V(-10.94f, 0),
            new V(-2, -7), new V(13, -7), new V(13, 7), new V(-13, 7),
            new V(-13, -2.6f), new V(-2, -2.6f));

        static readonly RoomFootprint firstDeliveryNorthFootprint = new RoomFootprint(new V(-10.94f, 0),
            new V(-13, -7), new V(13, -7), new V(13, 5.7628f),
            new V(10.3183f, 5.7628f), new V(10.3183f, 4.3506f),
            new V(8.2683f, 4.3506f), new V(8.2683f, 7),
            new V(5.1706f, 7), new V(5.1706f, 2.7333f),
            new V(-0.8428f, 2.7333f), new V(-0.8428f, 7),
            new V(-6.2183f, 7), new V(-6.2183f, 3.0978f),
            new V(-10.6144f, 3.0978f), new V(-10.6144f, 5.6489f),
            new V(-13, 5.6489f));

        // Replace only the northern wall. The existing side and south boxes, door
        // anchors, room entry and camera keep their rectangular-room contract.
        public static IReadOnlyList<RoomFootprint.Boundary> FirstDeliveryNorthBoundary { get; } =
            Array.AsReadOnly(firstDeliveryNorthFootprint.Perimeter
                .Where(edge => edge.Start.y > 0 && edge.End.y > 0).ToArray());

        static readonly RoomFootprint dispatchWalkNorthFootprint = new RoomFootprint(new V(-6, -4.94f),
            new V(-13, -7), new V(13, -7), new V(13, 4.760556f),
            new V(8.837778f, 4.760556f), new V(8.837778f, 3.735556f), new V(2.072778f, 3.735556f),
            new V(2.072778f, 2.733333f), new V(0.865556f, 2.733333f), new V(0.865556f, 4.601111f),
            new V(-5.466667f, 4.601111f), new V(-5.466667f, 2.733333f), new V(-13, 2.733333f));

        static readonly IReadOnlyList<RoomFootprint.Boundary> dispatchWalkNorthBoundary =
            Array.AsReadOnly(dispatchWalkNorthFootprint.Perimeter
                .Where(edge => edge.Start.y > 0 && edge.End.y > 0).ToArray());

        static readonly RoomFootprint dispatchDockNorthFootprint = new RoomFootprint(new V(-10.94f, 0),
            new V(-13, -7), new V(13, -7), new V(13, 4.373333f),
            new V(10.865f, 4.373333f), new V(10.865f, 3.166111f), new V(9.771667f, 3.166111f),
            new V(9.771667f, 4.760556f), new V(7.357222f, 4.760556f), new V(7.357222f, 6.537222f),
            new V(4.715f, 6.537222f), new V(4.715f, 6.127222f), new V(3.462222f, 6.127222f),
            new V(3.462222f, 6.423333f), new V(-2.05f, 6.423333f), new V(-2.05f, 3.485f),
            new V(-3.758333f, 3.485f), new V(-3.758333f, 2.733333f), new V(-5.307222f, 2.733333f),
            new V(-5.307222f, 4.760556f), new V(-8.587222f, 4.760556f), new V(-8.587222f, 2.733333f),
            new V(-13, 2.733333f));

        static readonly IReadOnlyList<RoomFootprint.Boundary> dispatchDockNorthBoundary =
            Array.AsReadOnly(dispatchDockNorthFootprint.Perimeter
                .Where(edge => edge.Start.y > 0 && edge.End.y > 0).ToArray());

        static readonly RoomFootprint returnWorkshopNorthFootprint = new RoomFootprint(new V(-10.94f, 0),
            new V(-13.0000000f, -7.0000000f), new V(13.0000000f, -7.0000000f), new V(13.0000000f, 4.0772222f),
            new V(11.1155556f, 4.0772222f), new V(11.1155556f, 2.7333333f), new V(8.2227778f, 2.7333333f),
            new V(8.2227778f, 4.4644444f), new V(7.0383333f, 4.4644444f), new V(7.0383333f, 2.7333333f),
            new V(2.4827778f, 2.7333333f), new V(2.4827778f, 5.1250000f), new V(1.2983333f, 5.1250000f),
            new V(1.2983333f, 6.0588889f), new V(-2.8472222f, 6.0588889f), new V(-2.8472222f, 5.3300000f),
            new V(-4.4416667f, 5.3300000f), new V(-4.4416667f, 2.8700000f), new V(-7.0155556f, 2.8700000f),
            new V(-7.0155556f, 5.3755556f), new V(-9.7944444f, 5.3755556f), new V(-9.7944444f, 3.0066667f),
            new V(-13.0000000f, 3.0066667f));

        static readonly IReadOnlyList<RoomFootprint.Boundary> returnWorkshopNorthBoundary =
            Array.AsReadOnly(returnWorkshopNorthFootprint.Perimeter
                .Where(edge => edge.Start.y > 0 && edge.End.y > 0).ToArray());

        static readonly RoomFootprint returnSluiceNorthFootprint = new RoomFootprint(new V(-11, 0),
            new V(-13.0000000f, -7.0000000f), new V(13.0000000f, -7.0000000f), new V(13.0000000f, 2.7561111f),
            new V(10.4777778f, 2.7561111f), new V(10.4777778f, 3.7583333f), new V(8.9972222f, 3.7583333f),
            new V(8.9972222f, 4.1911111f), new V(6.1044444f, 4.1911111f), new V(6.1044444f, 2.7333333f),
            new V(1.0022222f, 2.7333333f), new V(1.0022222f, 5.3527778f), new V(-1.0477778f, 5.3527778f),
            new V(-1.0477778f, 2.7333333f), new V(-4.2822222f, 2.7333333f), new V(-4.2822222f, 4.3505556f),
            new V(-6.5600000f, 4.3505556f), new V(-6.5600000f, 3.6216667f), new V(-7.0155556f, 3.6216667f),
            new V(-7.0155556f, 2.7561111f), new V(-11.1383333f, 2.7561111f), new V(-11.1383333f, 5.2388889f),
            new V(-13.0000000f, 5.2388889f));

        static readonly IReadOnlyList<RoomFootprint.Boundary> returnSluiceNorthBoundary =
            Array.AsReadOnly(returnSluiceNorthFootprint.Perimeter
                .Where(edge => edge.Start.y > 0 && edge.End.y > 0).ToArray());

        static readonly RoomFootprint foundryEntryNorthFootprint = new RoomFootprint(new V(-11, 0),
            new V(-13, -7), new V(13, -7), new V(13, 5.8f),
            new V(9.6f, 5.8f), new V(9.6f, 2.7333333f), new V(5.5f, 2.7333333f),
            new V(5.5f, 7), new V(-5.5f, 7), new V(-5.5f, 2.7333333f),
            new V(-10.1f, 2.7333333f), new V(-10.1f, 5.8f), new V(-13, 5.8f));

        static readonly IReadOnlyList<RoomFootprint.Boundary> foundryEntryNorthBoundary =
            Array.AsReadOnly(foundryEntryNorthFootprint.Perimeter
                .Where(edge => edge.Start.y > 0 && edge.End.y > 0).ToArray());

        static readonly RoomFootprint foundryStoreNorthFootprint = new RoomFootprint(new V(-11, 0),
            new V(-13, -7), new V(13, -7), new V(13, 6.1f),
            new V(11.5f, 6.1f), new V(11.5f, 3.65f), new V(9.4f, 3.65f), new V(9.4f, 7),
            new V(3.2f, 7), new V(3.2f, 2.7333333f), new V(-1.5f, 2.7333333f), new V(-1.5f, 7),
            new V(-8.4f, 7), new V(-8.4f, 3.35f), new V(-11.2f, 3.35f), new V(-11.2f, 6.1f),
            new V(-13, 6.1f));

        static readonly IReadOnlyList<RoomFootprint.Boundary> foundryStoreNorthBoundary =
            Array.AsReadOnly(foundryStoreNorthFootprint.Perimeter
                .Where(edge => edge.Start.y > 0 && edge.End.y > 0).ToArray());

        static readonly RoomFootprint foundryPressureNorthFootprint = new RoomFootprint(new V(-11, 0),
            new V(-13, -7), new V(13, -7), new V(13, 6),
            new V(11.45f, 6), new V(11.45f, 2.7333333f), new V(8.65f, 2.7333333f),
            new V(8.65f, 5.3f), new V(7.95f, 5.3f), new V(7.95f, 7),
            new V(-3.85f, 7), new V(-3.85f, 5.55f), new V(-5.05f, 5.55f),
            new V(-5.05f, 2.7333333f), new V(-10.15f, 2.7333333f), new V(-10.15f, 6),
            new V(-13, 6));

        static readonly IReadOnlyList<RoomFootprint.Boundary> foundryPressureNorthBoundary =
            Array.AsReadOnly(foundryPressureNorthFootprint.Perimeter
                .Where(edge => edge.Start.y > 0 && edge.End.y > 0).ToArray());

        static readonly RoomFootprint foundryOvensNorthFootprint = new RoomFootprint(new V(-11, 0),
            new V(-13, -7), new V(13, -7), new V(13, 5.65f),
            new V(11.28f, 5.65f), new V(11.28f, 4.7f), new V(10.52f, 4.7f),
            new V(10.52f, 2.7333333f), new V(8, 2.7333333f), new V(8, 4.12f),
            new V(4.65f, 4.12f), new V(4.65f, 7), new V(-2.1f, 7),
            new V(-2.1f, 2.975f), new V(-3.45f, 2.975f), new V(-3.45f, 4.45f),
            new V(-5.95f, 4.45f), new V(-5.95f, 3.76f), new V(-6.45f, 3.76f),
            new V(-6.45f, 2.7333333f), new V(-11.8f, 2.7333333f), new V(-11.8f, 5.5f),
            new V(-13, 5.5f));

        static readonly IReadOnlyList<RoomFootprint.Boundary> foundryOvensNorthBoundary =
            Array.AsReadOnly(foundryOvensNorthFootprint.Perimeter
                .Where(edge => edge.Start.y > 0 && edge.End.y > 0).ToArray());

        static readonly RoomFootprint foundryRegulationNorthFootprint = new RoomFootprint(new V(-11, 0),
            new V(-13, -7), new V(13, -7), new V(13, 5.65f),
            new V(11.65f, 5.65f), new V(11.65f, 4), new V(9.9f, 4), new V(9.9f, 5.12f),
            new V(6.75f, 5.12f), new V(6.75f, 2.7333333f), new V(4, 2.7333333f),
            new V(4, 4.85f), new V(3, 4.85f), new V(3, 7), new V(-4.75f, 7),
            new V(-4.75f, 4.6f), new V(-6, 4.6f), new V(-6, 2.7333333f),
            new V(-11.35f, 2.7333333f), new V(-11.35f, 5.55f), new V(-13, 5.55f));

        static readonly IReadOnlyList<RoomFootprint.Boundary> foundryRegulationNorthBoundary =
            Array.AsReadOnly(foundryRegulationNorthFootprint.Perimeter
                .Where(edge => edge.Start.y > 0 && edge.End.y > 0).ToArray());

        static readonly RoomFootprint foundryMainNorthFootprint = new RoomFootprint(new V(-11, 0),
            new V(-13, -7), new V(13, -7), new V(13, 5.65f),
            new V(11.48f, 5.65f), new V(11.48f, 4.65f), new V(10.62f, 4.65f),
            new V(10.62f, 2.7333333f), new V(7.7f, 2.7333333f), new V(7.7f, 4.25f),
            new V(6.35f, 4.25f), new V(6.35f, 7), new V(2, 7), new V(2, 6.35f),
            new V(-4.75f, 6.35f), new V(-4.75f, 4.35f), new V(-6.25f, 4.35f),
            new V(-6.25f, 2.7333333f), new V(-11.25f, 2.7333333f),
            new V(-11.25f, 5.65f), new V(-13, 5.65f));

        static readonly IReadOnlyList<RoomFootprint.Boundary> foundryMainNorthBoundary =
            Array.AsReadOnly(foundryMainNorthFootprint.Perimeter
                .Where(edge => edge.Start.y > 0 && edge.End.y > 0).ToArray());

        // RENACER. Sólo el frente norte de estas placas, sin sustituir laterales ni sur.
        static IReadOnlyList<RoomFootprint.Boundary> Front(float half, float bottom, params V[] top)
        {
            var outline = new[] { new V(-half, bottom), new V(half, bottom) }.Concat(top).ToArray();
            var floor = new RoomFootprint(V.zero, outline);
            return Array.AsReadOnly(floor.Perimeter.Where(e => e.Start.y > 0 && e.End.y > 0).ToArray());
        }

        static readonly IReadOnlyList<RoomFootprint.Boundary> BankFacade = Front(9.5f, -4.5f,
            new V(9.5f, 2.82f), new V(6.72f, 2.82f), new V(6.72f, 4.5f),
            new V(4.3f, 4.5f), new V(4.3f, 2.82f), new V(0.94f, 2.82f),
            new V(0.94f, 3.3f), new V(-0.94f, 3.3f), new V(-0.94f, 2.82f),
            new V(-9.5f, 2.82f));
        static readonly IReadOnlyList<RoomFootprint.Boundary> EncounterFacade = Front(9.5f, -4.5f,
            new V(9.5f, 1.86f), new V(-9.5f, 1.86f));
        static readonly IReadOnlyList<RoomFootprint.Boundary> RegulatorFacade = Front(9.5f, -4.5f,
            new V(9.5f, 2.69f), new V(2.4f, 2.69f), new V(2.4f, 4.5f),
            new V(-1.96f, 4.5f), new V(-1.96f, 2.69f), new V(-9.5f, 2.69f));
        static readonly IReadOnlyList<RoomFootprint.Boundary> CanalFacade = Front(13, -7,
            new V(13f, 4.02f), new V(12.03f, 4.02f), new V(12.03f, 3.22f),
            new V(-9.88f, 3.22f), new V(-9.88f, 4.02f), new V(-13f, 4.02f));
        static readonly IReadOnlyList<RoomFootprint.Boundary> HeadFacade = Front(13, -7,
            new V(13f, 4.44f), new V(-13f, 4.44f));
        static readonly IReadOnlyList<RoomFootprint.Boundary> EchoWorkshopFacade = Front(13, -7,
            new V(13f, 4.12f), new V(-13f, 4.12f));
        static readonly IReadOnlyList<RoomFootprint.Boundary> FirstDeliveryAntechamberFacade = Front(13, -7,
            new V(13f, 3.42f), new V(-5.98f, 3.42f), new V(-5.98f, 5.93f),
            new V(-8.98f, 5.93f), new V(-8.98f, 3.42f), new V(-13f, 3.42f));

        public static IReadOnlyList<RoomFootprint.Boundary> PaintedArchiveNorthBoundary(string room) => room switch
        {
            StableIds.Bank => BankFacade,
            StableIds.Encounter => EncounterFacade,
            Regulator => RegulatorFacade,
            Canal => CanalFacade,
            Head => HeadFacade,
            EchoWorkshop => EchoWorkshopFacade,
            FirstDeliveryAntechamber => FirstDeliveryAntechamberFacade,
            FirstDeliveryHall => FirstDeliveryNorthBoundary,
            DispatchWalk => dispatchWalkNorthBoundary,
            DispatchDock => dispatchDockNorthBoundary,
            ReturnWorkshop => returnWorkshopNorthBoundary,
            ReturnSluice => returnSluiceNorthBoundary,
            FoundryEntry => foundryEntryNorthBoundary,
            FoundryStore => foundryStoreNorthBoundary,
            FoundryPressure => foundryPressureNorthBoundary,
            FoundryOvens => foundryOvensNorthBoundary,
            FoundryRegulation => foundryRegulationNorthBoundary,
            FoundryMain => foundryMainNorthBoundary,
            _ => null
        };

        static readonly RoomFootprint distributionFootprint = new RoomFootprint(new V(-6, -4.94f),
            new V(-10, -7), new V(-1.5f, -7), new V(-1.5f, -3.5f), new V(13, -3.5f),
            new V(13, 3.18f), new V(9.9f, 3.18f), new V(9.9f, 2.35f), new V(7.9f, 2.35f),
            new V(7.9f, 2.85f), new V(4.05f, 2.85f), new V(4.05f, 2.55f), new V(.5f, 2.55f),
            new V(.5f, -.52f), new V(-1.5f, -.52f), new V(-1.5f, 2.18f), new V(-3.15f, 2.18f),
            new V(-3.15f, 3.92f), new V(-4.58f, 3.92f), new V(-4.58f, 7), new V(-7.42f, 7),
            new V(-7.42f, 3.78f), new V(-10, 3.78f));

        public static RoomFootprint ArchiveFootprint(string room) => room switch
        {
            EchoDepot => readingChamberFootprint,
            DistributionRoom => distributionFootprint,
            _ => null
        };
    }
}
