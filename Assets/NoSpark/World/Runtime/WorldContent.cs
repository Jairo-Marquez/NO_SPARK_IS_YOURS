using System;
using System.Collections.Generic;
using NoSpark.Operation;
using UnityEngine;
namespace NoSpark.World
{
    [Serializable] public class WorldVariant{public string when;public string[] lines;}
    [Serializable] public class WorldResident{public string id,name,role;public WorldVariant[] variants;}
    [Serializable] public class WorldRecord{public string id,title,when;public string[] lines;}
    [Serializable] public class WorldContent
    {
        public int version;public string[] intro,introRestored;public WorldResident[] residents;public WorldRecord[] records;
        public bool Validate()
        {
            if(version!=1 || intro==null || intro.Length==0 || introRestored==null || introRestored.Length==0 || residents==null || residents.Length!=3 || records==null)return false;
            var ids=new HashSet<string>();
            foreach(var resident in residents)
            {if(resident==null || string.IsNullOrEmpty(resident.name) || string.IsNullOrEmpty(resident.id) || !ids.Add(resident.id) || resident.variants==null || resident.variants.Length==0)return false;
             bool fallback=false;foreach(var variant in resident.variants){if(variant==null || !WorldFacts.Known(variant.when) || variant.lines==null || variant.lines.Length==0)return false;if(variant.when=="always")fallback=true;}if(!fallback)return false;}
            foreach(var record in records)if(record==null || string.IsNullOrEmpty(record.id) || !ids.Add(record.id) || !WorldFacts.Known(record.when) || record.lines==null || record.lines.Length==0)return false;
            return true;
        }
    }
    public enum SectorState{Blocked,Available,PendingRestoration,Restored}
    public static class WorldFacts
    {
        public const string ArchiveRecordId="world.record.archive.quietud";

        public static bool Known(string tag)=>tag=="always" || tag=="firstRescue" || tag=="foundryRestored" ||
            tag=="reservoirRestored" || tag=="archiveRestored" || tag=="clue" || tag=="research";

        public static bool Matches(CampaignProfile p,string tag)=>tag=="always" || tag=="firstRescue" && p.firstRescue ||
            tag=="foundryRestored" && p.foundryRestored || tag=="reservoirRestored" && p.foundryRestored && p.reservoirRestored ||
            tag=="archiveRestored" && p.foundryRestored && p.archiveRestored || tag=="clue" && (p.viveroClue || p.foundryClue) ||
            tag=="research" && (p.viveroResearch || p.foundryResearch);

        public static WorldVariant Dialogue(CampaignProfile p,WorldResident r)
        {
            WorldVariant primary=null;
            var lines=new List<string>();
            string newFacts="";
            foreach(var v in r.variants)
            {
                if(!Matches(p,v.when))continue;
                if(primary==null){primary=v;lines.AddRange(v.lines);}
                else if(v.when!="always")lines.Add(v.lines[0]);
                if(v.when=="reservoirRestored")newFacts+="-E";
                if(v.when=="archiveRestored")newFacts+="-A";
            }
            if(primary==null)return null;
            string key=primary.when+"-"+(p.firstRescue?"R":"r")+(p.foundryRestored?"F":"f")+(p.viveroClue?"V":"v")+(p.foundryClue?"C":"c")+(p.viveroResearch?"I":"i")+(p.foundryResearch?"J":"j");
            return new WorldVariant{when=key+newFacts,lines=lines.ToArray()};
        }
        public static bool Seen(CampaignProfile p,string id)=>p.worldSeen!=null && Array.IndexOf(p.worldSeen,id)>=0;
        public static SectorState Sector(CampaignProfile p,int index,bool reservoirAvailable=false,bool archiveAvailable=false)
        {
            if(index==0)return p.viveroRestored?SectorState.Restored:SectorState.PendingRestoration;
            if(index==4 && p.HeartReady)return SectorState.Available;
            if(index==1)return p.foundryRestored?SectorState.Restored:SectorState.Available;
            if(index==2 && p.foundryRestored)
                return p.reservoirRestored?SectorState.Restored:reservoirAvailable?SectorState.Available:SectorState.Blocked;
            if(index==3 && p.foundryRestored)
                return p.archiveRestored?SectorState.Restored:archiveAvailable?SectorState.Available:SectorState.Blocked;
            return index==5?SectorState.Available:SectorState.Blocked;
        }
        public static string Status(SectorState s)=>s==SectorState.Restored?"RESTAURADO":s==SectorState.Available?"DISPONIBLE":s==SectorState.PendingRestoration?"ESTACIÓN PENDIENTE · ruta accesible":"BLOQUEADO · contenido futuro";
        public static bool Near(Vector2 player,Vector2 point)=>Vector2.Distance(player,point)<=1.15f;
    }
}
