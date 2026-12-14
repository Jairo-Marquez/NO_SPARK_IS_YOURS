namespace NoSpark.Renacimiento
{
    public sealed partial class CombatWorld
    {
        public bool RenacerExpansion { get; }
        public const float FoundryRushSpeed = 5.8f, FoundryRushDuration = .46f;
        public const float FoundryFanAngle = 18f, FoundryFanRange = 7.2f, FoundrySealRadius = 1.05f;
        float nextExpansionWarning;
        V renacerWalkDirection;

        public static bool RenacerNewRoom(string room) => room is StableIds.Encounter or WorldGraph.ReturnSluice or
            WorldGraph.FoundryRegulation or WorldGraph.Beds or WorldGraph.Head or WorldGraph.EchoDepot or
            WorldGraph.FirstDeliveryHall or WorldGraph.DispatchDock or WorldGraph.DistributionRoom or
            WorldGraph.FoundryMain or WorldGraph.Canal;

        public static bool IsRenacerExpansionRole(EnemyRole role) =>
            role is EnemyRole.CinderPress or EnemyRole.RotarySieve or EnemyRole.WaxSealer;

        void ComposeRenacerExpansionRoom()
        {
            switch (spaceId)
            {
                case StableIds.Encounter:
                    Enemies.Add(RenacerNewActor("r04.lavadero.prensa", new V(1.6f, 1.14f), EnemyRole.CinderPress, 32));
                    break;
                case WorldGraph.ReturnSluice:
                    Enemies.Add(RenacerNewActor("r04.retorno.criba", new V(1.75f, 1.4f), EnemyRole.RotarySieve, 40));
                    break;
                case WorldGraph.FoundryRegulation:
                    Enemies.Add(RenacerNewActor("r04.regulacion.prensa", new V(.85f, 1.35f), EnemyRole.CinderPress, 40));
                    break;
                case WorldGraph.Beds:
                    Enemies.Add(RenacerNewActor("r04.bancales.lacrador", new V(-1.25f, .95f), EnemyRole.WaxSealer, 36));
                    break;
                case WorldGraph.Head:
                    Enemies.Add(RenacerNewActor("r04.cabecera.prensa", new V(-1.7f, .18f), EnemyRole.CinderPress, 40));
                    break;
                case WorldGraph.EchoDepot:
                    Enemies.Add(RenacerNewActor("r04.lectura.lacrador", new V(-3.15f, -.85f), EnemyRole.WaxSealer, 36));
                    break;
                case WorldGraph.FirstDeliveryHall:
                    Enemies.Add(RenacerNewActor("r04.reparto.criba", new V(5.55f, -.85f), EnemyRole.RotarySieve, 38));
                    break;
                case WorldGraph.DispatchDock:
                    Enemies.Add(RenacerNewActor("r04.embarcadero.lacrador", new V(3.3f, -1.65f), EnemyRole.WaxSealer, 36));
                    break;
            }
        }

        static Combatant RenacerNewActor(string id, V position, EnemyRole role, float health) =>
            new Combatant(id, position, role: role)
            {
                Health = health, Radius = role == EnemyRole.CinderPress ? .52f : .46f, Recovery = 1.25f
            };

        public V RenacerRushEnd(Combatant e)
        {
            V target = e.Position + e.Aim * (FoundryRushSpeed * FoundryRushDuration);
            float? wall = physics.SolidEntry(e.Position, target, e.Radius);
            return V.Lerp(e.Position, target, wall ?? 1);
        }

        public V RenacerSieveEnd(Combatant e, float offset)
        {
            V target = e.Position + V.Rotate(e.Aim, offset) * FoundryFanRange;
            return V.Lerp(e.Position, target, physics.SolidEntry(e.Position, target, .055f) ?? 1);
        }

        bool StepRenacerExpansionEnemy(Combatant e, float dt)
        {
            if (!IsRenacerExpansionRole(e.Role)) return false;
            V toPlayer = Player.Position - e.Position;
            if (e.AttackState == 1)
            {
                e.AttackRemaining -= dt;
                if (e.AttackRemaining > PhaseEpsilon) return true;
                if (e.Role == EnemyRole.CinderPress)
                {
                    e.AttackState = 2;
                    e.AttackRemaining = FoundryRushDuration;
                    Emit("r04.press.charge", e.Id);
                    return true;
                }
                if (e.Role == EnemyRole.RotarySieve)
                {
                    for (int i = -1; i <= 1; i++)
                        Spawn(e.Position, V.Rotate(e.Aim, i * FoundryFanAngle), 5.4f, FoundryFanRange, 9, Team.Enemy, false);
                    Emit("r04.sieve.fan", e.Id);
                }
                else
                {
                    if (V.Distance(Player.Position, e.AttackPoint) <= FoundrySealRadius + Player.Radius)
                        DamagePlayer(12);
                    Emit("r04.seal.stamp", e.Id);
                }
                OpenRenacerExpansionEnemy(e);
                return true;
            }

            if (e.AttackState == 2)
            {
                float travel = FoundryRushSpeed * N.Min(dt, e.AttackRemaining);
                V before = e.Position;
                V next = physics.Move(before, e.Radius, e.Aim * travel);
                bool blocked = V.Dot(next - before, e.Aim) < travel * .8f;
                if (!blocked) e.Position = next;
                var contact = Influence.CircleEntry(before, e.Position, Player.Position, e.Radius + Player.Radius);
                bool hit = contact.HasValue && physics.Visible(before, Player.Position);
                if (hit) DamagePlayer(13);
                e.AttackRemaining -= dt;
                if (hit || blocked || e.AttackRemaining <= PhaseEpsilon) OpenRenacerExpansionEnemy(e);
                return true;
            }

            e.Recovery = N.Max(0, e.Recovery - dt);
            if (e.AttackState == 3)
            {
                if (e.Recovery <= PhaseEpsilon) e.AttackState = 0;
                return true;
            }

            float range = e.Role == EnemyRole.CinderPress ? 3.4f : e.Role == EnemyRole.RotarySieve ? 6.9f : 6.1f;
            if (toPlayer.sqrMagnitude > .0001f) e.Aim = toPlayer.normalized;
            bool visible = physics.Visible(e.Position, Player.Position);
            if (e.Recovery <= PhaseEpsilon && toPlayer.magnitude <= range && visible &&
                Elapsed >= nextExpansionWarning && !Enemies.Exists(ExpansionWarningInUse))
            {
                e.AttackPoint = e.Role == EnemyRole.WaxSealer ? Player.Position : e.Position;
                e.AttackState = 1;
                e.AttackRemaining = e.Role == EnemyRole.WaxSealer ? 1.22f : 1f;
                Emit("enemy.warning", e.Id, amount: e.AttackRemaining);
            }
            else if (!visible || toPlayer.magnitude > range * .82f)
                FoundryMove(e, Player.Position, dt, e.Role == EnemyRole.CinderPress ? 1.75f : 1.15f);
            return true;
        }

        static bool ExpansionWarningInUse(Combatant actor) =>
            actor.Alive && (actor.AttackState == 1 || actor.AttackState == 2);

        void OpenRenacerExpansionEnemy(Combatant e)
        {
            e.AttackState = 3;
            e.AttackRemaining = 0;
            e.Recovery = e.Role == EnemyRole.WaxSealer ? 1.95f : 1.65f;
            nextExpansionWarning = Elapsed + .55f;
            Emit("enemy.opening", e.Id);
        }

        bool RenacerExpansionDamageAllowed(Combatant e,V source)
        {
            if (e.Role != EnemyRole.CinderPress || e.AttackState != 2 ||
                V.Dot((source - e.Position).normalized,e.Aim) < .65f) return true;
            Emit("enemy.guard",e.Id);
            return false;
        }

        void RenacerExpansionHit(Combatant e,V source)
        {
            if (!IsRenacerExpansionRole(e.Role) || e.AttackState != 1 && e.AttackState != 2) return;
            if (!e.Alive)
            {
                nextExpansionWarning = Elapsed + .55f;
                return;
            }
            if (e.AttackState != 1) return;
            bool aborted = e.Role == EnemyRole.WaxSealer || e.Role == EnemyRole.CinderPress &&
                V.Dot((source - e.Position).normalized,e.Aim) < .20f;
            if (!aborted) return;
            OpenRenacerExpansionEnemy(e);
            Emit("r04.warning.interrupted",e.Id);
        }

        bool CanLockRenacerGuardianLane(V origin, V direction, float width, float warning)
        {
            var lane = new Influence(origin, direction, 18, width);
            if (!lane.Contains(Player.Position, Player.Radius) || !physics.Visible(origin, Player.Position))
                return true;
            float travel = (warning - .18f) * (150f / 32f);
            V tangent = V.Perpendicular(direction);
            for (int i = 0; i < 8; i++)
            {
                V end = Player.Position + V.Rotate(tangent, i * 45) * travel;
                if (lane.Contains(end, Player.Radius + .05f) && physics.Visible(origin, end)) continue;
                if (V.Distance(physics.Move(Player.Position, Player.Radius, end - Player.Position), end) < .025f)
                    return true;
            }
            return false;
        }

        V RenacerCampanaSecondAim(Combatant bell)
        {
            V advance = renacerWalkDirection * 1.08f;
            V alternative = (Player.Position + advance - bell.Position).normalized;
            if (alternative.sqrMagnitude > .0001f &&
                CanLockRenacerGuardianLane(bell.Position, alternative, CampanaCorridorWidth, CampanaCorridorWarningSeconds))
                return alternative;
            return CampanaAim(bell);
        }

        V RenacerCanalAim(Combatant pump)
        {
            V direct = (Player.Position - pump.Position).normalized;
            if (direct.sqrMagnitude <= .0001f) direct = -V.right;
            if (pump.Health <= 2 && CanLockRenacerGuardianLane(pump.Position, direct, 1.6f, 1.2f))
                return direct;
            return new V(-1, pump.PatternStep % 2 == 0 ? .35f : -.35f).normalized;
        }
    }
}
