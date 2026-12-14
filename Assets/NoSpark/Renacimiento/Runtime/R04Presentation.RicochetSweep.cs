using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        internal const string SweepArt = "NoSpark/Renacimiento/RenacerR14/";
        SpriteRenderer sweepRibbon;
        readonly SpriteRenderer[] sweepImpacts=new SpriteRenderer[CombatWorld.SweepLimit];

        void BuildRicochetSweepView()
        {
            sweepRibbon=null;
            if(!FoundryExpeditionReview.RenacerSweepSelected || !host.Session.FoundryExpedition) return;
            float height=2*CombatWorld.SweepReach*Mathf.Sin(CombatWorld.SweepHalfAngle*Mathf.Deg2Rad);
            sweepRibbon=Image("Barrido · cinta de colada",SweepArt+"cinta",V.zero,new V(CombatWorld.SweepReach,height),10);
            sweepRibbon.enabled=false;
            for(int i=0;i<sweepImpacts.Length;i++)
            {
                sweepImpacts[i]=Image("Barrido · muesca de impacto",SweepArt+"muesca",V.zero,new V(.60f,.60f),19);
                sweepImpacts[i].enabled=false;
            }
        }

        void TickRicochetSweep(CombatWorld world)
        {
            if(!sweepRibbon) return;
            var sweep=world.LastRicochetSweep;
            bool visible=sweep!=null&&!world.Defeated&&world.Elapsed<sweep.Until;
            sweepRibbon.enabled=visible;
            for(int i=0;i<sweepImpacts.Length;i++) sweepImpacts[i].enabled=visible&&i<sweep.Hits.Count;
            if(!visible) return;

            float remaining=Mathf.Clamp01((sweep.Until-world.Elapsed)/CombatWorld.SweepFlash);
            float glow=ReviewProfiles.ReducedMotion ? .86f : .33f+.67f*remaining;
            var tint=new Color(1,1,1,glow);
            var angle=Quaternion.Euler(0,0,Mathf.Atan2(sweep.Direction.y,sweep.Direction.x)*Mathf.Rad2Deg);
            var center=sweep.Origin+sweep.Direction*(CombatWorld.SweepReach*.5f);
            sweepRibbon.transform.SetPositionAndRotation(UnityPhysics.ToUnity(center),angle);
            sweepRibbon.color=tint;
            for(int i=0;i<sweep.Hits.Count;i++)
            {
                sweepImpacts[i].transform.SetPositionAndRotation(UnityPhysics.ToUnity(sweep.Hits[i]),angle);
                sweepImpacts[i].color=tint;
            }
        }
    }
}
