namespace NoSpark.Renacimiento
{
    // Supplied by the current Player's room adapter. GameSession still owns visit and clear state.
    public interface ISecondFoundryEncounter
    {
        bool CompasEnabled { get; }
    }

    public enum CompasPhase { Rest, Travel, Plant, Sweep, Recover }

    public sealed partial class CombatWorld
    {
        public const float CompasWarningSeconds = 1.32f;
        public const float CompasRecoverySeconds = 1.65f;
        public const float CompasWidth = 1.10f;
        public const float CompasReach = 5.25f;
        const float CompasSweepSeconds = .24f;

        public Combatant Compas { get; private set; }
        public CompasPhase CompasPose { get; private set; }
        public Influence CompasDanger { get; private set; }
        public float CompasPhaseLeft { get; private set; }
        public V CompasFirstStation { get; private set; }
        public V CompasSecondStation { get; private set; }

        Combatant compasMarker, compasShuttle;
        bool compasSupportsPending, compasAtSecond;
        float compasCompanionWindow;

        bool UseCompas => physics is ISecondFoundryEncounter selection && selection.CompasEnabled && ArchiveRunEnabled;

        void ComposeCompas(bool pressure)
        {
            CompasFirstStation = pressure ? new V(1.72f, -.38f) : new V(2.82f, -.50f);
            CompasSecondStation = pressure ? new V(5.3f, -.38f) : new V(7.85f, -.50f);
            Compas = new Combatant(pressure ? "r12.presion.compas" : "r12.hornos.compas",
                CompasFirstStation, role: EnemyRole.Compas) { Health = pressure ? 44 : 40, Radius = .45f, Aim = -V.right };
            CompasPhaseLeft = .24f;
            Enemies.Add(Compas);
        }

        void PrepareCompasSupports(Combatant marker, Combatant shuttle)
        {
            compasMarker = marker;
            compasShuttle = shuttle;
            compasSupportsPending = true;
            marker.Health = shuttle.Health = 0;
        }

        void ReleaseCompasSupports()
        {
            if (!compasSupportsPending) return;
            compasMarker.Health = compasShuttle.Health = 48;
            compasMarker.Recovery = .58f;
            compasShuttle.Recovery = 1.16f;
            compasSupportsPending = false;
            Emit("r12.supports", Compas.Id);
        }

        bool GateCompasCompanion(Combatant actor)
        {
            if (Compas == null || !Compas.Alive) return false;
            if (actor.AttackState != 0) return false;
            return compasSupportsPending || CompasPose is CompasPhase.Plant or CompasPhase.Sweep;
        }

        void StepCompas(Combatant actor, float dt)
        {
            CompasPhaseLeft = N.Max(0, CompasPhaseLeft - dt);
            switch (CompasPose)
            {
                case CompasPhase.Rest:
                    if (CompasPhaseLeft > PhaseEpsilon) return;
                    var target = Player.Position - actor.Position;
                    if (target.magnitude < 8.2f && !Enemies.Exists(CompasCompanionCommitted))
                        PlantCompas(actor, target);
                    else if (V.Distance(actor.Position, Player.Position) < 14f)
                        StartCompasTravel(actor);
                    return;
                case CompasPhase.Plant:
                    if (CompasPhaseLeft > PhaseEpsilon) return;
                    CompasPose = CompasPhase.Sweep;
                    CompasPhaseLeft = CompasSweepSeconds;
                    actor.AttackState = 2;
                    if (CompasDanger.Length > .01f && CompasDanger.Contains(Player.Position, Player.Radius) &&
                        physics.Visible(CompasDanger.Origin, Player.Position))
                        DamagePlayer(10);
                    Emit("r12.sweep", actor.Id, amount: CompasDanger.Length);
                    return;
                case CompasPhase.Sweep:
                    if (CompasPhaseLeft > PhaseEpsilon) return;
                    CompasPose = CompasPhase.Recover;
                    CompasPhaseLeft = CompasRecoverySeconds;
                    actor.AttackState = 3;
                    CompasDanger = null;
                    compasCompanionWindow = Elapsed + .7f;
                    ReleaseCompasSupports();
                    Emit("r12.recover", actor.Id);
                    return;
                case CompasPhase.Recover:
                    if (CompasPhaseLeft <= PhaseEpsilon) StartCompasTravel(actor);
                    return;
                case CompasPhase.Travel:
                    var station = compasAtSecond ? CompasSecondStation : CompasFirstStation;
                    var delta = station - actor.Position;
                    if (delta.magnitude > .045f && CompasPhaseLeft > PhaseEpsilon)
                    {
                        actor.Aim = delta.normalized;
                        actor.Position = physics.Move(actor.Position, actor.Radius,
                            delta.normalized * N.Min(delta.magnitude, dt * 3.9f));
                        return;
                    }
                    CompasPose = CompasPhase.Rest;
                    CompasPhaseLeft = .18f;
                    return;
            }
        }

        bool CompasCompanionCommitted(Combatant actor) => actor != Compas && actor.Alive &&
            (actor.AttackState == 1 || actor.AttackState == 2);

        void PlantCompas(Combatant actor, V target)
        {
            if (Elapsed < compasCompanionWindow) return;
            // The arm traverses one fixed stroke along the floor plate's two axes.
            V direction = N.Abs(target.x) >= N.Abs(target.y) ? new V(target.x >= 0 ? 1 : -1, 0) :
                new V(0, target.y >= 0 ? 1 : -1);
            V end = actor.Position + direction * CompasReach;
            float fraction = physics.SolidEntry(actor.Position, end, CompasWidth * .5f) ?? 1;
            CompasDanger = new Influence(actor.Position, direction, CompasReach * N.Clamp01(fraction), CompasWidth);
            CompasPose = CompasPhase.Plant;
            CompasPhaseLeft = CompasWarningSeconds;
            actor.AttackState = 1;
            actor.Aim = direction;
            Emit("r12.plant", actor.Id, amount: CompasDanger.Length);
        }

        void StartCompasTravel(Combatant actor)
        {
            compasAtSecond = !compasAtSecond;
            CompasPose = CompasPhase.Travel;
            CompasPhaseLeft = 2.4f;
            actor.AttackState = 0;
            Emit("r12.travel", actor.Id);
        }
    }
}

