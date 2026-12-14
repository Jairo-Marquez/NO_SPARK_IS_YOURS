using System;
using System.Collections.Generic;

namespace NoSpark.Renacimiento
{
    public enum PreparedEnemyComposition { Pincer, LivingOven, CreatureFactory, LastMechanism }

    public sealed partial class CombatWorld
    {
        public const float SootStrikeRange = 1.35f, SootStrikeHalfAngle = 55f;
        public const float PicketBlastRadius = 1.35f;
        const float EnemyExpansionSpeed = 3.2f;
        const float SootWarningSeconds = .75f, SootRecoverySeconds = 1.1f;
        const float InitialNestDelay = 1.6f, SecondNestDelay = 2f, NestWarningSeconds = 1.2f;
        const float PicketTravelSeconds = 2f, PicketWarningSeconds = 1.1f;
        const float PhaseEpsilon = .00001f;
        const string FactoryKeeperId = "p05.factory.guardavia";
        static readonly float[] NestExitAngles = { 0, 90, -90, 180 };

        Combatant[] reservePickets;
        Combatant activePicket;
        int picketsSpawned;
        bool nestBirthPending;
        float nestWarningAt = InitialNestDelay;

        public PreparedEnemyComposition? PreparedComposition { get; }

        static (PreparedEnemyComposition? composition, IReadOnlyList<V> positions) CampaignEnemyExpansion(
            string space, bool repeatPressure, bool repeatOvens, bool archiveRun) => space switch
        {
            WorldGraph.FoundryPressure when !repeatPressure =>
                (PreparedEnemyComposition.Pincer, new[] { new V(-1.6f, -.45f), new V(-3.8f, 1.6f) }),
            WorldGraph.FoundryOvens when !repeatOvens =>
                (PreparedEnemyComposition.LivingOven, new[] { new V(1.1f, -.30f), new V(-4.3f, 1.25f), new V(4, 1) }),
            WorldGraph.EchoTurns when archiveRun =>
                (PreparedEnemyComposition.CreatureFactory, new[] { new V(4.1f, 0), new V(2.9f, 2) }),
            WorldGraph.ReturnWorkshop when archiveRun =>
                (PreparedEnemyComposition.LastMechanism, new[] { new V(-5.65f, 1.4f), new V(5.3f, 1.7f) }),
            _ => (null, null)
        };

        void ComposeEnemyExpansion(PreparedEnemyComposition composition, IReadOnlyList<V> positions)
        {
            int count = composition == PreparedEnemyComposition.LivingOven ? 3 : 2;
            if (positions == null || positions.Count != count)
                throw new ArgumentException($"Expected {count} authored positions.", nameof(positions));

            Enemies.Clear();
            switch (composition)
            {
                case PreparedEnemyComposition.Pincer:
                    Enemies.Add(new Combatant("p04.pincer.portero", positions[0], role: EnemyRole.Porter)
                        { Recovery = .85f });
                    Enemies.Add(SootRondador("p04.pincer.rondador", positions[1], 1));
                    break;
                case PreparedEnemyComposition.LivingOven:
                    Enemies.Add(new Combatant("p04.oven.fuelle", positions[0], role: EnemyRole.SlagBellows)
                        { Health = 40, Radius = .72f, Recovery = .76f });
                    Enemies.Add(SootRondador("p04.oven.rondador.1", positions[1], 1));
                    Enemies.Add(SootRondador("p04.oven.rondador.2", positions[2], -1));
                    break;
                case PreparedEnemyComposition.CreatureFactory:
                    Enemies.Add(new Combatant(FactoryKeeperId, positions[0], role: EnemyRole.RailKeeper)
                        { Health = 54, Radius = .55f, Recovery = .75f });
                    ReserveNest(positions[1]);
                    break;
                case PreparedEnemyComposition.LastMechanism:
                    Enemies.Add(new Combatant("p05.last.cruceta", positions[0], true, role: EnemyRole.CrossShuttle)
                        { Health = 20, Radius = .58f, Recovery = .45f });
                    ReserveNest(positions[1]);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(composition));
            }
        }

        static Combatant SootRondador(string id, V position, int side) =>
            new Combatant(id, position, role: EnemyRole.SootRondador)
                { Health = 40, Radius = .52f, Recovery = .24f, PatternStep = side };

        void ReserveNest(V position)
        {
            Enemies.Add(NestBuilder("p05.nidificador", position));
            BeginNestGeneration(AddPicketReserve("p05.piquete", position));
        }

        static Combatant NestBuilder(string id, V position) =>
            new Combatant(id, position, role: EnemyRole.NestBuilder) { Health = 50, Radius = .60f };

