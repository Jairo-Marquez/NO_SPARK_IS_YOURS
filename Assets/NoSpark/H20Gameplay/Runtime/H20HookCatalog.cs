namespace NoSpark.H20Gameplay
{
    public static class H20HookCatalog
    {
        public static readonly string[] Ids={"podador_alert","sembrador_alert","corredor_alert","nido_alert","brote_alert","depot_frame","service_glow","ui_focus","ui_disabled","ui_continue","ui_save_ok","ui_save_error","ui_mission_locked","ui_workshop"};
        public static string UnavailableReason(string id)
        {
            if(id=="nido_alert")return "Nido no tiene preaviso canónico; su temporizador de brotes no es una advertencia.";
            if(id=="brote_alert")return "Core transforma Brote en Podador antes de Initialize; no hay identidad original estable. Se conserva el aviso Podador real.";
            return null;
        }
    }
}
