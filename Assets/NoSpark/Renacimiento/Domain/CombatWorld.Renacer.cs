namespace NoSpark.Renacimiento
{
    public sealed partial class CombatWorld
    {
        const float RenacerAttackSpacing = .72f;
        const float RenacerProjectileRange = 11.5f;
        const int FanCount = 5, RingCount = 11;

        Combatant[] ovenReinforcements;
        int nextOvenReinforcement, nextRenacerAttacker;
        float ovenReinforcementAt = 4.2f, renacerNextAttack;
        Influence renacerSlagLane;
        V renacerPlayerVelocity;

        public bool RenacerEncounter { get; }
        public bool RenacerOvens => RenacerEncounter && spaceId == WorldGraph.FoundryOvens;
        bool RenacerReinforcementsPending => ovenReinforcements != null && nextOvenReinforcement < ovenReinforcements.Length;

        void ComposeRenacerEncounter()
        {
            Enemies.Clear();
            if (RenacerOvens)
            {
                Enemies.Add(new Combatant("r01.hornos.fuelle", new V(1.1f, -.30f), role: EnemyRole.SlagBellows)
                    { Health = 40, Radius = .72f, Recovery = .85f });
                Enemies.Add(RenacerRondador("r01.hornos.rondador.1", new V(-4.3f, 1.25f), 1, .40f));
                Enemies.Add(RenacerCross("r01.hornos.cruceta.1", new V(4f, .85f), -1, 1.6f));
                ovenReinforcements = new[]
                {
                    RenacerRondador("r01.hornos.rondador.2", new V(-5.4f, 3.15f), -1, .85f),
                    RenacerCross("r01.hornos.cruceta.2", new V(6.2f, 3.25f), 1, 1.15f),
                    RenacerRondador("r01.hornos.rondador.3", new V(8.1f, -2.35f), 1, 1.0f)
                };
                foreach (var enemy in ovenReinforcements)
                {
                    enemy.Health = 0;
                    Enemies.Add(enemy);
                }
                return;
            }

            Enemies.Add(new Combatant("r01.presion.portero", new V(-1.6f, -.45f), role: EnemyRole.Porter)
                { Recovery = 1.1f });
            Enemies.Add(RenacerRondador("r01.presion.rondador.1", new V(-5.35f, 1.5f), 1, .35f));
            Enemies.Add(RenacerRondador("r01.presion.rondador.2", new V(-3.8f, -1.5f), -1, .9f));
            Enemies.Add(RenacerRondador("r01.presion.rondador.3", new V(2.8f, .7f), 1, 1.3f));
            Enemies.Add(RenacerCross("r01.presion.cruceta.1", new V(.4f, -1.6f), 1, 1.25f));
            Enemies.Add(RenacerCross("r01.presion.cruceta.2", new V(7.2f, -.75f), -1, 1.85f));
        }

        static Combatant RenacerRondador(string id, V position, int side, float delay) =>
            new Combatant(id, position, role: EnemyRole.SootRondador)
                { Health = 40, Radius = .52f, Recovery = delay, PatternStep = side };

        Combatant RenacerCross(string id, V position, int side, float delay) =>
            new Combatant(id, position, shooter: true, role: EnemyRole.CrossShuttle)
                { Health = 40, Radius = .49f, Recovery = delay, PatternStep = side,
                    RenacerWarningEnds = new V[RenacerOvens ? RingCount : FanCount] };

        void StepRenacerReinforcements()
        {
            if (Defeated || !RenacerReinforcementsPending ||
                Elapsed < ovenReinforcementAt && Enemies.Exists(e => e.Alive)) return;

            var enemy = ovenReinforcements[nextOvenReinforcement++];
            enemy.Health = 40;
            ovenReinforcementAt = Elapsed + 3.2f;
            Emit("renacer.arrival", enemy.Id);
        }

        bool RenacerCanWarn(Combatant enemy)
        {
            if (Elapsed < renacerNextAttack) return false;
            foreach (var other in Enemies)
            {
                if (other == enemy || !other.Alive) continue;
                if (other.AttackState == 1 || other.Role == EnemyRole.SlagBellows && other.AttackState == 2)
                    return false;
            }
            return true;
        }

        void StepRenacerActors(float dt)
        {
            StepRenacerReinforcements();
            int start = nextRenacerAttacker;
            int count = Enemies.Count;
            for (int i = 0; i < count; i++)
                EnemyStep(Enemies[(start + i) % count], dt);
        }

        void RenacerWarned(Combatant enemy)
        {
            renacerNextAttack = Elapsed + RenacerAttackSpacing;
            nextRenacerAttacker = (Enemies.IndexOf(enemy) + 1) % Enemies.Count;
        }

        void RenacerAttackReleased() => renacerNextAttack = N.Max(renacerNextAttack, Elapsed + .37f);

        bool RenacerEnemyStep(Combatant enemy, float dt)
        {
            if (!RenacerEncounter) return false;
            switch (enemy.Role)
            {
                case EnemyRole.CrossShuttle: StepRenacerCross(enemy, dt); return true;
                case EnemyRole.SootRondador: StepSootRondador(enemy, dt); return true;
                case EnemyRole.Porter:
                case EnemyRole.SlagBellows: return FoundryEnemyStep(enemy, dt);
                default: return false;
            }
        }

        void MoveRenacerRondador(Combatant enemy, V inward, float distance, float dt)
        {
            V lead = Player.Position + renacerPlayerVelocity * (distance > 2.7f ? .27f : .10f);
            V intercept = (lead - enemy.Position).normalized;
            V lateral = V.Perpendicular(inward) * enemy.PatternStep;
            float flank = distance > 6f ? .20f : distance > 2.1f ? .56f : .16f;
            V separation = V.zero;
            foreach (var other in Enemies)
            {
                if (enemy == other || !other.Alive) continue;
                V offset = enemy.Position - other.Position;
                if (offset.sqrMagnitude < 1.35f * 1.35f)
                    separation += offset.normalized * .45f;
            }
            float speed = RenacerOvens ? 4.05f : 4.3f;
            MoveRenacerEnemy(enemy, intercept + lateral * flank + separation, lateral, speed * dt);
        }

        void MoveRenacerEnemy(Combatant enemy, V direction, V lateral, float distance)
        {
            V origin = enemy.Position;
            distance*=StoryWalking(enemy);
            enemy.Position = physics.Move(origin, enemy.Radius, direction.normalized * distance);
            if ((enemy.Position - origin).sqrMagnitude >= distance * distance * .16f) return;
            enemy.Position = physics.Move(origin, enemy.Radius, lateral.normalized * distance);
            if ((enemy.Position - origin).sqrMagnitude >= distance * distance * .16f) return;
            enemy.Position = physics.Move(origin, enemy.Radius, -lateral.normalized * distance);
        }

        public int RenacerRayCount(Combatant enemy) =>
            RenacerEncounter && enemy.Role == EnemyRole.CrossShuttle ? RenacerOvens ? RingCount : FanCount : 0;

        public V RenacerRay(Combatant enemy, int ray)
        {
            float offset = RenacerOvens
                ? 90 * enemy.PatternStep + 54 + ray * 25.2f
                : (ray - (FanCount - 1) * .5f) * 15;
            return V.Rotate(enemy.Aim, offset);
        }

        public V RenacerRayEnd(Combatant enemy, int ray) => enemy.RenacerWarningEnds[ray];

        V ComputeRenacerRayEnd(Combatant enemy, int ray)
        {
            V end = enemy.Position + RenacerRay(enemy, ray) * RenacerProjectileRange;
            float? stop = physics.SolidEntry(enemy.Position, end, .055f);
            return stop.HasValue ? V.Lerp(enemy.Position, end, stop.Value) : end;
        }

        void StepRenacerCross(Combatant enemy, float dt)
        {
            if (enemy.AttackState == 1)
            {
                enemy.AttackRemaining = N.Max(0, enemy.AttackRemaining - dt);
                if (enemy.AttackRemaining > PhaseEpsilon) return;
                int rays = RenacerRayCount(enemy);
                for (int i = 0; i < rays; i++)
                    Spawn(enemy.Position, RenacerRay(enemy, i), RenacerOvens ? 5f : 6.7f,
                        RenacerProjectileRange, 12, Team.Enemy, false);
                RenacerAttackReleased();
                Emit("renacer.volley", enemy.Id, amount: rays);
                enemy.PatternStep = -enemy.PatternStep;
                enemy.AttackState = 3;
                enemy.Recovery = RenacerOvens ? 1.65f : 1.8f;
                Emit("enemy.opening", enemy.Id);
                return;
            }

            enemy.Recovery = N.Max(0, enemy.Recovery - dt);
            if (enemy.AttackState == 3)
            {
                if (enemy.Recovery <= PhaseEpsilon) enemy.AttackState = 0;
                return;
            }

            V delta = Player.Position - enemy.Position;
            float distance = delta.magnitude;
            V inward = distance > .01f ? delta / distance : enemy.Aim;
            V lateral = V.Perpendicular(inward) * enemy.PatternStep;
            bool visible = distance < 9.4f && physics.Visible(enemy.Position, Player.Position);
            if (enemy.Recovery <= PhaseEpsilon && distance >= 2.35f && visible && RenacerCanWarn(enemy))
            {
                V lead = delta + renacerPlayerVelocity * (RenacerOvens ? .20f : .28f);
                enemy.Aim = lead.sqrMagnitude > .01f ? lead.normalized : inward;
                enemy.AttackState = 1;
                enemy.AttackRemaining = RenacerOvens ? 1.05f : .86f;
                for (int i = 0; i < RenacerRayCount(enemy); i++)
                    enemy.RenacerWarningEnds[i] = ComputeRenacerRayEnd(enemy, i);
                RenacerWarned(enemy);
                Emit(RenacerOvens ? "renacer.ring.warning" : "renacer.fan.warning",
                    enemy.Id, amount: enemy.AttackRemaining);
                return;
            }

            float radial = distance > 7.25f || !visible ? 1 : distance < 4.1f ? -.85f : 0;
            MoveRenacerEnemy(enemy, lateral * .52f + inward * radial, lateral, 1.8f * dt);
        }

        void ClearRenacerThreatsOnDefeat()
        {
            StopHostileProjectiles();
            foreach (var enemy in Enemies)
                if (enemy.Alive) enemy.AttackState = 0;
        }
    }
}
