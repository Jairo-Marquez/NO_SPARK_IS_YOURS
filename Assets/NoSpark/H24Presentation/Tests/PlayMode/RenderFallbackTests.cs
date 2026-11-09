using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using NoSpark.StageA;
using NoSpark.H21Gameplay;
using NoSpark.H21Presentation;
using NoSpark.H22Presentation;
using NoSpark.H23Presentation;
namespace NoSpark.H24Presentation.Tests
{
    // Render fixture only, not evidence of any playable activity/reward.
    public sealed class RenderProbe:MonoBehaviour
    {
        public int painted;Vector2 scroll;
        void OnGUI()
        {
            var s=new H21PresentationSnapshot("contract","contract.eco_prestado","archivo","combat",
                "SIMULACIÓN: objetivo extenso, con equipo temporal, condiciones conocidas y texto que debe ajustarse sin tapar controles.",2,3,"solution",false,true,true,false);
            H23PresentationAdapter.Draw(new Rect(8,8,300,300),ref scroll,s);
            H21ReadableCard.Draw(new Rect(320,8,300,300),ref scroll,"SIMULACIÓN sin arte","NoSpark/missing","failed",
                "El texto permanece visible sin sprites ni audio.",0,0,false,false,"No se ha confirmado ningún premio.");
            if(Event.current.type==EventType.Repaint)painted++;
        }
    }
    public sealed class RenderFallbackTests
    {
        [UnityTest] public IEnumerator RenderAtThreeTextScalesWithoutAudioOrGameplayWrites()
        {
            float prior=ReadableUI.TextScale;var go=new GameObject("SIMULACIÓN QA H24");var probe=go.AddComponent<RenderProbe>();
            try{foreach(float scale in new[]{1f,1.25f,1.5f}){ReadableUI.TextScale=scale;yield return null;yield return new WaitForEndOfFrame();}
                Assert.That(probe.painted,Is.GreaterThan(0));LogAssert.NoUnexpectedReceived();}
            finally{ReadableUI.TextScale=prior;Object.Destroy(go);}
        }
    }
}