        Combatant[] AddPicketReserve(string prefix, V position)
        {
            // The renderer and collision queries know the slots before any of them become alive.
            var slots = new[]
            {
                new Combatant(prefix + ".1", position, role: EnemyRole.Picket) { Health = 0, Radius = .30f },
                new Combatant(prefix + ".2", position, role: EnemyRole.Picket) { Health = 0, Radius = .30f }
            };
            Enemies.AddRange(slots);
            return slots;
        }

        void BeginNestGeneration(Combatant[] slots)
        {
            reservePickets = slots;
            activePicket = null;
            picketsSpawned = 0;
            nestBirthPending = false;
            nestWarningAt = Elapsed + InitialNestDelay;
        }

        public static bool IsExpansionEnemy(EnemyRole role) =>
            role == EnemyRole.SootRondador || role == EnemyRole.NestBuilder || role == EnemyRole.Picket || role == EnemyRole.BrassIndex;

        static bool IsExpansionAnchored(EnemyRole role) =>
            role == EnemyRole.NestBuilder || role == EnemyRole.Picket || role == EnemyRole.BrassIndex;

        bool EnemyExpansionStep(Combatant enemy, float dt)
        {
            switch (enemy.Role)
            {
                case EnemyRole.SootRondador: StepSootRondador(enemy, dt); return true;
                case EnemyRole.NestBuilder: StepNest(enemy, dt); return true;
                case EnemyRole.Picket: StepPicket(enemy, dt); return true;
                case EnemyRole.Porter:
                case EnemyRole.SlagBellows:
                    return PreparedComposition.HasValue && FoundryEnemyStep(enemy, dt);
                default: return false;
            }
        }

        bool OvenAttackAvailable(Combatant enemy)
        {
            if (RenacerEncounter) return RenacerCanWarn(enemy);
            if (PreparedComposition != PreparedEnemyComposition.LivingOven) return true;
            foreach (var ally in Enemies)
            {
                if (ally == enemy || !ally.Alive) continue;
                if (ally.AttackState == 1 || ally.Role == EnemyRole.SlagBellows && ally.AttackState == 2)
                    return false;
            }
            return true;
        }

        void StepSootRondador(Combatant enemy, float dt)
        {
            V toPlayer = Player.Position - enemy.Position;
            if (enemy.AttackState == 1)
            {
                enemy.AttackRemaining = N.Max(0, enemy.AttackRemaining - dt);
                if (enemy.AttackRemaining > PhaseEpsilon) return;

                bool inArc = toPlayer.magnitude <= SootStrikeRange &&
                    (toPlayer.sqrMagnitude < 1e-8f ||
                     V.Dot(toPlayer.normalized, enemy.Aim) >= N.Cos(SootStrikeHalfAngle * N.Deg2Rad));
                if (inArc && physics.Visible(enemy.Position, Player.Position)) DamagePlayer(10);
                enemy.AttackState = 3;
                enemy.Recovery = RenacerEncounter ? .92f : SootRecoverySeconds;
                if (RenacerEncounter) RenacerAttackReleased();
                Emit("soot.strike", enemy.Id);
                Emit("enemy.opening", enemy.Id);
                return;
            }

            enemy.Recovery = N.Max(0, enemy.Recovery - dt);
            if (enemy.AttackState == 3)
            {
                if (enemy.Recovery > PhaseEpsilon) return;
                enemy.AttackState = 0;
                enemy.Recovery = 0;
                return;
            }

            float distance = toPlayer.magnitude;
            V inward = distance > .0001f ? toPlayer / distance : enemy.Aim;
            enemy.Aim = inward;
            if (enemy.Recovery <= PhaseEpsilon && distance <= SootStrikeRange &&
                physics.Visible(enemy.Position, Player.Position) && OvenAttackAvailable(enemy))
            {
                if (!QueuePilotWarning(enemy))
                {
                    StartSootWarning(enemy);
                    return;
                }
            }

            if (RenacerEncounter)
            {
                MoveRenacerRondador(enemy, inward, distance, dt);
                return;
            }
            if (MovePilotSootAroundPillar(enemy, dt)) return;
            V lateral = V.Perpendicular(inward) * enemy.PatternStep;
            V radial = inward * (distance > 2.8f ? 1.4f : distance > 1.10f ? .75f : distance < .80f ? -.65f : 0);
            V before = enemy.Position;
            float travel = EnemyExpansionSpeed * dt;
            enemy.Position = physics.Move(before, enemy.Radius, (lateral + radial).normalized * travel);
            if (V.Distance(before, enemy.Position) >= travel * .25f) return;

            enemy.Position = physics.Move(before, enemy.Radius, (-lateral + radial).normalized * travel);
            if (V.Distance(before, enemy.Position) >= travel * .25f)
                enemy.PatternStep = -enemy.PatternStep;
            else if (distance > SootStrikeRange)
                enemy.Position = physics.Move(before, enemy.Radius, inward * travel);
        }

