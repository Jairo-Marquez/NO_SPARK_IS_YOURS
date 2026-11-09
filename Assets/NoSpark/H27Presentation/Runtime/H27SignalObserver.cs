using System;
using UnityEngine;
using NoSpark.H21Gameplay;
namespace NoSpark.H27Presentation
{
    public sealed class H27SignalObserver : MonoBehaviour
    {
        H21Experience source;
        string lastPhase;
        string lastOperation;
        string signal;
        float until;
        public string Signal => Time.unscaledTime<until?signal:null;
        public void Bind(H21Experience value)
        {
            if(ReferenceEquals(source,value))return;
            Unbind();source=value;
            if(source){var initial=source.GetSnapshot();lastPhase=initial?.phaseId;lastOperation=initial?.operationId;
                source.SnapshotChanged+=Changed;}
        }
        void OnEnable(){Bind(GetComponent<H21Experience>());}
        void Changed(H21PresentationSnapshot s)
        {
            if(s==null)return;
            if(s.operationId!=lastOperation){signal=null;until=0;lastOperation=s.operationId;lastPhase=s.phaseId;return;}
            if(s.phaseId!=lastPhase)
            {
                // Only actual phase transitions, never replay snapshot/reward at registration.
                signal=s.phaseId=="combat"?"warning":s.phaseId=="failed"?"denied":null;
                until=signal==null?0:Time.unscaledTime+(s.reduceFlashes?0.65f:0.9f);
                lastPhase=s.phaseId;
            }
        }
        void Update(){if(!source || !source.isActiveAndEnabled)Unbind();}
        void OnDisable(){Unbind();}
        void OnDestroy(){Unbind();}
        void Unbind(){if(!ReferenceEquals(source,null))source.SnapshotChanged-=Changed;source=null;signal=null;until=0;lastPhase=null;lastOperation=null;}
    }
}
