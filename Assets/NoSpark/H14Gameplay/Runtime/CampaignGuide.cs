using System.Collections.Generic;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.World;

namespace NoSpark.H14Gameplay
{
    public static class CampaignGuide
    {
        public static string Mission(CampaignOperation operation)
        {
            switch(operation)
            {
                case CampaignOperation.Foundry:return "Encender la Fundición";
                case CampaignOperation.Reservoir:return "Devolver el agua";
                case CampaignOperation.Vivero:return "Abrir el Vivero";
                case CampaignOperation.Heart:return "Interrumpir Quietud";
                case CampaignOperation.Archive:return "Recuperar el Archivo";
                default:return "Operación desconocida";
            }
        }

        public static bool Restored(CampaignProfile profile,CampaignOperation operation)
        {
            switch(operation)
            {
                case CampaignOperation.Foundry:return profile.foundryRestored;
                case CampaignOperation.Reservoir:return WorldFacts.Matches(profile,"reservoirRestored");
                case CampaignOperation.Vivero:return profile.viveroRestored;
                case CampaignOperation.Heart:return profile.quietudDefeated;
                case CampaignOperation.Archive:return WorldFacts.Matches(profile,"archiveRestored");
                default:return false;
            }
        }

        public static string Objective(CampaignOperation operation)
        {
            switch(operation)
            {
                case CampaignOperation.Foundry:return "Cruza Vivero, vence a Campana y confirma las tres válvulas de Fundición.";
                case CampaignOperation.Reservoir:return "Cruza Vivero, supera el itinerario elegido y la Bomba madre. Confirma un canal de servicio.";
                case CampaignOperation.Heart:return "Cruza Vivero y Fundición, supera las cuatro salas del Corazón y vence a Quietud. Confirma circulación o conservación en la salida.";
                case CampaignOperation.Vivero:return "Cruza Fundición y Vivero, vence al Jardinero, libera el depósito y confirma el regreso. Siete encuentros y taller en cada distrito.";
                default:return "Cruza Vivero, elige Lectura o Custodia, recupera tres fragmentos y vence al Archivista. Abre el registro y confirma la salida.";
            }
        }

        public static string Result(CampaignOperation operation)
        {
            switch(operation)
            {
                case CampaignOperation.Foundry:return "El horno al noreste vuelve a dar calor y cambia la cerámica del refugio. Custodia, Ritmo, Lanza y Brasa disponibles. Se habilitan Embalse y Archivo.";
                case CampaignOperation.Reservoir:return "El agua vuelve a la canaleta junto al muro norte. Acumuladora, Resina y las ofertas de Semilla y Retorno quedan disponibles donde corresponda.";
                case CampaignOperation.Heart:return "La elección cambia el epílogo visual y su texto. No bloquea piezas y puede revisitarse desde el refugio.";
                case CampaignOperation.Vivero:return "El jardín del refugio abre su servicio. Cercanía, Satélites e Impulso disponibles en las próximas ofertas. Corazón requiere los cuatro servicios confirmados.";
                default:return "El proyector junto al diario vuelve a funcionar. El registro recuperado queda disponible para su consulta.";
            }
        }

        public static string Next(CampaignProfile profile,bool reservoirAvailable,bool archiveAvailable)
        {
            if(!profile.foundryRestored)return "Siguiente objetivo · Encender la Fundición.";
            var choices=new List<string>();
            if(reservoirAvailable && !profile.reservoirRestored)choices.Add(Mission(CampaignOperation.Reservoir));
            if(archiveAvailable && !profile.archiveRestored)choices.Add(Mission(CampaignOperation.Archive));
            if(choices.Count>0)return "Objetivos disponibles · "+string.Join(" / ",choices)+".";
            return "Consulta registros, investiga pistas confirmadas o repite una expedición disponible.";
        }

