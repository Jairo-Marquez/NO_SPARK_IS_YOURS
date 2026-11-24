using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Audio
    {
        float pulsoMusicGain,pulsoStepDistance;V pulsoLast;int pulsoGeneration=-1;
        public void TickPulso(float dt){
            if(!PulsoReview.Selected||atmosphereHost==null||disposed)return;var s=atmosphereHost.Session;var c=s.Combat;
            if(pulsoGeneration!=s.Generation){pulsoGeneration=s.Generation;pulsoLast=c.Player.Position;pulsoStepDistance=0;}
            if(s.Paused||c.Defeated){pulsoLast=c.Player.Position;return;}
            pulsoStepDistance+=V.Distance(c.Player.Position,pulsoLast);pulsoLast=c.Player.Position;
            if(pulsoStepDistance>.88f&&c.DashRemaining<=0){pulsoStepDistance=0;APlay("pulso_step",200,.15f,"pulso.footstep");}
        }
        public void PulsoEvent(Fact f){
            if(!PulsoReview.Selected)return;
            if(f.Kind=="pulso.observation")APlay("pulso_read",150,.26f,"pulso.inspect");
        }
    }
}
