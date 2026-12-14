using System;
using System.IO;
using NoSpark.Renacimiento.Persistence;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R01Host
    {
        R04AudioCapture renacerPatioCapture;
        string renacerPatioCaptureFile;
        bool monumentalCameraReady;

        void FrameMonumentalArrival(Box bounds,float aspect)
        {
            const float halfHeight=6.9f;
            float halfWidth=halfHeight*aspect;
            V player=Session.Combat.Player.Position;
            float left=bounds.xMin+halfWidth-.25f, right=bounds.xMax-halfWidth+.25f;
            float bottom=bounds.yMin+halfHeight-.8f, top=bounds.yMax-halfHeight+1.85f;
            Vector3 target=new Vector3(left<=right ? Mathf.Clamp(player.x+1.45f,left,right) : (left+right)*.5f,
                bottom<=top ? Mathf.Clamp(player.y+.9f,bottom,top) : (bottom+top)*.5f,-10);
            View.orthographicSize=halfHeight;
            View.transform.position=!monumentalCameraReady||ReviewProfiles.ReducedMotion ? target :
                Vector3.Lerp(View.transform.position,target,1-Mathf.Exp(-Time.unscaledDeltaTime*8.5f));
            monumentalCameraReady=true;
        }

        void BeginRenacerPatioAudio()
        {
            if (!FoundryExpeditionReview.RenacerOpeningSelected || !Session.ArrivalActive && Session.State.Temporary.Space != StableIds.Bank) return;
            if (!Path.GetFileName(ReviewRoot.Root).StartsWith(FoundryExpeditionReview.ProfilePrefix+$"qa-{FoundryExpeditionReview.RenacerOpeningId}-",StringComparison.Ordinal)
                || Array.IndexOf(Environment.GetCommandLineArgs(),"--r08-record")<0) return;
            renacerPatioCapture = View.GetComponent<R04AudioCapture>();
            if (!renacerPatioCapture) return;
            renacerPatioCaptureFile = Path.Combine(ReviewRoot.Captures,$"r08-patio-{Guid.NewGuid():N}.wav");
            renacerPatioCapture.Begin();
            Debug.Log("[R08] host listo "+Session.State.Temporary.Space);
        }

        void FinishRenacerPatioAudio()
        {
            if (!renacerPatioCapture || !renacerPatioCapture.Recording) return;
            try { renacerPatioCapture.Finish(renacerPatioCaptureFile); }
            catch (Exception ex) { Debug.LogWarning("[R08] WAV de Patio "+ex.Message); }
        }
    }
}
