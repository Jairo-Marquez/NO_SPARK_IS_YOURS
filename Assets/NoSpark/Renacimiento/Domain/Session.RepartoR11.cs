namespace NoSpark.Renacimiento
{
    public sealed partial class CombatWorld
    {
        public static bool InReparto(string room) =>
            WorldGraph.FirstDeliverySpace(room) || WorldGraph.DispatchSpace(room) || WorldGraph.ReturnSpace(room);

        public static bool RepartoWorkroom(string room) =>
            WorldGraph.FirstDeliverySpace(room) || room==WorldGraph.ReturnWorkshop;
    }

    public sealed partial class GameSession
    {
        public bool DeliveryEdition { get; }

        public V RepartoInspectionPosition => State.Temporary.Space switch
        {
            WorldGraph.FirstDeliveryHall => FirstDeliveryGuide,
            WorldGraph.FirstDeliveryAntechamber => new V(0,3.42f),
            WorldGraph.DistributionRoom => new V(-6,1.8f),
            WorldGraph.DispatchWalk => new V(1.2f,.55f),
            WorldGraph.DispatchDock => new V(-6.7f,3.05f),
            WorldGraph.ReturnWorkshop => new V(.1f,2.65f),
            WorldGraph.ReturnSluice => new V(-5.6f,2.55f),
            _ => V.zero
        };

        public string RepartoInspectionLabel => State.Temporary.Space switch
        {
            WorldGraph.FirstDeliveryHall => ArchiveRestoredReader ? "la placa de destinos" : "la nota cosida",
            WorldGraph.FirstDeliveryAntechamber => "el paño del telar",
            WorldGraph.DistributionRoom => "el registro de bandejas",
            WorldGraph.DispatchWalk => "el tablón de mareas",
            WorldGraph.DispatchDock => "las marcas del muelle",
            WorldGraph.ReturnWorkshop => "el plano del banco",
            WorldGraph.ReturnSluice => "la regla de nivel",
            _ => string.Empty
        };

        bool RepartoInspectionNear => DeliveryEdition && CombatWorld.InReparto(State.Temporary.Space) &&
            Combat.Completed && !Combat.DefenseActive && V.Distance(Combat.Player.Position,RepartoInspectionPosition)<1.15f;

        string RepartoInspectionText => State.Temporary.Space switch
        {
            WorldGraph.FirstDeliveryHall => ArchiveRestoredReader
                ? "Tres ranuras, tres destinos. Sira volvió a grabarlos en la placa del lector."
                : "Sira cosió los destinos a un cordel. Los nudos se pueden contar cuando falla la luz.",
            WorldGraph.FirstDeliveryAntechamber => FirstDeliveryClosed
                ? "Queda la marca del primer sobre. Jun dejó sitio para el siguiente."
                : "La trama más gastada señala el banco. Antes se usaba para contar los envíos que sí llegaban.",
            WorldGraph.DistributionRoom => State.SortingDefenseVictory
                ? "Las tres bandejas quedaron en orden. Sira reconoce los destinos sin volver a abrir los sobres."
                : "Una bandeja por destino. Las ranuras vacías esperaban los sobres del Vivero.",
            WorldGraph.DispatchWalk => "Dos clavos altos marcan la última crecida. El mamparo oculta esta entrada al muelle.",
            WorldGraph.DispatchDock => DispatchComplete
                ? "El saco deja una marca nueva en la tabla. La baliza avisa al Taller de que ya llegó."
                : "Las marcas cortas eran sacos de semillas. Las largas, cajas que llevaban dos personas.",
            WorldGraph.ReturnWorkshop => "Este plano pertenece al carrete de la compuerta. La pieza del lector encaja en otro mecanismo.",
            WorldGraph.ReturnSluice => ReturnGateInstalled && ArchiveReturnResolved
                ? "El flotador sube. La corriente alcanza de nuevo el paso bajo el Patio."
                : "La última raya está gastada a mano. Desde aquí se medía si el paso del Patio podía recibir agua.",
            _ => string.Empty
        };

        string RepartoSiraReading
        {
            get
            {
                string origin=ArchiveRestoredReader ? "El lector ya marca los sobres." : "Los nombres que escribí llegaron legibles.";
                string returnLine=ReturnGateInstalled
                    ? " La compuerta ya lleva agua al Patio."
                    : " Jun dejó libre la Pasarela para los siguientes envíos.";
                return "Sira: "+origin+returnLine+" Mañana salen los otros sobres.";
            }
        }

        string RepartoObjective()
        {
            if (!DeliveryEdition) return null;
            switch (State.Temporary.Space)
            {
                case WorldGraph.FirstDeliveryHall:
                    return ArchiveRestoredReader
                        ? "Sigue las placas perforadas por el lado norte. Entrega el lote en la Antesala, al este."
                        : "Sigue las notas cosidas por el lado sur. Entrega el lote en la Antesala, al este.";
                case WorldGraph.FirstDeliveryAntechamber:
                    if (!FirstDeliveryClosed) return "Busca el paño tendido al este. Entrega los sobres en el banco de recepción.";
                    return DispatchComplete ? "Sur · vuelve al Patio con el acuse." : "Norte · las bandejas del lote abrieron la Mesa de distribución.";
                case WorldGraph.DistributionRoom:
                    if (!DistributionReady) return "Pon en marcha la mesa al este. Un registro al oeste guarda los destinos.";
                    return DispatchComplete ? "Sur · vuelve a la Antesala y toma la salida al Patio." :
                        "Este · muelle directo. Norte · Pasarela cubierta. El clasificador ofrece una defensa opcional.";
                case WorldGraph.ReturnWorkshop:
                    if (!ReturnPieceFound) return "Recoge el carrete de retorno del soporte junto al banco.";
                    if (!ReturnGateInstalled) return "Instala el Carrete de retorno en el banco. Rebote te acompañará en este tramo.";
                    return ArchiveReturnResolved ? "Oeste · Embarcadero. Vuelve por la Mesa y la Antesala." : "Este · Compuerta de retorno.";
                default:
                    return null;
            }
        }
    }
}
