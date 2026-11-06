using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.World;
using UnityEngine;

[assembly: InternalsVisibleTo("NoSpark.H15Gameplay.Tests")]

namespace NoSpark.H14Gameplay
{
    internal enum JournalStatus { Locked, New, Read }

    internal sealed class ServiceConfirmation
    {
        internal readonly CampaignOperation Operation;
        internal readonly string Title;
        internal readonly string ReadKey;
        internal readonly string ResidentSpritePrefix;

        internal ServiceConfirmation(CampaignOperation operation,string title,string readKey,string residentSpritePrefix)
        {
            Operation=operation;
            Title=title;
            ReadKey=readKey;
            ResidentSpritePrefix=residentSpritePrefix;
        }

        internal JournalStatus Status(CampaignProfile profile)=>
            RefugeConsequences.ReadingStatus(profile,ReadKey,CampaignGuide.Restored(profile,Operation));

        internal bool MarkRead(OperationDirector owner)=>
            Status(owner.Save.profile)!=JournalStatus.Locked && owner.MarkWorldSeen(ReadKey);
    }

    internal sealed class RefugeConsequences
    {
        // The Fundición entry reuses the published record key. The other services have independent keys.
        internal static readonly IReadOnlyList<ServiceConfirmation> Services=Array.AsReadOnly(new[]{
            new ServiceConfirmation(CampaignOperation.Foundry,"Fundición restaurada","world.record.kiln","resident_maintenance"),
            new ServiceConfirmation(CampaignOperation.Reservoir,"Embalse restaurado","world.record.service.reservoir","resident_survey"),
            new ServiceConfirmation(CampaignOperation.Archive,"Archivo restaurado","world.record.service.archive","resident_archive")
        });

        readonly Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>();

        internal static JournalStatus ReadingStatus(CampaignProfile profile,string readKey,bool available)
        {
            if(!available)return JournalStatus.Locked;
            return WorldFacts.Seen(profile,readKey)?JournalStatus.Read:JournalStatus.New;
        }

        internal static JournalStatus ArchiveRecordStatus(CampaignProfile profile)=>
            ReadingStatus(profile,WorldFacts.ArchiveRecordId,WorldFacts.Matches(profile,"archiveRestored"));

        internal static string JournalSpriteId(JournalStatus status)
        {
            switch(status)
            {
                case JournalStatus.New:return "journal_new";
                case JournalStatus.Read:return "journal_read";
                default:return "journal_locked";
            }
        }

        internal Sprite SpriteFor(string id)
        {
            if(!sprites.TryGetValue(id,out var sprite))
            {
                sprite=Resources.Load<Sprite>("NoSpark/H15Presentation/"+id);
                sprites.Add(id,sprite);
            }
            return sprite;
        }

        internal void Build(Transform root,StageVisuals visuals,CampaignProfile profile)
        {
            for(int i=0;i<Services.Count;i++)
            {
                var service=Services[i];
                string state=CampaignGuide.Restored(profile,service.Operation)?"_confirmed":"_idle";
                Place(root,visuals,service.ResidentSpritePrefix+state,TramaRefuge.Points[i]+new Vector2(-.68f,.24f),
                    new Vector2(.32f,.32f),10);
            }

            if(CampaignGuide.Restored(profile,CampaignOperation.Foundry))
                Place(root,visuals,"refuge_foundry_afterglow",new Vector2(7.42f,1.17f),new Vector2(1.05f,.24f),6);
            if(CampaignGuide.Restored(profile,CampaignOperation.Reservoir))
                Place(root,visuals,"refuge_reservoir_ripple",new Vector2(5.5f,3.53f),new Vector2(.85f,.20f),6);
            if(CampaignGuide.Restored(profile,CampaignOperation.Archive))
                Place(root,visuals,"refuge_archive_projection",new Vector2(6.16f,-.16f),new Vector2(.46f,.49f),6);
        }

        void Place(Transform root,StageVisuals visuals,string id,Vector2 position,Vector2 size,int order)
        {
            var sprite=SpriteFor(id);
            if(!sprite)return;
            var bounds=sprite.bounds;
            float scale=Mathf.Min(size.x/bounds.size.x,size.y/bounds.size.y);
            var renderer=visuals.MakeSprite(id,root,position-(Vector2)bounds.center*scale,Vector2.one,Color.white,order);
            renderer.sprite=sprite;
            renderer.transform.localScale=new Vector3(scale,scale,1);
        }
    }
}
