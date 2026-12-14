using System;
using System.Linq;

namespace NoSpark.Renacimiento
{
    public sealed partial class SaveData
    {
        public bool AtrioArrivalRead=>WorldGraph.Has(Restorations,WorldGraph.AtrioArrivals);
        public bool AtrioReunited=>WorldGraph.Has(Restorations,WorldGraph.AtrioAgreement);
        public bool AtrioMatrixRecovered=>WorldGraph.Has(Restorations,WorldGraph.AtrioMatrix);
        public bool AtrioMaraInformed=>WorldGraph.Has(Restorations,WorldGraph.AtrioMaraCopy);
        internal bool ContainsAtrioProgress=>WorldGraph.AtrioSpace(Checkpoint)||WorldGraph.AtrioSpace(Temporary.Space)||
            Array.Exists(DiscoveredSpaces,WorldGraph.AtrioSpace)||Array.Exists(Restorations,WorldGraph.AtrioFact)||
            Temporary.Mampara||Temporary.Lastre||Temporary.PowerOffers?.Any(o=>o!=null&&o.Site>=ExpeditionOfferSite.AtrioTower)==true;

        internal bool ValidAtrioProgress()
        {
            if(!ContainsAtrioProgress)return true;
            bool Seen(string id)=>WorldGraph.Has(DiscoveredSpaces,id);
            bool Won(string id)=>WorldGraph.Has(ClearedSpaces,id);
            return VigiliaMapMarked&&(Seen(WorldGraph.AtrioBridge)||Seen(WorldGraph.AtrioWalk))&&
                (!WorldGraph.AtrioSpace(Checkpoint)||Seen(Checkpoint))&&
                (!WorldGraph.AtrioSpace(Temporary.Space)||Seen(Temporary.Space))&&
                ClearedSpaces.All(id=>!WorldGraph.AtrioSpace(id)||Seen(id))&&
                (!Seen(WorldGraph.AtrioPit)||Won(WorldGraph.AtrioGuides))&&
                (!Seen(WorldGraph.AtrioBoss)||Won(WorldGraph.AtrioPit))&&
                (!Seen(WorldGraph.AtrioSeals)||Won(WorldGraph.AtrioWells))&&
                (!AtrioArrivalRead||Seen(WorldGraph.AtrioTable))&&
                (!AtrioReunited||AtrioArrivalRead&&Won(WorldGraph.AtrioBoss))&&
                (!Seen(WorldGraph.AtrioUpper)||AtrioReunited)&&
                (!AtrioMatrixRecovered||Seen(WorldGraph.AtrioSeals))&&
                (!AtrioMaraInformed||AtrioMatrixRecovered&&Seen(WorldGraph.PathsOrchard))&&
                (!WorldGraph.Has(Restorations,WorldGraph.AtrioSiraReport)||AtrioReunited);
        }
    }

    public sealed partial class GameSession
    {
        public bool AtrioEdition {get;}
        public bool InAtrio=>AtrioEdition&&WorldGraph.AtrioSpace(State.Temporary.Space);
        public static readonly V AtrioNerea=new(-2.9f,2.65f), AtrioElba=new(-.7f,2.75f),
            AtrioLedger=new(3.35f,2.7f), AtrioBrais=new(1.15f,2.75f), AtrioFirstOffer=new(-6.7f,-2.4f),
            AtrioSecondOffer=new(-6.35f,-2.5f), AtrioMatrixDesk=new(3.6f,2.45f), AtrioBossRecord=new(6.2f,3.35f);

        bool AtrioRouteOpen(Connection edge)=>AtrioEdition&&(edge.RequiredRoute switch
        {
            WorldGraph.AtrioEntryGate=>State.VigiliaMapMarked,
            WorldGraph.AtrioUpperGate=>State.AtrioReunited,
            WorldGraph.AtrioOrchardGate=>State.AtrioMatrixRecovered,
            _=>true
        });

        public bool AtrioRetreat(Connection edge)=>AtrioEdition&&edge!=null&&edge.Id is
            "atriotorres.guias.torre" or "atriotorres.foso.guias" or "atriotorres.alzador.foso" or "atriotorres.pozos.portico";

