using System;

namespace NoSpark.Renacimiento
{
    public sealed partial class SaveData
    {
        public bool PathsMainClear=>WorldGraph.Has(ClearedSpaces,WorldGraph.PathsBoss);
        public bool PathsPlantsSafe=>WorldGraph.Has(Restorations,WorldGraph.PathsPlantStock);
        public bool PathsSecretRead=>WorldGraph.Has(Restorations,WorldGraph.PathsCartography);
        public bool PathsShortcutOpen=>WorldGraph.Has(Restorations,WorldGraph.PathsShortcut);
        internal bool ContainsPathsProgress=>WorldGraph.PathsSpace(Checkpoint)||WorldGraph.PathsSpace(Temporary.Space)||
            Array.Exists(DiscoveredSpaces,WorldGraph.PathsSpace)||Array.Exists(Restorations,WorldGraph.PathsFact);

        internal bool ValidPathsProgress()
        {
            if(!ContainsPathsProgress) return true;
            bool Seen(string id)=>WorldGraph.Has(DiscoveredSpaces,id);
            bool Clear(string id)=>WorldGraph.Has(ClearedSpaces,id);
            return ArchiveSnapshot&&CisternReopened&&Seen(WorldGraph.PathsJunction)&&
                (!WorldGraph.PathsSpace(Checkpoint)||Seen(Checkpoint))&&
                (!WorldGraph.PathsSpace(Temporary.Space)||Seen(Temporary.Space))&&
                Array.TrueForAll(ClearedSpaces,id=>!WorldGraph.PathsSpace(id)||Seen(id))&&
                (!Seen(WorldGraph.PathsEntry)||Seen(WorldGraph.PathsMarks))&&
                (!Seen(WorldGraph.PathsRun)||Clear(WorldGraph.PathsEntry))&&
                (!Seen(WorldGraph.PathsBoss)||Clear(WorldGraph.PathsRun))&&
                (!Seen(WorldGraph.PathsOverlook)||PathsMainClear)&&
                (!Seen(WorldGraph.PathsGlass)||Seen(WorldGraph.PathsOrchard))&&
                (!Seen(WorldGraph.PathsSeedroom)||Seen(WorldGraph.PathsOrchard))&&
                (!PathsPlantsSafe||Clear(WorldGraph.PathsSeedroom))&&
                (!Seen(WorldGraph.PathsTerrace)||PathsPlantsSafe)&&
                (!(PathsShortcutOpen||PathsSecretRead)||Seen(WorldGraph.PathsGlass));
        }
    }

    public sealed partial class GameSession
    {
        public bool PathsEdition { get; }
        public bool InPathsRegion=>PathsEdition&&WorldGraph.PathsSpace(State.Temporary.Space);
        public static readonly V PathsTeo=new(-4.4f,2.1f),PathsMara=new(-3.8f,2.3f),
            PathsPrint=new(3.1f,2.7f),PathsLatch=new(-.8f,4.22f),PathsCrank=new(-6.85f,-1.55f),
            PathsTray=new(8.45f,1.0f),PathsJun=new(4.6f,2.1f),PathsOffer=new(-7.5f,1.30f);

        bool PathsRouteOpen(Connection edge)=>PathsEdition&&(edge.RequiredRoute switch
        {
            WorldGraph.PathsAccess=>State.CisternReopened,
            WorldGraph.PathsShortcutGate=>State.PathsShortcutOpen,
            WorldGraph.PathsQuarryGate=>State.PathsMainClear,
            WorldGraph.PathsGardenGate=>State.PathsPlantsSafe,
            _=>true
        });

        public bool PathsRetreat(Connection edge)=>PathsEdition&&edge!=null&&edge.Id is
            "mojones.banco.mojonera" or "mojones.cortes.banco" or "mojones.deslinde.cortes" or "mojones.semillero.huertos";

        enum PathsAction { None, Teo, Mara, Print, Postern, Shutters, Seed, Jun }

        PathsAction NearbyPathsAction()
        {
            if(!PathsEdition) return PathsAction.None;
            bool Near(V point)=>V.Distance(Combat.Player.Position,point)<1.10f;
            return State.Temporary.Space switch
            {
                WorldGraph.PathsMarks when Near(PathsTeo)=>PathsAction.Teo,
                WorldGraph.PathsOrchard when Near(PathsMara)=>PathsAction.Mara,
                WorldGraph.PathsGlass when Near(PathsPrint)=>PathsAction.Print,
                WorldGraph.PathsGlass when Near(PathsLatch)&&!State.PathsShortcutOpen=>PathsAction.Postern,
                WorldGraph.PathsSeedroom when Near(PathsCrank)=>PathsAction.Shutters,
                WorldGraph.PathsSeedroom when Combat.Completed&&!State.PathsPlantsSafe&&Near(PathsTray)=>PathsAction.Seed,
                WorldGraph.Grafts when State.PathsPlantsSafe&&Near(PathsJun)=>PathsAction.Jun,
                _=>PathsAction.None
            };
        }

        public string PathsInteractionLabel=>NearbyPathsAction() switch
        {
            PathsAction.Teo=>"E / X · hablar con Teo",
            PathsAction.Mara=>"E / X · hablar con Mara",
            PathsAction.Print=>"E / X · leer el calco bajo el vidrio",
            PathsAction.Postern=>"E / X · levantar el postigo",
            PathsAction.Shutters=>Combat.SeedNorthClosed?"E / X · abrir la contraventana norte":"E / X · abrir la contraventana sur",
            PathsAction.Seed=>"E / X · liberar la bandeja de plantones",
            PathsAction.Jun=>"E / X · leer la bandeja de Mara",
            _=>null
        };

