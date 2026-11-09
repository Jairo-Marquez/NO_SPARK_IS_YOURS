using System;
using System.Collections.Generic;
using UnityEngine;
using NoSpark.H21Gameplay;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.H18Signals;
namespace NoSpark.H27Presentation
{
    public sealed class H27SignalObserver : MonoBehaviour
    {
        H21Experience source;
        OperationDirector owner;
        StageASession session;
        readonly HashSet<string> received=new HashSet<string>();
        string lastSave;
        public event Action<string> AudioCue;
        public int CommittedCount {get;private set;}
        public string LastCommittedKey {get;private set;}
        string lastPhase;
        string lastOperation;
        string signal;
        float until;
        public string Signal => Time.unscaledTime<until?signal:null;
        // Fade only the event badge; reduced-flash preference keeps it entirely static.
        public float Opacity=>Signal==null?0:source && source.GetSnapshot().reduceFlashes?1:Mathf.Clamp01((until-Time.unscaledTime)/.18f);
        public void Bind(H21Experience value)
        {Bind(value,null);}
        public void Bind(H21Experience value,OperationDirector director)
        {
            if(ReferenceEquals(source,value) && ReferenceEquals(owner,director))return;
            Unbind();source=value;
            if(source){var initial=source.GetSnapshot();lastPhase=initial?.phaseId;lastOperation=initial?.operationId;
                source.SnapshotChanged+=Changed;}
            owner=director;
            if(owner){lastSave=owner.GetCampaignSnapshot().saveStatus;owner.CampaignCueCommitted+=Committed;}
            H18SignalBus.OnCue+=ExistingSignal;
            BindSession();
        }
        void OnEnable(){} // The existing H24 coordinator supplies the scene's actual director.
        void Changed(H21PresentationSnapshot s)
        {
            if(s==null)return;
            string save=s.Campaign?.saveStatus;
            if(save!=lastSave && save=="write_failed" && string.IsNullOrEmpty(s.activityId))
            {Show("denied");AudioCue?.Invoke("h21.ui.save_error");}
            lastSave=save;
            if(s.operationId!=lastOperation){signal=null;until=0;lastOperation=s.operationId;lastPhase=s.phaseId;return;}
            if(s.phaseId!=lastPhase)
            {
                // Only actual phase transitions, never replay snapshot/reward at registration.
                Show(s.phaseId=="combat"?"warning":s.phaseId=="failed" || s.phaseId=="defeated"?"denied":null);
                lastPhase=s.phaseId;
            }
        }
        void Committed(CampaignGameplayCue cue)
        {
            if(cue==null || string.IsNullOrEmpty(cue.uniqueKey) || !received.Add(cue.uniqueKey))return;
            CommittedCount++;LastCommittedKey=cue.uniqueKey;
            Show(cue.id=="defeat.confirmed"?"denied":cue.id=="mechanism.confirmed" || cue.id=="hydraulic.confirmed"?"mechanism":"confirmed");
            // H18 already owns guardian/depot/restoration/ending audio. Do not replay it here.
            if(cue.id=="encounter.confirmed" && owner &&
                !(owner.ActiveOperation==CampaignOperation.Vivero && owner.Session.RoomIndex==15))
                AudioCue?.Invoke("h21.contract.progress");
        }
        void Show(string value)
        {signal=value;until=value==null?0:Time.unscaledTime+(source && source.GetSnapshot().reduceFlashes ? .65f : .9f);}
        void ExistingSignal(string id)
        {
            if(!source || !source.isActiveAndEnabled || !owner || gameObject.scene!=UnityEngine.SceneManagement.SceneManager.GetActiveScene())return;
            if(id.EndsWith("_warn",StringComparison.Ordinal))Show("warning");
        }
        void BindSession()
        {
            var next=source && source.ActivitySession?source.ActivitySession:owner?owner.Session:null;
            if(next && !next.gameObject.activeInHierarchy)next=null;
            if(ReferenceEquals(session,next))return;
            DetachSession();session=next;
            if(session){session.Facts.ChannelCast+=Cast;session.Facts.ArcResolved+=Arc;session.Facts.ReturnTravelled+=Return;}
        }
        void Cast(int channel,long execution){Show("execute");}
        void Arc(ArcResolvedFact fact){if(fact.Victims.Count>0)Show(fact.Donated?"conductor":"impact");}
        void Return(ReturnSegmentFact fact){if((fact.To-fact.From).sqrMagnitude>0)Show("execute");}
        void DetachSession()
        {
            if(!ReferenceEquals(session,null)){session.Facts.ChannelCast-=Cast;session.Facts.ArcResolved-=Arc;session.Facts.ReturnTravelled-=Return;}
            session=null;
        }
        void Update(){if(!source || !source.isActiveAndEnabled){Unbind();return;}BindSession();}
        void OnDisable(){Unbind();}
        void OnDestroy(){Unbind();}
        void Unbind()
        {
            if(!ReferenceEquals(source,null))source.SnapshotChanged-=Changed;
            if(!ReferenceEquals(owner,null))owner.CampaignCueCommitted-=Committed;
            H18SignalBus.OnCue-=ExistingSignal;DetachSession();
            source=null;owner=null;signal=null;until=0;lastPhase=null;lastOperation=null;lastSave=null;
            received.Clear();CommittedCount=0;LastCommittedKey=null;
        }
    }
}
