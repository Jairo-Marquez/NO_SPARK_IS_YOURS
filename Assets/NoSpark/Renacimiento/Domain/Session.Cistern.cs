using System;

namespace NoSpark.Renacimiento
{
    public sealed partial class SaveData
    {
        public bool CisternWaterLow=>WorldGraph.Has(Restorations,WorldGraph.CisternLow);
        public bool CisternIvoSafe=>WorldGraph.Has(Restorations,WorldGraph.CisternRescue);
        public bool CisternReopened=>WorldGraph.Has(Restorations,WorldGraph.CisternRestored);
        public bool CisternLedgerRead=>WorldGraph.Has(Restorations,WorldGraph.CisternSecret);
        internal bool ContainsCisternProgress=>WorldGraph.CisternSpace(Checkpoint)||WorldGraph.CisternSpace(Temporary.Space)||
            Array.Exists(DiscoveredSpaces,WorldGraph.CisternSpace)||Array.Exists(Restorations,WorldGraph.CisternFact);

        internal bool ValidCisternProgress()
        {
            if (!ContainsCisternProgress) return true;
            bool Seen(string id)=>WorldGraph.Has(DiscoveredSpaces,id);
            bool Cleared(string id)=>WorldGraph.Has(ClearedSpaces,id);
            return ArchiveSnapshot&&SignalRestored&&Seen(WorldGraph.CisternTrail)&&
                (!WorldGraph.CisternSpace(Checkpoint)||Seen(Checkpoint))&&
                (!WorldGraph.CisternSpace(Temporary.Space)||Seen(Temporary.Space))&&
                Array.TrueForAll(ClearedSpaces,id=>!WorldGraph.CisternSpace(id)||Seen(id))&&
                (!Seen(WorldGraph.CisternArch)||Seen(WorldGraph.CisternRefuge))&&
                (!Seen(WorldGraph.CisternVessels)||Cleared(WorldGraph.CisternArch))&&
                (!CisternWaterLow||Seen(WorldGraph.CisternVessels))&&
                (!Seen(WorldGraph.CisternWell)||Cleared(WorldGraph.CisternVessels))&&
                (!CisternIvoSafe||Seen(WorldGraph.CisternWell))&&
                (!Seen(WorldGraph.CisternSpillway)||CisternIvoSafe)&&
                (!CisternReopened||Cleared(WorldGraph.CisternSpillway))&&
                (!Seen(WorldGraph.CisternGallery)||CisternReopened)&&
                (!CisternLedgerRead||Seen(WorldGraph.CisternDrying));
        }
    }

    public sealed partial class GameSession
    {
        public bool CisternEdition { get; }
        public bool InCisternRegion=>CisternEdition&&WorldGraph.CisternSpace(State.Temporary.Space);
        public bool CisternReplyAvailable => CisternEdition && State.CisternReopened &&
            State.Temporary.Space == WorldGraph.Delivery;
        bool CisternReturnToPaths => TramaOrientationEdition && CisternReplyAvailable && PathsEdition &&
            !WorldGraph.Has(State.DiscoveredSpaces, WorldGraph.PathsJunction);
        public static readonly V CisternAda=new V(-4.6f,2.05f), CisternCrank=new V(-7.3f,-1.56f),
            CisternIvo=new V(.4f,3.65f), CisternLatch=new V(.25f,2.12f), CisternLedger=new V(2.7f,3.25f),
            CisternWheel=new V(8.3f,1.85f), CisternReply=new V(-9.0f,-3.45f), CisternOffer=new V(-7.5f,1.3f);

        bool CisternRouteOpen(Connection edge)=>CisternEdition&&(edge.RequiredRoute switch
        {
            WorldGraph.CisternStart=>State.SignalRestored,
            WorldGraph.CisternLowPass=>State.CisternWaterLow||State.CisternIvoSafe,
            WorldGraph.CisternHighPass=>!State.CisternWaterLow&&WorldGraph.Has(State.ClearedSpaces,WorldGraph.CisternVessels),
            WorldGraph.CisternRescuedPass=>State.CisternIvoSafe,
            WorldGraph.CisternReturn=>State.CisternReopened,
            _=>true
        });

        enum CisternAction { None, Ada, Crank, Ivo, Ledger, Wheel, Reply }

        CisternAction NearbyCisternAction()
        {
            if (!CisternEdition) return CisternAction.None;
            bool Near(V position)=>V.Distance(Combat.Player.Position,position)<1.12f;
            return State.Temporary.Space switch
            {
                WorldGraph.CisternRefuge when Near(CisternAda)=>CisternAction.Ada,
                WorldGraph.CisternVessels when Near(CisternCrank)=>CisternAction.Crank,
                WorldGraph.CisternWell when Near(CisternLatch)=>CisternAction.Ivo,
                WorldGraph.CisternDrying when Near(CisternLedger)=>CisternAction.Ledger,
                WorldGraph.CisternSpillway when Combat.Completed&&!State.CisternReopened&&Near(CisternWheel)=>CisternAction.Wheel,
                WorldGraph.Delivery when CisternReplyAvailable&&Near(CisternReply)=>CisternAction.Reply,
                _=>CisternAction.None
            };
        }

