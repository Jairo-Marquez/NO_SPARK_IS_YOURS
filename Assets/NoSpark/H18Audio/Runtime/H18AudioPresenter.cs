using System;
using System.Collections;
using System.Collections.Generic;
using NoSpark.H18Signals;
using UnityEngine;

namespace NoSpark.H18Audio
{
    // Optional presentation-only component. Add explicitly during audited integration.
    // No bootstrap, save access, progression flags, event emission or gameplay dependency.
    [DisallowMultipleComponent]
    public sealed class H18AudioPresenter : MonoBehaviour
    {
        [Serializable] public sealed class Cue
        {
            public string id;
            public bool loop;
            public int priority;
            public float gain;
            public float cooldown;
        }
        [Serializable] sealed class CueCatalog { public Cue[] cues; }
        [Range(0,1)] public float master = .7f;
        [Range(0,1)] public float ambience = .5f;
        [Range(0,1)] public float signals = .65f;
        [SerializeField] bool muted;
        [SerializeField, Range(.1f,5)] float crossfadeSeconds = 2;
        static H18AudioPresenter active;
        readonly Dictionary<string,Cue> cues = new Dictionary<string,Cue>();
        readonly Dictionary<string,AudioClip> clips = new Dictionary<string,AudioClip>();
        readonly Dictionary<string,float> last = new Dictionary<string,float>();
        AudioSource[] beds, voices;
        AudioSource layer;
        int bedIndex;
        readonly int[] voicePriority = new int[4];
        readonly float[] voiceTime = new float[4];
        readonly float[] voiceGain = new float[4];
        readonly float[] bedWeight = new float[2];
        readonly float[] bedGain = new float[2];
        float layerGain;
        float duck = 1;
        public bool IsMuted => muted;
        string wantedBed, wantedLayer;
        Coroutine fading;

