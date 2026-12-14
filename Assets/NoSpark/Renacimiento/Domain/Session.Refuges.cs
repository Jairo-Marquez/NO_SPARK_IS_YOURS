using System;
using System.Linq;

namespace NoSpark.Renacimiento
{
    public sealed partial class SaveData
    {
        public bool RefugeListReady => HasRefugeFact(WorldGraph.RefugeNames) || HasRefugeFact(WorldGraph.RefugeMarks);
        public bool HasRefugeFact(string id) => WorldGraph.Has(Restorations, id);

        internal bool ContainsRefugeProgress => WorldGraph.RefugeSpace(Checkpoint) ||
            WorldGraph.RefugeSpace(Temporary.Space) || Array.Exists(DiscoveredSpaces, WorldGraph.RefugeSpace) ||
            Array.Exists(Restorations, WorldGraph.RefugeFact);

        internal bool ValidRefugeProgress()
        {
            if (!ContainsRefugeProgress) return true;

            bool Seen(string id) => WorldGraph.Has(DiscoveredSpaces, id);
            bool Won(string id) => WorldGraph.Has(ClearedSpaces, id);
            bool Requires(string room, string access) => !Seen(room) || Seen(access);

            return AtrioReunited &&
                (!WorldGraph.RefugeSpace(Checkpoint) || Seen(Checkpoint)) &&
                (!WorldGraph.RefugeSpace(Temporary.Space) || Seen(Temporary.Space)) &&
                ClearedSpaces.All(id => !WorldGraph.RefugeSpace(id) || Seen(id)) &&
                !(HasRefugeFact(WorldGraph.RefugeNames) && HasRefugeFact(WorldGraph.RefugeMarks)) &&
                Requires(WorldGraph.RefugeSewing, WorldGraph.AtrioPorch) &&
                Requires(WorldGraph.RefugeLaundry, WorldGraph.RefugeSewing) &&
                Requires(WorldGraph.RefugeShade, WorldGraph.PathsOrchard) &&
                Requires(WorldGraph.RefugeGarden, WorldGraph.RefugeShade) &&
                Requires(WorldGraph.RefugeKeys, WorldGraph.CisternDrying) &&
                Requires(WorldGraph.RefugeSluice, WorldGraph.RefugeKeys) &&
                Requires(WorldGraph.RefugeSignal, WorldGraph.WindLookout) &&
                Requires(WorldGraph.RefugeBridge, WorldGraph.RefugeSignal) &&
                (!Seen(WorldGraph.RefugeShade) || AtrioMaraInformed) &&
                (!RefugeListReady || Seen(WorldGraph.RefugeSewing)) &&
                (!HasRefugeFact(WorldGraph.RefugeSeeds) || Seen(WorldGraph.RefugeGarden)) &&
                (!HasRefugeFact(WorldGraph.RefugeWater) || Won(WorldGraph.RefugeSluice)) &&
                (!HasRefugeFact(WorldGraph.RefugeSignalReady) || Won(WorldGraph.RefugeBridge));
        }
    }

    public sealed partial class GameSession
    {
        public bool RefugeEdition { get; }
        public bool InRefuge => RefugeEdition && WorldGraph.RefugeSpace(State.Temporary.Space);

        public static readonly V RefugeBedMarks = new(-2.75f, 1.85f), RefugeBedNames = new(2.75f, 1.85f),
            RefugeMara = new(1.7f, 2.15f), RefugePlant = new(2.15f, 1.9f), RefugeIvo = new(1.9f, 2.15f),
            RefugeWheel = new(8.0f, 2.15f), RefugeLua = new(1.6f, 2.0f), RefugePennant = new(8.05f, 2.2f),
            RefugeArrivalNotice = new(-4.75f, 1.9f);

        bool RefugeRouteOpen(Connection edge) => RefugeEdition && State.AtrioReunited && (edge.RequiredRoute switch
        {
            WorldGraph.RefugeGardenEntry => State.AtrioMaraInformed,
            WorldGraph.RefugeSewingExit => State.RefugeListReady,
            WorldGraph.RefugeGardenExit => State.HasRefugeFact(WorldGraph.RefugeSeeds),
            WorldGraph.RefugeSluiceExit => State.HasRefugeFact(WorldGraph.RefugeWater),
            WorldGraph.RefugeBridgeExit => State.HasRefugeFact(WorldGraph.RefugeSignalReady),
            _ => true
        });

        public bool RefugeRetreat(Connection edge) => RefugeEdition && edge?.Id is
            ("refugios.esclusa.llaves" or "refugios.pasarela.caseta");

