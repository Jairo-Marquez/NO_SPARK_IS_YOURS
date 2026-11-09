using System.Text;
using UnityEngine;
using NoSpark.Operation;
using NoSpark.H21Presentation;
namespace NoSpark.H24Presentation
{
    // A small read-only status in the actual reserved H21 refuge card, NOT a new campaign menu.
    // No buttons, no attempt to infer equipment/seed, no campaign mutation.
    public static class H24CampaignSummary
    {
        static readonly CampaignOperation[] Operations={CampaignOperation.Foundry,CampaignOperation.Reservoir,
            CampaignOperation.Archive,CampaignOperation.Vivero,CampaignOperation.Heart};
        static readonly string[] Titles={"Fundición","Embalse","Archivo","Vivero","Corazón"};
        public static string Build(CampaignProfile profile)
        {
            if(profile==null)return "No hay perfil confirmado para mostrar.";
            var b=new StringBuilder();
            for(int i=0;i<Operations.Length;i++)
            {
                if(i>0)b.Append(" · ");
                b.Append(Titles[i]).Append(": ").Append(H24CampaignView.Restored(profile,Operations[i])?"restaurado":"pendiente");
            }
            if(profile.quietudDefeated && profile.ending==EndingChoice.None)
                b.Append(" · Elección final aún sin confirmar");
            if(H24CampaignView.EndingResource(profile)!=null)
                b.Append(" · Final registrado: ").Append(profile.ending==EndingChoice.Circulation?"Circulación":"Conservación");
            return b.ToString();
        }
        public static bool Draw(Rect slot,ref Vector2 scroll,OperationDirector owner)
        {
            if(!owner || owner.Save?.profile==null || !H21ReadableCard.ValidRect(slot))return false;
            H21ReadableCard.Draw(slot,ref scroll,"Campaña · registro del perfil",
                "NoSpark/H14Presentation/map_sector_heart","unknown",Build(owner.Save.profile),
                0,0,false,false,"Vista informativa. Las acciones siguen en el menú original.");
            return true;
        }
    }
}
