using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        readonly List<SpriteRenderer> atmosphereDust=new List<SpriteRenderer>(),atmosphereMarks=new List<SpriteRenderer>();
        readonly HashSet<string> atmosphereVisualFacts=new HashSet<string>();Sprite[] atmosphereSigns;float[] atmosphereMarkLife=new float[8];V[] atmosphereDustOrigins=new V[8];
        bool atmosphereFx,atmosphereFxDefeated;float atmosphereFxElapsed;int atmosphereMarkIndex;NeedlePhase atmosphereFxNeedle;
        public bool AtmosphereEffectsActive=>atmosphereFx;
        public int AtmosphereEffectCount {get;private set;}
        public int AtmosphereCelebrations {get;private set;}
        void BuildAtmosphere()
        {
            atmosphereDust.Clear();atmosphereMarks.Clear();atmosphereVisualFacts.Clear();atmosphereFx=AtmosphereReview.Selected&&host.Session.Expansion;if(!atmosphereFx)return;
            if(atmosphereSigns==null){var t=Resources.Load<Texture2D>("NoSpark/Renacimiento/AtmosphereT064/vfx");atmosphereSigns=new Sprite[10];for(int i=0;i<10;i++){var sp=Sprite.Create(t,new Rect(i*32,0,32,32),new Vector2(.5f,.5f),32);sp.name="T064-vfx/"+i;atmosphereSigns[i]=sp;transient.Add(sp);}}
            var s=host.Session;atmosphereFxElapsed=s.Combat.Elapsed;atmosphereFxNeedle=s.Combat.Needle.Phase;atmosphereFxDefeated=s.Defeated;bool large=WorldGraph.FoundryLayout(s.State.Temporary.Space)!=null;
            bool paintedReading=HasExpeditionPaint(WorldGraph.EchoDepot);
            for(int i=0;i<8;i++){
                V p=new V((i%4-1.5f)*(large?6:4.4f),i<4?(large?5.7f:3.9f):-(large?5.7f:3.9f));
                if (!paintedReading || s.Combat.Footprint.Contains(p, .3f))
                {
                    atmosphereDustOrigins[atmosphereDust.Count]=p;
                    var dust=Image("T06.4 · ambiente subordinado "+i,null,p,new V(.22f,.22f),2);
                    dust.sprite=atmosphereSigns[9];Fit(dust,new V(.22f,.22f));atmosphereDust.Add(dust);
                }
                var mark=Image("T06.4 · respuesta de evento "+i,null,V.zero,new V(.55f,.55f),16);mark.sprite=atmosphereSigns[2];Fit(mark,new V(.55f,.55f));mark.enabled=false;atmosphereMarks.Add(mark);atmosphereMarkLife[i]=0;
            }
        }
        void AtmosphereMark(int sign,V p,float duration=.22f)
        {
            int i=atmosphereMarkIndex++%8;var r=atmosphereMarks[i];r.sprite=atmosphereSigns[sign];Fit(r,new V(.55f,.55f));r.transform.position=UnityPhysics.ToUnity(p);r.color=new Color(1,1,1,.8f);r.enabled=true;atmosphereMarkLife[i]=duration;AtmosphereEffectCount++;
        }
        void AtmosphereFact(Fact f)
        {
            if(!atmosphereFx)return;string key=f.SessionId+"/"+f.Generation+"/"+f.Tick+"/"+f.Kind+"/"+f.Detail+"/"+f.Execution;if(!atmosphereVisualFacts.Add(key))return;
            var c=host.Session.Combat;var e=c.Enemies.Find(x=>x.Id==f.Detail);
            if(f.Kind=="enemy.damage"&&e!=null)AtmosphereMark(2,e.Position);
            if(f.Kind=="enemy.interrupted"&&e!=null)AtmosphereMark(4,e.Position);
            if(f.Kind=="player.damage")AtmosphereMark(4,c.Player.Position);
            if(f.Kind=="dodge.accepted")AtmosphereMark(1,c.Player.Position);
            if(f.Kind=="pulse.accepted"&&c.PulseVolume!=null)AtmosphereMark(3,c.PulseVolume.Origin);
            if((f.Kind=="enemy.guard"||f.Kind=="guardian.guarded")&&e!=null)AtmosphereMark(3,e.Position);
            if(f.Kind=="guardian.opening"){var guardian=c.Enemies.Find(x=>x.Alive&&(x.Role==EnemyRole.WaterPump||x.Role==EnemyRole.FurnaceBell));if(guardian!=null)AtmosphereMark(3,guardian.Position,.3f);}
            if(f.Kind=="enemy.defeated"&&e!=null)AtmosphereMark(9,e.Position,.35f);
            // A cover event gives no contact coordinate: existing analytic projectile and feedback remain the visual evidence.
            if(f.Kind=="restoration.confirmed"){
                int sign=f.Detail==WorldGraph.Air?5:f.Detail==WorldGraph.Heat?8:f.Detail==WorldGraph.Water?6:f.Detail==WorldGraph.Irrigation?7:-1;
                if(sign>=0){AtmosphereMark(sign,c.BellowsPosition,.8f);AtmosphereCelebrations++;}
            }
        }
        void TickAtmosphere()
        {
            if(!atmosphereFx)return;var s=host.Session;var c=s.Combat;float dt=s.Paused?0:Mathf.Max(0,c.Elapsed-atmosphereFxElapsed);atmosphereFxElapsed=c.Elapsed;
            string space=s.State.Temporary.Space;bool vivero=WorldGraph.ExpansionSpace(space)&&WorldGraph.ViveroSpace(space),embalse=WorldGraph.ExpansionSpace(space)&&!vivero,foundry=WorldGraph.FoundryLayout(space)!=null&&!WorldGraph.ExpansionSpace(space);
            int shape=vivero&&s.State.Irrigated?7:embalse&&s.State.WaterRestored?6:foundry&&s.State.HeatRestored?8:space!=StableIds.Bank&&s.State.AirRestored?5:9;
            for(int i=0;i<atmosphereDust.Count;i++){
                var r=atmosphereDust[i];r.sprite=atmosphereSigns[shape];r.enabled=!ReviewProfiles.ReducedMotion;r.color=new Color(.8f,.82f,.76f,.22f);
                V offset=ReviewProfiles.ReducedMotion?V.zero:new V(Mathf.Sin(c.Elapsed*.17f+i)*.12f,Mathf.Sin(c.Elapsed*.23f+i)*.08f);r.transform.position=UnityPhysics.ToUnity(atmosphereDustOrigins[i]+offset);
            }
            for(int i=0;i<atmosphereMarks.Count;i++){atmosphereMarkLife[i]=Mathf.Max(0,atmosphereMarkLife[i]-dt);atmosphereMarks[i].enabled=atmosphereMarkLife[i]>0;}
            if(atmosphereFxNeedle==NeedlePhase.Preparation&&c.Needle.Phase!=NeedlePhase.Preparation)AtmosphereMark(c.Needle.Kind==NeedleKind.Close?0:1,c.Player.Position+c.Player.Aim*.5f);
            if(!atmosphereFxDefeated&&s.Defeated)AtmosphereMark(9,c.Player.Position,.45f);atmosphereFxDefeated=s.Defeated;atmosphereFxNeedle=c.Needle.Phase;
        }
    }
}
