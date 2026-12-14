using System;

namespace NoSpark.Renacimiento
{
    public sealed partial class SaveData
    {
        public bool SignalRestored=>WorldGraph.Has(Restorations,WorldGraph.WindRestored);
        public bool LookoutSuppliesUsed=>WorldGraph.Has(Restorations,WorldGraph.WindCache);

        internal bool ContainsWindProgress=>WorldGraph.WindSpace(Checkpoint)||WorldGraph.WindSpace(Temporary.Space)||
            Array.Exists(DiscoveredSpaces,WorldGraph.WindSpace)||Array.Exists(Restorations,WorldGraph.WindFact);

        internal bool ValidWindProgress()
        {
            if (!ContainsWindProgress) return true;
            if (!ArchiveSnapshot||!RescueGift||!WorldGraph.Has(Restorations,ArchiveCampaignCompletion)) return false;
            bool Seen(string id)=>WorldGraph.Has(DiscoveredSpaces,id);
            bool Cleared(string id)=>WorldGraph.Has(ClearedSpaces,id);
            return Seen(WorldGraph.WindEscarpment) &&
                (!WorldGraph.WindSpace(Temporary.Space)||Seen(Temporary.Space)) &&
                (!WorldGraph.WindSpace(Checkpoint)||Seen(Checkpoint)) &&
                Array.TrueForAll(ClearedSpaces,id=>!WorldGraph.WindSpace(id)||Seen(id)) &&
                (!Seen(WorldGraph.WindPortal)||Seen(WorldGraph.WindCourt)) &&
                (!Seen(WorldGraph.WindGallery)||Seen(WorldGraph.WindPortal)) &&
                (!Seen(WorldGraph.WindSails)||Cleared(WorldGraph.WindGallery)) &&
                (!Seen(WorldGraph.WindCounterweight)||Cleared(WorldGraph.WindSails)) &&
                (!SignalRestored||Cleared(WorldGraph.WindCounterweight)) &&
                (!LookoutSuppliesUsed||Seen(WorldGraph.WindLookout));
        }
    }

    public sealed partial class GameSession
    {
        public bool WindEdition { get; }
        public static bool WindClimaxAvailable=>true;
        public static readonly V WindLua=new V(-4.65f,2.25f), WindNilo=new V(4.5f,-1.45f),
            WindSupply=new V(2.35f,3.5f), WindControl=new V(7.75f,.2f),
            WindFirstOffer=new V(.6f,1.35f), WindSecondOffer=new V(-4.65f,-1.6f);
        public bool InWindRegion=>WindEdition&&WorldGraph.WindSpace(State.Temporary.Space);
        public bool WindControlAvailable=>InWindRegion&&State.Temporary.Space==WorldGraph.WindCounterweight&&
            Combat.Completed&&WindClimaxAvailable&&!State.SignalRestored;
        public bool WindSuppliesAvailable=>InWindRegion&&State.Temporary.Space==WorldGraph.WindLookout&&
            !State.LookoutSuppliesUsed&&Combat.Integrity.Value<100;

        bool WindRouteOpen(Connection edge)=>WindEdition&&(edge.RequiredRoute switch
        {
            WorldGraph.WindStartRoute=>ArchiveCampaignCompleted&&State.RescueGift,
            WorldGraph.WindGuardianRoute=>WindClimaxAvailable,
            WorldGraph.WindShortcut=>State.SignalRestored,
            _=>true
        });

        string WindLocalAction()
        {
            if (!InWindRegion) return null;
            V pos=Combat.Player.Position;
            switch (State.Temporary.Space)
            {
                case WorldGraph.WindCourt:
                    if (V.Distance(pos,WindLua)<1.15f) return "lua";
                    if (V.Distance(pos,WindNilo)<1.15f) return "nilo";
                    break;
                case WorldGraph.WindLookout:
                    if (V.Distance(pos,WindSupply)<1.15f) return "refugio";
                    break;
                case WorldGraph.WindCounterweight:
                    if (WindControlAvailable&&V.Distance(pos,WindControl)<1.15f) return "telar";
                    break;
            }
            return null;
        }

        public string WindInteractionLabel=>WindLocalAction() switch
        {
            "lua"=>"E / X · hablar con Lúa",
            "nilo"=>"E / X · hablar con Nilo",
            "refugio"=>WindSuppliesAvailable?"E / X · usar la reserva":"E / X · leer la señal de abrigo",
            "telar"=>"E / X · tensar el paño de señales",
            _=>null
        };