        enum AtrioAction {None, Nerea, Elba, Llegadas, Brais, Relevos, Matriz, Mara, Sira}
        AtrioAction NearbyAtrioAction()
        {
            if(!AtrioEdition)return AtrioAction.None;
            bool Close(V point)=>V.Distance(Combat.Player.Position,point)<1.10f;
            return State.Temporary.Space switch
            {
                WorldGraph.AtrioPorch when Close(AtrioNerea)=>AtrioAction.Nerea,
                WorldGraph.AtrioTable when Close(AtrioElba)=>AtrioAction.Elba,
                WorldGraph.AtrioTable when Close(AtrioLedger)=>AtrioAction.Llegadas,
                WorldGraph.AtrioTower or WorldGraph.AtrioUpper when Close(AtrioBrais)=>AtrioAction.Brais,
                WorldGraph.AtrioBoss when Combat.Completed&&Close(AtrioBossRecord)=>AtrioAction.Relevos,
                WorldGraph.AtrioSeals when Close(AtrioMatrixDesk)=>AtrioAction.Matriz,
                WorldGraph.PathsOrchard when State.AtrioMatrixRecovered&&!State.AtrioMaraInformed&&Close(PathsMara)=>AtrioAction.Mara,
                WorldGraph.Delivery when State.AtrioReunited&&!WorldGraph.Has(State.Restorations,WorldGraph.AtrioSiraReport)&&Close(VigiliaSira)=>AtrioAction.Sira,
                _=>AtrioAction.None
            };
        }

        public string AtrioInteractionLabel=>NearbyAtrioAction() switch
        {
            AtrioAction.Nerea=>"E / X · hablar con Nerea",
            AtrioAction.Elba=>"E / X · hablar con Elba",
            AtrioAction.Llegadas=>"E / X · leer la hoja de llegadas",
            AtrioAction.Brais=>"E / X · hablar con Brais",
            AtrioAction.Relevos=>"E / X · cotejar las hojas de relevo",
            AtrioAction.Matriz=>"E / X · revisar la matriz de los sellos",
            AtrioAction.Mara=>"E / X · entregar la copia a Mara",
            AtrioAction.Sira=>"E / X · cotejar el relevo con Sira",
            _=>null
        };

        bool AtrioInteract(out bool result)
        {
            result=true;
            switch(NearbyAtrioAction())
            {
                case AtrioAction.Nerea:
                    Emit("atrio.nerea",State.AtrioReunited?
                        "Nerea: He dejado dos mantas en el pórtico. Quien cruce el Paso Alto ya tiene sitio.":
                        "Nerea: Deja los ganchos del extremo libres. Son para quienes todavía vienen de camino.");
                    return true;
                case AtrioAction.Elba:
                    Emit("atrio.elba",State.AtrioMatrixRecovered?
                        "Elba: La matriz encaja con los sellos de la lista. Lleva esta copia a Mara por el postigo.":
                        State.AtrioReunited?"Elba: Ahora puedo unir las llegadas con las salidas. Algunas familias cambiaron de refugio dos veces.":
                        "Elba: Copié los nombres que siguen claros. Las rayas al margen son camas, no cuentas.");
                    return true;
                case AtrioAction.Brais:
                    Emit("atrio.brais",ClosingEdition && State.AtrioReunited && !State.TowersClosed ?
                        "Brais: Escucha. Una torre ha callado. La otra se está apagando. Te espero junto al banco de la Plaza." :
                        State.AtrioReunited?
                        "Brais: Ya doblaron la esquina del Paso Alto. Hacía años que aquí nadie esperaba un relevo.":
                        "Brais: Mira primero la sombra del peso. Cuando asienta, su cuerpo corta el alcance de la rastra.");
                    return true;
                case AtrioAction.Llegadas:
                    result=AtrioRecord(WorldGraph.AtrioArrivals,"atrio.llegadas","Las marcas de Vigilia ocupan tres bancos. La hoja registra su llegada.");
                    return true;
                case AtrioAction.Relevos:
                    if(!State.AtrioArrivalRead)
                    {
                        Emit("atrio.hint","Esta hoja enumera los relevos. La Mesa de Elba conserva la de llegadas.");
                        return true;
                    }
                    result=AtrioRecord(WorldGraph.AtrioAgreement,"atrio.relevo",
                        ClosingEdition ?
                        "Las hojas coinciden. Brais mira hacia la Plaza. La luz de las dos torres acaba de menguar." :
                        "Los nombres coinciden. Algunos vecinos de Vigilia continuaron desde la segunda torre hacia otros refugios.");
                    return true;
                case AtrioAction.Matriz:
                    result=AtrioRecord(WorldGraph.AtrioMatrix,"atrio.matriz","La matriz de los relevos vuelve a servir. El postigo lleva a los Huertos.");
                    return true;
                case AtrioAction.Mara:
                    result=AtrioRecord(WorldGraph.AtrioMaraCopy,"atrio.mara","Mara: Dejaré un plantón en el Atrio la próxima vez que suba por el postigo.");
                    return true;
                case AtrioAction.Sira:
                    result=AtrioRecord(WorldGraph.AtrioSiraReport,"atrio.sira","Sira: Vigilia apuntó la salida. El Atrio apuntó las llegadas y los relevos. Podemos seguir esas rutas.");
                    return true;
                default:result=false;return false;
            }
        }

        bool AtrioRecord(string id,string kind,string message)
        {
            if(WorldGraph.Has(State.Restorations,id))
            {
                Emit("atrio.hint",message);
                return true;
            }
            var next=State.Copy();
            next.Restorations=WorldGraph.Add(next.Restorations,id);
            next.Temporary.Integrity=Combat.Integrity.Value;
            if(!Commit(next))return false;
            Emit(kind,message);
            return true;
        }

