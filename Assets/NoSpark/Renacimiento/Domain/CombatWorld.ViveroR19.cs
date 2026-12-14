namespace NoSpark.Renacimiento
{
    public sealed partial class CombatWorld
    {
        public const string SembradoraId = "r19.bancales.sembradora";
        public const int SeedCount = 3;
        public const float SeedRadius = .77f, SeedWarning = 1.08f, SeedInterval = .34f;
        const float HeadSideTime = .45f;
        static readonly float[] seedRows = { -1.50f, -.05f, 1.45f };
        V seedOrigin;
        int seedDirection;
        bool seedContact, headArmedSide;

        public Combatant Sembradora { get; private set; }
        public int CurrentSeed { get; private set; }
        public bool StaggeredHead { get; private set; }

        void ComposeViveroEncounter()
        {
            if (spaceId == WorldGraph.Beds)
            {
                Enemies.RemoveAll(actor => actor.Id == "vivero.tensor" || actor.Id == "r04.bancales.lacrador");
                Sembradora = new Combatant(SembradoraId,new V(4.05f,-.05f),role:EnemyRole.Sembradora)
                    { Health=60, Radius=.56f, Recovery=.65f, Aim=-V.right };
                Enemies.Add(Sembradora);
            }
            else if (spaceId == WorldGraph.Head)
            {
                Enemies.RemoveAll(actor => actor.Id == "r04.cabecera.prensa");
                StaggeredHead=true;
            }
        }

        // The two bands share the existing taut state, with non-overlapping attack windows.
        public bool ViveroPrimaryActive(Combatant winch) => !StaggeredHead ||
            !headArmedSide || winch.AttackRemaining > HeadSideTime;
        public bool ViveroSideActive(Combatant winch) => !StaggeredHead ||
            headArmedSide && winch.AttackRemaining <= HeadSideTime;

        public V SeedCenter(int index) => seedOrigin+new V(seedDirection*(2.0f+index*2.15f),0);

        void StepSembradora(float dt)
        {
            var actor=Sembradora;
            if (actor.AttackState==1 || actor.AttackState==2)
            {
                actor.AttackRemaining=N.Max(0,actor.AttackRemaining-dt);
                if (actor.AttackRemaining>PhaseEpsilon) return;
                V center=SeedCenter(CurrentSeed);
                if (!seedContact && !Invulnerable &&
                    V.Distance(center,Player.Position)<=SeedRadius+Player.Radius &&
                    physics.Visible(center,Player.Position))
                {
                    seedContact=true;
                    DamagePlayer(13);
                    Emit("vivero.seed.contact",actor.Id,amount:CurrentSeed);
                }
                Emit("vivero.seed.strike",actor.Id,amount:CurrentSeed);
                CurrentSeed++;
                actor.AttackState=CurrentSeed==SeedCount?3:2;
                actor.AttackRemaining=SeedInterval;
                actor.Recovery=1.55f;
                return;
            }
            actor.Recovery=N.Max(0,actor.Recovery-dt);
            if (actor.Recovery>PhaseEpsilon) return;
            if (V.Distance(actor.Position,Player.Position)>13.5f)
            {
                actor.AttackState=0;
                return;
            }
            int row=0;
            for(int i=1;i<seedRows.Length;i++)
                if (N.Abs(seedRows[i]-Player.Position.y)<N.Abs(seedRows[row]-Player.Position.y))
                    row=i;
            seedDirection=Player.Position.x<=actor.Position.x?-1:1;
            seedOrigin=new V(4.05f,seedRows[row]);
            actor.Aim=new V(seedDirection,0);
            CurrentSeed=0;
            seedContact=false;
            actor.AttackState=1;
            actor.AttackRemaining=SeedWarning;
            Emit("vivero.seed.warning",actor.Id,amount:SeedWarning);
        }
    }
}
