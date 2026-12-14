namespace NoSpark.Renacimiento
{
    public sealed partial class CombatWorld
    {
        public const int CampanaRedesignedClosures = 3;
        public const float CampanaCorridorWarningSeconds = 1.05f;
        public const float CampanaCorridorHitSpacing = .60f;
        public const float CampanaCorridorWidth = 1.2f;
        public const float CampanaSteamRadius = 1.5f;
        public const float CampanaSteamWarningSeconds = 1.2f;
        public const float CampanaSteamSeconds = 1.5f;
        const float CampanaCorridorSettleSeconds = .3f;
        const int CampanaSteamWarningState = 5;
        const int CampanaSteamActiveState = 6;
        const string CampanaId = "foundry.campana";
        const string CampanaAuxiliaryId = "foundry.campana.cerrador";

        bool campanaAuxiliaryActivated, campanaSecondLocked;
        readonly bool campanaAlternateFlank;
        int campanaSecondFlank;
        float campanaSequenceStart;
        int campanaSteamSpent;
        public bool CampanaRedesignEnabled => Expedition && TramaFoundry && spaceId == WorldGraph.FoundryMain;
        public Combatant RedesignedCampana { get; private set; }
        public int CampanaOpenFlank => RedesignedCampana?.PatternStep == 1 ? campanaSecondFlank : 0;
        public bool CampanaFlankAllows(V origin) =>
            CampanaOpenFlank == 0 || (origin.y - RedesignedCampana.Position.y) * CampanaOpenFlank >= 1.15f;
        public bool CampanaPrimaryWarning { get; private set; }
        public bool CampanaSecondaryWarning { get; private set; }
        public V CampanaSecondaryAim { get; private set; }
        public V CampanaSteamFirst { get; private set; }
        public V CampanaSteamSecond { get; private set; }
        public bool CampanaSteamWarning => RedesignedCampana?.Alive == true &&
            RedesignedCampana.AttackState == CampanaSteamWarningState;
        public bool CampanaSteamActive => RedesignedCampana?.Alive == true &&
            RedesignedCampana.AttackState == CampanaSteamActiveState;

        void ComposeCampana()
        {
            var bell = new Combatant(CampanaId, new V(7, 0), role: EnemyRole.FurnaceBell)
                { Health = CampanaRedesignEnabled ? CampanaRedesignedClosures : 2, Radius = .9f, Recovery = 1.8f };
            if (CampanaRedesignEnabled) RedesignedCampana = bell;
            Enemies.Add(bell);
            // The original auxiliary is admitted once from a reserved slot.
            Enemies.Add(new Combatant(CampanaAuxiliaryId, new V(-1, -4), role: EnemyRole.Closer)
                { Health = 0, Recovery = 1.4f });
        }

        void FinishCampanaTransition(Combatant e)
        {
            if (e.PatternStep == 1 && !campanaAuxiliaryActivated)
            {
                var aux = Enemies.Find(a => a.Id == CampanaAuxiliaryId);
                if (aux != null)
                {
                    campanaAuxiliaryActivated = true;
                    aux.Health = 56;
                    aux.AttackState = 0;
                    aux.Recovery = 1.4f;
                    Emit("guardian.auxiliary", "Un Cerrador entra por el corredor sur");
                }
            }
            e.AttackState = 0;
            e.Recovery = .8f;
        }

        static Influence CampanaLane(V origin, V direction) => new Influence(origin, direction, 18, CampanaCorridorWidth);

        public V CampanaWarningEnd(V origin, V direction)
        {
            var limit = origin + direction * CampanaLane(origin, direction).Length;
            return V.Lerp(origin, limit, physics.SolidEntry(origin, limit, .015f) ?? 1);
        }

        bool CampanaCorridorTouches(Combatant bell, V direction) =>
            CampanaLane(bell.Position, direction).Contains(Player.Position, Player.Radius) &&
            physics.Visible(bell.Position, Player.Position);

        void OpenCampana(Combatant bell)
        {
            bell.AttackState = 3;
            bell.Recovery = LatidoVivoEnabled && !bell.LiveContact ? 3.2f : 2.6f;
            Emit("guardian.opening", "Cierre lateral expuesto");
        }

        bool CampanaClosureAllows(Combatant bell, V origin)
        {
            if (!campanaAlternateFlank || bell != RedesignedCampana) return true;
            if (bell.PatternStep == 0)
                campanaSecondFlank = origin.y >= bell.Position.y ? -1 : 1;
            return CampanaFlankAllows(origin);
        }

        void StepRedesignedCampana(Combatant bell, float dt)
        {
            switch (bell.AttackState)
            {
                case 4:
                    if (CampanaClockDone(bell, dt)) FinishCampanaTransition(bell);
                    return;
                case 3:
                    bell.Recovery = N.Max(0, bell.Recovery - dt);
                    if (bell.Recovery <= PhaseEpsilon)
                    {
                        bell.AttackState = 0;
                        bell.Recovery = .6f;
                    }
                    return;
                case 1:
                    StepCampanaCorridors(bell);
                    return;
                case 2:
                    if (!CampanaClockDone(bell, dt)) return;
                    if (bell.PatternStep == 2) BeginCampanaSteam(bell);
                    else OpenCampana(bell);
                    return;
                case CampanaSteamWarningState:
                    if (!CampanaClockDone(bell, dt)) return;
                    bell.AttackState = CampanaSteamActiveState;
                    bell.AttackRemaining = CampanaSteamSeconds;
                    Emit("campana.steam.active", bell.Id, amount: CampanaSteamSeconds);
                    ApplyCampanaSteam(bell);
                    return;
                case CampanaSteamActiveState:
                    if (CampanaClockDone(bell, dt)) OpenCampana(bell);
                    else ApplyCampanaSteam(bell);
                    return;
                default:
                    bell.Recovery = N.Max(0, bell.Recovery - dt);
                    if (bell.Recovery <= PhaseEpsilon) BeginCampanaCorridors(bell);
                    return;
            }
        }

        static bool CampanaClockDone(Combatant bell, float dt)
        {
            bell.AttackRemaining = N.Max(0, bell.AttackRemaining - dt);
            return bell.AttackRemaining <= PhaseEpsilon;
        }

        void BeginCampanaCorridors(Combatant bell)
        {
            campanaSequenceStart = Elapsed;
            campanaSecondLocked = false;
            CampanaPrimaryWarning = true;
            CampanaSecondaryWarning = false;
            bell.LiveContact = false;
            bell.Aim = CampanaAim(bell);
            bell.AttackPoint = Player.Position;
            bell.AttackState = 1;
            bell.AttackRemaining = CampanaCorridorWarningSeconds;
            Emit("enemy.warning", bell.Id, amount: 1);
            Emit("campana.corridor.warning", bell.Id, amount: 1);
        }

        V CampanaAim(Combatant bell)
        {
            V toward = (Player.Position - bell.Position).normalized;
            return toward.sqrMagnitude > 0 ? toward : bell.Aim;
        }

        float CampanaSecondSpacing => RenacerExpansion ? .88f : CampanaCorridorHitSpacing;

        void StepCampanaCorridors(Combatant bell)
        {
            float elapsed = Elapsed - campanaSequenceStart;
            bool pair = bell.PatternStep == 1;
            // Equal warning lengths imply that the warning starts share the .60 s impact spacing.
            if (pair && !campanaSecondLocked && elapsed + PhaseEpsilon >= CampanaSecondSpacing)
            {
                campanaSecondLocked = CampanaSecondaryWarning = true;
                CampanaSecondaryAim = RenacerExpansion ? RenacerCampanaSecondAim(bell) : CampanaAim(bell);
                Emit("enemy.warning", bell.Id, amount: 2);
                Emit("campana.corridor.warning", bell.Id, amount: 2);
            }

            if (CampanaPrimaryWarning)
            {
                bell.AttackRemaining = N.Max(0, CampanaCorridorWarningSeconds - elapsed);
                if (bell.AttackRemaining > PhaseEpsilon) return;
                CampanaPrimaryWarning = false;
                StrikeCampanaCorridor(bell, bell.Aim, 1);
                if (pair)
                {
                    bell.Aim = CampanaSecondaryAim;
                    bell.AttackRemaining = N.Max(0, CampanaCorridorWarningSeconds + CampanaSecondSpacing - elapsed);
                    return;
                }
            }
            else
            {
                bell.AttackRemaining = N.Max(0, CampanaCorridorWarningSeconds + CampanaSecondSpacing - elapsed);
                if (bell.AttackRemaining > PhaseEpsilon) return;
                CampanaSecondaryWarning = false;
                StrikeCampanaCorridor(bell, CampanaSecondaryAim, 2);
            }
            bell.AttackState = 2;
            bell.AttackRemaining = CampanaCorridorSettleSeconds;
        }

        void StrikeCampanaCorridor(Combatant bell, V direction, int strike)
        {
            bool touches = CampanaCorridorTouches(bell, direction);
            bell.LiveContact |= touches;
            if (touches) DamagePlayer(10);
            Emit("guardian.strike", "Golpe de corredor");
            Emit("campana.corridor.hit", bell.Id, amount: strike);
        }

        void BeginCampanaSteam(Combatant bell)
        {
            CampanaSteamFirst = Player.Position;
            CampanaSteamSecond = SecondCampanaSteamCenter(CampanaSteamFirst);
            campanaSteamSpent = 0;
            bell.AttackState = CampanaSteamWarningState;
            bell.AttackRemaining = CampanaSteamWarningSeconds;
            Emit("campana.steam.warning", bell.Id, amount: CampanaSteamWarningSeconds);
        }

        V SecondCampanaSteamCenter(V first)
        {
            const float spacing = 3.25f;
            V inward = first.sqrMagnitude < .01f ? -V.right : -first.normalized;
            for (int i = 0; i < 8; i++)
            {
                V center = first + V.Rotate(inward, i * 45) * spacing;
                // These bounds keep the second center inside the existing rectangular Foundry floor.
                if (N.Abs(center.x) > 11.5f || N.Abs(center.y) > 5.5f) continue;
                if (!physics.SolidEntry(center, center + V.right * .02f, .06f).HasValue) return center;
            }
            return first + inward * spacing;
        }

        void ApplyCampanaSteam(Combatant bell)
        {
            ApplyCampanaSteamZone(bell, CampanaSteamFirst, 1);
            ApplyCampanaSteamZone(bell, CampanaSteamSecond, 2);
        }

        void ApplyCampanaSteamZone(Combatant bell, V center, int bit)
        {
            if ((campanaSteamSpent & bit) != 0 || V.Distance(Player.Position, center) > CampanaSteamRadius) return;
            bell.LiveContact = true;
            float before = Integrity.Value;
            DamagePlayer(8);
            if (Integrity.Value >= before) return;
            campanaSteamSpent |= bit;
            Emit("campana.steam.hit", bell.Id, amount: bit);
        }
    }
}