        bool TryPathsInteraction(out bool result)
        {
            result=true;
            switch(NearbyPathsAction())
            {
                case PathsAction.Teo:
                    Emit("paths.talk",State.PathsMainClear?
                        "Teo: La Cornisa vuelve a tener paso. Dejé una piedra sin pulir para que las botas agarren.":
                        "Teo: Los mojones marcan dónde sí pasa un carro. El Caballete sigue tirando líneas. Si carga, arrímalo a un tope y cambia de lado.");
                    return true;
                case PathsAction.Mara:
                    Emit("paths.talk",State.PathsPlantsSafe?
                        "Mara: Jun aceptó los injertos de la ladera baja. Los que arraiguen aquí tendrán etiqueta propia.":
                        "Mara: Encontré brotes entre los vidrios. El peine del semillero los sigue cribando. La palanca deja aire por el lado que abre.");
                    return true;
                case PathsAction.Print:
                    if(!State.PathsSecretRead) result=CommitPathsFact(WorldGraph.PathsCartography,"paths.secret");
                    else Emit("paths.talk","Un calco de los mojones une la Galería y la mesa de Teo. La manija del muro norte abre desde aquí.");
                    return true;
                case PathsAction.Postern:
                    result=CommitPathsFact(WorldGraph.PathsShortcut,"paths.shortcut");
                    return true;
                case PathsAction.Shutters:
                    Combat.ToggleSeedShutter();
                    return true;
                case PathsAction.Seed:
                    result=CommitPathsFact(WorldGraph.PathsPlantStock,"paths.plants");
                    return true;
                case PathsAction.Jun:
                    Emit("paths.talk","Jun: Mara me dejó los que aguantan la sombra. Voy a probarlos al pie del muro del Vivero.");
                    return true;
                default:
                    result=false;
                    return false;
            }
        }

        bool CommitPathsFact(string id,string kind)
        {
            var next=State.Copy();
            next.Restorations=WorldGraph.Add(next.Restorations,id);
            next.Temporary.Integrity=Combat.Integrity.Value;
            if(!Commit(next)) return false;
            Emit(kind,id);
            return true;
        }

        string PathsObjective()=>!PathsEdition?null:State.Temporary.Space switch
        {
            WorldGraph.CisternRefuge when State.CisternReopened=>"El reparto cruza los mojones. Noreste · Cruce de los Mojones.",
            WorldGraph.PathsJunction=>"Norte · Cantera del Umbral. Este · Huertos de la Hondonada. Puedes recorrerlos en cualquier orden.",
            WorldGraph.PathsMarks when State.PathsMainClear=>"Teo repone las marcas. Este · Banco de cal y paso por la Cornisa.",
            WorldGraph.PathsMarks=>"Teo levanta los mojones. Este · Cantera. Sur · postigo de la Galería.",
            WorldGraph.PathsEntry when ClosingEdition && Combat.Completed=>"Banco de cal despejado. Este · Cortes.",
            WorldGraph.PathsEntry=>"Despeja el Banco de cal. Los tajos del Tizador tienen dirección fija.",
            WorldGraph.PathsRun when ClosingEdition && Combat.Completed=>"El corredor está despejado. Este · Sala de deslinde.",
            WorldGraph.PathsRun=>"Cruza entre cortes. Si el Pesero planta el contrapeso, sal de su arco.",
            WorldGraph.PathsBoss when State.PathsMainClear=>"Este · Cornisa. La senda de piedra vuelve al Mirador de las cuerdas.",
            WorldGraph.PathsBoss=>"Dispara en movimiento. Cuando el Caballete baje el bastidor, deja que la carga encuentre un tope.",
            WorldGraph.PathsOverlook=>"Este · Mirador de las cuerdas. Oeste · Sala de deslinde.",
            WorldGraph.PathsOrchard when State.PathsPlantsSafe=>"Los plantones volvieron. Sur · Terraza y retorno a Injertos. Este · Galería.",
            WorldGraph.PathsOrchard=>"Mara trabaja junto al banco. Norte · Semillero opcional. Este · Galería de las lucernas.",
            WorldGraph.PathsGlass=>"El vidrio protege un calco. Norte · postigo hacia Teo.",
            WorldGraph.PathsSeedroom when State.PathsPlantsSafe=>"Este · Terraza de plantones y retorno a Injertos.",
            WorldGraph.PathsSeedroom when Combat.Completed=>"Libera la bandeja en la mesa del este.",
            WorldGraph.PathsSeedroom=>Combat.SeedNorthClosed?
                "Sur abierto. La contraventana norte corta el paso y las semillas.":
                "Norte abierto. La contraventana sur corta el paso y las semillas.",
            WorldGraph.PathsTerrace=>"Este · Injertos. Norte · Huertos. Los primeros plantones ya tienen etiqueta.",
            _=>null
        };

        string PathsDestination()=>!PathsEdition?null:State.Temporary.Space switch
        {
            WorldGraph.CisternRefuge when State.CisternReopened&&!WorldGraph.Has(State.DiscoveredSpaces,WorldGraph.PathsJunction)=>WorldGraph.PathsJunction,
            WorldGraph.PathsMarks=>WorldGraph.PathsEntry,
            WorldGraph.PathsEntry when Combat.Completed=>WorldGraph.PathsRun,
            WorldGraph.PathsRun when Combat.Completed=>WorldGraph.PathsBoss,
            WorldGraph.PathsBoss when State.PathsMainClear=>WorldGraph.PathsOverlook,
            WorldGraph.PathsOverlook=>WorldGraph.WindLookout,
            WorldGraph.PathsSeedroom when State.PathsPlantsSafe=>WorldGraph.PathsTerrace,
            WorldGraph.PathsTerrace=>WorldGraph.Grafts,
            _=>null
        };
    }
}
