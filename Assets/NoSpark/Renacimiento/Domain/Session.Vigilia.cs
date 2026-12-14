using System.Linq;

namespace NoSpark.Renacimiento
{
    public sealed partial class SaveData
    {
        public bool VigiliaRecordRead=>WorldGraph.Has(Restorations,WorldGraph.VigiliaLedger);
        public bool VigiliaMapMarked=>WorldGraph.Has(Restorations,WorldGraph.VigiliaSiraMark);
        public bool VigiliaCopiesFound=>WorldGraph.Has(Restorations,WorldGraph.VigiliaSideProof);
        public bool VigiliaUsedRest=>WorldGraph.Has(Restorations,GameSession.VigiliaRestFact);
        public bool VigiliaDefeated=>WorldGraph.Has(ClearedSpaces,WorldGraph.VigiliaBoss);
        internal bool ContainsVigiliaProgress=>WorldGraph.VigiliaSpace(Checkpoint)||WorldGraph.VigiliaSpace(Temporary.Space)||
            System.Array.Exists(DiscoveredSpaces,WorldGraph.VigiliaSpace)||System.Array.Exists(Restorations,WorldGraph.VigiliaFact);

        internal bool ValidVigiliaProgress()
        {
            if(!ContainsVigiliaProgress)return true;
            bool Seen(string id)=>WorldGraph.Has(DiscoveredSpaces,id);
            bool Clear(string id)=>WorldGraph.Has(ClearedSpaces,id);
            return ArchiveSnapshot&&CisternReopened&&
                (Seen(WorldGraph.VigiliaEaves)||Seen(WorldGraph.VigiliaAsh))&&
                (!Seen(WorldGraph.VigiliaEaves)||PathsMainClear)&&
                (!Seen(WorldGraph.VigiliaAsh)||PathsSecretRead)&&
                (!WorldGraph.VigiliaSpace(Checkpoint)||Seen(Checkpoint))&&
                (!WorldGraph.VigiliaSpace(Temporary.Space)||Seen(Temporary.Space))&&
                ClearedSpaces.All(id=>!WorldGraph.VigiliaSpace(id)||Seen(id))&&
                (!Seen(WorldGraph.VigiliaBench)||Seen(WorldGraph.VigiliaAtrium))&&
                (!Seen(WorldGraph.VigiliaPlatform)||Seen(WorldGraph.VigiliaBench))&&
                (!Seen(WorldGraph.VigiliaMarkers)||Clear(WorldGraph.VigiliaPlatform))&&
                (!Seen(WorldGraph.VigiliaRest)||Clear(WorldGraph.VigiliaMarkers))&&
                (!(Seen(WorldGraph.VigiliaBoss)||Seen(WorldGraph.VigiliaSide)||VigiliaUsedRest)||Seen(WorldGraph.VigiliaRest))&&
                (!Seen(WorldGraph.VigiliaExit)||VigiliaDefeated)&&
                (!VigiliaRecordRead||Seen(WorldGraph.VigiliaExit))&&
                (!VigiliaMapMarked||VigiliaRecordRead&&Seen(WorldGraph.Delivery))&&
                (!VigiliaCopiesFound||Clear(WorldGraph.VigiliaSide))&&
                (!WorldGraph.Has(Restorations,WorldGraph.VigiliaChalk)||Seen(WorldGraph.VigiliaAtrium));
        }
    }

    public sealed partial class GameSession
    {
        public const string VigiliaRestFact="world.service.vigilia.descanso";
        public bool VigiliaEdition {get;}
        public bool InVigilia=>VigiliaEdition&&WorldGraph.VigiliaSpace(State.Temporary.Space);
        public static readonly V VigiliaTally=new(.4f,3.25f),VigiliaRestPoint=new(-2.35f,2.1f),VigiliaCopies=new(7.3f,2.25f),
            VigiliaRecord=new(2.75f,2.2f),VigiliaSira=new(-2.55f,2.84f),VigiliaOffer=new(-7.85f,-1.55f);

        bool VigiliaRouteOpen(Connection edge)=>VigiliaEdition&&(edge.RequiredRoute switch
        {
            WorldGraph.VigiliaUpperAccess=>State.PathsMainClear,
            WorldGraph.VigiliaLowerAccess=>State.PathsSecretRead,
            WorldGraph.VigiliaPass=>State.VigiliaDefeated,
            WorldGraph.VigiliaReturnGate=>State.VigiliaRecordRead,
            _=>true
        });

        public bool VigiliaRetreat(Connection edge)=>VigiliaEdition&&edge!=null&&edge.Id is
            "vigilia.anden.banco" or "vigilia.marcadores.anden" or "vigilia.turnos.llaves" or "vigilia.bisagra.llaves";