        public string CisternInteractionLabel=>NearbyCisternAction() switch
        {
            CisternAction.Ada=>"E / X · hablar con Ada",
            CisternAction.Crank=>State.CisternWaterLow?"E / X · subir el agua":"E / X · bajar el agua",
            CisternAction.Ivo=>State.CisternIvoSafe?"E / X · leer el aforo":"E / X · soltar el pasador de Ivo",
            CisternAction.Ledger=>"E / X · mirar bajo las tablillas",
            CisternAction.Wheel=>"E / X · abrir el rebosadero",
            CisternAction.Reply=>"E / X · leer la respuesta de las Cisternas",
            _=>null
        };

        bool TryCisternInteraction(out bool result)
        {
            result=false;
            switch(NearbyCisternAction())
            {
                case CisternAction.Ada:
                    Emit("cistern.conversation",State.CisternReopened
                        ?"Ada: Dos cántaros para cada patio. Ivo vuelve a leer la regla. Hoy puedo dejar uno lleno junto al banco."
                        :State.CisternIvoSafe?"Ada: Ivo ya mide el agua. Deja que baje el lodo antes de abrir el reparto."
                        :"Ada: Vi las dos cintas de Lúa y saqué los cántaros. Ivo quedó al otro lado del paso bajo. La manivela de los Vasos baja el agua.");
                    result=true;
                    return true;
                case CisternAction.Crank:
                    result=ChangeCisternFact(WorldGraph.CisternLow,!State.CisternWaterLow,"cistern.level");
                    return true;
                case CisternAction.Ivo:
                    if (State.CisternIvoSafe)
                    {
                        Emit("cistern.conversation","Ivo dejó la tablilla en el Pozo. Volverá al Patio de los Cálices.");
                        result=true;
                    }
                    else if (State.CisternWaterLow)
                        result=ChangeCisternFact(WorldGraph.CisternRescue,true,"cistern.rescued",30);
                    return true;
                case CisternAction.Ledger:
                    if (State.CisternLedgerRead)
                    {
                        Emit("cistern.conversation","Las tablillas antiguas cuentan turnos de agua. Una marca de tiza las une a la acequia alta.");
                        result=true;
                    }
                    else result=ChangeCisternFact(WorldGraph.CisternSecret,true,"cistern.ledger");
                    return true;
                case CisternAction.Wheel:
                    result=ChangeCisternFact(WorldGraph.CisternRestored,true,"cistern.restored");
                    return true;
                case CisternAction.Reply:
                    Emit("cistern.conversation","Sira: La tablilla azul llegó con las cuentas de Ada. Ya puedo marcar los patios que recibirán agua mañana.");
                    result=true;
                    return true;
                default: return false;
            }
        }

        bool ChangeCisternFact(string id,bool add,string kind,float recovery=0)
        {
            var next=State.Copy();
            next.Restorations=add?WorldGraph.Add(next.Restorations,id):Array.FindAll(next.Restorations,item=>item!=id);
            next.Temporary.Integrity=N.Min(100,Combat.Integrity.Value+recovery);
            if(!Commit(next)) return false;
            if(recovery>0)
            {
                Combat.Integrity.Restore(State.Temporary.Integrity);
                Combat.Player.Health=State.Temporary.Integrity;
            }
            Emit(kind,id);
            return true;
        }

