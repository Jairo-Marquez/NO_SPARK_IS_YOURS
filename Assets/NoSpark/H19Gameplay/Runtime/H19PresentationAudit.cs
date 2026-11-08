using System;
using System.Collections.Generic;
using NoSpark.H18Gameplay;
using UnityEngine;
namespace NoSpark.H19Gameplay
{
    // Read-only consumer. It never changes colliders, progression, mixer or signals.
    public static class H19PresentationAudit
    {
        [Serializable] public sealed class Entry { public string id,path,status; }
        [Serializable] public sealed class Result
        {
            public string unity,scene;
            public Entry[] entries;
            public int missing;
            public bool catalogueValid;
        }
        [Serializable] sealed class Cue { public string id; }
        [Serializable] sealed class Catalogue { public Cue[] cues; }
        public static Result Capture()
        {
            var rows=new List<Entry>();var ids=new HashSet<string>();int missing=0;
            foreach(string id in GardenArt.Ids)
            {
                string path="NoSpark/H18Presentation/"+id;
                bool found=Resources.Load<Sprite>(path);
                rows.Add(new Entry{id=id,path=path,status=found?"FOUND":"FALLBACK"});
                if(!found)missing++;
            }
            var asset=Resources.Load<TextAsset>("NoSpark/H18Audio/CueMix_H18");
            Catalogue catalogue=null;
            if(asset)try{catalogue=JsonUtility.FromJson<Catalogue>(asset.text);}catch(ArgumentException){}
            bool valid=catalogue?.cues!=null && catalogue.cues.Length==24;
            if(catalogue?.cues!=null)foreach(var cue in catalogue.cues)
            {
                if(cue==null || string.IsNullOrEmpty(cue.id) || !ids.Add(cue.id)){valid=false;continue;}
                string path="NoSpark/H18Audio/"+cue.id;
                bool found=Resources.Load<AudioClip>(path);
                rows.Add(new Entry{id=cue.id,path=path,status=found?"FOUND":"SILENT_FALLBACK"});
                if(!found)missing++;
            }
            return new Result{unity=Application.unityVersion,scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().path,entries=rows.ToArray(),missing=missing,catalogueValid=valid};
        }
    }
}