        public static string Next(CampaignProfile profile,bool reservoirAvailable,bool archiveAvailable,bool viveroAvailable)
        {
            string original=Next(profile,reservoirAvailable,archiveAvailable);
            if(!profile.viveroRestored && viveroAvailable)return original+" También disponible · Abrir el Vivero (Fundición → Vivero).";
            if(profile.ending!=EndingChoice.None)return "Quietud interrumpida · epílogo "+(profile.ending==EndingChoice.Circulation?"circulación":"conservación")+" confirmado. Puedes revisitarlo sin repetir campaña.";
            if(profile.quietudDefeated)return "Quietud vencida · confirma el epílogo desde el refugio o reanuda la salida pendiente.";
            if(profile.HeartReady)return "Cuatro estaciones confirmadas · Interrumpir Quietud disponible.";
            return original;
        }

        public static IEnumerable<string> Journal(CampaignProfile profile)=>Journal(profile,true);

        internal static IEnumerable<string> Journal(CampaignProfile profile,bool includeServices)
        {
            if(profile.quietudDefeated)yield return "Quietud vencida · "+(profile.ending==EndingChoice.None?"elección pendiente":(profile.ending==EndingChoice.Circulation?"circulación":"conservación"));
            if(profile.viveroRestored)yield return "Vivero restaurado · depósito liberado y retorno confirmado. Cercanía, Satélites e Impulso habilitados.";
            if(profile.firstRescue)yield return "Primer rescate confirmado.";
            if(includeServices)
                foreach(var service in RefugeConsequences.Services)
                    if(Restored(profile,service.Operation))yield return service.Title+" · "+Result(service.Operation);
            if(profile.viveroClue)yield return "Pista del Vivero localizada.";
            if(profile.foundryClue)yield return "Pista de Fundición localizada.";
            if(profile.viveroResearch)yield return "Investigación del Vivero completada.";
            if(profile.foundryResearch)yield return "Investigación de Fundición completada.";
            if(RefugeConsequences.ArchiveRecordStatus(profile)==JournalStatus.Read)
                yield return "Registro leído · la orden Quietud aisló sectores. Su motivo concreto sigue abierto.";
        }

        public static string Checkpoint(RunSave run)
        {
            if(run==null)return "Sin intento suspendido.";
            int room=run.session.room;
            var phase=(TrialPhase)run.session.phase;
            string district=run.operation==CampaignOperation.Heart && room>=16?"Corazón":run.operation==CampaignOperation.Vivero?(room<8?"Fundición":"Vivero"):room<8?"Vivero":run.operation==CampaignOperation.Archive?"Archivo":
                run.operation==CampaignOperation.Reservoir?"Embalse":"Fundición";
            string step=run.h08Exploration?"enlace explorable":phase==TrialPhase.Workshop?"taller":
                phase==TrialPhase.Entry?"entrada":"sala resuelta";
            string detail=run.operation==CampaignOperation.Vivero && run.vivero.depotReleased?" · depósito liberado, retorno pendiente":"";
            if(run.livingRoute.Active)detail=" · "+LivingRoute.Label(run.livingRoute.plan)+" · semilla "+run.livingRoute.seed;
            if(run.operation==CampaignOperation.Archive && room>=8)
            {
                int mask=run.archive.fragments;
                int fragments=(mask&1)+((mask>>1)&1)+((mask>>2)&1);
                detail=" · "+ArchiveProgress.WingName(run.archive.wing)+" · "+fragments+"/3 fragmentos";
                if(run.archive.recordOpened)detail+=" · registro abierto, retorno pendiente";
            }
            if(run.foundryApproach!=FoundryApproach.Unset)
                detail+=run.foundryApproach==FoundryApproach.Ceded?" · energía cedida":" · energía conservada";
            bool guardian=run.operation==CampaignOperation.Reservoir &&
                room==(run.livingRoute.Active?LivingRoute.BossRoom:ReservoirProgress.ArenaRoom);
            return Mission(run.operation)+" · "+district+" · "+step+
                (guardian?" de Bomba madre":" "+(room%8+1))+" · "+run.economy.money+" remaches"+detail;
        }
    }
}
