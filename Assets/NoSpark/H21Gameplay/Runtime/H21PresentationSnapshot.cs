using NoSpark.Operation;
namespace NoSpark.H21Gameplay
{
    public sealed class H21PresentationSnapshot
    {
        public string contextId { get; }
        public string activityId { get; }
        public string districtId { get; }
        public string phaseId { get; }
        public string currentObjective { get; }
        public int progress { get; }
        public int @required { get; }
        public string hintState { get; }
        public bool firstRewardConfirmed { get; }
        public bool loanActive { get; }
        public bool reduceFlashes { get; }
        public bool profileComplete { get; }
        public string AudioCueId { get; }

        public string operationId { get; }
        public int roomIndex { get; }
        public int restoredMask { get; }
        public string endingId { get; }
        public bool operationSuspended { get; }
        public CampaignGameplaySnapshot Campaign { get; }

        public static readonly H21PresentationSnapshot Empty =
            new H21PresentationSnapshot("none", "", "", "locked", "", 0, 0, "none", false, false, true, false);

        public H21PresentationSnapshot(string context, string activity, string district, string phase, string objective,
            int value, int count, string hint, bool reward, bool loan, bool reduced, bool complete, string cue = "")
            : this(context, activity, district, phase, objective, value, count, hint, reward, loan, reduced, complete,
                cue, "", -1, 0, "", false) { }

        H21PresentationSnapshot(string context, string activity, string district, string phase, string objective,
            int value, int count, string hint, bool reward, bool loan, bool reduced, bool complete, string cue,
            string operation, int room, int restoration, string ending, bool suspended,CampaignGameplaySnapshot campaign=null)
        {
            contextId = context;
            activityId = activity;
            districtId = district;
            phaseId = phase;
            currentObjective = objective;
            progress = value;
            @required = count;
            hintState = hint;
            firstRewardConfirmed = reward;
            loanActive = loan;
            reduceFlashes = reduced;
            profileComplete = complete;
            AudioCueId = cue;
            operationId = operation;
            roomIndex = room;
            restoredMask = restoration;
            endingId = ending;
            operationSuspended = suspended;
            Campaign=campaign;
        }

        internal H21PresentationSnapshot WithCampaign(string operation, int room, int restoration, string ending, bool suspended) =>
            new H21PresentationSnapshot(contextId, activityId, districtId, phaseId, currentObjective, progress, @required,
                hintState, firstRewardConfirmed, loanActive, reduceFlashes, profileComplete, AudioCueId,
                operation, room, restoration, ending, suspended);

        internal H21PresentationSnapshot WithCampaign(CampaignGameplaySnapshot fact,string ending) =>
            new H21PresentationSnapshot(contextId,activityId,districtId,phaseId,currentObjective,progress,@required,
                hintState,firstRewardConfirmed,loanActive,reduceFlashes,profileComplete,AudioCueId,
                fact.operationId,fact.roomIndex,fact.restoredMask,ending,fact.suspended,fact);

        internal H21PresentationSnapshot WithCue(string cue) =>
            new H21PresentationSnapshot(contextId, activityId, districtId, phaseId, currentObjective, progress, @required,
                hintState, firstRewardConfirmed, loanActive, reduceFlashes, profileComplete, cue,
                operationId, roomIndex, restoredMask, endingId, operationSuspended,Campaign);

        internal bool Same(H21PresentationSnapshot other) =>
            other != null && contextId == other.contextId && activityId == other.activityId &&
            districtId == other.districtId && phaseId == other.phaseId && currentObjective == other.currentObjective &&
            progress == other.progress && @required == other.@required && hintState == other.hintState &&
            firstRewardConfirmed == other.firstRewardConfirmed && loanActive == other.loanActive &&
            reduceFlashes == other.reduceFlashes && profileComplete == other.profileComplete &&
            operationId == other.operationId && roomIndex == other.roomIndex && restoredMask == other.restoredMask &&
            endingId == other.endingId && operationSuspended == other.operationSuspended &&
            (Campaign==null?other.Campaign==null:Campaign.Same(other.Campaign));
    }
}