        void OnEnable()
        {
            if(active && active != this) { enabled = false; return; }
            active = this;
            try
            {
                var data = Resources.Load<TextAsset>("NoSpark/H18Audio/CueMix_H18");
                var catalog = data ? JsonUtility.FromJson<CueCatalog>(data.text) : null;
                cues.Clear();
                if(catalog?.cues != null)
                    foreach(var cue in catalog.cues)
                        if(cue != null && !string.IsNullOrEmpty(cue.id)) cues[cue.id] = cue;
                if(beds == null)
                {
                    beds = new[]{ MakeSource(), MakeSource() };
                    layer = MakeSource();
                    voices = new[]{ MakeSource(), MakeSource(), MakeSource(), MakeSource() };
                }
                H18SignalBus.OnCue += Receive;
            }
            catch(Exception ex) { Debug.LogWarning("H18 audio unavailable: " + ex.Message); }
        }
        AudioSource MakeSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false; source.spatialBlend = 0; source.volume = 0;
            source.ignoreListenerPause = false;
            return source;
        }
        void OnDisable()
        {
            H18SignalBus.OnCue -= Receive;
            if(fading != null) StopCoroutine(fading);
            fading = null;
            StopSources();
            if(active == this) active = null;
            wantedBed = wantedLayer = null;
        }
        AudioClip Clip(string id)
        {
            if(clips.TryGetValue(id,out var clip)) return clip;
            try { clip = Resources.Load<AudioClip>("NoSpark/H18Audio/" + id); }
            catch(Exception) { clip = null; }
            clips[id] = clip;
            return clip;
        }
        public bool RegisterExternalCue(string id,AudioClip clip,int priority=1,float gain=.65f,float cooldown=.12f)
        {
            if(string.IsNullOrEmpty(id) || !(id.StartsWith("h21.",StringComparison.Ordinal) || id.StartsWith("h22.",StringComparison.Ordinal) || id.StartsWith("h23.",StringComparison.Ordinal) || id.StartsWith("h24.",StringComparison.Ordinal)) || !clip || float.IsNaN(gain) || float.IsNaN(cooldown))return false;
            cues[id]=new Cue{id=id,loop=false,priority=Mathf.Clamp(priority,0,2),gain=Mathf.Clamp01(gain),cooldown=Mathf.Max(.08f,cooldown)};clips[id]=clip;return true;
        }
        public void PlayExternalCue(string id){if(!string.IsNullOrEmpty(id) && id.StartsWith("h",StringComparison.Ordinal))Receive(id);}
        void Receive(string id)
        {
            if(!isActiveAndEnabled || beds == null)return;
            // Control event, not a sound cue: close the combat layer on encounter exit.
            if(id == "combat_layer_stop") { StopCombatLayer(); return; }
            if(!cues.TryGetValue(id,out var cue))return;
            if(cue.loop)
            {
                if(id.StartsWith("combat_",StringComparison.Ordinal))
                {
                    if(wantedLayer == id) return;
                    wantedLayer = id;
                    if(muted) return;
                    layer.Stop(); layer.clip = Clip(id); layer.loop = true;
                    layerGain = Mathf.Clamp01(cue.gain);
                    if(layer.clip) layer.Play();
                }
                else
                {
                    if(wantedBed == id) return;
                    wantedBed = id;
                    if(!muted) StartBed(cue);
                }
                return;
            }
            if(muted) return;
            float now = Time.unscaledTime;
            if(last.TryGetValue(id,out float previous) && now-previous < Mathf.Max(.08f,cue.cooldown)) return;
            var clip = Clip(id); if(!clip) return;
            int slot = -1;
            for(int i=0;i<voices.Length;i++) if(!voices[i].isPlaying) { slot=i; break; }
            if(slot<0)
            {
                slot=0;
                for(int i=1;i<voices.Length;i++)
                    if(voicePriority[i]<voicePriority[slot] ||
                        voicePriority[i]==voicePriority[slot] && voiceTime[i]<voiceTime[slot]) slot=i;
                if(voicePriority[slot]>cue.priority) return;
            }
            last[id] = now;
            voices[slot].Stop(); voices[slot].clip=clip; voices[slot].loop=false;
            voicePriority[slot]=cue.priority; voiceTime[slot]=now;
            voiceGain[slot]=Mathf.Clamp01(cue.gain);
            voices[slot].priority=128-Mathf.Clamp(cue.priority,0,3)*24;
            voices[slot].volume=Mathf.Clamp01(master)*Mathf.Clamp01(signals)*voiceGain[slot];
            voices[slot].Play();
        }
        void StartBed(Cue cue)
        {
            var clip = Clip(cue.id); if(!clip) return;
            if(fading != null) StopCoroutine(fading);
            int next = 1-bedIndex;
            beds[next].Stop(); beds[next].clip=clip; beds[next].loop=true;
            bedWeight[next]=0; bedGain[next]=Mathf.Clamp01(cue.gain); beds[next].volume=0;
            beds[next].Play();
            fading=StartCoroutine(FadeBed(bedIndex,next)); bedIndex=next;
        }
        IEnumerator FadeBed(int old,int next)
        {
            float elapsed=0, previous=bedWeight[old];
            while(elapsed<crossfadeSeconds)
            {
                elapsed+=Time.unscaledDeltaTime;
                float t=Mathf.Clamp01(elapsed/Mathf.Max(.1f,crossfadeSeconds));
                bedWeight[old]=previous*(1-t); bedWeight[next]=t;
                yield return null;
            }
            beds[old].Stop(); bedWeight[old]=0; bedWeight[next]=1; fading=null;
        }
        void Update()
        {
            if(beds == null) return;
            bool alert=false;
            for(int i=0;i<voices.Length;i++)
            {
                if(voices[i].isPlaying && voicePriority[i]>=3) alert=true;
                voices[i].volume=muted?0:Mathf.Clamp01(master)*Mathf.Clamp01(signals)*voiceGain[i];
            }
            duck=Mathf.MoveTowards(duck,alert ? .35f : 1,Time.unscaledDeltaTime*4);
            float volume=muted?0:Mathf.Clamp01(master)*Mathf.Clamp01(ambience)*duck;
            for(int i=0;i<beds.Length;i++) beds[i].volume=volume*bedWeight[i]*bedGain[i];
            layer.volume=volume*layerGain;
        }
        public void SetMuted(bool value)
        {
            if(muted==value)return;
            muted=value;
            if(value)
            {
                if(fading!=null) StopCoroutine(fading);
                fading=null; StopSources(); return;
            }
            if(wantedBed != null && cues.TryGetValue(wantedBed,out var cue)) StartBed(cue);
            if(wantedLayer != null && cues.TryGetValue(wantedLayer,out var combat))
            {
                layer.clip=Clip(wantedLayer); layer.loop=true; layerGain=Mathf.Clamp01(combat.gain);
                if(layer.clip) layer.Play();
            }
        }
        public void StopCombatLayer() { wantedLayer=null; if(layer) layer.Stop(); }
        public void StopAmbience()
        {
            wantedBed=null;
            if(fading!=null) StopCoroutine(fading);
            fading=null;
            if(beds!=null) for(int i=0;i<beds.Length;i++) { beds[i].Stop(); bedWeight[i]=0; }
            StopCombatLayer();
        }
        void StopSources()
        {
            if(beds!=null) for(int i=0;i<beds.Length;i++) { beds[i].Stop(); bedWeight[i]=0; }
            if(layer) layer.Stop();
            if(voices!=null) foreach(var voice in voices) voice.Stop();
        }
    }
}