        public (V position, string label) RefugeAction
        {
            get
            {
                if (!InRefuge) return default;
                return State.Temporary.Space switch
                {
                    WorldGraph.RefugeSewing when !State.RefugeListReady => (RefugeBedMarks, "Habla con Nerea · registro de plazas"),
                    WorldGraph.RefugeGarden when !State.HasRefugeFact(WorldGraph.RefugeSeeds) => (RefugePlant, "Abre el bancal de semillas"),
                    WorldGraph.RefugeSluice when Combat.Completed && !State.HasRefugeFact(WorldGraph.RefugeWater) =>
                        (RefugeWheel, "Fija el turno de agua"),
                    WorldGraph.RefugeBridge when Combat.Completed && !State.HasRefugeFact(WorldGraph.RefugeSignalReady) =>
                        (RefugePennant, "Iza la señal de relevo"),
                    _ => default
                };
            }
        }

        (string label, string fact, string line) NearbyRefugeInteraction()
        {
            if (!RefugeEdition || !State.AtrioReunited) return default;
            bool Close(V point) => V.Distance(Combat.Player.Position, point) < 1.10f;
            return State.Temporary.Space switch
            {
                WorldGraph.RefugeSewing when Close(RefugeBedMarks) => State.RefugeListReady ?
                    ("hablar con Nerea", null, "Nerea: Ahora las camas tienen un turno, incluso cuando falta quien lo explique.") :
                    ("publicar las plazas sin nombres", WorldGraph.RefugeMarks,
                    "Nerea: Cuelgo cuántas camas quedan. Elba guarda los nombres para quien venga a preguntar."),
                WorldGraph.RefugeSewing when Close(RefugeBedNames) => State.RefugeListReady ?
                    ("hablar con Elba", null, "Elba: Cualquiera puede consultar el cuaderno conmigo. La primera página ya tiene fecha.") :
                    ("publicar los nombres de quienes dieron permiso", WorldGraph.RefugeNames,
                    "Elba: Pondré los nombres de quienes lo pidieron. Para el resto basta el número. Nerea ya prepara las camas."),
                WorldGraph.RefugeShade when Close(RefugeMara) =>
                    ("hablar con Mara", null, "Mara: En la copia de Elba llaman a este bancal «el del umbral». Cada familia dejó aquí una hilera para quien llegara después."),
                WorldGraph.RefugeGarden when Close(RefugePlant) =>
                    ("abrir el bancal de semillas", WorldGraph.RefugeSeeds,
                    "La etiqueta de Mara dice «una hilera para la casa, dos para el camino». El paso de la Mesa queda abierto."),
                WorldGraph.RefugeKeys when Close(RefugeIvo) =>
                    ("hablar con Ivo", null, "Ivo: Guardé esta llave cuando dejaron de venir los cántaros. Hay dos carriles en la esclusa. Si te tiran desde uno, busca una pilastra."),
                WorldGraph.RefugeSluice when Combat.Completed && Close(RefugeWheel) =>
                    ((State.HasRefugeFact(WorldGraph.RefugeWater) ? "consultar el turno de agua" : "fijar el turno de agua"), WorldGraph.RefugeWater,
                    "El indicador se fija en reparto. Los cántaros pueden ir del Secadero a la Galería sin volver al Rebosadero."),
                WorldGraph.RefugeSignal when Close(RefugeLua) =>
                    ("hablar con Lúa", null, "Lúa: Nilo puede leer mi paño desde el Alto. En la pasarela, primero aparta al que sale por debajo. Luego habrá sitio para levantar el brazo."),
                WorldGraph.RefugeBridge when Combat.Completed && Close(RefugePennant) =>
                    ((State.HasRefugeFact(WorldGraph.RefugeSignalReady) ? "comprobar la señal de relevo" : "izar la señal de relevo"), WorldGraph.RefugeSignalReady,
                    "El paño queda arriba. Brais responde desde el Paso Alto. Ahora las dos cuadrillas saben cuándo cruzar."),
                WorldGraph.AtrioUpper when State.RefugeListReady && Close(RefugeArrivalNotice) =>
                    ("leer el aviso de Nerea", null, State.HasRefugeFact(WorldGraph.RefugeNames) ?
                    "El cartel reúne las plazas libres y los nombres de quienes pidieron que los buscaran." :
                    "El cartel anuncia plazas libres. Los nombres siguen en el cuaderno de Elba."),
                WorldGraph.AtrioTable when State.HasRefugeFact(WorldGraph.RefugeSeeds) && Close(RefugeArrivalNotice) =>
                    ("leer la nota de Mara", null, "Mara dejó al lado de los sobres la primera hilera. Elba anota a qué refugio irá cada plantón."),
                WorldGraph.CisternGallery when State.HasRefugeFact(WorldGraph.RefugeWater) && Close(RefugeArrivalNotice) =>
                    ("leer el turno de Ada", null, "Ada dejó dos cántaros para la primera ronda. La siguiente cuadrilla los recoge con el alba."),
                WorldGraph.WindLookout when State.HasRefugeFact(WorldGraph.RefugeSignalReady) && Close(RefugeArrivalNotice) =>
                    ("leer el aviso de Nilo", null, "Nilo marcó la respuesta del Atrio. De madrugada el paño debe quedar arriba hasta que llegue el relevo."),
                _ => default
            };
        }

