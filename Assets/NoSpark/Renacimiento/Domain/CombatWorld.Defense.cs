namespace NoSpark.Renacimiento
{
    public enum DefensePhase { Unstarted, Fighting, Rest, Won, Lost }

    public sealed partial class CombatWorld
    {
        public static readonly V DefensePosition = new V(2.9f, .05f);
        public static readonly V SortingDefensePosition = new V(5.9f, 1.15f);
        public const int DefenseWaveCount = 4, DefenseMaxIntegrity = 3;
        public const float DefenseWarningSeconds = 1.2f, DefenseDamageInterval = 2f, DefenseRestSeconds = 3f;
        const float DefenseBoltSpeed = 3.3f;
        const float DefenseBoltRange = 12;
        const string DefenseMechanismId = "p06.distribuidor";

        sealed class DefenseWave
        {
            public readonly Combatant Attacker;
            public readonly (Combatant actor, float health)[] Members;
            public Combatant[] Pickets;

            public DefenseWave(Combatant attacker, params Combatant[] pressure)
            {
                Attacker = attacker;
                Members = new (Combatant, float)[1 + pressure.Length];
                Members[0] = (attacker, attacker.Health);
                for (int i = 0; i < pressure.Length; i++)
                    Members[i + 1] = (pressure[i], pressure[i].Health);
            }
        }

        Combatant defenseMechanism;
        DefenseWave[] defenseWaves;
        float defenseRestUntil, defenseHitAt = float.NegativeInfinity;

        public DefensePhase Defense { get; private set; }
        public bool DefenseActive => Defense == DefensePhase.Fighting || Defense == DefensePhase.Rest;
        public int DefenseWaveNumber { get; private set; }
        public int DefenseIntegrity => defenseMechanism == null ? DefenseMaxIntegrity : (int)defenseMechanism.Health;
        public float DefenseRestRemaining => Defense == DefensePhase.Rest ? N.Max(0, defenseRestUntil - Elapsed) : 0;
        public bool DefenseRecentHit => Elapsed - defenseHitAt < .38f;
        public Combatant DefenseAttacker => Defense == DefensePhase.Fighting ? defenseWaves[DefenseWaveNumber - 1].Attacker : null;
        public bool SortingDefense => RenacerExpansion && spaceId == WorldGraph.DistributionRoom;
        public V DefenseTarget => SortingDefense ? SortingDefensePosition : DefensePosition;
        public int DefenseWavesTotal => SortingDefense ? 3 : DefenseWaveCount;
        string DefenseId => SortingDefense ? "r04.clasificador" : DefenseMechanismId;
        internal bool CanStartDefense => Expedition && TramaFoundry && (spaceId == WorldGraph.Beds || SortingDefense) &&
            !Defeated && Defense == DefensePhase.Unstarted && Completed;

        internal void StartDefense()
        {
            defenseMechanism = new Combatant(DefenseId, DefenseTarget)
                { Health = DefenseMaxIntegrity, Radius = .42f };
            defenseWaves = SortingDefense ? SortingDefenseWaves() : new[]
            {
                new DefenseWave(DefenseEnemy("p06.1.cerrador-distribuidor", new V(7.2f, .45f), EnemyRole.Closer, 40),
                    DefenseEnemy("p06.1.cerrador-miga", new V(-2, -.8f), EnemyRole.Closer, 40)),
                new DefenseWave(DefenseEnemy("p06.2.portero", new V(7.4f, .50f), EnemyRole.Porter, 56),
                    SootRondador("p06.2.rondador", new V(-2.1f, .8f), 1)),
                new DefenseWave(DefenseEnemy("p06.3.guardavia", new V(8, .45f), EnemyRole.RailKeeper, 54, .55f),
                    NestBuilder("p06.3.nidificador", new V(-2.3f, -.65f))),
                new DefenseWave(DefenseEnemy("p06.4.cruceta", new V(8.6f, .9f), EnemyRole.CrossShuttle, 48, .58f),
                    SootRondador("p06.4.rondador", new V(-.6f, 1.05f), -1),
                    NestBuilder("p06.4.nidificador", new V(-3, -.8f)))
            };

            // Register the whole roster once, outside the combat step. The host can build its
            // projections once and keep stable actor IDs through every wave and rest interval.
            for (int i = 0; i < defenseWaves.Length; i++)
            {
                var wave = defenseWaves[i];
                foreach (var (actor, _) in wave.Members)
                {
                    actor.Health = 0;
                    Enemies.Add(actor);
                    if (actor.Role == EnemyRole.NestBuilder)
                        wave.Pickets = AddPicketReserve("p06." + (i + 1) + ".piquete", actor.Position);
                }
            }
            BeginDefenseWave();
            Emit("defense.started", DefenseId);
        }

        static DefenseWave[] SortingDefenseWaves() => new[]
        {
            new DefenseWave(DefenseEnemy("r04.mesa.1.cerrador", new V(1.2f, 1.22f), EnemyRole.Closer, 36),
                RenacerNewActor("r04.mesa.1.lacrador", new V(2.35f, -.55f), EnemyRole.WaxSealer, 30)),
            new DefenseWave(DefenseEnemy("r04.mesa.2.portero", new V(7.24f, 2.15f), EnemyRole.Porter, 42),
                RenacerNewActor("r04.mesa.2.prensa", new V(2.35f, .6f), EnemyRole.CinderPress, 32)),
            new DefenseWave(DefenseEnemy("r04.mesa.3.cruceta", new V(10.52f, 2.12f), EnemyRole.CrossShuttle, 38, .52f),
                RenacerNewActor("r04.mesa.3.criba", new V(2.45f, -.40f), EnemyRole.RotarySieve, 36))
        };

        static Combatant DefenseEnemy(string id, V p, EnemyRole role, float health, float radius = 11f / 32) =>
            new Combatant(id, p, shooter: role == EnemyRole.CrossShuttle, role: role)
                { Health = health, Radius = radius, Recovery = .65f };

        void BeginDefenseWave()
        {
            var wave = defenseWaves[DefenseWaveNumber++];
            foreach (var (actor, health) in wave.Members) actor.Health = health;
            if (wave.Pickets != null) BeginNestGeneration(wave.Pickets);
            Defense = DefensePhase.Fighting;
            Emit("defense.wave", wave.Attacker.Id, amount: DefenseWaveNumber);
        }

        void StepDefense()
        {
            if (SortingDefense && DefenseActive && Defeated)
            {
                LoseDefense();
                return;
            }
            if (Defense == DefensePhase.Rest)
            {
                if (Elapsed + PhaseEpsilon >= defenseRestUntil) BeginDefenseWave();
                return;
            }
            if (Defense != DefensePhase.Fighting || Defeated) return;
            if (DefenseIntegrity == 0)
            {
                LoseDefense();
                return;
            }
            if (Enemies.Exists(e => e.Alive) || Projectiles.Exists(shot => shot.Active && !shot.Own))
                return;

            if (DefenseWaveNumber == DefenseWavesTotal)
            {
                Defense = DefensePhase.Won;
                return;
            }
            Defense = DefensePhase.Rest;
            defenseRestUntil = Elapsed + DefenseRestSeconds;
            Emit("defense.rest", DefenseId, amount: DefenseRestSeconds);
        }

        void LoseDefense()
        {
            Defense = DefensePhase.Lost;
            foreach (var enemy in Enemies) enemy.Health = 0;
            foreach (var shot in Projectiles)
                if (!shot.Own) shot.Stop();
            Emit("defense.lost", DefenseId);
        }

        bool StepDefenseAttacker(Combatant enemy, float dt)
        {
            if (enemy != DefenseAttacker) return false;
            V toward = DefenseTarget - enemy.Position;
            bool ranged = enemy.Role == EnemyRole.CrossShuttle;
            float reach = ranged ? DefenseBoltRange : enemy.Role == EnemyRole.Closer ? 1.35f : 1.6f;
            bool inPosition = toward.magnitude <= reach &&
                (ranged ? !physics.SolidEntry(enemy.Position, DefenseTarget, .055f).HasValue
                        : physics.Visible(enemy.Position, DefenseTarget));

            if (enemy.AttackState == 1)
            {
                enemy.AttackRemaining = N.Max(0, enemy.AttackRemaining - dt);
                if (enemy.AttackRemaining > PhaseEpsilon) return true;
                if (inPosition)
                {
                    if (ranged)
                        Spawn(enemy.Position, enemy.Aim, DefenseBoltSpeed, DefenseBoltRange, 1, Team.Enemy, false)
                            .DefenseSource = enemy.Id;
                    else
                        DamageDefense(enemy.Id);
                }
                enemy.AttackState = 3;
                enemy.Recovery = SortingDefense ? 1.9f : enemy.Role == EnemyRole.RailKeeper ? 2.2f : 1.1f;
                return true;
            }

            enemy.Recovery = N.Max(0, enemy.Recovery - dt);
            if (enemy.AttackState == 3)
            {
                if (enemy.Recovery > PhaseEpsilon) return true;
                enemy.AttackState = 0;
            }
            if (toward.sqrMagnitude > .0001f) enemy.Aim = toward.normalized;
            if (!inPosition)
            {
                if (!ranged)
                    FoundryMove(enemy, DefenseTarget, dt, enemy.Role == EnemyRole.RailKeeper ? 2.3f : 1.65f);
                return true;
            }
            if (enemy.Recovery > PhaseEpsilon) return true;

            enemy.AttackPoint = DefenseTarget;
            enemy.AttackState = 1;
            enemy.AttackRemaining = SortingDefense ? 1.7f : DefenseWarningSeconds;
            Emit("defense.warning", enemy.Id, amount: enemy.AttackRemaining);
            return true;
        }

        void DamageDefense(string source)
        {
            if (Defense != DefensePhase.Fighting || !defenseMechanism.Alive ||
                Elapsed - defenseHitAt + PhaseEpsilon < DefenseDamageInterval) return;
            defenseMechanism.Health--;
            defenseHitAt = Elapsed;
            Emit("defense.hit", source, amount: DefenseIntegrity);
        }
    }
}
