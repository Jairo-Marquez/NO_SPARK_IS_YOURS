using UnityEngine;
using NoSpark.H21Gameplay;
using NoSpark.H21Presentation;
namespace NoSpark.H26Presentation
{
    public static class H26ObjectiveView
    {
        public static string Resource(H21PresentationSnapshot s)
        {
            if(s==null)return "NoSpark/H26Presentation/unknown";
            if(s.operationSuspended)return "NoSpark/H26Presentation/suspended";
            if(s.phaseId=="locked")return "NoSpark/H26Presentation/blocked";
            if(s.loanActive)return "NoSpark/H26Presentation/loan";
            if(s.required>0)return "NoSpark/H26Presentation/progress";
            return string.IsNullOrEmpty(s.currentObjective)?"NoSpark/H26Presentation/unknown":"NoSpark/H26Presentation/objective";
        }
        public static string Objective(H21PresentationSnapshot s)
        {
            if(s==null)return "Sin datos confirmados";
            if(s.operationSuspended)return "Intento suspendido; la reanudación se gestiona en el menú original.";
            if(s.phaseId=="locked")return "Acceso bloqueado; consulta los requisitos en el menú original.";
            if(string.IsNullOrEmpty(s.currentObjective))return "Objetivo no publicado por gameplay.";
            return s.currentObjective;
        }
        public static string Detail(H21PresentationSnapshot s)
        {
            if(s==null)return "Estado desconocido";
            string progress=s.required>0?"Progreso observado: "+Mathf.Max(0,s.progress)+" / "+s.required+". ":"Progreso no disponible. ";
            string loan=s.loanActive?"Préstamo temporal; no es mejora permanente. ":"";
            string hint=s.hintState=="principle"?"Pista de principio solicitada. ":s.hintState=="solution"?"Consulta la solución en la actividad. ":"";
            string action=s.Campaign?.nextAction??"";
            if(s.Campaign?.exitConfirmed==true)action="Extracción confirmada. "+action;
            else if(s.Campaign?.exitReady==true)action="Falta confirmar la extracción. "+action;
            return progress+loan+hint+action;
        }
        public static bool Draw(Rect area,ref Vector2 scroll,H21PresentationSnapshot s)
        {
            if(!H21ReadableCard.ValidRect(area))return false;
            H21ReadableCard.Draw(area,ref scroll,"Objetivo · "+(s?.districtId??"sin distrito"),Resource(s),s?.phaseId??"unknown",
                Objective(s),s?.progress??0,s?.required??0,s!=null && s.loanActive,false,Detail(s));return true;
        }
    }
}
