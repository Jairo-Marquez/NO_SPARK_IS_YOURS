namespace NoSpark.Renacimiento
{
    // Derived view of existing facts, never serialized and never an independent quest state.
    public enum VinculoStage {Need,Entrance,Lighting,Gallery,Panel,Closure,Prepared,Return,Complete}
    public sealed partial class GameSession
    {
        public bool VinculoAdventure {get;}
        public bool EnvironmentalWork=>Tesitura&&State.Temporary.Space==WorldGraph.CosturaLookout||Costura&&WorldGraph.CosturaSpace(State.Temporary.Space)&&!WorldGraph.Find(State.Temporary.Space).Encounter||Evolution&&WorldGraph.EvolutionSpace(State.Temporary.Space)&&!WorldGraph.Find(State.Temporary.Space).Encounter||FinalCampaign&&WorldGraph.FinalSpace(State.Temporary.Space)&&!WorldGraph.Find(State.Temporary.Space).Encounter||Ecos&&WorldGraph.EcosSpace(State.Temporary.Space)&&!WorldGraph.Find(State.Temporary.Space).Encounter||VinculoAdventure&&State.Temporary.Space==WorldGraph.Regulator||Expansion&&WorldGraph.ExpansionSpace(State.Temporary.Space)&&!WorldGraph.Find(State.Temporary.Space).Encounter;
        public VinculoStage AdventureStage {
            get {
                if(State.AirRestored)return Safe?VinculoStage.Complete:VinculoStage.Return;
                if(Safe)return VinculoStage.Need;
                if(State.Temporary.Space==StableIds.Encounter)return !Combat.Completed?VinculoStage.Entrance:!State.Restored?VinculoStage.Lighting:VinculoStage.Gallery;
                if(RegulatorMechanism!=null)return RegulatorMechanism.Prepared?VinculoStage.Prepared:RegulatorMechanism.ReturnOpen?VinculoStage.Closure:VinculoStage.Panel;
                return VinculoStage.Gallery;
            }
        }
        string VinculoObjective {
            get {
                if(VinculoNarrative){switch(AdventureStage){
                        case VinculoStage.Need:return "Devuelve aire al Patio para que Tesa continúe su remiendo.";
                        case VinculoStage.Entrance:return "Abre el paso del Lavadero para llegar al conducto de aire del Patio.";
                        case VinculoStage.Lighting:return "Devuelve la luz a la entrada para reconocer el conducto hacia el regulador.";
                        case VinculoStage.Gallery:return "Este conducto lleva al Patio. Busca dónde se detuvo el aire.";
                        case VinculoStage.Panel:return "Levanta las telas con el Fuelle para alcanzar el cierre. Asegura el regreso.";
                        case VinculoStage.Closure:return "El regreso está abierto. Libera el cierre para que el aire llegue al circuito.";
                        case VinculoStage.Prepared:return "Cierre libre. Ordena otro ciclo del Fuelle para arrancar el servicio de aire.";
                        case VinculoStage.Return:return "El circuito mantiene el aire sin tu latido. Vuelve a ver a Tesa en el Patio.";
                        default:return "Tesa puede seguir remendando. El aire permanece; puedes explorar libremente.";
                    }}
                switch(AdventureStage){
                    case VinculoStage.Need:return "Tesa no consigue remendar la tela húmeda. Devuelve aire al Patio desde el Lavadero.";
                    case VinculoStage.Entrance:return "El paso del Lavadero está ocupado. Abre camino para seguir la conducción de aire.";
                    case VinculoStage.Lighting:return "La entrada está despejada. Devuelve la luz para reconocer el conducto que sigue hacia dentro.";
                    case VinculoStage.Gallery:return "Las telas inmóviles señalan un conducto sin aire. Busca dónde se detuvo la circulación.";
                    case VinculoStage.Panel:return "El Fuelle puede levantar las telas. El cierre de regulación está al otro lado; conserva una vuelta segura.";
                    case VinculoStage.Closure:return "El pestillo deja libre el retorno. El cierre interior todavía impide que el aire llegue al circuito.";
                    case VinculoStage.Prepared:return "El cierre ya está libre. Un nuevo ciclo del Fuelle permitirá que el circuito tome el relevo.";
                    case VinculoStage.Return:return "El circuito mantiene el aire sin tu latido. Vuelve al Patio para ver qué puede continuar.";
                    default:return "Tesa vuelve a remendar por sí misma. La tarea está terminada; el aire permanece y puedes seguir explorando.";
                }
            }
        }
    }
}
