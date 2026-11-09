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
            if(!UniqueSource){DetachCard();audioBridge.Clear();audioHost=null;return;}
            AttachCard();
            if(Time.unscaledTime>=nextAudioScan)ScanAudio();
        }
        void ScanAudio()
        {
            nextAudioScan=Time.unscaledTime+.5f;
            if(!UniqueSource || gameObject.scene!=SceneManager.GetActiveScene()){audioBridge.Clear();audioHost=null;return;}
            if(!audioHost || !audioHost.isActiveAndEnabled || audioHost.gameObject.scene!=gameObject.scene)
            {
                audioHost=null;
                foreach(var candidate in FindObjectsByType<H18AudioPresenter>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
                    if(candidate.isActiveAndEnabled && candidate.gameObject.scene==gameObject.scene){audioHost=candidate;break;}
            }
            audioBridge.BindHost(audioHost); // Re-registration after host OnEnable; no replay.
            if(!campaignOwner || campaignOwner.gameObject.scene!=gameObject.scene)
            {
                campaignOwner=null;
                foreach(var candidate in FindObjectsByType<OperationDirector>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
                    if(candidate.gameObject.scene==gameObject.scene){campaignOwner=candidate;break;}
            }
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
            audioBridge.Clear();audioHost=null;campaignOwner=null;scroll=Vector2.zero;lastActivity=null;
        }
        // CALL ONLY INSIDE A SLOT RESERVED BY THE EXISTING GAMEPLAY UI.
        public bool DrawReserved(Rect area)
        {
            if(!UniqueSource || gameObject.scene!=SceneManager.GetActiveScene() || !isActiveAndEnabled || !adapter || !adapter.Connected || !H21ReadableCard.ValidRect(area))return false;
            var s=adapter.Current;
            if(lastActivity!=s.activityId){lastActivity=s.activityId;scroll=Vector2.zero;}
            if(H21CardView.KnownActivity(s.activityId))return adapter.DrawReserved(area,ref scroll);
            if(H22PresentationAdapter.Draw(area,ref scroll,s))return true;
            if(H23PresentationAdapter.Draw(area,ref scroll,s))return true;
            return false;
        }
    }
}
