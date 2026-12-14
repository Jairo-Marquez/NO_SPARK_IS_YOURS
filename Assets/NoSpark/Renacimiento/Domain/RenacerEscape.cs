using System;

namespace NoSpark.Renacimiento
{
    // The escape precedes creation of the campaign profile. The authored route is outside WorldGraph.
    public sealed class RenacerEscape
    {
        public const float Gate = 99f;
        const float PhysicalEntryDistance = 24f;
        const float ChaseMovementScale = 5.8f / (150f / 32f);
        readonly IWorldPhysics physics;
        readonly float pursuitStart;
        readonly bool physicalPursuit;
        readonly bool extended;
        public const float TramaGate = 230;
        public float Progress { get; private set; }
        public int Phase => Progress < 20 ? 0 : Progress < 48 ? 1 : Progress < 135 ? 2 : Progress < 157 ? 3 : 4;
        public float ClawAge { get; private set; }
        public V Claw { get; private set; }
        public float Slow { get; private set; }
        float nextClaw;
        void RunStreet(float dt,V direction)
        {
            Slow=N.Max(0,Slow-dt);
            float speed=(Progress<19?4.6f:5.8f)*(Slow>0?.5f:1);
            Position=CombatWorld.Walk(physics,Position,Combatant.PlayerRadius,direction,dt*speed/(150f/32));
            int previous=Phase;
            Progress=N.Max(Progress,Position.x);
            Reached=Position.x>=TramaGate&&N.Abs(Position.y)<1.65f;
            if(Reached)return;
            if(Phase==3)
            {
                Approaching=Pursued=false;
                ThreatSpeed=0;
                ClawAge=-1;
                nextClaw=169;
                Position=new V(N.Max(134,Position.x),Position.y);
                return;
            }
            if(Phase==0)return;
            if(previous==0||previous==3) Threat=Position.x-15;
            Approaching=Pursued=true;
            ApproachTime+=dt;
            float lead=Position.x-Threat;
            ThreatSpeed=N.Clamp((lead-9)*.92f,0,8)+(lead<7?2.65f:Phase==4?5.48f:5.04f);
            Threat+=dt*ThreatSpeed;
            if(ClawAge<0&&Progress>nextClaw&&Progress<219)
            {
                Claw=new V(Position.x+5.8f,Position.y);
                ClawAge=0;
                nextClaw=Progress+29;
            }
            if(ClawAge>=0)
            {
                float before=ClawAge;
                ClawAge+=dt;
                if(before<1.16f&&ClawAge>=1.16f&&V.Distance(Claw,Position)<1.9f) Slow=.62f;
                if(ClawAge>1.73f) ClawAge=-1;
            }
            Caught=Position.x-Threat<1.25f;
        }
        float pursuitTime;
        public V Position { get; private set; }
        public float Threat { get; private set; }
        public float Elapsed { get; private set; }
        public bool Caught { get; private set; }
        public bool Reached { get; private set; }
        public bool Pursued { get; private set; }
        public bool Approaching { get; private set; }
        public float ApproachTime { get; private set; }
        public float ThreatSpeed { get; private set; }

        public RenacerEscape(IWorldPhysics physics,float pursuitStart=0,bool physicalPursuit=false,bool extended=false)
        {
            this.extended=extended;
            this.physics = physics ?? throw new ArgumentNullException(nameof(physics));
            this.pursuitStart=pursuitStart;
            this.physicalPursuit=physicalPursuit;
            Reset();
        }

        public void Reset()
        {
            Progress=Slow=0; ClawAge=-1; nextClaw=46;
            Position = V.zero;
            Threat = physicalPursuit ? pursuitStart - PhysicalEntryDistance : -10f;
            Elapsed = 0;
            pursuitTime=0;
            Pursued=!physicalPursuit&&pursuitStart==0;
            Approaching=false;
            ApproachTime=ThreatSpeed=0;
            Caught = Reached = false;
        }

        public void Step(float dt, V direction)
        {
            N.Time(dt);
            if (Caught || Reached) return;
            Elapsed += dt;
            if (direction.sqrMagnitude > 1) direction = direction.normalized;
            if(extended){RunStreet(dt,direction);return;}
            float movementStep = physicalPursuit && Approaching ? dt * ChaseMovementScale : dt;
            Position = CombatWorld.Walk(physics, Position, Combatant.PlayerRadius, direction, movementStep);
            Reached = Position.x >= Gate && N.Abs(Position.y) <= 1.8f;
            if (Reached) return;
            if (physicalPursuit)
            {
                AdvancePhysicalThreat(dt);
                return;
            }
            if (!Pursued && Position.x>=pursuitStart)
            {
                Pursued=true;
                Threat=Position.x-10;
            }
            if (!Pursued) return;
            pursuitTime+=dt;
            if (pursuitTime > 1.6f)
                Threat += dt * N.Min(7f, 2.65f + N.Max(0, Position.x - Threat - 9) * .46f);
            Caught = Position.x - Threat <= 2.7f;
        }

        void AdvancePhysicalThreat(float dt)
        {
            if (!Approaching)
            {
                if(Position.x<pursuitStart) return;
                Approaching=true;
            }
            ApproachTime+=dt;
            if(ApproachTime<.64f) return;

            float lead=Position.x-Threat;
            float pace = Pursued ? N.Min(10f, 4.45f + N.Max(0, lead - 6.4f) * .87f) :
                N.Min(21f, 4f + N.Max(0, lead - 10f) * 1.5f);
            float acceleration = !Pursued ? 24f : pace < ThreatSpeed ? 10f : 8f;
            ThreatSpeed = N.MoveTowards(ThreatSpeed, pace, dt * acceleration);
            if (!Pursued && dt > 0)
                ThreatSpeed = N.Min(ThreatSpeed, N.Max(0, (lead - 3.2f) / dt));
            Threat+=ThreatSpeed*dt;
            if(ApproachTime>=2.8f) Pursued=true;
            Caught=Pursued&&Position.x-Threat<=2.7f;
        }
    }
}
