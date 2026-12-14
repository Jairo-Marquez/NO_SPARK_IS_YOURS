using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        static readonly Color CampanaAmber = new Color(1, .67f, .28f);
        static readonly Color CampanaIce = new Color(.53f, .93f, 1);
        static readonly Color CampanaDark = new Color(.17f, .12f, .12f, .96f);
        static readonly Color CampanaViolet = new Color(.89f, .69f, 1);
        readonly SpriteRenderer[] campanaFirstRails = new SpriteRenderer[3];
        readonly SpriteRenderer[] campanaSecondDashes = new SpriteRenderer[32];
        readonly SpriteRenderer[][] campanaVapor = { new SpriteRenderer[40], new SpriteRenderer[40] };
        readonly SpriteRenderer[] campanaSeals = new SpriteRenderer[CombatWorld.CampanaRedesignedClosures];
        readonly SpriteRenderer[] campanaFlanks = new SpriteRenderer[2];
        Transform campanaMarkers;
        Sprite campanaClosedSeal, campanaOpenSeal, campanaBrokenSeal;
        SpriteRenderer campanaSideSeal;

        void BuildCampana()
        {
            campanaMarkers = null;
            campanaSideSeal = null;
            var bell = host.Session.Combat.RedesignedCampana;
            if (bell == null) return;

            campanaMarkers = ExpansionGroup("Campana · cierres y apertura", root);
            campanaMarkers.position = UnityPhysics.ToUnity(bell.Position);
            if (FoundryExpeditionReview.RenacerR07Selected)
            {
                campanaClosedSeal = Asset(FoundryIdentityPath + "cierre");
                campanaOpenSeal = Asset(FoundryIdentityPath + "cierre-abierto");
                campanaBrokenSeal = Asset(FoundryIdentityPath + "cierre-liberado");
            }
            for (int i = 0; i < campanaSeals.Length; i++)
            {
                V mark = new V((i - 1) * .27f, 1.10f);
                ExpansionRect("Campana · marco de cierre", campanaMarkers, mark, new V(.24f, .25f), CampanaDark, 19);
                campanaSeals[i] = ExpansionRect("Campana · cierre", campanaMarkers, mark,
                    new V(.13f, .13f), CampanaAmber, 20);
            }
            for (int i = 0; i < campanaFlanks.Length; i++)
            {
                campanaFlanks[i] = Image("Campana · flanco abierto", null, bell.Position, new V(.5f, .10f), 15);
                campanaFlanks[i].color = CampanaIce;
            }
            if (FoundryExpeditionReview.CampanaFlanksAndLoomKeyboard)
                campanaSideSeal = Image("Campana · cierre lateral alterno", FoundryIdentityPath + "cierre",
                    bell.Position, new V(.61f, .61f), 21, campanaMarkers);
            for (int i = 0; i < campanaFirstRails.Length; i++)
                campanaFirstRails[i] = Image("Campana · corredor 1 continuo", null, bell.Position, new V(1, .05f), 8);
            for (int i = 0; i < campanaSecondDashes.Length; i++)
                campanaSecondDashes[i] = Image("Campana · corredor 2 discontinuo", null, bell.Position, new V(1, .06f), 9);
            foreach (var ring in campanaVapor)
                for (int i = 0; i < ring.Length; i++)
                    ring[i] = Image("Campana · círculo de vapor", null, bell.Position, new V(1, .08f), 9);
            TickCampanaView();
        }

        void TickCampanaView()
        {
            if (!campanaMarkers) return;
            var c = host.Session.Combat;
            var bell = c.RedesignedCampana;
            bool opening = bell.Alive && bell.AttackState == 3;
            int openFlank = c.CampanaOpenFlank;
            if (campanaSideSeal)
            {
                campanaSideSeal.enabled = bell.Alive && openFlank != 0;
                if (campanaSideSeal.enabled)
                {
                    campanaSideSeal.transform.localPosition = new Vector3(-.46f, openFlank * .86f);
                    campanaSideSeal.sprite = opening ? campanaOpenSeal : campanaClosedSeal;
                    Fit(campanaSideSeal, opening ? new V(.69f, .69f) : new V(.52f, .52f));
                }
            }
            for (int i = 0; i < campanaSeals.Length; i++)
            {
                SpriteRenderer seal = campanaSeals[i];
                bool sealedLock = i < bell.Health;
                if (campanaClosedSeal)
                {
                    seal.sprite = !sealedLock ? campanaBrokenSeal : opening && i == (int)bell.Health - 1 ? campanaOpenSeal : campanaClosedSeal;
                    seal.color = Color.white;
                    Fit(seal, new V(.24f, .24f));
                    continue;
                }
                seal.color = sealedLock ? opening ? CampanaIce : CampanaAmber : CampanaViolet;
                Fit(seal, sealedLock ? new V(.13f, .13f) : new V(.13f, .035f));
                seal.transform.localRotation = Quaternion.Euler(0, 0, sealedLock ? 45 : 0);
            }
            for (int i = 0; i < campanaFlanks.Length; i++)
            {
                var flank = campanaFlanks[i];
                flank.enabled = opening && openFlank == 0;
                if (!flank.enabled) continue;
                V anchor = bell.Position + V.Perpendicular(bell.Aim) * ((i == 0 ? -1 : 1) * 1.35f);
                PlaceCampanaSegment(flank, anchor - bell.Aim * .30f, anchor + bell.Aim * .30f, .11f);
            }
            for (int i = 0; i < campanaFirstRails.Length; i++)
            {
                var rail = campanaFirstRails[i];
                rail.enabled = bell.Alive && c.CampanaPrimaryWarning;
                if (!rail.enabled) continue;
                V from = bell.Position + V.Perpendicular(bell.Aim) *
                    ((i - 1) * CombatWorld.CampanaCorridorWidth * .5f);
                rail.color = i == 1 ? new Color(1, .51f, .21f, .43f) : CampanaAmber;
                PlaceCampanaSegment(rail, from, c.CampanaWarningEnd(from, bell.Aim), i == 1 ? .09f : .055f);
            }
            bool second = bell.Alive && c.CampanaSecondaryWarning;
            bool identity = FoundryExpeditionReview.RenacerR07Selected;
            int segmentsPerSide = campanaSecondDashes.Length / 2;
            for (int side = 0; side < 2; side++)
            {
                V from = bell.Position + V.Perpendicular(c.CampanaSecondaryAim) *
                    ((side - .5f) * CombatWorld.CampanaCorridorWidth);
                V to = second ? c.CampanaWarningEnd(from, c.CampanaSecondaryAim) : from;
                for (int i = 0; i < segmentsPerSide; i++)
                {
                    var dash = campanaSecondDashes[side * segmentsPerSide + i];
                    dash.enabled = second;
                    if (!second) continue;
                    dash.color = identity ? R07Ivory : CampanaViolet;
                    PlaceCampanaSegment(dash, V.Lerp(from, to, i / (float)segmentsPerSide),
                        V.Lerp(from, to, (i + .55f) / segmentsPerSide), .12f);
                }
            }
            DrawCampanaVaporRing(campanaVapor[0], c.CampanaSteamFirst, c.CampanaSteamWarning, c.CampanaSteamActive);
            DrawCampanaVaporRing(campanaVapor[1], c.CampanaSteamSecond, c.CampanaSteamWarning, c.CampanaSteamActive);
        }

        static void DrawCampanaVaporRing(SpriteRenderer[] ring, V center, bool warning, bool active)
        {
            for (int i = 0; i < ring.Length; i++)
            {
                var dash = ring[i];
                dash.enabled = active || warning && i % 2 == 0;
                if (!dash.enabled) continue;
                V radius = V.right * CombatWorld.CampanaSteamRadius;
                dash.color = active ? CampanaIce : CampanaViolet;
                if (FoundryExpeditionReview.RenacerR07Selected)
                    dash.color = active ? R07Open : i % 4 == 0 ? R07Ivory : CampanaIce;
                PlaceCampanaSegment(dash, center + V.Rotate(radius, 360f * i / ring.Length),
                    center + V.Rotate(radius, 360f * (i + 1) / ring.Length), active ? .12f : .085f);
            }
        }

        static void PlaceCampanaSegment(SpriteRenderer renderer, V start, V end, float width)
        {
            V direction = end - start;
            renderer.transform.position = UnityPhysics.ToUnity((start + end) * .5f);
            renderer.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            Fit(renderer, new V(direction.magnitude + width * .15f, width));
        }

        public static (string title, string state) CampanaHud(CombatWorld combat)
        {
            var bell = combat.RedesignedCampana;
            if (bell == null) return ("", "");
            if (!bell.Alive)
                return ("Campana derrotada", combat.Completed ? "Cámara despejada" : "El Cerrador sigue activo");
            string phase = bell.PatternStep switch
            {
                0 => "I · Despertar",
                1 => "II · Sobrepresión",
                _ => "III · Colapso"
            };
            string state = bell.AttackState switch
            {
                4 => "Cierre liberado · cambiando de fase",
                3 when combat.CampanaOpenFlank != 0 => combat.CampanaOpenFlank > 0 ?
                    "Cierre superior expuesto · dispara desde ese lado" : "Cierre inferior expuesto · dispara desde ese lado",
                3 => "Cierre expuesto · un impacto",
                _ when combat.CampanaSteamWarning => "Vapor anunciado · sal de los dos círculos",
                _ when combat.CampanaSteamActive => "Vapor activo",
                _ when combat.CampanaPrimaryWarning && combat.CampanaSecondaryWarning => "Dos avisos · primero continuo, segundo discontinuo",
                _ when combat.CampanaSecondaryWarning => "Segundo golpe anunciado",
                _ when combat.CampanaPrimaryWarning => "Golpe de corredor anunciado",
                _ => "Guardia cerrada"
            };
            return ($"Campana · {phase} · Cierres {(int)bell.Health}/{CombatWorld.CampanaRedesignedClosures}", state);
        }

        void DrawCampanaHUD(float width, float height)
        {
            if (!campanaMarkers || map || bank || host.Session.Paused || host.Session.Defeated) return;
            var content = CampanaHud(host.Session.Combat);
            var panel = new Rect(width * .5f - 260, height - 187, 520, 74);
            Panel(panel);
            GUI.Label(new Rect(panel.x + 14, panel.y + 5, 490, 31), content.title, text);
            GUI.Label(new Rect(panel.x + 14, panel.y + 38, 490, 27), content.state, small);
        }
    }
}
