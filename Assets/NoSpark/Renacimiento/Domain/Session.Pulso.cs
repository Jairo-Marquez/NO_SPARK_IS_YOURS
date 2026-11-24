namespace NoSpark.Renacimiento
{
    public sealed partial class GameSession
    {
        public bool Pulso {get;}public bool LatidoVivo {get;}
        public V PulsoInspectionPoint=>LatidoVivo?LiveInspectionPoint:(WorldGraph.FoundryLayout(State.Temporary.Space)?.Entry??new V(-7.6f,0))+new V(0,-1.4f);
        V LiveInspectionPoint {get{
            string room=State.Temporary.Space;
            if(room==WorldGraph.FoundryEntry)return new V(-5,2.8f);
            if(room==WorldGraph.Rim)return new V(-5,-3.5f);
            if(room==WorldGraph.Delivery)return new V(-3,2.5f);
            if(room==WorldGraph.EchoEntrance)return new V(-5,-2.8f);
            if(room==WorldGraph.CosturaEntrance)return new V(-4,-3.5f);
            return (WorldGraph.FoundryLayout(room)?.Entry??new V(-7.6f,0))+new V(0,-1.4f);
        }}
        public bool PulsoInspectionAvailable {
            get {
                if(!Pulso||Defeated||!Combat.Completed)return false;
                float distance=V.Distance(Combat.Player.Position,PulsoInspectionPoint);if(distance>=1.1f)return false;
                // Match the contextual door prompt: a nearer legitimate threshold must receive E.
                foreach(var edge in Connections)if(edge.From==State.Temporary.Space&&V.Distance(Combat.Player.Position,edge.Door)<1.1f&&V.Distance(Combat.Player.Position,edge.Door)<=distance)return false;
                return true;
            }
        }
        bool TryPulsoInteraction(out bool result){
            result=false;if(!PulsoInspectionAvailable)return false;
            string room=State.Temporary.Space;
            string text=WorldGraph.FinalSpace(room)||room==WorldGraph.Relay?State.FinalRestored?"El cobre conserva el calor del ciclo. El trabajo continúa sin retener el latido.":"El polvo deja un hueco limpio alrededor del cierre: alguien comprobó esta pieza antes.":WorldGraph.EcosSpace(room)||room==WorldGraph.Letter?State.ArchiveRestored?"La ficha ya tiene destino. En la mesa queda espacio para la siguiente mano.":"Las marcas de los cajones distinguen las piezas usadas de las que esperan turno.":WorldGraph.ViveroSpace(room)||room==WorldGraph.Grafts?State.Irrigated?"El agua alcanza las raíces. Los sobres abiertos se secan junto a los brotes.":"Una cuerda sostiene los sobres lejos del suelo húmedo. Las raíces siguen esperando agua.":WorldGraph.ExpansionSpace(room)||room==WorldGraph.Weights?State.WaterRestored?"La rueda deja una franja limpia en el cobre. El agua tiene por dónde regresar.":"Una línea de cal señala hasta dónde llegó el agua. El canal permanece quieto.":room==WorldGraph.Molds||WorldGraph.FoundryLayout(room)!=null&& !WorldGraph.EvolutionSpace(room)?State.HeatRestored?"La cerámica reparada está tibia. Las pinzas descansan abiertas al terminar cada turno.":"Las juntas del horno llevan reparaciones de distintas manos; ninguna tapa las anteriores.":State.AirRestored?"El borde del tejido se levanta con el aire. Un remiendo sostiene al siguiente.":"La tela pesa inmóvil. Sus puntadas conservan el trabajo de quien pasó antes.";
            Emit("pulso.observation",text);result=true;return true;
        }
    }
}
