namespace NoSpark.Renacimiento
{
    public sealed partial class CombatWorld
    {
        public const float CableWarning = 1.18f, CableTaut = .70f, CableOpening = 2.15f;
        static readonly FoundryRoom HeadCrossfire = new FoundryRoom(WorldGraph.Head,
            new V(-4,1.5f),new V(2,-2),new V(2,2),
            new Box(new V(-2,4),new V(4,1)),
            new Box(new V(5,-3.4f),new V(3,1.5f)),
            new Box(new V(1.9f,1.08f),new V(.62f,2.76f)));

        void ComposeDownstreamEnemies(string space)
        {
            if (space != WorldGraph.Beds && space != WorldGraph.Head) return;
            bool head = space == WorldGraph.Head;
            bool revisedHead = head && ArchiveRunEnabled;
            V winch = revisedHead ? new V(6.1f,-1.35f) : head ? new V(5.85f,1.1f) : new V(4.2f,-.15f);
            Enemies.Add(new Combatant("vivero.tensor",winch,role:EnemyRole.CableWinch)
                { Health=48, Radius=.62f, Recovery=revisedHead?1.4f:.95f });
            if (head) Enemies.Add(new Combatant("vivero.cruceta",revisedHead?new V(3.6f,1.8f):new V(4.4f,-.85f),true,role:EnemyRole.CrossShuttle)
                { Health=52, Radius=.58f, Recovery=.65f });
        }

        // Overhead cable on sliding rails. The same immutable lane drives collision and drawing.
        public static Influence CableLane(Combatant winch) =>
            new Influence(new V(-10.6f, winch.AttackPoint.y), V.right, 20.5f, .44f);

        void StepCableWinch(Combatant winch, float dt)
        {
            switch (winch.AttackState)
            {
                case 1:
                    winch.AttackRemaining -= dt;
                    if (winch.AttackRemaining > 0) return;
                    winch.AttackState = 2;
                    headArmedSide=StaggeredHead && winch.LiveFollowUp && CablePartner!=null;
                    winch.AttackRemaining = headArmedSide ? CableTaut+HeadSideTime : CableTaut;
                    winch.LiveContact = false;
                    Emit("enemy.cable.taut",winch.Id);
                    break;
                case 2:
                    bool firstBand=winch.AttackRemaining>HeadSideTime;
                    winch.AttackRemaining -= dt;
                    if (headArmedSide && firstBand && winch.AttackRemaining<=HeadSideTime && CablePartner!=null)
                        Emit("vivero.head.second",winch.Id);
                    if (winch.AttackRemaining <= 0)
                    {
                        winch.AttackState = 3;
                        winch.Recovery = DistributionEncounter ? 2.45f : ReturnEncounter ? 2.7f : CableOpening;
                        Emit("enemy.opening",winch.Id);
                        return;
                    }
                    break;
                case 3:
                    winch.Recovery -= dt;
                    if (winch.Recovery <= 0) { winch.AttackState = 0; winch.Recovery = .42f; winch.PatternStep++; }
                    return;
                default:
                    winch.Recovery -= dt;
                    float y = N.Max(-4.9f,N.Min(4.9f,Player.Position.y));
                    if (winch.Recovery > 0 || !DistributionCanWarn(winch) || !ReturnCanWarn(winch) || Player.Position.x < -10.8f && (Player.Position-winch.Position).magnitude > 16) return;
                    if (QueuePilotWarning(winch)) return;
                    StartCableWarning(winch, y);
                    return;
            }
            ResolveCableSide(winch);
            if (!ViveroPrimaryActive(winch) || winch.LiveContact || Invulnerable || !CableLane(winch).Contains(Player.Position,Player.Radius)) return;
            winch.LiveContact = true;
            DamagePlayer(ReturnEncounter ? 14 : DistributionEncounter ? 15 : 22);
            Emit("enemy.cable.contact",winch.Id);
        }

        void StartCableWarning(Combatant winch, float y)
        {
            winch.AttackPoint = new V(0,y);
            winch.AttackState = 1;
            winch.AttackRemaining = CableWarning;
            PrepareCableSide(winch);
            DistributionWarned(winch);
            if (ReturnEncounter) returnProwlerTurn=true;
            Emit("enemy.warning",winch.Id);
        }
    }
}
