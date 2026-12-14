using System;
using System.IO;
using NoSpark.Renacimiento.Persistence;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Menu
    {
        Camera menuView;
        RenacerPrologue prologue;
#if NOSPARK_QA_BACKGROUND && DEVELOPMENT_BUILD && !UNITY_EDITOR
        internal RenacerPrologue QaPrologue => prologue;
#endif

#if !NOSPARK_V4_PLAYER
        bool OpenRenacerReview()
        {
            if (!FoundryExpeditionReview.RenacerOpeningSelected || !ReviewRoot.IsConfigured || Available != null) return false;
            string id = Path.GetFileName(ReviewRoot.Root);
            string prefix = FoundryExpeditionReview.ProfilePrefix;
            string[] args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "--review-reopen") >= 0) return false;
            string edition=FoundryExpeditionReview.RenacerOpeningId;
            bool qa = id.StartsWith(prefix + $"qa-{edition}-", StringComparison.Ordinal);
            if (FoundryExpeditionReview.RenacerR08ASelected && Array.IndexOf(args,"--r08a-tesa")>=0 &&
                (qa || id.StartsWith(prefix+"review-r08a-tesa-",StringComparison.Ordinal)))
                return EnterNewCampaign(true);
            if (FoundryExpeditionReview.RenacerRescueSelected)
            {
                if (Array.IndexOf(args,$"--{edition}-refugio")>=0 && (qa || id.StartsWith(prefix+$"review-{edition}-refugio-",StringComparison.Ordinal)))
                    return EnterNewCampaign(rescueStart:RescueReviewStart.Refuge);
                if (Array.IndexOf(args,$"--{edition}-mazmorra")>=0 && (qa || id.StartsWith(prefix+$"review-{edition}-mazmorra-",StringComparison.Ordinal)))
                    return EnterNewCampaign(rescueStart:RescueReviewStart.Dungeon);
            }
            bool arrival = Array.IndexOf(args, "--r08-arrival") >= 0 &&
                (qa || id.StartsWith(prefix + $"review-{edition}-llegada-", StringComparison.Ordinal));
            bool direct = Array.IndexOf(args, "--r08-prologue") >= 0 &&
                (qa || id.StartsWith(prefix + $"review-{edition}-prologo-", StringComparison.Ordinal));
            if (arrival || direct) BeginRenacer(arrival);
            return arrival || direct;
        }

#endif
        void BeginRenacer(bool arrival)
        {
            bool gamepad=Input.LastInputWasGamepad;
            Input.Dispose();
            Input = new ExclusiveInput { ContextualDeviceTracking = true,LastInputWasGamepad=gamepad };
            Audio.SetPaused(true);
            prologue = new RenacerPrologue(menuView, Input, tramaFont, arrival, CompleteRenacer, CancelRenacer);
        }

        void FixedUpdate() => prologue?.Step(Time.fixedDeltaTime);

        void CompleteRenacer()
        {
            var start=FoundryExpeditionReview.RenacerOrientationSelected ? RescueReviewStart.Gallery : RescueReviewStart.Passage;
            if (!EnterNewCampaign(rescueStart:start)) CancelRenacer();
            else prologue.FinishCapture();
        }

        void CancelRenacer()
        {
            EndRenacer();
            Audio.SetPaused(false);
            page = "main";
            focus = TramaInitialFocus;
            lastSubmit = Time.unscaledTime;
        }

        void EndRenacer()
        {
            prologue?.Dispose();
            prologue = null;
        }
    }
}