        enum VigiliaAction {None, LampNorth,LampSouth,Tally,Rest,Copies,Record,Sira,Teo}
        VigiliaAction NearbyVigiliaAction()
        {
            if(!VigiliaEdition)return VigiliaAction.None;
            bool Near(V at)=>V.Distance(Combat.Player.Position,at)<1.10f;
            string room=State.Temporary.Space;
            if(WorldGraph.VigiliaHasMirrors(room))
            {
                if(Near(WorldGraph.VigiliaLamp(0)))return VigiliaAction.LampNorth;
                if(Near(WorldGraph.VigiliaLamp(1)))return VigiliaAction.LampSouth;
            }
            return room switch
            {
                WorldGraph.VigiliaAtrium when Near(VigiliaTally)=>VigiliaAction.Tally,
                WorldGraph.VigiliaRest when Near(VigiliaRestPoint)=>VigiliaAction.Rest,
                WorldGraph.VigiliaSide when Combat.Completed&&Near(VigiliaCopies)=>VigiliaAction.Copies,
                WorldGraph.VigiliaExit when Near(VigiliaRecord)=>VigiliaAction.Record,
                WorldGraph.Delivery when State.VigiliaRecordRead&&Near(VigiliaSira)=>VigiliaAction.Sira,
                WorldGraph.PathsMarks when State.VigiliaRecordRead&&Near(PathsTeo)=>VigiliaAction.Teo,
                _=>VigiliaAction.None
            };
        }

        public string VigiliaInteractionLabel=>NearbyVigiliaAction() switch
        {
            VigiliaAction.LampNorth=>"E / X · girar el deflector norte",
            VigiliaAction.LampSouth=>"E / X · girar el deflector sur",
            VigiliaAction.Tally=>"E / X · leer las marcas de los dinteles",
            VigiliaAction.Rest=>State.VigiliaUsedRest?"E / X · leer el banco de los turnos":"E / X · descansar en el banco",
            VigiliaAction.Copies=>"E / X · mirar los turnos de evacuación",
            VigiliaAction.Record=>State.VigiliaRecordRead?"E / X · volver al relato de la evacuación":"E / X · abrir el registro de Vigilia",
            VigiliaAction.Sira=>"E / X · cotejar la ruta con Sira",
            VigiliaAction.Teo=>"E / X · hablar de las marcas con Teo",
            _=>null
        };

        bool VigiliaInteract(out bool result)
        {
            result=true;
            switch(NearbyVigiliaAction())
            {
                case VigiliaAction.LampNorth:
                    Combat.ToggleVigiliaMirror(0);
                    return true;
                case VigiliaAction.LampSouth:
                    Combat.ToggleVigiliaMirror(1);
                    return true;
                case VigiliaAction.Tally:
                    if(WorldGraph.Has(State.Restorations,WorldGraph.VigiliaChalk))
                        Emit("vigilia.talk","En el dintel bajo hay marcas de salida. En el alto, marcas de cierre. Los dos relojes llevan la misma muesca.");
                    else result=CommitVigilia(WorldGraph.VigiliaChalk,"vigilia.chalk");
                    return true;
                case VigiliaAction.Rest:
                    if(State.VigiliaUsedRest)Emit("vigilia.talk","Las llaves tienen cintas de distintos tamaños. Este banco esperaba a quienes relevaban la puerta.");
                    else result=CommitVigilia(VigiliaRestFact,"vigilia.rest",42);
                    return true;
                case VigiliaAction.Copies:
                    if(State.VigiliaCopiesFound)Emit("vigilia.talk","Tres calles compartían la guardia. Los turnos acababan sólo cuando pasaba el último carro.");
                    else result=CommitVigilia(WorldGraph.VigiliaSideProof,"vigilia.copies");
                    return true;
                case VigiliaAction.Record:
                    if(State.VigiliaRecordRead||CommitVigilia(WorldGraph.VigiliaLedger,"vigilia.recorded"))
                        Emit("vigilia.cinematic",WorldGraph.VigiliaDestination);
                    else result=false;
                    return true;
                case VigiliaAction.Teo:
                    Emit("vigilia.talk","Teo: Una muesca indica camino abierto. Dos, cámara cerrada. Voy a repasar la primera en la Cornisa.");
                    return true;
                case VigiliaAction.Sira:
                    if(!State.VigiliaMapMarked&&!CommitVigilia(WorldGraph.VigiliaSiraMark,"vigilia.sira"))
                    {
                        result=false;
                        return true;
                    }
                    Emit("vigilia.talk",State.VigiliaCopiesFound?
                        "Sira: Tengo sus turnos y su destino. El Atrio de las Dos Torres queda en este mapa. Falta saber quién hizo el último relevo.":
                        "Sira: Dos Torres. El registro de salida y esta ruta coinciden. Voy a devolver ese nombre al mapa.");
                    return true;
                default:
                    result=false;
                    return false;
            }
        }