        bool TryWindInteraction(out bool result)
        {
            string action=WindLocalAction();
            result=false;
            if (action==null) return false;
            switch (action)
            {
                case "lua":
                    Emit("wind.conversation",State.SignalRestored
                        ?"Lúa: El paño azul se ve desde la ladera. Puedo coser el de aviso sin usar de nuevo la tela del refugio."
                        :"Lúa: Antes cosía dos paños, uno para el paso y otro para la ráfaga. Si los cuelgo aquí, nadie al otro lado sabe cuál ve.");
                    result=true;
                    break;
                case "nilo":
                    Emit("wind.conversation",State.SignalRestored
                        ?"Nilo: Ya puedo llevar el parte por el sendero alto. Dejé una cinta baja para quien viene con carga."
                        :"Nilo: Llevo las cuentas de la ladera. Cuando se cayó el paño, marqué de memoria dónde dejar una carga a cubierto. La marca está en el mirador.");
                    result=true;
                    break;
                case "refugio":
                    if (!WindSuppliesAvailable)
                    {
                        Emit("wind.conversation",State.LookoutSuppliesUsed
                            ?"La reserva está vacía. Sus sacos abrigaban ambas caras del muro."
                            :"La marca baja apunta al abrigo. Aquí queda una reserva para quien llegue herido.");
                        result=true;
                        break;
                    }
                    var recovery=State.Copy();
                    recovery.Restorations=WorldGraph.Add(recovery.Restorations,WorldGraph.WindCache);
                    recovery.Temporary.Integrity=N.Min(100,Combat.Integrity.Value+25);
                    result=Commit(recovery);
                    if (result)
                    {
                        Combat.Integrity.Restore(State.Temporary.Integrity);
                        Combat.Player.Health=State.Temporary.Integrity;
                        Emit("wind.conversation","Usas la reserva de abrigo. Recuperas hasta 25 puntos de integridad.");
                    }
                    break;
                case "telar":
                    var restored=State.Copy();
                    restored.Restorations=WorldGraph.Add(restored.Restorations,WorldGraph.WindRestored);
                    restored.Temporary.Integrity=Combat.Integrity.Value;
                    result=Commit(restored);
                    if (result) Emit("wind.restored","Las cintas vuelven a marcar el paso. Al norte se abre el retorno al Patio de las Veletas.");
                    break;
            }
            return true;
        }

        string WindObjective()=>!WindEdition ? null : State.Temporary.Space switch
        {
            WorldGraph.Delivery when ArchiveCampaignCompleted&&State.RescueGift=>State.SignalRestored
                ?"Reparto continúa. El sendero sur lleva al Alto de las Cometas."
                :"Los paños del Alto siguen inmóviles. Desde el Patio de sobres, toma el sendero sur.",
            WorldGraph.WindEscarpment=>"Este · Patio de las Veletas. Norte · Mirador de las cuerdas. Oeste · Patio de sobres.",
            WorldGraph.WindCourt=>State.SignalRestored
                ?"El paño vuelve a verse desde la ladera. Habla con Lúa y Nilo o baja a Reparto."
                :"Habla con Lúa junto al taller de paños. Al este se levanta el Telar del Viento.",
            WorldGraph.WindLookout=>"La marca baja señala un abrigo con provisiones. El paso sur vuelve a las Veletas.",
            WorldGraph.WindPortal=>"Puedes preparar un poder en el soporte. La galería se abre al este.",
            WorldGraph.WindGallery=>Combat.Completed?"Este · Cámara de las Velas.":"Evita las puntadas de Tirabrida. Cruza entre los bastidores cuando recoja la brida.",
            WorldGraph.WindSails=>Combat.Completed?(WindClimaxAvailable?"Este · sala del Contrapeso. Puedes preparar otro poder.":"El paso al Contrapeso está cerrado.")
                :"Espera a que el abanico de Velero se fije. Cambia de carril y entra durante su recuperación.",
            WorldGraph.WindCounterweight=>State.SignalRestored?"Norte · salida de servicio a las Veletas.":Combat.Completed
                ?"Junto al bastidor del este, tensa el paño de señales.":"Busca el resguardo entre los corredores marcados.",
            _=>null
        };

        string WindDestination()=>!WindEdition ? null : State.Temporary.Space switch
        {
            WorldGraph.Delivery when ArchiveCampaignCompleted&&State.RescueGift&&!State.SignalRestored=>WorldGraph.WindEscarpment,
            WorldGraph.WindEscarpment=>WorldGraph.WindCourt,
            WorldGraph.WindCourt=>State.SignalRestored?WorldGraph.WindEscarpment:WorldGraph.WindPortal,
            WorldGraph.WindLookout=>WorldGraph.WindCourt,
            WorldGraph.WindPortal=>WorldGraph.WindGallery,
            WorldGraph.WindGallery when Combat.Completed=>WorldGraph.WindSails,
            WorldGraph.WindSails when Combat.Completed&&WindClimaxAvailable=>WorldGraph.WindCounterweight,
            WorldGraph.WindCounterweight when State.SignalRestored=>WorldGraph.WindCourt,
            _=>null
        };

    }
}