        bool AtrioSiraReportAvailable => AtrioEdition && State.AtrioReunited &&
            !WorldGraph.Has(State.Restorations, WorldGraph.AtrioSiraReport);
        bool PatioAtrioRoute => AtrioEdition && State.VigiliaMapMarked &&
            !WorldGraph.Has(State.DiscoveredSpaces, WorldGraph.AtrioBridge);

        string AtrioObjective()=>!AtrioEdition?null:State.Temporary.Space switch
        {
            WorldGraph.Delivery when AtrioSiraReportAvailable=>"Coteja con Sira el nuevo registro de los relevos.",
            WorldGraph.Delivery when PatioAtrioRoute=>"El mapa de Sira señala el Atrio. Noreste · Puente del Arribo.",
            WorldGraph.VigiliaExit when State.VigiliaMapMarked&&!WorldGraph.Has(State.DiscoveredSpaces,WorldGraph.AtrioWalk)=>"Las rodadas salen al norte. Norte · Paseo del Relevo.",
            WorldGraph.AtrioBridge or WorldGraph.AtrioWalk=>"Sigue las señales de alojamiento hasta la Plaza de las Dos Torres.",
            WorldGraph.AtrioSquare when State.AtrioReunited=>"El Paso Alto está abierto. El relevo entra por el pórtico.",
            WorldGraph.AtrioSquare=>"Norte · Pórtico y Mesa de Relevo. Este · Torre Baja.",
            WorldGraph.AtrioPorch=>"Nerea ordena los alojamientos. Este · Mesa de Relevo. Sur · Galería de los Pozos.",
            WorldGraph.AtrioTable=>"Lee la hoja de llegadas sobre la mesa. Elba puede señalar las marcas dudosas.",
            WorldGraph.AtrioTower=>"Habla con Brais y observa el carril. Este · Sala de Guías.",
            WorldGraph.AtrioGuides when ClosingEdition && Combat.Completed=>"El cable está suelto. Este · Foso.",
            WorldGraph.AtrioGuides=>"El cable marca la dirección del arrastre. Sal del carril antes de que tense.",
            WorldGraph.AtrioPit when ClosingEdition && Combat.Completed=>"El carril ha quedado libre. Este · Cámara del Alzador.",
            WorldGraph.AtrioPit=>"Los huecos laterales permiten elegir el ángulo. El Guardacuerda cubre el carril.",
            WorldGraph.AtrioBoss when State.AtrioReunited=>"Este · Paso Alto. Lleva a Sira la noticia de los relevos.",
            WorldGraph.AtrioBoss when Combat.Completed=>"Coteja la hoja junto al tambor. La copia de llegadas está en la Mesa de Elba.",
            WorldGraph.AtrioBoss=>"Las sombras anuncian el peso. Usa el peso asentado para cubrirte de la rastra.",
            WorldGraph.AtrioUpper=>"El Paso Alto vuelve a comunicar las torres. Este · Plaza.",
            WorldGraph.AtrioWells=>"Las plataformas alternan entre los dos huecos. Su canto dentado marca la cara que bloquea.",
            WorldGraph.AtrioSeals=>"Recupera la matriz y abre el postigo de los Huertos.",
            _=>null
        };

        string AtrioDestination()=>!AtrioEdition?null:State.Temporary.Space switch
        {
            WorldGraph.Delivery when TramaOrientationEdition && PatioAtrioRoute => WorldGraph.AtrioBridge,
            WorldGraph.AtrioBridge or WorldGraph.AtrioWalk=>WorldGraph.AtrioSquare,
            WorldGraph.AtrioSquare when !State.AtrioArrivalRead=>WorldGraph.AtrioTable,
            WorldGraph.AtrioSquare when !State.AtrioReunited=>WorldGraph.AtrioTower,
            WorldGraph.AtrioPorch=>WorldGraph.AtrioTable,
            WorldGraph.AtrioTable=>WorldGraph.AtrioSquare,
            WorldGraph.AtrioTower=>WorldGraph.AtrioGuides,
            WorldGraph.AtrioGuides when Combat.Completed=>WorldGraph.AtrioPit,
            WorldGraph.AtrioPit when Combat.Completed=>WorldGraph.AtrioBoss,
            WorldGraph.AtrioBoss when State.AtrioReunited=>WorldGraph.AtrioUpper,
            WorldGraph.AtrioUpper=>WorldGraph.AtrioSquare,
            WorldGraph.AtrioWells when Combat.Completed=>WorldGraph.AtrioSeals,
            WorldGraph.AtrioSeals when State.AtrioMatrixRecovered=>WorldGraph.PathsOrchard,
            _=>null
        };
    }
}
