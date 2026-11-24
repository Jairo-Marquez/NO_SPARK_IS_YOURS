using System;
using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Audio
    {
        readonly bool finalAudio=IntegrationReview.Selected;
        AudioSource serviceCue,openingCue,damageCue;
        sealed class Admission {public string clip;public double dsp;public long samples;}
        readonly Dictionary<AudioSource,Admission> admissions=new Dictionary<AudioSource,Admission>();
        readonly List<AudioSource> endedVoices=new List<AudioSource>();
        readonly List<VoiceEvidence> voiceEvidence=new List<VoiceEvidence>();long voiceSerial;
        public IReadOnlyList<VoiceEvidence> VoiceEvents=>voiceEvidence;
        void InitializeIntegrationVoices()
        {
            if(!finalAudio||!Atmospheric)return;
            serviceCue=Source("T06.5 · confirmación de servicio");openingCue=Source("T06.5 · apertura del guardián");damageCue=Source("T06.5 · daño y derrota");
            serviceCue.priority=45;openingCue.priority=50;damageCue.priority=55;
        }
        void VoiceTrace(string phase,AudioSource source,string clip,long startSamples=0)
        {
            if(!finalAudio||!Atmospheric)return;if(voiceEvidence.Count>=4096)voiceEvidence.RemoveRange(0,1024);
            var probe=source?source.GetComponent<RenderedVoiceProbe>():null;
            voiceEvidence.Add(new VoiceEvidence{serial=++voiceSerial,phase=phase,channel=source?source.name:"",clip=clip,dsp=AudioSettings.dspTime,tick=atmosphereHost.Session.Tick,generation=atmosphereHost.Session.Generation,processedSamples=probe?probe.ProcessedSamples-startSamples:0,isPlaying=source&&source.isPlaying,isVirtual=source&&source.isVirtual});
        }
        void TrackStop(AudioSource source,string reason)
        {
            if(!finalAudio||!source||!admissions.TryGetValue(source,out var a))return;
            VoiceTrace(!paused&&!source.isPlaying?"completed":reason,source,a.clip,a.samples);admissions.Remove(source);
        }
        void TrackStart(AudioSource source,string id)
        {
            if(!finalAudio)return;var probe=source.GetComponent<RenderedVoiceProbe>();admissions[source]=new Admission{clip=id,dsp=AudioSettings.dspTime,samples=probe?probe.ProcessedSamples:0};VoiceTrace("admitted",source,id);
        }
        void TrackCompletions()
        {
            if(!finalAudio||paused)return;endedVoices.Clear();foreach(var e in admissions)if(!e.Key||!e.Key.isPlaying)endedVoices.Add(e.Key);foreach(var s in endedVoices)TrackStop(s,"completed");
        }
        bool IntegrationCriticalPlay(string id,int priority,float gain,string origin)
        {
            if(!finalAudio||!Atmospheric)return false;
            AudioSource source=(id.StartsWith("restore_",StringComparison.Ordinal)||id=="final_confirm"||EcosReview.Selected&&(id=="ecos_service"||id=="ecos_confirm"))?serviceCue:id=="quietud_open"||id=="campana_open"||id=="bomba_open"?openingCue:id=="damage"||id=="defeat"?damageCue:null;
            if(!source)return false;TrackCompletions();
            if(disposed||paused){SuppressedCues++;ATrace(origin,id,gain,priority,false);VoiceTrace("suppressed.paused",source,id);return true;}
            TrackStop(source,"interrupted.same-category");source.Stop();source.clip=AClip(id);source.volume=gain*ReviewProfiles.Master*ReviewProfiles.Effects;source.Play();TrackStart(source,id);AcceptedCues++;ATrace(origin,id,gain,priority,true);return true;
        }
        void IntegrationContextStop()
        {
            if(!finalAudio)return;foreach(var source in new[]{serviceCue,openingCue,damageCue})if(source){TrackStop(source,"interrupted.context");source.Stop();source.clip=null;}
        }
        void IntegrationVoiceGains()
        {
            if(!finalAudio)return;foreach(var source in new[]{serviceCue,openingCue,damageCue})if(source)source.volume=(source==openingCue?.43f:.5f)*ReviewProfiles.Master*ReviewProfiles.Effects;
        }
        [Serializable] public sealed class VoiceEvidence {public long serial,tick,processedSamples;public int generation;public string phase,channel,clip;public double dsp;public bool isPlaying,isVirtual;}
    }
}