        public string RefugeInteractionLabel => NearbyRefugeInteraction().label is string label ? "E / X · " + label : null;

        bool RefugeInteract(out bool result)
        {
            var (label, fact, line) = NearbyRefugeInteraction();
            if (label == null)
            {
                result = false;
                return false;
            }
            if (fact != null && !State.HasRefugeFact(fact))
            {
                var next = State.Copy();
                next.Restorations = WorldGraph.Add(next.Restorations, fact);
                next.Temporary.Integrity = Combat.Integrity.Value;
                if (!Commit(next))
                {
                    result = false;
                    return true;
                }
                Emit("refugios.confirmado", fact);
            }
            Emit("refugios.dialogo", line);
            result = true;
            return true;
        }

        string RefugeObjective() => !InRefuge ? null : State.Temporary.Space switch
        {
            WorldGraph.RefugeSewing when !State.RefugeListReady =>
                "Nerea · plazas sin nombres. Elba · solo nombres autorizados. Puedes seguir por el este.",
            WorldGraph.RefugeSewing => "Este · Tendedero del relevo. Oeste · Pórtico.",
            WorldGraph.RefugeLaundry => "Este · Paso Alto. El registro de camas se acuerda en el Costurero.",
            WorldGraph.RefugeShade => "Habla con Mara junto a los tiestos. Este · Huerto de los umbrales.",
            WorldGraph.RefugeGarden => "Revisa el bancal del umbral. La puerta este lleva a la Mesa de Relevo.",
            WorldGraph.RefugeKeys => "Ivo conoce los dos carriles. Este · Esclusa de Cal. Oeste · Secadero.",
            WorldGraph.RefugeSluice when State.HasRefugeFact(WorldGraph.RefugeWater) =>
                "Turno de agua confirmado. Este · Galería de retorno.",
            WorldGraph.RefugeSluice when Combat.Completed => "Acciona la rueda junto a la salida este para confirmar el reparto.",
            WorldGraph.RefugeSluice => "Cruza de pilastra a pilastra. Un guardacuerda cubre el centro y otro el fondo.",
            WorldGraph.RefugeSignal => "Habla con Lúa. Este · Pasarela de las cuerdas. Oeste · Mirador.",
            WorldGraph.RefugeBridge when State.HasRefugeFact(WorldGraph.RefugeSignalReady) =>
                "Señal de relevo izada. Este · Paso Alto.",
            WorldGraph.RefugeBridge when Combat.Completed => "Iza el paño en el extremo este. Brais verá la señal desde el Paso Alto.",
            WorldGraph.RefugeBridge => "Los asentadores avanzan por distintos carriles. Puedes retroceder a la Caseta.",
            _ => null
        };

        string RefugeDestination() => !InRefuge ? null : State.Temporary.Space switch
        {
            WorldGraph.RefugeSewing => WorldGraph.RefugeLaundry,
            WorldGraph.RefugeLaundry => State.RefugeListReady ? WorldGraph.AtrioUpper : WorldGraph.RefugeSewing,
            WorldGraph.RefugeShade => WorldGraph.RefugeGarden,
            WorldGraph.RefugeGarden when State.HasRefugeFact(WorldGraph.RefugeSeeds) => WorldGraph.AtrioTable,
            WorldGraph.RefugeKeys => WorldGraph.RefugeSluice,
            WorldGraph.RefugeSluice when State.HasRefugeFact(WorldGraph.RefugeWater) => WorldGraph.CisternGallery,
            WorldGraph.RefugeSignal => WorldGraph.RefugeBridge,
            WorldGraph.RefugeBridge when State.HasRefugeFact(WorldGraph.RefugeSignalReady) => WorldGraph.AtrioUpper,
            _ => null
        };
    }
}
