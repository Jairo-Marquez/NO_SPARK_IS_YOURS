namespace NoSpark.Renacimiento
{
    public sealed partial class CombatWorld
    {
        public const float HorquillaRadius = .76f, CondensadorHalfWidth = .63f;
        const float HorquillaWarning = .70f, FirstVentWarning = 1.06f, SecondVentWarning = .86f;
        const float ReelWarning = .60f, ReelTravel = .36f;
        Combatant reelAlly, reelOperator;
        V reelDestination;
        int reeledVolley;

        public bool RepertoryEncounter { get; }
        public Combatant ReelAlly => reelAlly;
        public V ReelDestination => reelDestination;
        public static bool RepertoryRoom(string room,int visit) =>
            visit==3 && room==WorldGraph.FoundryStore ||
            (visit==3 || visit==4) && room==WorldGraph.FoundryPressure;
        public static bool IsRepertoryEnemy(EnemyRole role) =>
            role is EnemyRole.Horquilla or EnemyRole.Condensador or EnemyRole.Bobinador;

        void ComposeRepertory(int visit)
        {
            Enemies.Clear();
            if (spaceId == WorldGraph.FoundryStore || visit==4)
                Enemies.Add(new Combatant("r17.horquilla", spaceId == WorldGraph.FoundryStore
                    ? new V(-3.2f,.9f) : new V(-1.8f,.8f), role:EnemyRole.Horquilla)
                    { Health=40, Radius=.49f, Recovery=.85f });
            if (spaceId == WorldGraph.FoundryStore) return;
            if (visit==3)
                Enemies.Add(new Combatant("r17.condensador", new V(4.8f,0), role:EnemyRole.Condensador)
                    { Health=40, Radius=.58f, Recovery=.85f });
            else
            {
                reelOperator=new Combatant("r17.bobinador", new V(4.6f,1.62f), role:EnemyRole.Bobinador)
                    { Health=40, Radius=.52f, Recovery=.55f };
                Enemies.Add(reelOperator);
            }
            var shuttle = new Combatant("foundry.lanzadera", new V(6.1f,.05f), true, role:EnemyRole.Shuttle)
                { Health=36, Recovery=2.4f };
            Enemies.Add(shuttle);
            if (visit==4) reelAlly=shuttle;
        }

        bool StepRepertory(Combatant actor, float dt)
        {
            switch (actor.Role)
            {
                case EnemyRole.Horquilla: StepHorquilla(actor,dt); return true;
                case EnemyRole.Condensador: StepCondensador(actor,dt); return true;
                case EnemyRole.Bobinador: StepBobinador(actor,dt); return true;
                default: return false;
            }
        }

        static bool RepertoryOpening(Combatant actor, float dt)
        {
            actor.Recovery=N.Max(0,actor.Recovery-dt);
            if (actor.AttackState!=3) return false;
            if (actor.Recovery<=PhaseEpsilon) actor.AttackState=0;
            return true;
        }

        void OpenRepertory(Combatant actor, float recovery)
        {
            actor.AttackState=3;
            actor.AttackRemaining=0;
            actor.Recovery=recovery;
            Emit("r17.open",actor.Id,amount:recovery);
        }

        void WarnRepertory(Combatant actor, float duration)
        {
            actor.AttackState=1;
            actor.AttackRemaining=duration;
            Emit("r17.warn",actor.Id,amount:duration);
        }

        void StepHorquilla(Combatant actor,float dt)
        {
            actor.Clock+=dt;
            if (RepertoryOpening(actor,dt)) return;
            V toPlayer=Player.Position-actor.Position;
            if (actor.AttackState==1)
            {
                actor.AttackRemaining-=dt;
                if (actor.AttackRemaining>PhaseEpsilon) return;
                if (V.Distance(Player.Position,actor.AttackPoint)<=HorquillaRadius+Player.Radius &&
                    physics.Visible(actor.Position,Player.Position) && physics.Visible(actor.AttackPoint,Player.Position))
                    DamagePlayer(11);
                Emit("r17.strike",actor.Id);
                actor.PatternStep++;
                OpenRepertory(actor,1.32f);
                return;
            }
            if (toPlayer.sqrMagnitude>.001f) actor.Aim=toPlayer.normalized;
            if (actor.Recovery<=PhaseEpsilon && toPlayer.magnitude<2.45f && physics.Visible(actor.Position,Player.Position))
            {
                V lead=Player.Position+renacerWalkDirection*.94f;
                float fraction=physics.SolidEntry(Player.Position,lead,Player.Radius)??1;
                actor.AttackPoint=V.Lerp(Player.Position,lead,fraction*.98f);
                if (!physics.Visible(actor.Position,actor.AttackPoint)) actor.AttackPoint=Player.Position;
                WarnRepertory(actor,HorquillaWarning);
                return;
            }
            float side=actor.PatternStep%2==0 ? 1 : -1;
            var flank=Player.Position+V.Perpendicular(actor.Aim)*side*.85f;
            if (toPlayer.magnitude>1.66f) FoundryMove(actor,flank,dt,2.25f);
        }

        public static V VentStart(Combatant actor, int lane) =>
            actor.Position + new V(0,lane==0 ? -1.07f : 1.07f);

        public V VentEnd(Combatant actor, int lane)
        {
            V start=VentStart(actor,lane);
            V end=start-new V(11.45f,0);
            return V.Lerp(start,end,physics.SolidEntry(start,end,CondensadorHalfWidth)??1);
        }

        void StepCondensador(Combatant actor,float dt)
        {
            if (RepertoryOpening(actor,dt)) return;
            if (actor.AttackState==1 || actor.AttackState==2)
            {
                actor.AttackRemaining-=dt;
                if (actor.AttackRemaining>PhaseEpsilon) return;
                int lane=actor.PatternStep;
                V start=VentStart(actor,lane);
                if (Influence.CircleEntry(start,VentEnd(actor,lane),Player.Position,
                    CondensadorHalfWidth+Player.Radius).HasValue && physics.Visible(start,Player.Position))
                    DamagePlayer(10);
                Emit("r17.strike",actor.Id,amount:lane);
                if (actor.AttackState==1)
                {
                    actor.AttackState=2;
                    actor.PatternStep=1-lane;
                    actor.AttackRemaining=SecondVentWarning;
                    Emit("r17.vent.next",actor.Id,amount:actor.PatternStep);
                }
                else OpenRepertory(actor,1.80f);
                return;
            }
            if (actor.Recovery>PhaseEpsilon || V.Distance(Player.Position,actor.Position)>12.5f) return;
            actor.PatternStep=Player.Position.y>0 ? 1 : 0;
            WarnRepertory(actor,FirstVentWarning);
        }

        bool ReelClear(Combatant actor) =>
            reelAlly!=null && reelAlly.Alive && reelAlly.AttackState==3 &&
            physics.Visible(actor.Position,reelAlly.Position);

        bool ReelGuides(Combatant actor) => actor==reelAlly && reelOperator!=null &&
            reelOperator.Alive && reelOperator.AttackState==2 && ReelClear(reelOperator);

        bool FindReelDestination(Combatant actor)
        {
            V from=reelAlly.Position;
            V side=new V(0,Player.Position.y>from.y ? -1 : 1);
            for (int i=0;i<2;i++)
            {
                V end=from+new V(-1.24f,0)+side*1.35f;
                if (physics.Visible(actor.Position,end) && !physics.SolidEntry(from,end,reelAlly.Radius).HasValue)
                {
                    reelDestination=end;
                    return true;
                }
                side=-side;
            }
            return false;
        }

        void StepBobinador(Combatant actor,float dt)
        {
            if (RepertoryOpening(actor,dt)) return;
            if (actor.AttackState==2)
            {
                if (ReelClear(actor))
                {
                    V delta=reelDestination-reelAlly.Position;
                    V step=delta.normalized*N.Min(delta.magnitude,8.2f*dt);
                    V next=physics.Move(reelAlly.Position,reelAlly.Radius,step);
                    if (!Influence.CircleEntry(reelAlly.Position,next,Player.Position,reelAlly.Radius+Player.Radius).HasValue)
                        reelAlly.Position=next;
                    actor.AttackRemaining-=dt;
                    if (actor.AttackRemaining>PhaseEpsilon && delta.sqrMagnitude>.0025f) return;
                }
                OpenRepertory(actor,1.05f);
                return;
            }
            if (actor.AttackState==1)
            {
                if (actor.LiveFollowUp && !ReelClear(actor))
                {
                    OpenRepertory(actor,1.05f);
                    return;
                }
                actor.AttackRemaining-=dt;
                if (actor.AttackRemaining>PhaseEpsilon) return;
                if (actor.LiveFollowUp)
                {
                    actor.AttackState=2;
                    actor.AttackRemaining=ReelTravel;
                    Emit("r17.reel",actor.Id);
                }
                else
                {
                    Spawn(actor.Position,actor.Aim,4.1f,4.3f,8,Team.Enemy,false);
                    Emit("r17.strike",actor.Id);
                    OpenRepertory(actor,1.58f);
                }
                return;
            }
            if (actor.Recovery>PhaseEpsilon) return;
            if (reelAlly!=null && reelAlly.Alive)
            {
                if (ReelClear(actor) && reelAlly.PatternStep!=reeledVolley && reelAlly.Recovery>=1.04f &&
                    FindReelDestination(actor))
                {
                    reeledVolley=reelAlly.PatternStep;
                    actor.LiveFollowUp=true;
                    WarnRepertory(actor,ReelWarning);
                }
                return;
            }
            V deltaToPlayer=Player.Position-actor.Position;
            if (deltaToPlayer.magnitude<=4.8f && physics.Visible(actor.Position,Player.Position))
            {
                actor.Aim=deltaToPlayer.sqrMagnitude>.001f ? deltaToPlayer.normalized : V.right;
                actor.LiveFollowUp=false;
                WarnRepertory(actor,.88f);
            }
        }
    }
}
