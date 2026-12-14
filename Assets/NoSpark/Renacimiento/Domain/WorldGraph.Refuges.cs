using System;
using System.Linq;

namespace NoSpark.Renacimiento
{
    public static partial class WorldGraph
    {
        const string RefugePrefix = "world.trama.refugios.";
        public const string RefugeSewing = RefugePrefix + "costurero", RefugeLaundry = RefugePrefix + "tendedero",
            RefugeShade = RefugePrefix + "umbraculo", RefugeGarden = RefugePrefix + "huerto",
            RefugeKeys = RefugePrefix + "llaves", RefugeSluice = RefugePrefix + "esclusa",
            RefugeSignal = RefugePrefix + "caseta", RefugeBridge = RefugePrefix + "pasarela";

        public const string RefugeNames = "world.discover.refugios.nombres", RefugeMarks = "world.discover.refugios.marcas",
            RefugeSeeds = "world.service.refugios.semillas", RefugeWater = "world.service.refugios.turno",
            RefugeSignalReady = "world.service.refugios.senal";
        public const string RefugeEntry = "refugios.relevos", RefugeGardenEntry = "refugios.copia",
            RefugeSewingExit = "refugios.lista", RefugeGardenExit = "refugios.semillas",
            RefugeSluiceExit = "refugios.turno", RefugeBridgeExit = "refugios.senal";

        static readonly SpaceDefinition[] refugeSpaces =
        {
            new(RefugeSewing, "Costurero de las camas"),
            new(RefugeLaundry, "Tendedero del relevo"),
            new(RefugeShade, "Umbráculo de Mara"),
            new(RefugeGarden, "Huerto de los umbrales"),
            new(RefugeKeys, "Cámara de las llaves"),
            new(RefugeSluice, "Esclusa de Cal", true),
            new(RefugeSignal, "Caseta del viento"),
            new(RefugeBridge, "Pasarela de las cuerdas", true)
        };

        static readonly RoomFootprint[] refugeFootprints =
        {
            AtrioFoot(8.3f, 8.7f, 4.2f, 4.8f, 3.8f),
            AtrioFoot(9.6f, 9.2f, 4.7f, 4.9f, 4.7f),
            AtrioFoot(9.6f, 8.7f, 4.9f, 5.1f, 4.2f),
            AtrioFoot(10.2f, 9.2f, 4.4f, 5.2f, 4.7f),
            AtrioFoot(8.5f, 9.5f, 4.5f, 4.9f, 3.9f),
            AtrioFoot(11.5f, 11.7f, 5.6f, 5.4f, 5.8f),
            AtrioFoot(8.1f, 8.8f, 4.2f, 4.6f, 3.6f),
            AtrioFoot(12.2f, 12.0f, 5.35f, 4.8f, 5.5f)
        };

        public static int RefugeIndex(string room) => Array.FindIndex(refugeSpaces, space => space.Id == room);
        static SpaceDefinition RefugeDefinition(string room)
        {
            int index = RefugeIndex(room);
            return index < 0 ? null : refugeSpaces[index];
        }
        public static bool RefugeSpace(string room) => RefugeIndex(room) >= 0;
        public static RoomFootprint RefugeFootprint(string room)
        {
            int index = RefugeIndex(room);
            return index < 0 ? null : refugeFootprints[index];
        }

        public static bool RefugeFact(string id) =>
            id is RefugeNames or RefugeMarks or RefugeSeeds or RefugeWater or RefugeSignalReady;

        static readonly Box[] refugeSluiceCover =
        {
            new(new V(-2.6f, 1.8f), new V(2.6f, 1.35f)),
            new(new V(2.3f, -1.85f), new V(2.9f, 1.45f)),
            new(new V(6.25f, 2.5f), new V(1.1f, 1.9f))
        };
        static readonly Box[] refugeBridgeCover =
        {
            new(new V(-2.4f, -2.2f), new V(3.1f, 1.1f)),
            new(new V(.6f, 1.8f), new V(1.1f, 2.5f)),
            new(new V(4.3f, -1.0f), new V(1.2f, 2.5f))
        };

        public static ReadOnlySpan<Box> RefugeCover(string room) => room switch
        {
            RefugeSluice => refugeSluiceCover,
            RefugeBridge => refugeBridgeCover,
            _ => Array.Empty<Box>()
        };