        string CisternObjective()=>!CisternEdition?null:State.Temporary.Space switch
        {
            WorldGraph.WindCourt when State.SignalRestored&&!State.CisternReopened=>"Lúa recibió una cinta de respuesta. Sur · sigue la Acequia Alta.",
            WorldGraph.CisternTrail=>"Este · Patio de los Cálices. Norte · tablillas del Secadero.",
            WorldGraph.CisternRefuge when State.CisternReopened=>"El agua vuelve a los cántaros. Sur · galería hacia el Patio de sobres.",
            WorldGraph.CisternRefuge=>"Habla con Ada en la mesa de cántaros. Este · Arco de Aforos.",
            WorldGraph.CisternDrying=>"Busca las tablillas bajo el tejado. El paso a los Vasos usa la pasarela alta.",
            WorldGraph.CisternArch when Combat.Completed=>"Este · Los Vasos. La manivela queda junto a la orilla oeste.",
            WorldGraph.CisternArch=>"Aparta a Miga de la línea de la cuchara. Usa los pilares para cortar el salpique.",
            WorldGraph.CisternVessels when !Combat.Completed=>"La manivela del oeste cambia el paso y la cobertura. Despeja los Vasos.",
            WorldGraph.CisternVessels when State.CisternWaterLow&&!State.CisternIvoSafe=>"Nivel bajo. Cruza por el sur del vaso. Este · Pozo de Ivo.",
            WorldGraph.CisternVessels when !State.CisternIvoSafe=>"Baja el agua y cruza por el sur del vaso. Este · Pozo de Ivo.",
            WorldGraph.CisternVessels=>"Este · Pozo de Ivo. Norte · pasarela si el nivel está alto.",
            WorldGraph.CisternWell when !State.CisternIvoSafe=>"Suelta el pasador de la escala junto a Ivo.",
            WorldGraph.CisternWell=>"Ivo puede regresar. Este · Rebosadero.",
            WorldGraph.CisternSpillway when State.CisternReopened=>"Norte · galería de retorno. La señal de respuesta llega al Patio de sobres.",
            WorldGraph.CisternSpillway when Combat.Completed=>"Abre el rebosadero con la rueda del este.",
            WorldGraph.CisternSpillway=>"Corta el oleaje detrás de una hoja. Golpea el interior cuando la Bivalva se abra.",
            WorldGraph.CisternGallery when ClosingEdition && PathsEdition &&
                !WorldGraph.Has(State.DiscoveredSpaces,WorldGraph.PathsJunction)=>"Sur · Patio de los Cálices. Desde allí, sigue al Cruce de los Mojones.",
            WorldGraph.CisternGallery=>"Este · Patio de sobres. Sur · Patio de los Cálices.",
            WorldGraph.Delivery when CisternReplyAvailable && !TramaOrientationEdition =>
                "La tablilla de Ada confirma el reparto. Búscala al suroeste.",
            _=>null
        };

        public (string objective, V position, string label, bool active) PatioOrientation
        {
            get
            {
                if (!TramaOrientationEdition || State.Temporary.Space != WorldGraph.Delivery) return default;

                string atrio = AtrioObjective();
                if (atrio != null)
                    return AtrioSiraReportAvailable
                        ? (atrio, VigiliaSira, "Coteja con Sira el nuevo registro", true)
                        : (atrio, default, null, false);
                string vigilia = VigiliaObjective();
                if (vigilia != null)
                    return (vigilia, VigiliaSira, "Ayuda a Sira a marcar el mapa", true);
                if (ArchiveSiraObjective)
                    return (null, ArchiveReturnSiraPosition, "Habla con Sira junto a la mesa", true);
                if (CisternReplyAvailable)
                    return (CisternPatioObjective(), CisternReply, "Tablilla de Ada · suroeste", false);
                if (ArchiveReturnVisible && ArchiveReturnResolved)
                    return (null, ArchiveReturnSiraPosition, "Sira · junto a la mesa", false);
                return default;
            }
        }

        string CisternPatioObjective()
        {
            var next = ExpeditionNextDoor;
            if (next?.To == WorldGraph.CisternGallery)
                return ExpeditionDoorLabel(next) + ". Por el Patio de los Cálices, sigue hacia el Cruce de los Mojones.";
            return next == null ? "La tablilla de Ada está al suroeste, junto al paso de Cisternas." : null;
        }

        string CisternDestination()=>!CisternEdition?null:State.Temporary.Space switch
        {
            WorldGraph.WindCourt when State.SignalRestored&&!State.CisternReopened=>WorldGraph.CisternTrail,
            WorldGraph.CisternTrail=>WorldGraph.CisternRefuge,
            WorldGraph.CisternRefuge=>State.CisternReopened?WorldGraph.CisternGallery:WorldGraph.CisternArch,
            WorldGraph.CisternDrying=>WorldGraph.CisternRefuge,
            WorldGraph.CisternArch when Combat.Completed=>WorldGraph.CisternVessels,
            WorldGraph.CisternVessels when Combat.Completed&&(State.CisternWaterLow||State.CisternIvoSafe)=>WorldGraph.CisternWell,
            WorldGraph.CisternWell when State.CisternIvoSafe=>WorldGraph.CisternSpillway,
            WorldGraph.CisternSpillway when State.CisternReopened=>WorldGraph.CisternGallery,
            WorldGraph.CisternGallery when ClosingEdition && PathsEdition &&
                !WorldGraph.Has(State.DiscoveredSpaces,WorldGraph.PathsJunction)=>WorldGraph.CisternRefuge,
            WorldGraph.CisternGallery=>WorldGraph.Delivery,
            WorldGraph.Delivery when CisternReturnToPaths => WorldGraph.CisternGallery,
            _=>null
        };
    }
}
