using UnityEngine;
using NoSpark.H21Gameplay;
using NoSpark.H21Presentation;
namespace NoSpark.H25Presentation
{
    // Read-only: stages with no authoritative evidence stay unknown.
    public static class H25JourneyView
    {
        public static string Stage(H21PresentationSnapshot s)
        {
            if(s==null)return "unknown";
            if(s.operationSuspended)return "return"; // In refuge, a suspended operation is waiting.
            if(s.contextId=="refuge" && string.IsNullOrEmpty(s.activityId))return "refuge";
            if(s.Campaign!=null)
            {
                if(s.Campaign.rewardPending && s.Campaign.phaseId=="cleared")return "reward";
                switch(s.Campaign.phaseId)
                {case "preparing":case "workshop":return "prepare";case "combat":return "encounter";
                 case "exit_required":return "extract";case "cleared":return "return";case "defeated":case "finished":return "return";}
            }
            if(!string.IsNullOrEmpty(s.operationId) && s.contextId!="refuge")
            {
                if(s.phaseId=="intro")return "prepare";
                if(s.phaseId=="combat")return "encounter";
                if(s.phaseId=="return")return "return";
                if(s.roomIndex>=0)return "depart"; // Room observed, not an asserted extraction.
            }
            return "unknown";
        }
        public static string Resource(string stage)
        {
            switch(stage){case "refuge":case "prepare":case "depart":case "encounter":case "extract":case "reward":case "return":return "NoSpark/H25Presentation/"+stage;default:return null;}
        }
        public static string Caption(string stage)
        {
            switch(stage){case "refuge":return "Refugio · consulta la ruta desde el menú original";
            case "prepare":return "Preparación observada · confirma desde el menú original";
            case "depart":return "Operación activa · sala registrada";
            case "encounter":return "Encuentro activo · observa avisos del escenario";
            case "extract":return "Objetivo resuelto · confirma la extracción en la salida";
            case "reward":return "Encuentro confirmado · resuelve la oferta antes de avanzar";
            case "return":return "Regreso o suspensión · verifica la operación en el menú";
            default:return "Etapa sin evidencia suficiente";}
        }
        public static bool Draw(Rect area,ref Vector2 scroll,H21PresentationSnapshot s)
        {
            string stage=Stage(s);if(stage=="unknown" || !H21ReadableCard.ValidRect(area))return false;
            string detail=s.operationSuspended?"Existe un intento suspendido. Reanudar o sustituir corresponde al menú de operación.":
                !string.IsNullOrEmpty(s.operationId)?"Operación: "+s.operationId+(s.roomIndex>=0?" · sala "+s.roomIndex:""):"No hay operación confirmada en esta tarjeta.";
            H21ReadableCard.Draw(area,ref scroll,"Recorrido · "+Caption(stage),Resource(stage),s.phaseId,
                detail,0,0,false,false,s.Campaign?.nextAction??"");return true;
        }
    }
}
