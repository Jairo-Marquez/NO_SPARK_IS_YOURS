using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using NoSpark.H21Gameplay;
using NoSpark.H21Presentation;
using NoSpark.H21Audio;
using NoSpark.H18Audio;
using NoSpark.H22Presentation;
using NoSpark.H23Presentation;
using NoSpark.Operation;
using NoSpark.H29Presentation;
using NoSpark.H27Presentation;
namespace NoSpark.H24Presentation
{
    [DisallowMultipleComponent]
    public sealed class H24PresentationCoordinator:MonoBehaviour
    {
        H21PresentationAdapter adapter;
        H21Experience source;
        bool cardAttached;
        H18AudioPresenter audioHost;
        OperationDirector campaignOwner;
        H27SignalObserver signals;
        public H27SignalObserver Signals=>signals;
        public int LastDrawFrame {get;private set;}=-1;
        float nextAudioScan;
        Vector2 scroll;
        string lastActivity;
        internal bool UniqueSource=true;
        readonly H21OptionalAudioBridge audioBridge=new H21OptionalAudioBridge();
        public H21PresentationAdapter Adapter=>adapter;
        void OnEnable()
        {
            source=GetComponent<H21Experience>();
            adapter=GetComponent<H21PresentationAdapter>();
            if(!adapter)adapter=gameObject.AddComponent<H21PresentationAdapter>();
            adapter.Bind(source);
            adapter.TransientCue-=Cue;adapter.TransientCue+=Cue;
            // This slot is physically reserved inside CELULAR's existing RefugePanel GUILayout.
            // We never create a second OnGUI overlay or intercept the existing buttons/input.
            AttachCard();
            nextAudioScan=0;
            ScanAudio();
        }
        void Update()
        {
            if(!UniqueSource || !source || !source.isActiveAndEnabled){DetachCard();DetachCampaign();audioBridge.Clear();audioHost=null;return;}
            AttachCard();
            if(Time.unscaledTime>=nextAudioScan)ScanAudio();
        }
        void ScanAudio()
        {
            nextAudioScan=Time.unscaledTime+.5f;
            if(!UniqueSource || gameObject.scene!=SceneManager.GetActiveScene()){audioBridge.Clear();audioHost=null;return;}
            if(!campaignOwner || campaignOwner.gameObject.scene!=gameObject.scene)
            {
                DetachCampaign();
                foreach(var candidate in FindObjectsByType<OperationDirector>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                    if(candidate.gameObject.scene==gameObject.scene)
                    {campaignOwner=candidate;campaignOwner.PresentationSlot+=CampaignCard;break;}
            }
            signals=H29ObserverBootstrap.Bind(source,campaignOwner);
            if(signals){signals.AudioCue-=Cue;signals.AudioCue+=Cue;}
            var session=source && source.ActivitySession?source.ActivitySession:campaignOwner?campaignOwner.Session:null;
            audioHost=session?session.GetComponent<H18AudioPresenter>():null;
            // A loan suspends the original root. Reuse its presenter type on the temporary
            // session, with the same mix/mute; it dies with that session, never persists.
            if(source && source.ActivitySession && campaignOwner && campaignOwner.Session)
            {
                var original=campaignOwner.Session.GetComponent<H18AudioPresenter>();
                if(original)
                {
                    if(!audioHost)audioHost=session.gameObject.AddComponent<H18AudioPresenter>();
                    audioHost.master=original.master;audioHost.ambience=original.ambience;audioHost.signals=original.signals;
                    audioHost.SetMuted(original.IsMuted);
                }
            }
            audioBridge.BindHost(audioHost); // Re-registration after host OnEnable; no replay.
        }
        void Cue(string id)
        {
            if(!UniqueSource || gameObject.scene!=SceneManager.GetActiveScene())return;
            if(!audioHost || !audioHost.isActiveAndEnabled)ScanAudio();
            audioBridge.TryDeliver(id);
        }
        // Existing external bridge contract, if a future host needs an explicit delegate.
        public void ConfigureAudio(H18AudioPresenter host,Func<string,AudioClip,bool> actualHostMethod)
        {audioHost=host;audioBridge.Configure(host,actualHostMethod);nextAudioScan=Time.unscaledTime+.5f;}
        void AttachCard()
        {
            if(cardAttached || !source || !UniqueSource)return;
            source.DrawPresentationCard-=DrawCard;source.DrawPresentationCard+=DrawCard;
            cardAttached=true;
        }
        void DetachCard()
        {
            if(!ReferenceEquals(source,null))source.DrawPresentationCard-=DrawCard;
            cardAttached=false;
        }
        void DrawCard(Rect area,H21PresentationSnapshot snapshot)
        {
            if(!UniqueSource || !isActiveAndEnabled || Event.current==null)return;
            if(DrawReserved(area))return;
            // Empty/unknown activity is never presented as unlocked or rewarded.
            if(snapshot!=null && string.IsNullOrEmpty(snapshot.activityId) && H24CampaignSummary.Draw(area,ref scroll,campaignOwner))return;
            if(H21ReadableCard.ValidRect(area))
                H21ReadableCard.Draw(area,ref scroll,"Actividad opcional",null,"unknown",
                    "Selecciona una actividad para consultar su estado confirmado.",0,0,false,false,"");
        }
        void OnDisable(){Detach();}
        void OnDestroy(){Detach();}
        void Detach()
        {
            DetachCard();
            if(adapter)adapter.TransientCue-=Cue;
            DetachCampaign();audioBridge.Clear();audioHost=null;scroll=Vector2.zero;lastActivity=null;LastDrawFrame=-1;
        }
        void DetachCampaign()
        {
            if(!ReferenceEquals(campaignOwner,null))campaignOwner.PresentationSlot-=CampaignCard;
            if(signals){signals.AudioCue-=Cue;signals.enabled=false;}
            signals=null;campaignOwner=null;
        }
        void CampaignCard(Rect area)
        {
            if(NoSpark.World.TramaRefuge.AlphaBlocksInput?.Invoke()==true)return;
            DrawCard(area,adapter.Current);
        }
        // CALL ONLY INSIDE A SLOT RESERVED BY THE EXISTING GAMEPLAY UI.
        public bool DrawReserved(Rect area)
        {
            if(!UniqueSource || gameObject.scene!=SceneManager.GetActiveScene() || !isActiveAndEnabled || !adapter || !adapter.Connected || !H21ReadableCard.ValidRect(area))return false;
            var s=adapter.Current;
            if(lastActivity!=s.activityId){lastActivity=s.activityId;scroll=Vector2.zero;}
            bool rendered;
            if(H29UnifiedPresentation.ViewFor(s)!="legacy")rendered=H29UnifiedPresentation.Draw(area,ref scroll,s,signals);
            else
            {
                rendered=H21CardView.KnownActivity(s.activityId)?adapter.DrawReserved(area,ref scroll):
                    H22PresentationAdapter.Draw(area,ref scroll,s) || H23PresentationAdapter.Draw(area,ref scroll,s);
                if(rendered && signals)H27FeedbackView.Draw(new Rect(area.xMax-56,area.y+8,44,44),signals.Signal,signals.Opacity);
            }
            if(rendered && Event.current?.type==EventType.Repaint)LastDrawFrame=Time.frameCount;
            return rendered;
        }
    }
}
