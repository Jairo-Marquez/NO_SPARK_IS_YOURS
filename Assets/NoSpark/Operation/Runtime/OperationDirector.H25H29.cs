using System;
using System.Collections.Generic;
using NoSpark.Core;
using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.Operation
{
    // H25-H29 / v1. Read-only gameplay contract. The renderer never owns a run or save.
    public sealed class CampaignGameplaySnapshot
    {
        public readonly string operationId, districtId, phaseId, objective, nextAction, saveStatus;
        public readonly int roomIndex, progress, required, restoredMask;
        public readonly bool suspended, exitReady, exitConfirmed, rewardPending;

        public CampaignGameplaySnapshot(string operation, string district, string phase, string description,
            string action, int room, int value, int total, int restored, bool isSuspended,
            bool canExit, bool didExit, bool pendingReward, string persistence)
        {
            operationId=operation??"";districtId=district??"";phaseId=phase??"unknown";
            objective=description??"";nextAction=action??"";roomIndex=room;
            progress=value;required=total;restoredMask=restored;suspended=isSuspended;
            exitReady=canExit;exitConfirmed=didExit;rewardPending=pendingReward;
            saveStatus=persistence??"unknown";
        }
        public bool Same(CampaignGameplaySnapshot other) => other!=null &&
            operationId==other.operationId && districtId==other.districtId && phaseId==other.phaseId &&
            objective==other.objective && nextAction==other.nextAction && roomIndex==other.roomIndex &&
            progress==other.progress && required==other.required && restoredMask==other.restoredMask &&
            suspended==other.suspended && exitReady==other.exitReady && exitConfirmed==other.exitConfirmed &&
            rewardPending==other.rewardPending && saveStatus==other.saveStatus;

        // H26: the only counts we publish are actual unique activations in EncounterState.
        public static void ObjectiveCounts(EncounterState state, out int value, out int total,
            out bool ready, out bool confirmed)
        {
            value=0;total=0;ready=false;confirmed=false;
            if(state==null || state.Kind==EncounterKind.Combat)return;
            value=state.Count;total=3;ready=state.Ready;confirmed=state.Extracted;
        }
    }

    public sealed class CampaignGameplayCue
    {
        public readonly string id, uniqueKey;
        public CampaignGameplayCue(string cue, string key){id=cue;uniqueKey=key;}
    }

    public sealed partial class OperationDirector
    {
        bool lastWriteFailed,lastWriteSucceeded;
        // H28: a failed receipt write must not silently skip a cleared encounter.
        public bool NeedsEncounterReceipt
        {
            get
            {
                if(hub || s==null || s.Phase!=TrialPhase.Cleared || State.OfferPending)return false;
                int local=CustodianContract?CustodianSlot(s.RoomIndex):
                    IsHeart && s.RoomIndex==19 || IsReservoir && s.RoomIndex==ReservoirBossRoom?7:s.RoomIndex%8;
                return Array.IndexOf(State.Capture().paid,local)<0;
            }
        }
        public bool RetryEncounterCommit()
        {
            if(!NeedsEncounterReceipt || loadError)return false;
            Resolved();
            return State.OfferPending && !lastWriteFailed;
        }
        CampaignGameplaySnapshot lastCampaignSnapshot;
        readonly HashSet<string> publishedCampaignCues=new HashSet<string>();
        public const int CampaignContractVersion=1;
        public event Action<CampaignGameplaySnapshot> CampaignSnapshotChanged;
        public event Action<CampaignGameplayCue> CampaignCueCommitted;
        // Reserved slots in this director's existing HUD/panel; no parallel UI owner.
        public event Action<Rect> PresentationSlot;
        public CampaignGameplaySnapshot GetCampaignSnapshot()
        {
            var profile=Save?.profile;
            int restored=profile==null?0:(profile.foundryRestored?1:0) |
                (profile.reservoirRestored?2:0) | (profile.archiveRestored?4:0) | (profile.viveroRestored?8:0);
            string saveStatus=loadError?"unavailable":lastWriteFailed?"write_failed":lastWriteSucceeded?"saved":"no_error_reported";
            if(s==null || !s.Player || journey==null || profile==null)
                return new CampaignGameplaySnapshot("","","unknown","Sesión aún no disponible.","",-1,0,0,restored,false,false,false,false,saveStatus);
            if(hub)
            {
                var attempt=Save.run;
                return new CampaignGameplaySnapshot(attempt==null?"":attempt.operation.ToString().ToLowerInvariant(),
                    "refugio",attempt==null?"refuge":"suspended",attempt==null?"Preparar expedición.":"Intento suspendido; el progreso se conserva en el punto seguro.",
                    attempt==null?"Seleccionar operación.":"Reanudar o confirmar reemplazo.",
                    attempt?.session?.room??-1,0,0,restored,attempt!=null,false,false,false,saveStatus);
            }
            var objective=s.Objective;
            CampaignGameplaySnapshot.ObjectiveCounts(objective,out int progress,out int required,out bool ready,out bool extracted);
            string phase;
            switch(s.Phase)
            {
                case TrialPhase.Entry:phase="preparing";break;
                case TrialPhase.Workshop:phase="workshop";break;
                case TrialPhase.Combat:phase=ready?"exit_required":"combat";break;
                case TrialPhase.Cleared:phase="cleared";break;
                case TrialPhase.Defeated:phase="defeated";break;
                case TrialPhase.Finished:phase="finished";break;
                default:phase="unknown";break;
            }
            string district=ActiveOperation==CampaignOperation.Heart && s.RoomIndex>=16?"corazon":
                s.RoomIndex<8?(ActiveOperation==CampaignOperation.Vivero?"fundicion":"vivero"):ActiveOperation==CampaignOperation.Vivero?"vivero":
                ActiveOperation==CampaignOperation.Reservoir?"embalse":
                ActiveOperation==CampaignOperation.Archive?"archivo":ActiveOperation==CampaignOperation.Heart?"corazon":"fundicion";
            string description=objective==null?"":s.ObjectiveStatus;
            string action=s.InCombat?s.InteractionHint:s.Phase==TrialPhase.Cleared?
                State.OfferPending?"Resolver oferta antes de continuar.":"Usar salida o confirmar restauración cuando corresponda.":
                s.CanEdit?"Revisar ruta, equipo y cesión.":"";
            return new CampaignGameplaySnapshot(ActiveOperation.ToString().ToLowerInvariant(),district,phase,
                description,action,s.RoomIndex,progress,required,restored,false,ready,extracted,
                State.OfferPending,saveStatus);
        }
        void PublishCampaignSnapshot()
        {
            var next=GetCampaignSnapshot();
            if(next.Same(lastCampaignSnapshot))return;
            lastCampaignSnapshot=next;
            var listeners=CampaignSnapshotChanged;
            if(listeners!=null)foreach(Action<CampaignGameplaySnapshot> listener in listeners.GetInvocationList())
                try{listener(next);}catch(Exception exception){Debug.LogException(exception);}
        }
        // H27: transient cues are emitted only after a persisted fact; no audio is played here.
        void EmitCampaignCue(string id,string key)
        {
            if(string.IsNullOrEmpty(id) || string.IsNullOrEmpty(key) || !publishedCampaignCues.Add(key))return;
            var cue=new CampaignGameplayCue(id,key);var listeners=CampaignCueCommitted;
            if(listeners!=null)foreach(Action<CampaignGameplayCue> listener in listeners.GetInvocationList())
                try{listener(cue);}catch(Exception exception){Debug.LogException(exception);}
        }
        void DrawPresentationSlot(Rect area)
        {
            var listeners=PresentationSlot;
            if(listeners!=null)foreach(Action<Rect> listener in listeners.GetInvocationList())
                try{listener(area);}catch(Exception exception){Debug.LogException(exception);}
        }
        // H28: preferences share the campaign writer; failure restores both runtime and disk-facing state.
        bool SaveOptionChanges(float scale,bool flashes,float damage,float tempo)
        {
            float oldScale=Save.textScale,oldDamage=Save.damageHelp,oldTempo=Save.enemyTempo;
            bool oldFlashes=Save.reduceFlashes;
            Save.textScale=scale;Save.reduceFlashes=flashes;Save.damageHelp=damage;Save.enemyTempo=tempo;
            bool saved=hub?Write():SaveSafe();
            if(!saved)
            {
                Save.textScale=oldScale;Save.reduceFlashes=oldFlashes;Save.damageHelp=oldDamage;Save.enemyTempo=oldTempo;
                Message="No se guardaron los cambios de opciones.";
            }
            ReadableUI.TextScale=Save.textScale;ReadableUI.ReduceFlashes=Save.reduceFlashes;
            return saved;
        }
    }
}
