using UnityEngine;
using NoSpark.H21Gameplay;
using NoSpark.H21Presentation;
namespace NoSpark.H28Presentation
{
    public static class H28ContinuityView
    {
        public static string State(H21PresentationSnapshot s)
        {
            if(s==null)return "no_data";
            if(s.Campaign?.saveStatus=="write_failed" || s.Campaign?.saveStatus=="unavailable")return "save_error";
            if(s.operationSuspended)return "suspended";
            if(s.Campaign?.saveStatus=="saved")return "confirmed";
            if(s.AudioCueId=="h21.ui.save_error")return "save_error"; // Transient confirmed failure cue only.
            if(s.firstRewardConfirmed)return "confirmed"; // Profile fact; never interpreted as new reward event.
            return "no_data";
        }
        public static string Text(H21PresentationSnapshot s)
        {
            if(s==null)return "Datos no disponibles.";
            if(s.Campaign?.saveStatus=="unavailable")return "No se pudo cargar el guardado. Conserva el archivo original y reintenta su lectura.";
            if(s.Campaign?.saveStatus=="write_failed")return "No se confirmó el guardado. El punto anterior se conserva; reintenta desde la operación.";
            if(s.operationSuspended)return "Intento suspendido en el refugio. El menú de operación decide la reanudación.";
            if(s.Campaign?.saveStatus=="saved")return "Última escritura confirmada por la operación.";
            if(s.AudioCueId=="h21.ui.save_error")return "Error de guardado informado por gameplay; conserva el punto anterior.";
            if(s.phaseId=="failed")return "Intento fallido; el estado del guardado no está confirmado.";
            if(s.firstRewardConfirmed)return "Registro ya presente en el perfil. No indica recompensa nueva.";
            return "Sin confirmación de guardado, retorno o recompensa.";
        }
        public static bool Draw(Rect area,ref Vector2 scroll,H21PresentationSnapshot s)
        {
            if(!H21ReadableCard.ValidRect(area))return false;
            H21ReadableCard.Draw(area,ref scroll,"Continuidad · estado registrado","NoSpark/H28Presentation/"+State(s),s?.phaseId??"unknown",
                Text(s),s?.progress??0,s?.required??0,false,false,"No se escriben partidas ni se ejecutan acciones desde esta tarjeta.");return true;
        }
    }
}
