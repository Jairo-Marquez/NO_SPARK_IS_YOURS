using System;
namespace NoSpark.Renacimiento
{
    public sealed partial class GameSession
    {
        string RhythmArrivalId()
        {
            string space=State.Temporary.Space;
            if(space==WorldGraph.FoundryEntry&&State.AirRestored&&!State.HeatRestored)return "foundry.first-breath";
            if(space==WorldGraph.Delivery&&State.HeatRestored&&!State.Irrigated)return "vivero.jun-turn";
            if(space==WorldGraph.EchoWorkshop&&!State.ArchiveRestored)return "archivo.sira-response";
            if(space==WorldGraph.CosturaContinuation&&WorldGraph.Has(State.Restorations,WorldGraph.CosturaRelay))return "costura.nara-relay";
            if(space==WorldGraph.FinalThreshold&&State.ArchiveRestored)return "final.threshold";
            if(space==WorldGraph.FinalQuiet&&!Combat.Completed)return "final.quiet";
            return null;
        }

        string RhythmArrivalText(string id)
        {
            switch(id)
            {
                case "foundry.first-breath": return "El aire ya llega hasta Tesa. La Fundición conserva el calor que falta; cada golpe debe dejar sitio para la siguiente mano.";
                case "vivero.jun-turn": return "Jun ha guardado los sobres y espera el agua. El Vivero no pide más piezas: pide que el cauce encuentre su turno.";
                case "archivo.sira-response": return "Sira no repite la orden. El Archivo guarda lo que no respondió y devuelve solo la confirmación que falta.";
                case "costura.nara-relay": return "Nara toma el borde reparado. La Costura puede continuar sin borrar las manos que la sostuvieron.";
                case "final.threshold": return "El Archivo ya respondió. Más allá, las estaciones no necesitan otra orden: necesitan que Miga deje que sus frenos permanezcan.";
                case "final.quiet": return "Quietud no es otra estación. Lee su barrido, espera la abertura y cruza cuando el suelo deje de pedirte que corras.";
                default: return "El trabajo cambia de ritmo. Mira qué respuesta quedó pendiente antes de avanzar.";
            }
        }

        void RhythmArrival()
        {
            string id=RhythmArrivalId();
            if(id==null||!rhythmArrivals.Add(id))return;
            Emit("rhythm.arrival",RhythmArrivalText(id));
        }
    }
}
