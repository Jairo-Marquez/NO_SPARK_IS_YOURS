using System;

namespace NoSpark.Renacimiento
{
    public enum NeedleKind { Close, Thrown }
    public enum NeedlePhase { Ready, Preparation, Impact, Recovery }
    // Experimental values for GDD 6.2. One design body is C02Host.BodyLength == 1 world unit.
    public static class NeedleTuning
    {
        public static float Range(NeedleKind kind)=>kind==NeedleKind.Close?1.2f:4.5f;
        public static float Damage(NeedleKind kind)=>kind==NeedleKind.Close?14:20;
        public static float Preparation(NeedleKind kind)=>kind==NeedleKind.Close?.12f:.14f;
        public static float Impact(NeedleKind kind)=>kind==NeedleKind.Close?.08f:0;
        public static float Recovery(NeedleKind kind)=>kind==NeedleKind.Close?.30f:.56f;
        public static float Cycle(NeedleKind kind)=>kind==NeedleKind.Close?.5f:.7f;
        public const float CloseHalfAngle=45;
    }
    public sealed class NeedleCycle
    {
        public NeedleKind Kind {get;}
        public NeedlePhase Phase {get;private set;}
        public float Remaining {get;private set;}
        internal bool StoryClock;
        internal float NoriaRecovery;public NeedleCycle(NeedleKind kind){Kind=kind;}
        // At most one start per call. Holding repeats only when ready; there is no queued click.
        public void Step(float dt,bool held,bool canStart,Action begin,Action impact)
        {
            if(dt<0 || float.IsNaN(dt) || float.IsInfinity(dt))throw new ArgumentOutOfRangeException(nameof(dt));
            if(Phase==NeedlePhase.Ready)
            {
                if(!held || !canStart)return;
                Phase=NeedlePhase.Preparation;Remaining=NeedleTuning.Preparation(Kind);begin?.Invoke();
            }
            float left=dt;
            while(Phase!=NeedlePhase.Ready)
            {
                if(Phase==NeedlePhase.Impact)impact?.Invoke();
                float step=Math.Min(left,Remaining);Remaining=Math.Max(0,Remaining-step);left-=step;
                if(Remaining>.000001f)return;
                if(Phase==NeedlePhase.Preparation){Phase=NeedlePhase.Impact;Remaining=NeedleTuning.Impact(Kind);}
                else if(Phase==NeedlePhase.Impact){Phase=NeedlePhase.Recovery;Remaining=NoriaRecovery>0?NoriaRecovery:NeedleTuning.Recovery(Kind)-(StoryClock?.03f:0);}
                else {Phase=NeedlePhase.Ready;Remaining=0;return;}
                // Evaluate impact at the exact boundary, even if the current step ends there.
                if(left<=.000001f && Phase!=NeedlePhase.Impact)return;
            }
        }
        public void Cancel(){Phase=NeedlePhase.Ready;Remaining=0;}
    }
}
