using UnityEngine;
using NoSpark.Operation;
using NoSpark.H21Presentation;
namespace NoSpark.H24Presentation
{
    public static class H24CampaignView
    {
        public static string EndingResource(CampaignProfile profile)
        {
            if(profile==null || !profile.quietudDefeated)return null;
            if(profile.ending==EndingChoice.Circulation)return "NoSpark/H24Presentation/epilogue_circulation";
            if(profile.ending==EndingChoice.Conservation)return "NoSpark/H24Presentation/epilogue_conservation";
            return null;
        }
        public static bool Restored(CampaignProfile p,CampaignOperation op)
        {
            if(p==null)return false;
            switch(op){case CampaignOperation.Foundry:return p.foundryRestored;case CampaignOperation.Reservoir:return p.reservoirRestored;
            case CampaignOperation.Archive:return p.archiveRestored;case CampaignOperation.Vivero:return p.viveroRestored;
            case CampaignOperation.Heart:return p.quietudDefeated && p.ending!=EndingChoice.None;default:return false;}
        }
        public static bool DrawOperation(Rect slot,ref Vector2 scroll,OperationDirector owner,CampaignOperation operation)
        {
            if(!owner || !owner.Session || !owner.Session.Player || owner.Save?.profile==null)return false;
            bool available=false;string title,icon;
            switch(operation)
            {
                case CampaignOperation.Foundry:title="Encender la Fundición";icon="ui_mission_foundry";available=owner.CanUseCampaign;break;
                case CampaignOperation.Reservoir:title="Devolver el agua";icon="ui_mission_reservoir";available=owner.ReservoirAvailable;break;
                case CampaignOperation.Archive:title="Recuperar el Archivo";icon="ui_mission_archive";available=owner.ArchiveAvailable;break;
                case CampaignOperation.Vivero:title="Abrir el Vivero";icon="map_sector_vivero";available=owner.ViveroAvailable;break;
                case CampaignOperation.Heart:title="Interrumpir Quietud";icon="map_sector_heart";available=owner.HeartAvailable;break;
                default:return false;
            }
            bool restored=Restored(owner.Save.profile,operation);
            string phase=restored?"completed":available?"available":"locked";
            string suspended=owner.Save.run!=null?"Hay un intento suspendido; la selección y sustitución pertenecen al panel de operación.":"";
            H21ReadableCard.Draw(slot,ref scroll,title,"NoSpark/H14Presentation/"+icon,phase,
                restored?"Hito confirmado en el perfil.":available?"Consulta equipo, ruta y riesgos antes de salir.":"La autoridad aún no habilita esta operación.",
                0,0,false,restored,suspended);return true;
        }
        public static bool DrawEnding(Rect area,CampaignProfile profile)
        {
            if(Event.current==null)return false;
            var path=EndingResource(profile);if(path==null)return false;
            var sprite=H21ReadableCard.Sprite(path);if(!sprite)return false;
            GUI.DrawTexture(area,sprite.texture,ScaleMode.ScaleToFit,true);return true;
        }
    }
}
