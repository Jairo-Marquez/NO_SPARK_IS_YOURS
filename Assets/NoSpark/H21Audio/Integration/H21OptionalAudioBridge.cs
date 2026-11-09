using System;
using System.Collections.Generic;
using UnityEngine;
using NoSpark.H18Audio;
namespace NoSpark.H21Audio
{
    // Uses only the H18AudioPresenter API delivered by CELULAR. No AudioSource, mixer or bus.
    // Cues are transient: registration never plays them and there is no pending-sound queue.
    public sealed class H21OptionalAudioBridge
    {
        static readonly string[] KnownCues={
            "h21.research.clue", "h21.research.chamber", "h21.contract.progress",
            "h21.contract.complete", "h21.protocol.select", "h21.ui.save_error"
        };
        readonly HashSet<string> registered=new HashSet<string>(StringComparer.Ordinal);
        H18AudioPresenter host;
        Func<string,AudioClip,bool> legacyDelivery; // Explicit external delegate, retained for compatibility.
        float nextRegistration;
        public bool Configured=>host && host.isActiveAndEnabled && (legacyDelivery!=null || registered.Count>0);
        public int RegisteredCount=>Configured?registered.Count:0;
        // Real CELULAR API: RegisterExternalCue / PlayExternalCue, both on the EXISTING host.
        // Re-register periodically: H18 clears its catalog on OnEnable, without a lifecycle event.
        public void BindHost(H18AudioPresenter existingHost)
        {
            if(!existingHost || !existingHost.isActiveAndEnabled){Clear();return;}
            if(!ReferenceEquals(host,existingHost)){Clear();host=existingHost;}
            if(registered.Count>0 && Time.unscaledTime<nextRegistration)return;
            registered.Clear();
            foreach(var id in KnownCues)
            {
                var clip=H21CueAssets.Resolve(id);
                if(!clip)continue; // Audio is optional. Never block presentation/gameplay.
                int priority=id=="h21.ui.save_error"?2:id=="h21.contract.complete"?2:1;
                try{if(host.RegisterExternalCue(id,clip,priority,.60f,.16f))registered.Add(id);}
                catch(Exception ex){Debug.LogWarning("H21 optional cue registration: "+ex.GetType().Name);}
            }
            nextRegistration=Time.unscaledTime+1f;
        }
        // Compatibility with the original partial delivery contract. Runtime uses BindHost.
        public void Configure(H18AudioPresenter existingHost,Func<string,AudioClip,bool> actualHostMethod)
        {Clear();host=existingHost;legacyDelivery=actualHostMethod;}
        public void Clear(){host=null;legacyDelivery=null;registered.Clear();nextRegistration=0;}
        public bool TryDeliver(string cue)
        {
            if(!Configured || host.IsMuted || H21CueAssets.ResourceFor(cue)==null)return false;
            if(legacyDelivery!=null)
            {
                var clip=H21CueAssets.Resolve(cue);if(!clip)return false;
                try{return legacyDelivery(cue,clip);}
                catch(Exception ex){Debug.LogWarning("H21 optional host rejected cue: "+ex.GetType().Name);return false;}
            }
            if(!registered.Contains(cue))return false;
            try{host.PlayExternalCue(cue);return true;}
            catch(Exception ex){Debug.LogWarning("H21 optional host playback: "+ex.GetType().Name);return false;}
        }
    }
}
