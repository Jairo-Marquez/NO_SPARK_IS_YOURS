using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        static readonly Color DefenseWater = new Color(.42f, .96f, .97f);
        static readonly Color DefenseBrass = new Color(.62f, .41f, .24f);
        static readonly Color DefenseDark = new Color(.12f, .19f, .20f);
        static readonly Color DefenseImpact = new Color(1f, .43f, .29f);
        Transform defenseView;
        SpriteRenderer defenseGauge;
        readonly SpriteRenderer[] defensePips = new SpriteRenderer[CombatWorld.DefenseMaxIntegrity];

        void BuildDefense()
        {
            defenseView = null;
            if (!host.Session.DefenseVisible) return;

            defenseView = ExpansionGroup(host.Session.Combat.SortingDefense ? "Clasificador de Archivo" : "P‑06 · distribuidor de Bancales", root);
            defenseView.position = UnityPhysics.ToUnity(host.Session.Combat.DefenseTarget);
            ExpansionRect("Anclaje", defenseView, new V(0, -.24f), new V(1.15f, .30f), DefenseDark, 9);
            ExpansionRect("Entrada de agua", defenseView, new V(-.48f, -.08f), new V(.48f, .19f), DefenseBrass, 10);
            ExpansionRect("Salida de agua", defenseView, new V(.48f, -.08f), new V(.48f, .19f), DefenseBrass, 10);
            ExpansionRect("Cuerpo de latón", defenseView, V.zero, new V(.87f, .60f), DefenseBrass, 11);
            var plate = ExpansionRect("Placa", defenseView, new V(0, .05f), new V(.50f, .31f), DefenseDark, 12);
            plate.transform.localRotation = Quaternion.Euler(0, 0, 45);
            defenseGauge = ExpansionRect("Canal visible", defenseView, new V(0, .05f), new V(.28f, .23f), DefenseWater, 13);
            defenseGauge.transform.localRotation = Quaternion.Euler(0, 0, 45);
            for (int i = 0; i < defensePips.Length; i++)
            {
                V p = new V((i - 1) * .23f, .49f);
                ExpansionRect("Marco de integridad", defenseView, p, new V(.20f, .16f), DefenseDark, 14);
                defensePips[i] = ExpansionRect("Punto de integridad", defenseView, p, new V(.14f, .10f), DefenseWater, 15);
            }
            TickDefenseView();
        }

        void TickDefenseView()
        {
            if (!defenseView) return;
            var session = host.Session;
            var combat = session.Combat;
            var attacker = combat.DefenseAttacker;
            bool warning = attacker != null && attacker.Alive && attacker.AttackState == 1;
            bool showPips = combat.Defense != DefensePhase.Unstarted || !session.CurrentDefenseAttemptUsed;
            defenseGauge.color = combat.DefenseRecentHit || combat.Defense == DefensePhase.Lost ? DefenseImpact : DefenseWater;
            for (int i = 0; i < defensePips.Length; i++)
            {
                defensePips[i].enabled = showPips;
                defensePips[i].color = i < combat.DefenseIntegrity ? DefenseWater : DefenseImpact;
            }
            Fit(defenseGauge,warning ? new V(.12f,.30f) : new V(.28f,.23f));
            defenseGauge.transform.localRotation=Quaternion.Euler(0,0,warning ? 0 : 45);
        }

        public static string DefenseStatus(GameSession session)
        {
            var combat = session.Combat;
            if (session.CurrentDefenseVictory) return combat.SortingDefense ? "Victoria · clasificación protegida" : "Victoria · recompensa confirmada";
            string target = combat.SortingDefense ? "clasificador" : "distribuidor";
            return combat.Defense switch
            {
                DefensePhase.Fighting => combat.DefenseAttacker.AttackState == 1 && combat.DefenseAttacker.Alive
                    ? "¡Ataque al " + target + "!" : "Protege el " + target,
                DefensePhase.Rest => "Descanso · " + combat.DefenseRestRemaining.ToString("0.0") + " s",
                DefensePhase.Won => combat.SortingDefense ? "Victoria · confirmando el resultado" : "Victoria · confirmando recompensa",
                DefensePhase.Lost => "Derrota · puedes continuar por las salidas",
                _ => session.CurrentDefenseAttemptUsed ? "Intento consumido" : "Defensa opcional · un intento"
            };
        }

        void DrawDefenseHUD(float width, float height)
        {
            var session = host.Session;
            if (!session.DefenseVisible || map || bank || session.Paused || session.Defeated) return;
            var combat = session.Combat;
            var panel = new Rect(width * .5f - 240, 14, 480, 76);
            DrawFieldPlate(panel,FieldCopper);
            string title = combat.SortingDefense ? "Clasificador" : "Distribuidor de agua";
            if (combat.DefenseWaveNumber > 0)
                title += $" · Tanda {combat.DefenseWaveNumber}/{combat.DefenseWavesTotal} · " +
                    $"Resistencia {combat.DefenseIntegrity}/{CombatWorld.DefenseMaxIntegrity}";
            GUI.Label(new Rect(panel.x + 14, panel.y + 6, 455, 30), title, text);
            GUI.Label(new Rect(panel.x + 14, panel.y + 38, 455, 27), DefenseStatus(session), small);
        }
    }
}
