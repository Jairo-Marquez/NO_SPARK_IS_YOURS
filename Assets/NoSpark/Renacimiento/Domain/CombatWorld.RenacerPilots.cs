namespace NoSpark.Renacimiento
{
    public sealed partial class CombatWorld
    {
        public const float PilotTurnGap = .50f;
        public const float ScreenWarning = .90f, ScreenReach = 1.25f, ScreenHalfAngle = 45f;
        public const float ScreenOpening = 1.50f, RegulatorWarning = .75f, RegulatorOpening = 1.60f;
        public const int ScreenWaiting = 5, ScreenGuard = 4;
        const float ScreenBoundary = -3.50f;
        const float ScreenGuardTime = 1f, ScreenNoticeReach = 1.65f, TwinUseRadius = 1.10f;
        const float EscapeMargin = .035f;
        static readonly float ScreenGuardDot = N.Cos(55f * N.Deg2Rad);

        Combatant[] pilotActors;
        Combatant pilotTurn, pilotTensor, pilotCloser;
        int pilotCursor, pilotWaiting;
        float pilotNextWarning, pilotTensorPriorityUntil;
        int regulatorOpeningUsed = -1;
        bool screenWithoutCloser;

        public Combatant PilotTensor => pilotTensor;
        public bool PilotTensorHasPriority => pilotTensorPriorityUntil > Elapsed &&
            pilotTensor != null && pilotTensor.Alive;
        public static bool IsPilotEnemy(EnemyRole role) =>
            role == EnemyRole.RollingScreen || role == EnemyRole.RopeRegulator;

        bool ComposePilotEncounter()
        {
            if (!Expedition || !TramaFoundry) return false;
            if (spaceId == WorldGraph.FoundryStore)
            {
                ComposeFoundryEnemies(spaceId, false, false);
                pilotCloser = Enemies.Find(e => e.Role == EnemyRole.Closer);
                var screen = new Combatant("foundry.biombo", new V(.45f, 1.10f), role: EnemyRole.RollingScreen)
                    { Health = 40, Radius = .55f, AttackState = ScreenWaiting, Aim = new V(-1, 0) };
                Enemies.Add(screen);
                pilotActors = new[] { pilotCloser, screen };
                return true;
            }
            if (spaceId != WorldGraph.FirstDeliveryAntechamber || !ArchiveRunEnabled) return false;

            Enemies.Clear();
            pilotTensor = new Combatant("reparto.tensor", new V(3.8f, -1.25f), role: EnemyRole.CableWinch)
                { Health = 42, Radius = .62f, Recovery = .58f };
            var regulator = new Combatant("reparto.regulador", new V(4.1f, 1.7f), role: EnemyRole.RopeRegulator)
                { Health = 40, Radius = .46f, Recovery = .80f };
            var soot = SootRondador("reparto.rondador.hollin", new V(-4.4f, -.85f), 1);
            pilotActors = new[] { soot, pilotTensor, regulator };
            Enemies.AddRange(pilotActors);
            return true;
        }

        bool QueuePilotWarning(Combatant enemy)
        {
            if (pilotActors == null) return false;
            int index = System.Array.IndexOf(pilotActors, enemy);
            if (index < 0) return false;
            pilotWaiting |= 1 << index;
            return true;
        }

        void ReleasePilotTurn()
        {
            string id = pilotTurn.Id;
            pilotTurn = null;
            pilotNextWarning = Elapsed + PilotTurnGap;
            Emit("r03a.released", id);
        }

        void ResolvePilotTurn()
        {
            if (pilotTurn != null && (!pilotTurn.Alive || Defeated ||
                (pilotTurn.AttackState != 1 && pilotTurn.AttackState != 2))) ReleasePilotTurn();
            int waiting = pilotWaiting;
            pilotWaiting = 0;
            if (pilotTurn != null || Defeated || waiting == 0 || Elapsed < pilotNextWarning) return;
            if (PilotTensorHasPriority && (waiting & 2) != 0 && StartPilotWarning(pilotTensor))
            {
                pilotCursor = 0;
                return;
            }
            for (int i = 0; i < pilotActors.Length; i++)
            {
                int index = (pilotCursor + i) % pilotActors.Length;
                if ((waiting & (1 << index)) == 0 || !StartPilotWarning(pilotActors[index])) continue;
                pilotCursor = (index + 1) % pilotActors.Length;
                return;
            }
        }

        bool StartPilotWarning(Combatant enemy)
        {
            if (!enemy.Alive) return false;
            float y = N.Clamp(Player.Position.y, -4.9f, 4.9f);
            V inward = (Player.Position - enemy.Position).normalized;
            float distance = V.Distance(Player.Position, enemy.Position);
            if (enemy.Role == EnemyRole.SootRondador && (distance > SootStrikeRange ||
                !physics.Visible(enemy.Position, Player.Position))) return false;
            if (enemy.Role == EnemyRole.Closer && (distance >= 1.70f ||
                !physics.Visible(enemy.Position, Player.Position))) return false;
            if (inward.sqrMagnitude < .0001f) inward = enemy.Aim;
            V aim = enemy.Role == EnemyRole.RollingScreen ? enemy.Aim : inward;
            if (enemy.Role != EnemyRole.RopeRegulator && !PilotHasEscape(enemy, aim, y)) return false;
            if (enemy.Role == EnemyRole.RollingScreen && ScreenOverlapsGemela(enemy.Position, aim)) return false;

            pilotTurn = enemy;
            Emit("r03a.turn", enemy.Id);
            switch (enemy.Role)
            {
                case EnemyRole.CableWinch:
                    pilotTensorPriorityUntil = 0;
                    StartCableWarning(enemy, y);
                    break;
                case EnemyRole.SootRondador:
                    // Movement continued while waiting. Lock the current line at commitment.
                    enemy.Aim = aim;
                    StartSootWarning(enemy);
                    break;
                case EnemyRole.RopeRegulator:
                    regulatorOpeningUsed = pilotTensor.PatternStep;
                    enemy.AttackState = 1;
                    enemy.AttackRemaining = RegulatorWarning;
                    Emit("r03a.regulator.warning", enemy.Id);
                    break;
                default:
                    enemy.Aim = aim;
                    enemy.AttackPoint = Player.Position;
                    enemy.AttackState = 1;
                    enemy.AttackRemaining = enemy.Role == EnemyRole.Closer ? .75f : ScreenWarning;
                    Emit("enemy.warning", enemy.Id);
                    break;
            }
            return true;
        }

        bool StepPilotActor(Combatant enemy, float dt)
        {
            if (enemy.Role == EnemyRole.RollingScreen) { StepRollingScreen(enemy, dt); return true; }
            if (enemy.Role == EnemyRole.RopeRegulator) { StepRopeRegulator(enemy, dt); return true; }
            return false;
        }

        void StepRollingScreen(Combatant screen, float dt)
        {
            if (screen.AttackState == ScreenWaiting)
            {
                if (Player.Position.x <= ScreenBoundary) return;
                screen.AttackState = 0;
                Emit("r03a.screen.activated", screen.Id);
            }
            V delta = Player.Position - screen.Position;
            switch (screen.AttackState)
            {
                case 1:
                    screen.AttackRemaining -= dt;
                    if (screen.AttackRemaining > PhaseEpsilon) return;
                    if (PilotSectorContains(delta, screen.Aim, ScreenReach + Player.Radius,
                        ScreenHalfAngle) && physics.Visible(screen.Position, Player.Position))
                        DamagePlayer(8);
                    Emit("r03a.screen.push", screen.Id);
                    OpenScreen(screen);
                    return;
                case 3:
                    screen.Recovery = N.Max(0, screen.Recovery - dt);
                    if (screen.Recovery <= PhaseEpsilon) screen.AttackState = 0;
                    return;
                case ScreenGuard:
                    screen.AttackRemaining -= dt;
                    if (screen.AttackRemaining <= PhaseEpsilon) { OpenScreen(screen); return; }
                    if (PilotSectorContains(delta, screen.Aim, ScreenNoticeReach, 55f) &&
                        physics.Visible(screen.Position, Player.Position)) QueuePilotWarning(screen);
                    return;
            }

            if (screenWithoutCloser)
            {
                if (delta.sqrMagnitude > .0001f) screen.Aim = delta.normalized;
                if (delta.magnitude <= ScreenNoticeReach && physics.Visible(screen.Position, Player.Position))
                    QueuePilotWarning(screen);
                return;
            }
            V goal = pilotCloser.Position + (Player.Position - pilotCloser.Position).normalized * 1.25f;
            goal = new V(N.Max(ScreenBoundary, goal.x), goal.y);
            if (V.Distance(goal, screen.Position) <= .35f && delta.magnitude <= 4.50f &&
                physics.Visible(screen.Position, Player.Position))
            {
                if (delta.sqrMagnitude > .0001f) screen.Aim = delta.normalized;
                screen.AttackState = ScreenGuard;
                screen.AttackRemaining = ScreenGuardTime;
                return;
            }
            if (TryMoveScreen(screen, goal, dt)) return;
            V lateral = V.Perpendicular((goal - screen.Position).normalized);
            if (!TryMoveScreen(screen, goal + lateral * .65f, dt))
                TryMoveScreen(screen, goal - lateral * .65f, dt);
        }

        bool TryMoveScreen(Combatant screen, V goal, float dt)
        {
            goal = new V(N.Max(ScreenBoundary, goal.x), goal.y);
            if (physics.SolidEntry(screen.Position, goal, screen.Radius).HasValue) return false;
            V delta = goal - screen.Position;
            V next = physics.Move(screen.Position, screen.Radius, delta.normalized * N.Min(delta.magnitude, 1.80f * dt));
            if (next.x < ScreenBoundary || Influence.CircleEntry(screen.Position, next,
                GameSession.TwinPosition, TwinUseRadius + screen.Radius).HasValue) return false;
            screen.Position = next;
            if (delta.sqrMagnitude > .0001f) screen.Aim = delta.normalized;
            return true;
        }

        static bool ScreenOverlapsGemela(V origin, V aim)
        {
            V support = GameSession.TwinPosition - origin;
            float reach = ScreenReach + 10f / 32;
            float nearest = support.magnitude;
            if (PilotSectorContains(support, aim, float.PositiveInfinity, ScreenHalfAngle))
                nearest = N.Max(0, nearest - reach);
            else
            {
                V edge = V.Rotate(aim, V.Dot(support, V.Perpendicular(aim)) < 0 ? -ScreenHalfAngle : ScreenHalfAngle);
                nearest = V.Distance(support, edge * N.Clamp(V.Dot(support, edge), 0, reach));
            }
            return nearest <= TwinUseRadius;
        }

        void OpenScreen(Combatant screen)
        {
            screen.AttackState = 3;
            screen.AttackRemaining = 0;
            screen.Recovery = ScreenOpening;
            Emit("enemy.opening", screen.Id);
        }

        bool PilotDamageAllowed(Combatant enemy, V source)
        {
            if (enemy.Role != EnemyRole.RollingScreen || screenWithoutCloser ||
                (enemy.AttackState != ScreenGuard && enemy.AttackState != 1)) return true;
            V incoming = source - enemy.Position;
            if (incoming.sqrMagnitude > 1e-6f && V.Dot(incoming.normalized, enemy.Aim) < ScreenGuardDot)
                return true;
            Emit("enemy.guard", enemy.Id);
            return false;
        }

        void PilotActorDamaged(Combatant enemy)
        {
            if (pilotActors == null) return;
            if (enemy.Role == EnemyRole.RollingScreen && enemy.AttackState == ScreenWaiting && enemy.Alive)
            {
                enemy.AttackState = 0;
                Emit("r03a.screen.activated", enemy.Id);
            }
            if (enemy == pilotCloser && !enemy.Alive)
            {
                screenWithoutCloser = true;
                Combatant screen = pilotActors[1];
                if (screen.Alive) OpenScreen(screen);
            }
            if (enemy.Role == EnemyRole.RopeRegulator && enemy.AttackState == 1) FinishRegulator(enemy, false);
            if (enemy == pilotTensor && !enemy.Alive)
            {
                pilotTensorPriorityUntil = 0;
                Combatant regulator = pilotActors[2];
                if (regulator.Alive && regulator.AttackState == 1) FinishRegulator(regulator, false);
            }
            if (enemy.Role == EnemyRole.RopeRegulator && !enemy.Alive) pilotTensorPriorityUntil = 0;
            if (pilotTurn != null && (!pilotTurn.Alive ||
                (pilotTurn.AttackState != 1 && pilotTurn.AttackState != 2))) ReleasePilotTurn();
        }

        void StepRopeRegulator(Combatant regulator, float dt)
        {
            if (regulator.AttackState == 1)
            {
                if (!RegulatorLinkClear(regulator)) { FinishRegulator(regulator, false); return; }
                regulator.AttackRemaining -= dt;
                if (regulator.AttackRemaining <= PhaseEpsilon) FinishRegulator(regulator, true);
                return;
            }
            regulator.Recovery = N.Max(0, regulator.Recovery - dt);
            if (regulator.Recovery > PhaseEpsilon) return;
            regulator.AttackState = 0;
            if (pilotTensor.AttackState == 3 && pilotTensor.Recovery >= .85f &&
                regulatorOpeningUsed != pilotTensor.PatternStep && RegulatorLinkClear(regulator))
                QueuePilotWarning(regulator);
        }

        bool RegulatorLinkClear(Combatant regulator) =>
            pilotTensor.Alive && physics.Visible(regulator.Position, pilotTensor.Position);

        void FinishRegulator(Combatant regulator, bool confirmed)
        {
            regulator.AttackState = 3;
            regulator.AttackRemaining = 0;
            regulator.Recovery = RegulatorOpening;
            if (confirmed) pilotTensorPriorityUntil = Elapsed + 3.00f;
            Emit(confirmed ? "r03a.regulator.confirmed" : "r03a.regulator.cancelled", regulator.Id);
        }

        static bool PilotSectorContains(V delta, V aim, float reach, float halfAngle) =>
            delta.sqrMagnitude <= reach * reach &&
            (delta.sqrMagnitude < 1e-8f || V.Dot(delta.normalized, aim) >= N.Cos(halfAngle * N.Deg2Rad));

        // Test a conservative destination at walking speed. A straight swept segment gives
        // a route that the same physical controller can execute without a dash or a slide.
        bool PilotHasEscape(Combatant enemy, V aim, float cableY)
        {
            float margin = Player.Radius + EscapeMargin;
            float warning = enemy.Role == EnemyRole.CableWinch ? CableWarning :
                enemy.Role == EnemyRole.RollingScreen ? ScreenWarning : .75f;
            if (PilotDestinationSafe(enemy, aim, cableY, margin, Player.Position)) return true;
            float distance = (warning - .10f) * (150f / 32);
            for (int i = 0; i < 16; i++)
            {
                V direction = V.Rotate(V.Perpendicular(aim), 22.5f * i);
                for (float travel = .25f; travel <= distance; travel += .25f)
                {
                    V end = Player.Position + direction * travel;
                    if (!PilotDestinationSafe(enemy, aim, cableY, margin, end)) continue;
                    // Use Miga's real body for the sweep. The extra margin belongs to the
                    // destination check, otherwise contact with a wall can mask a free exit.
                    V landing = physics.Move(Player.Position, Player.Radius, end - Player.Position);
                    if (V.Distance(landing, end) <= .015f) return true;
                    break;
                }
            }
            return false;
        }

        static bool PilotDestinationSafe(Combatant enemy, V aim, float cableY, float margin, V point)
        {
            if (enemy.Role == EnemyRole.CableWinch)
                return point.x < -10.6f - margin || point.x > 9.9f + margin || N.Abs(point.y - cableY) > .22f + margin;
            V delta = point - enemy.Position;
            if (enemy.Role == EnemyRole.Closer)
            {
                // The existing lunge travels at most 1 unit, including collision sliding.
                // Outside the envelope or behind its origin there can be no forward contact.
                return delta.magnitude > 2.25f + margin || V.Dot(delta, aim) < -.40f - EscapeMargin;
            }
            if (enemy.Role == EnemyRole.RollingScreen)
                return !PilotSectorContains(delta, aim, ScreenReach + margin, ScreenHalfAngle + 2);
            return !PilotSectorContains(delta, aim, SootStrikeRange + EscapeMargin, SootStrikeHalfAngle + 2);
        }

        bool MovePilotSootAroundPillar(Combatant enemy, float dt)
        {
            if (pilotTensor == null || physics.Visible(enemy.Position, Player.Position)) return false;
            if ((enemy.Position.x < 1.7f) == (Player.Position.x < 1.7f)) return false;
            // Preserve the original movement wherever the target is visible. In the central
            // pillar's shadow, use its two open shoulders instead of sliding into its face.
            bool left = enemy.Position.x < 1.7f;
            float side = left ? .35f : 3.25f;
            float other = left ? 3.25f : .35f;
            float y = (enemy.PatternStep > 0) == left ? 2.55f : -1.15f;
            if (TrySootShoulder(enemy, new V(side, y), new V(other, y), dt)) return true;
            y = y > 0 ? -1.15f : 2.55f;
            return TrySootShoulder(enemy, new V(side, y), new V(other, y), dt);
        }

        bool TrySootShoulder(Combatant enemy, V near, V far, float dt)
        {
            V goal = physics.SolidEntry(enemy.Position, far, enemy.Radius + .02f).HasValue ? near : far;
            V delta = goal - enemy.Position;
            if (delta.magnitude < .01f || physics.SolidEntry(enemy.Position, goal, enemy.Radius + .02f).HasValue)
                return false;
            enemy.Aim = delta.normalized;
            enemy.Position = physics.Move(enemy.Position, enemy.Radius, enemy.Aim * N.Min(delta.magnitude, EnemyExpansionSpeed * dt));
            return true;
        }
    }
}