        bool CommitVigilia(string id,string kind,float recovery=0)
        {
            var next=State.Copy();
            next.Restorations=WorldGraph.Add(next.Restorations,id);
            next.Temporary.Integrity=N.Min(100,Combat.Integrity.Value+recovery);
            if(!Commit(next))return false;
            if(recovery>0)
            {
                Combat.Integrity.Restore(State.Temporary.Integrity);
                Combat.Player.Health=State.Temporary.Integrity;
            }
            Emit(kind,id);
            return true;
        }

        string VigiliaObjective()=>!VigiliaEdition?null:State.Temporary.Space switch
        {
            WorldGraph.PathsOverlook when !WorldGraph.Has(State.DiscoveredSpaces,WorldGraph.VigiliaEaves)=>"La escalera del norte conserva una marca de salida. Norte · Camino del Alar.",
            WorldGraph.PathsGlass when State.PathsSecretRead&&!WorldGraph.Has(State.DiscoveredSpaces,WorldGraph.VigiliaAsh)=>"El calco coincide con una puerta al este. Este · Patio de la Ceniza.",
            WorldGraph.VigiliaEaves=>"Este · Andén de las Dos Puertas. Oeste · Cornisa.",
            WorldGraph.VigiliaAsh=>"Sigue las muescas hasta el andén. Oeste · Galería de las lucernas.",
            WorldGraph.VigiliaAtrium=>"Los dos dinteles llevan marcas distintas. Este · estación de Vigilia.",
            WorldGraph.VigiliaBench=>"Prueba una lámpara. Las placas de cobre giran. Este · Andén de Carga.",
            WorldGraph.VigiliaPlatform=>"El Rasante lanza discos. Las placas pueden cambiar su rumbo.",
            WorldGraph.VigiliaMarkers=>"El Broncista envía discos hacia los deflectores. La Cimbra embiste a corta distancia.",
            WorldGraph.VigiliaRest=>"El banco de guardia permite descansar. Norte · Archivo opcional. Este · Sala de la Bisagra.",
            WorldGraph.VigiliaSide=>Combat.Completed?"Lee las copias en el cajón del este.":"Entre cajas quedaron copias de los turnos. El regreso al Descanso está al oeste.",
            WorldGraph.VigiliaBoss=>Combat.Completed?"La Bisagra guarda silencio. Este · Puerta de la Deriva.":
                "Gira una lámpara para devolver un disco a su anclaje. La aguja puede dañar el cuerpo en todo momento.",
            WorldGraph.VigiliaExit=>State.VigiliaRecordRead?"Este · Patio de sobres. Lleva a Sira el nombre del refugio.":
                "Abre el registro sobre la mesa. Las marcas terminan en esta puerta.",
            WorldGraph.Delivery when State.VigiliaRecordRead&&!State.VigiliaMapMarked=>"Sira espera junto al registro copiado. Ayúdala a marcar el destino en el mapa.",
            _=>null
        };

        string VigiliaDestination()=>!VigiliaEdition?null:State.Temporary.Space switch
        {
            WorldGraph.PathsOverlook when ClosingEdition && !WorldGraph.Has(State.DiscoveredSpaces,WorldGraph.VigiliaEaves)=>WorldGraph.VigiliaEaves,
            WorldGraph.PathsGlass when ClosingEdition && State.PathsSecretRead && !WorldGraph.Has(State.DiscoveredSpaces,WorldGraph.VigiliaAsh)=>WorldGraph.VigiliaAsh,
            WorldGraph.VigiliaEaves or WorldGraph.VigiliaAsh=>WorldGraph.VigiliaAtrium,
            WorldGraph.VigiliaAtrium=>WorldGraph.VigiliaBench,
            WorldGraph.VigiliaBench=>WorldGraph.VigiliaPlatform,
            WorldGraph.VigiliaPlatform when Combat.Completed=>WorldGraph.VigiliaMarkers,
            WorldGraph.VigiliaMarkers when Combat.Completed=>WorldGraph.VigiliaRest,
            WorldGraph.VigiliaRest=>WorldGraph.VigiliaBoss,
            WorldGraph.VigiliaBoss when Combat.Completed=>WorldGraph.VigiliaExit,
            WorldGraph.VigiliaExit when State.VigiliaRecordRead=>WorldGraph.Delivery,
            _=>null
        };
    }
}
