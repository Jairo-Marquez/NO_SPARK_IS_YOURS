namespace NoSpark.Renacimiento
{
    public sealed partial class CombatWorld
    {
        public const float SlagWarningSeconds = 1.15f;
        const float SlagReach = 18;
        const float SlagWidth = 3;
        const float SlagActiveSeconds = .50f;
        const float SlagOpeningSeconds = 2.15f;
        public const float SlagFloorRadius = 2.15f;

        public Influence SlagLane(Combatant enemy) => RenacerOvens && renacerSlagLane != null
            ? renacerSlagLane : ComputeSlagLane(enemy);

        Influence ComputeSlagLane(Combatant enemy)
        {
            var origin = enemy.Position + enemy.Aim * .50f;
            var stop = physics.SolidEntry(origin, origin + enemy.Aim * SlagReach, .055f);
            return new Influence(origin, enemy.Aim, SlagReach * (stop ?? 1), SlagWidth);
        }

        void StepSlagBellows(Combatant enemy, float dt)
        {
            if (enemy.AttackState == 0)
            {
                enemy.Recovery = N.Max(0, enemy.Recovery - dt);
                V delta = Player.Position - enemy.Position;
                if (enemy.Recovery > 0 || delta.magnitude > SlagReach || !OvenAttackAvailable(enemy)) return;
                bool visible = physics.Visible(enemy.Position, Player.Position);
                if (!visible && !ArchiveRunEnabled) return;
                enemy.Aim = delta.sqrMagnitude > .01f ? delta.normalized : -V.right;
                enemy.LiveFollowUp = ArchiveRunEnabled && !visible;
                enemy.AttackPoint = Player.Position;
                enemy.AttackRemaining = SlagWarningSeconds;
                enemy.AttackState = 1;
                enemy.LiveContact = false;
                if (RenacerOvens)
                {
                    if (!enemy.LiveFollowUp) renacerSlagLane = ComputeSlagLane(enemy);
                    RenacerWarned(enemy);
                }
                Emit(enemy.LiveFollowUp ? "enemy.steam.floor.warning" : "enemy.warning", enemy.Id);
                return;
            }
            if (enemy.AttackState == 3)
            {
                enemy.Recovery = N.Max(0, enemy.Recovery - dt);
                if (enemy.Recovery <= 0) { enemy.AttackState = 0; enemy.Recovery = .42f; }
                return;
            }

            enemy.AttackRemaining = N.Max(0, enemy.AttackRemaining - dt);
            if (enemy.AttackState == 1)
            {
                if (enemy.AttackRemaining > 0) return;
                enemy.AttackState = 2;
                enemy.AttackRemaining = SlagActiveSeconds;
                Emit(enemy.LiveFollowUp ? "enemy.steam.floor" : "enemy.steam", enemy.Id);
                return;
            }

            if (!enemy.LiveContact && !Invulnerable && SlagContains(enemy))
            {
                enemy.LiveContact = true;
                DamagePlayer(16);
                Emit(enemy.LiveFollowUp ? "enemy.steam.floor.contact" : "enemy.steam.contact", enemy.Id);
            }
            if (enemy.AttackRemaining > 0) return;
            enemy.AttackState = 3;
            enemy.Recovery = SlagOpeningSeconds;
            if (RenacerOvens) RenacerAttackReleased();
            Emit("enemy.opening", enemy.Id);
        }

        bool SlagContains(Combatant enemy)
        {
            if (enemy.LiveFollowUp)
                return V.Distance(enemy.AttackPoint, Player.Position) < SlagFloorRadius + Player.Radius;
            var lane = SlagLane(enemy);
            return lane.Contains(Player.Position, Player.Radius) && physics.Visible(lane.Origin, Player.Position);
        }
    }
}