        void StartSootWarning(Combatant enemy)
        {
            enemy.AttackState = 1;
            enemy.AttackRemaining = RenacerEncounter ? .67f : SootWarningSeconds;
            if (RenacerEncounter) RenacerWarned(enemy);
            Emit("soot.warning", enemy.Id, amount: enemy.AttackRemaining);
        }

        void StepNest(Combatant nest, float dt)
        {
            if (picketsSpawned >= reservePickets.Length || activePicket != null) return;
            if (nest.AttackState == 0)
            {
                if (Elapsed + PhaseEpsilon < nestWarningAt) return;
                nest.AttackState = 1;
                if (BrassArchive) nest.AttackPoint = CasaNestMouth(nest,picketsSpawned%2==0);
                nest.AttackRemaining = NestWarningSeconds;
                Emit("nest.warning", nest.Id, amount: NestWarningSeconds);
                return;
            }

            nest.AttackRemaining = N.Max(0, nest.AttackRemaining - dt);
            if (nest.AttackRemaining <= PhaseEpsilon) nestBirthPending = true;
        }

        void ActivatePendingPicket()
        {
            if (!nestBirthPending) return;
            nestBirthPending = false;
            var nest = Enemies.Find(e => e.Role == EnemyRole.NestBuilder && e.Alive);
            if (nest == null || Defeated) return;

            var picket = reservePickets[picketsSpawned++];
            picket.AttackPoint = Player.Position;
            picket.Position = BrassArchive && !physics.SolidEntry(nest.Position,nest.AttackPoint,picket.Radius).HasValue
                ? nest.AttackPoint : PicketExit(nest, picket);
            var direction = (picket.AttackPoint - picket.Position).normalized;
            picket.Aim = direction.sqrMagnitude > 0 ? direction : V.right;
            picket.AttackState = 2;
            picket.AttackRemaining = PicketTravelSeconds;
            picket.Health = 14;
            activePicket = picket;
            nest.AttackState = 0;
            Emit("picket.spawned", picket.Id, amount: picketsSpawned);
        }

        V PicketExit(Combatant nest, Combatant picket)
        {
            V aim = (picket.AttackPoint - nest.Position).normalized;
            if (aim.sqrMagnitude == 0) aim = V.right;
            float clearance = nest.Radius + picket.Radius + .025f;
            foreach (float angle in NestExitAngles)
            {
                V exit = nest.Position + V.Rotate(aim, angle) * clearance;
                if (!physics.SolidEntry(nest.Position, exit, picket.Radius).HasValue) return exit;
            }
            return nest.Position;
        }

        void StepPicket(Combatant picket, float dt)
        {
            float time = N.Min(dt, picket.AttackRemaining);
            picket.AttackRemaining -= time;
            if (picket.AttackState == 1)
            {
                if (picket.AttackRemaining > PhaseEpsilon) return;
                picket.Health = 0;
                picket.AttackState = 0;
                ResolvePicket(picket);
                if (V.Distance(picket.Position, Player.Position) <= PicketBlastRadius &&
                    physics.Visible(picket.Position, Player.Position)) DamagePlayer(12);
                Emit("picket.detonated", picket.Id, amount: PicketBlastRadius);
                return;
            }

            V remaining = picket.AttackPoint - picket.Position;
            float distance = remaining.magnitude;
            float travel = N.Min(distance, EnemyExpansionSpeed * time);
            V next = picket.Position + remaining.normalized * travel;
            var obstruction = physics.SolidEntry(picket.Position, next, picket.Radius);
            picket.Position = obstruction.HasValue
                ? V.Lerp(picket.Position, next, obstruction.Value)
                : next;
            if (!obstruction.HasValue && travel < distance && picket.AttackRemaining > PhaseEpsilon) return;

            picket.AttackState = 1;
            picket.AttackRemaining = PicketWarningSeconds;
            Emit("picket.warning", picket.Id, amount: PicketWarningSeconds);
        }

        void ResolvePicket(Combatant enemy)
        {
            if (activePicket != enemy) return;
            activePicket = null;
            nestWarningAt = Elapsed + SecondNestDelay;
        }
    }
}
