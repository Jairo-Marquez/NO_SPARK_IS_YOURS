namespace NoSpark.Renacimiento
{
    public enum CustodioAction { Listen, RopeWarning, RopeStrike, Recovery, Walk, Release, HaulWarning, Haul, Arrival, Fallen }

    public sealed partial class CombatWorld
    {
        public const string CustodioId = "r18.embarcadero.custodio";
        public const int CustodioIntegrity = 160;
        public const float CustodioRadius = .76f, CustodioRopeRadius = .42f;
        public const float CustodioRopeWarning = 1.20f, CustodioHaulWarning = 1.35f;
        static readonly V[] dockRoute = { new V(-4.4f,-.35f),new V(-2.1f,-2.85f),new V(3.9f,-2.85f),new V(4.9f,-.35f) };
        static readonly V[] dockAnchors = { new V(-7,-2),new V(-3,2.6f),new V(5.1f,3.4f),new V(6.2f,-2.1f) };
        int dockStation, dockNext, dockDirection;
        bool dockContact, dockResumeWalk;

        public Combatant Custodio { get; private set; }
        public CustodioAction CustodioState { get; private set; }
        public bool CustodioSecondPhase { get; private set; }
        public V CustodioRopeStart { get; private set; }
        public V CustodioRopeEnd { get; private set; }
        public int CustodioNextPoint => dockNext;
        public int CustodioDirection => dockDirection;
        public static int CustodioPathCount => dockRoute.Length;
        public static V CustodioPathPoint(int index) => dockRoute[index];
        public static V CustodioAnchor(int index) => dockAnchors[index];

        void ComposeCustodio()
        {
            Enemies.RemoveAll(enemy=>enemy.Id==DispatchProwler);
            Custodio=new Combatant(CustodioId,dockRoute[0],role:EnemyRole.Custodio)
            {
                Health=CustodioIntegrity, Radius=CustodioRadius, AttackRemaining=1.1f, Aim=-V.right
            };
            Enemies.Add(Custodio);
        }

        void SetCustodio(CustodioAction state,float duration)
        {
            CustodioState=state;
            Custodio.AttackRemaining=duration;
        }

        void WarnCustodioRope()
        {
            int first=dockStation==0 ? 0 : 2;
            V a=dockAnchors[first], b=dockAnchors[first+1];
            V anchor=(Player.Position-a).sqrMagnitude<(Player.Position-b).sqrMagnitude ? a : b;
            V at=Custodio.Position;
            Custodio.Aim=(anchor-at).normalized;
            CustodioRopeStart=at;
            CustodioRopeEnd=V.Lerp(at,anchor,physics.SolidEntry(at,anchor,CustodioRopeRadius)??1);
            SetCustodio(CustodioAction.RopeWarning,CustodioRopeWarning);
            Emit("custodio.rope.warning",CustodioId,amount:CustodioRopeWarning);
        }

        void PrepareCustodioWalk(bool hauling)
        {
            dockDirection=dockStation==0 ? 1 : -1;
            dockNext=dockStation+dockDirection;
            dockContact=false;
            Custodio.Aim=(dockRoute[dockNext]-Custodio.Position).normalized;
            if (!hauling)
            {
                SetCustodio(CustodioAction.Walk,0);
                Emit("custodio.cross",CustodioId);
                return;
            }
            SetCustodio(CustodioAction.HaulWarning,CustodioHaulWarning);
            Emit("custodio.haul.warning",CustodioId,amount:CustodioHaulWarning);
        }

        void MoveCustodio(float dt,bool hauling)
        {
            V before=Custodio.Position;
            V delta=dockRoute[dockNext]-before;
            float distance=N.Min(delta.magnitude,(hauling?5.8f:4.45f)*dt);
            Custodio.Aim=delta.normalized;
            V next=physics.Move(before,CustodioRadius,Custodio.Aim*distance);
            Custodio.Position=next;
            if (hauling && !dockContact && Influence.CircleEntry(before,next,Player.Position,
                CustodioRadius+Player.Radius).HasValue && physics.Visible(next,Player.Position))
            {
                dockContact=true;
                DamagePlayer(14);
                Emit("custodio.haul.contact",CustodioId);
            }
            if (V.Distance(next,dockRoute[dockNext])>.025f) return;
            if (dockNext!=0 && dockNext!=dockRoute.Length-1)
            {
                dockNext+=dockDirection;
                return;
            }
            dockStation=dockNext;
            SetCustodio(CustodioAction.Arrival,hauling ? .52f : .35f);
            Emit("custodio.arrive",CustodioId,amount:dockStation);
        }

        void StepCustodio(float dt)
        {
            if (CustodioState==CustodioAction.Walk || CustodioState==CustodioAction.Haul)
            {
                MoveCustodio(dt,CustodioState==CustodioAction.Haul);
                return;
            }
            Custodio.AttackRemaining=N.Max(0,Custodio.AttackRemaining-dt);
            if (Custodio.AttackRemaining>PhaseEpsilon) return;
            switch (CustodioState)
            {
                case CustodioAction.RopeWarning:
                    if (Influence.CircleEntry(CustodioRopeStart,CustodioRopeEnd,Player.Position,
                        CustodioRopeRadius+Player.Radius).HasValue &&
                        physics.Visible(CustodioRopeStart,Player.Position))
                        DamagePlayer(12);
                    SetCustodio(CustodioAction.RopeStrike,.23f);
                    Emit("custodio.rope.strike",CustodioId);
                    break;
                case CustodioAction.RopeStrike:
                    SetCustodio(CustodioAction.Recovery,1.30f);
                    Emit("custodio.open",CustodioId);
                    break;
                case CustodioAction.Recovery:
                    PrepareCustodioWalk(CustodioSecondPhase);
                    break;
                case CustodioAction.HaulWarning:
                    SetCustodio(CustodioAction.Haul,0);
                    Emit("custodio.haul.start",CustodioId);
                    break;
                case CustodioAction.Release:
                    if (dockResumeWalk) SetCustodio(CustodioAction.Walk,0);
                    else PrepareCustodioWalk(true);
                    break;
                case CustodioAction.Arrival:
                    if (dockResumeWalk)
                    {
                        dockResumeWalk=false;
                        PrepareCustodioWalk(true);
                    }
                    else WarnCustodioRope();
                    break;
                default:
                    WarnCustodioRope();
                    break;
            }
        }

        float CustodioDamage(Combatant actor,float amount)
        {
            if (actor!=Custodio) return amount;
            if (CustodioState==CustodioAction.Release) return 0;
            return CustodioSecondPhase ? amount : N.Min(amount,actor.Health-CustodioIntegrity*.5f);
        }

        void CustodioHit(Combatant actor)
        {
            if (actor!=Custodio) return;
            if (!actor.Alive)
            {
                SetCustodio(CustodioAction.Fallen,0);
                Emit("custodio.fallen",CustodioId);
            }
            else if (!CustodioSecondPhase && actor.Health<=CustodioIntegrity*.5f)
            {
                CustodioSecondPhase=true;
                dockResumeWalk=CustodioState==CustodioAction.Walk;
                SetCustodio(CustodioAction.Release,1.04f);
                Emit("custodio.release",CustodioId);
            }
        }
    }
}
