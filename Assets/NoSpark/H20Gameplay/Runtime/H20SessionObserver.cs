using System;
using NoSpark.Operation;
using NoSpark.H17Gameplay;
using NoSpark.StageA;
using UnityEngine;
namespace NoSpark.H20Gameplay
{
    [DisallowMultipleComponent,DefaultExecutionOrder(-100)]
    public sealed class H20SessionObserver:MonoBehaviour
    {
        public StageASession Session {get;private set;}
        public AlphaApplication Application {get;private set;}
        public H20Snapshot State {get;private set;}
        public event Action<H20Snapshot> Changed;
        public int ObservedWrites {get;private set;}
        OperationDirector owner;SaveFeedback feedback;float expires;
        public void Bind(StageASession session,AlphaApplication application)
        {Session=session;Application=application;owner=session?session.GetComponent<OperationDirector>():null;feedback=SaveFeedback.None;ObservedWrites=0;State=H20Snapshot.Capture(Session,owner,feedback,0);}
        void OnEnable(){OperationSaveStore.WriteObserved+=Written;}
        void OnDisable(){OperationSaveStore.WriteObserved-=Written;feedback=SaveFeedback.None;ObservedWrites=0;State=default;}
        void Written(OperationSave model,bool success)
        {
            if(!owner || !ReferenceEquals(model,owner.Save))return;
            ObservedWrites++;feedback=success?SaveFeedback.Success:SaveFeedback.Error;expires=Time.unscaledTime+5;
            // Capture in LateUpdate after the Director has completed commit/rollback.
        }
        void LateUpdate()
        {
            if(feedback!=SaveFeedback.None && Time.unscaledTime>=expires)feedback=SaveFeedback.None;
            var next=H20Snapshot.Capture(Session,owner,feedback,ObservedWrites);
            if(State.Equals(next))return;State=next;var listeners=Changed;
            if(listeners!=null)foreach(Delegate listener in listeners.GetInvocationList())
                try{((Action<H20Snapshot>)listener)(next);}catch(Exception){ }
        }
    }
}