        static Connection RefugeLink(string id, string from, string to, float x, float y, string gate = "") =>
            new("refugios." + id, from, to, new V(x, y), gate,
                RefugeFootprint(from) ?? AtrioFootprint(from) ?? PathsFootprint(from) ??
                CisternFootprint(from) ?? WindFootprint(from));

        static readonly Lazy<Connection[]> refugeLinks = new(() => new[]
        {
            RefugeLink("portico.costurero", AtrioPorch, RefugeSewing, 0, 5.24f, RefugeEntry),
            RefugeLink("costurero.portico", RefugeSewing, AtrioPorch, -7.54f, 0),
            RefugeLink("costurero.tendedero", RefugeSewing, RefugeLaundry, 7.94f, 0),
            RefugeLink("tendedero.costurero", RefugeLaundry, RefugeSewing, -8.84f, 0),
            RefugeLink("tendedero.alto", RefugeLaundry, AtrioUpper, 8.44f, 0, RefugeSewingExit),
            RefugeLink("alto.tendedero", AtrioUpper, RefugeLaundry, -1.3f, 5.04f, RefugeSewingExit),

            RefugeLink("huertos.sombra", PathsOrchard, RefugeShade, -3.1f, -4.94f, RefugeGardenEntry),
            RefugeLink("sombra.huertos", RefugeShade, PathsOrchard, -8.84f, 0),
            RefugeLink("sombra.huerto", RefugeShade, RefugeGarden, 7.94f, 0),
            RefugeLink("huerto.sombra", RefugeGarden, RefugeShade, -9.44f, 0),
            RefugeLink("huerto.mesa", RefugeGarden, AtrioTable, 8.44f, 0, RefugeGardenExit),
            RefugeLink("mesa.huerto", AtrioTable, RefugeGarden, 1.4f, 4.89f, RefugeGardenExit),

            RefugeLink("secadero.llaves", CisternDrying, RefugeKeys, .4f, 3.94f, RefugeEntry),
            RefugeLink("llaves.secadero", RefugeKeys, CisternDrying, -7.74f, 0),
            RefugeLink("llaves.esclusa", RefugeKeys, RefugeSluice, 8.74f, 0),
            RefugeLink("esclusa.llaves", RefugeSluice, RefugeKeys, -10.74f, 0),
            RefugeLink("esclusa.retorno", RefugeSluice, CisternGallery, 10.94f, 0, RefugeSluiceExit),
            RefugeLink("retorno.esclusa", CisternGallery, RefugeSluice, 0, 3.94f, RefugeSluiceExit),

            RefugeLink("mirador.caseta", WindLookout, RefugeSignal, 1.3f, 4.64f, RefugeEntry),
            RefugeLink("caseta.mirador", RefugeSignal, WindLookout, -7.34f, 0),
            RefugeLink("caseta.pasarela", RefugeSignal, RefugeBridge, 8.04f, 0),
            RefugeLink("pasarela.caseta", RefugeBridge, RefugeSignal, -11.44f, 0),
            RefugeLink("pasarela.alto", RefugeBridge, AtrioUpper, 11.24f, 0, RefugeBridgeExit),
            RefugeLink("alto.pasarela", AtrioUpper, RefugeBridge, -1.3f, -4.74f, RefugeBridgeExit)
        });

        public static bool RefugeEdge(Connection edge) =>
            edge != null && (RefugeSpace(edge.From) || RefugeSpace(edge.To));

        static SpaceDefinition[] refugeCampaign;
        static Connection[] refugeRoutes;
        public static SpaceDefinition[] RefugeCampaignSpaces =>
            refugeCampaign ??= AtrioCampaignSpaces.Concat(refugeSpaces).ToArray();
        public static Connection[] RefugeCampaignConnections =>
            refugeRoutes ??= AtrioCampaignConnections.Concat(refugeLinks.Value).ToArray();

        public static bool ValidateRefugeCampaign() => ValidateAtrioCampaign() &&
            SetValid(RefugeCampaignSpaces.Select(s => s.Id).ToArray(), id => Find(id) != null) &&
            SetValid(RefugeCampaignConnections.Select(e => e.Id).ToArray(), id => !string.IsNullOrWhiteSpace(id)) &&
            refugeLinks.Value.All(e => Find(e.From) != null && Find(e.To) != null &&
                e.Inward.sqrMagnitude > 0 && refugeLinks.Value.Any(pair => pair.To == e.From && pair.From == e.To) &&
                RefugeCampaignConnections.All(other => other == e || other.From != e.From ||
                    V.Distance(e.Door, other.Door) >= 2 * GameSession.DoorUseRadius));
    }
}
