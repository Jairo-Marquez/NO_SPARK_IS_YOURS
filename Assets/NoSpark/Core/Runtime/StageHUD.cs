using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace NoSpark.StageA
{
    public sealed class StageHUD : MonoBehaviour
    {
        StageASession session;
        RectTransform canvas;
        Font font;
        GameObject panel, results, pausePanel;
        Text integrity, channelA, channelB, dodge, title, goal, notice, planTitle, planNote, planA, planB, planRule, summary, previous, pairs;
        Image healthBar, chargeA, chargeB;
        Button confirm, swapEffects, swapTriggers, swapShapes;
        readonly List<InputActionReference> references = new List<InputActionReference>();
        MiniMap map1, map2;
        readonly List<Button> catalogButtons = new List<Button>();
        readonly List<Button> planOptions = new List<Button>();
        public bool PointerOverControls => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        public void Initialize(StageASession owner)
        {
            session = owner;
            if(owner.IsJourney && owner.journey.ExternalLoadout) { gameObject.AddComponent<ReadableHUD>().Initialize(owner);return; }
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var go = new GameObject("HUD · NO SPARK IS YOURS", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false); canvas = (RectTransform)go.transform;
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;
            if (!EventSystem.current)
            {
                var events = new GameObject("Entrada UI del ensayo", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(transform, false);
                var module = events.GetComponent<InputSystemUIInputModule>(); module.actionsAsset = session.Input.Asset;
                module.point = Action("UI/Point"); module.leftClick = Action("UI/Click"); module.rightClick = Action("UI/RightClick");
                module.scrollWheel = Action("UI/ScrollWheel"); module.move = Action("UI/Navigate");
                module.submit = Action("UI/Submit"); module.cancel = Action("UI/Cancel");
            }
            Box(canvas, 0, 0, 1280, 109, new Color(.035f, .05f, .065f, .98f));
            Label(canvas, "NO SPARK IS YOURS", 24, 14, 410, 30, 25, StageVisuals.Copper, true);
            title = Label(canvas, "ETAPA A", 640, 18, 400, 25, 19, StageVisuals.Cyan);
            ButtonAt(canvas, "Tab · Bastidor", 1050, 16, 205, 34, () => { if (session.PanelOpen) session.ClosePanel(); else session.OpenPlan(); });
            integrity = Label(canvas, "", 24, 56, 210, 24, 19, Color.white);
            healthBar = Box(canvas, 24, 89, 170, 7, StageVisuals.Cyan);
            channelA = Label(canvas, "", 250, 52, 295, 33, 16, Color.white);
            chargeA = Box(canvas, 250, 89, 270, 7, StageVisuals.Cyan);
            channelB = Label(canvas, "", 565, 52, 295, 33, 16, Color.white);
            chargeB = Box(canvas, 565, 89, 270, 7, StageVisuals.Frost);
            dodge = Label(canvas, "", 900, 57, 350, 32, 18, Color.white);
            Box(canvas, 0, 611, 1280, 109, new Color(.035f, .05f, .065f, .98f));
            goal = Label(canvas, "", 24, 623, 1220, 24, 18, StageVisuals.Cyan);
            Label(canvas, "WASD mover · Ratón apuntar · Clic izq. aguja · Espacio esquiva · Clic der. A / Q B (Manual) · Paso: fin de esquiva", 24, 653, 1235, 25, 16, new Color(.8f, .84f, .82f));
            notice = Label(canvas, "", 24, 687, 1235, 24, 15, StageVisuals.Amber);
            BuildPlan(); BuildResults();
            pausePanel = Box(canvas, 390, 270, 500, 160, new Color(.04f, .065f, .08f, .98f)).gameObject;
            Label(pausePanel.transform, "PAUSA", 25, 20, 450, 35, 27, StageVisuals.Cyan, true);
            Label(pausePanel.transform, "Los avisos y las recargas conservan su tiempo.", 25, 65, 450, 40, 17, Color.white);
            ButtonAt(pausePanel.transform, "Continuar · Esc", 25, 112, 450, 35, () => session.TogglePause());
        }
        InputActionReference Action(string name)
        { var r = InputActionReference.Create(session.Input.Asset.FindAction(name, true)); references.Add(r); return r; }
        void BuildPlan()
        {
            if (session.IsComparison) { BuildComparisonPlan(); return; }
            panel = Box(canvas, 115, 120, 1050, 475, new Color(.045f, .075f, .09f, .98f), true).gameObject;
            planTitle = Label(panel.transform, "", 25, 16, 970, 34, 25, StageVisuals.Cyan, true);
            planNote = Label(panel.transform, "", 25, 59, 970, 40, 17, Color.white);
            planOptions.Add(ButtonAt(panel.transform, "Conservar Chispa", 25, 110, 192, 42, () => session.SelectPlan(false, session.PreviewLayout)));
            planOptions.Add(ButtonAt(panel.transform, "Ceder · Cruce", 232, 110, 192, 42, () => session.SelectPlan(true, LayoutKind.Cruce)));
            planOptions.Add(ButtonAt(panel.transform, "Ceder · Borde", 439, 110, 192, 42, () => session.SelectPlan(true, LayoutKind.Borde)));
            planRule = Label(panel.transform, "", 25, 167, 605, 48, 17, StageVisuals.Amber);
            planA = Label(panel.transform, "", 25, 228, 605, 42, 18, Color.white);
            planB = Label(panel.transform, "", 25, 276, 605, 42, 18, Color.white);
            swapTriggers = ButtonAt(panel.transform, "Intercambiar activadores", 25, 334, 192, 37, () => session.SwapDraft(0));
            swapShapes = ButtonAt(panel.transform, "Intercambiar formas", 232, 334, 192, 37, () => session.SwapDraft(1));
            swapEffects = ButtonAt(panel.transform, "Intercambiar efectos", 439, 334, 192, 37, () => session.SwapDraft(2));
            ButtonAt(panel.transform, "Cancelar cambios", 25, 410, 192, 42, () => { session.ResetPreview(); session.Notify("Previsualización cancelada; configuración anterior restaurada."); });
            confirm = ButtonAt(panel.transform, "Confirmar e iniciar · F", 232, 410, 399, 42, () => session.ConfirmAndStart());
            Label(panel.transform, "SALAS SIGUIENTES", 675, 103, 340, 24, 17, StageVisuals.Copper, true);
            map1 = new MiniMap(this, panel.transform, 675, 141);
            map2 = new MiniMap(this, panel.transform, 675, 295);
            pairs = Label(panel.transform, "", 675, 440, 340, 25, 14, StageVisuals.Cyan);
        }
        void BuildComparisonPlan()
        {
            panel = Box(canvas, 115, 120, 1050, 475, new Color(.045f, .075f, .09f, .98f), true).gameObject;
            planTitle = Label(panel.transform, "", 25, 16, 980, 34, 25, StageVisuals.Cyan, true);
            planNote = Label(panel.transform, "", 25, 57, 990, 42, 16, Color.white);
            var laws = new[] { EffectKind.Neutro, EffectKind.Chispa, EffectKind.Chispa, EffectKind.Resina, EffectKind.Resina };
            var layouts = new[] { LayoutKind.Cruce, LayoutKind.Cruce, LayoutKind.Borde, LayoutKind.Cruce, LayoutKind.Borde };
            var labels = new[] { "Conservar", "Chispa / Cruce", "Chispa / Borde", "Resina / Cruce", "Resina / Borde" };
            for (int i = 0; i < laws.Length; i++)
            {
                int choice = i;
                planOptions.Add(ButtonAt(panel.transform, labels[i], 25 + i * 122, 106, 114, 42,
                    () => session.SelectLaw(laws[choice], layouts[choice])));
            }
            planRule = Label(panel.transform, "", 25, 159, 608, 52, 16, StageVisuals.Amber);
            planA = Label(panel.transform, "", 25, 219, 608, 38, 16, Color.white);
            planB = Label(panel.transform, "", 25, 311, 608, 38, 16, Color.white);
            for (int channel = 0; channel < 2; channel++) for (int category = 0; category < 3; category++)
            {
                int c = channel, piece = category;
                catalogButtons.Add(ButtonAt(panel.transform, "", 25 + category * 205, 263 + channel * 92, 195, 36,
                    () => session.CycleDraft(c, piece)));
            }
            ButtonAt(panel.transform, "Cancelar cambios", 25, 416, 192, 36,
                () => { session.ResetPreview(); session.Notify("Cancelado: los canales y la red confirmados siguen intactos."); });
            confirm = ButtonAt(panel.transform, "Confirmar e iniciar · F", 232, 416, 399, 36, () => session.ConfirmAndStart());
            Label(panel.transform, "MISMA SALA · DOS TRAZADOS", 675, 103, 340, 24, 16, StageVisuals.Copper, true);
            map1 = new MiniMap(this, panel.transform, 675, 153);
            map2 = new MiniMap(this, panel.transform, 675, 307);
            pairs = Label(panel.transform, "", 675, 440, 340, 25, 14, StageVisuals.Cyan);
        }
        void BuildResults()
        {
            results = Box(canvas, 150, 135, 980, 450, new Color(.045f, .075f, .09f, .98f), true).gameObject;
            Label(results.transform, session.IsJourney ? "VIVERO · FIN DEL RECORRIDO" : "RESULTADO DEL ENSAYO", 25, 18, 930, 32, 26, StageVisuals.Cyan, true);
            summary = Label(results.transform, "", 25, 68, 930, session.IsJourney ? 300 : 165, 16, Color.white);
            if (!session.IsJourney)
                Label(results.transform, "ENSAYO ANTERIOR (misma geometría; compara también tu configuración)", 25, 238, 930, 25, 15, StageVisuals.Copper);
            previous = Label(results.transform, "", 25, 272, 930, 112, 15, new Color(.76f, .8f, .8f));
            if (session.IsJourney) previous.gameObject.SetActive(false);
            ButtonAt(results.transform, session.IsJourney ? "R · Reiniciar Vivero desde la entrada" : "R · Volver a la entrada y comparar otra decisión", 25, 399, 930, 36, () => session.NewTrial());
        }
        void Update()
        {
            if (session == null || !session.Player || !canvas) return;
            integrity.text = $"INTEGRIDAD {session.Player.Integrity.Value:0} / {session.Player.Integrity.Maximum:0}";
            healthBar.rectTransform.sizeDelta = new Vector2(170 * session.Player.Integrity.Value / session.Player.Integrity.Maximum, 7);
            channelA.text = Describe(session.Channels[0], "A"); channelB.text = Describe(session.Channels[1], "B");
            chargeA.rectTransform.sizeDelta = new Vector2(270 * session.Channels[0].Charge / session.Channels[0].Capacity, 7);
            chargeB.rectTransform.sizeDelta = new Vector2(270 * session.Channels[1].Charge / session.Channels[1].Capacity, 7);
            dodge.text = session.Player.Invulnerable ? "ESQUIVA · INVULNERABLE" : $"ESQUIVA · {(session.Player.DodgeRemaining > 0 ? session.Player.DodgeRemaining.ToString("0.00") + " s" : "LISTA")}";
            title.text = $"{session.RoomName} · {(session.Donation.Active ? session.Donation.Law + " / " + session.Donation.Layout : "CONSERVAR")}";
            notice.text = session.Notice;
            int alive = 0; foreach (var e in session.Enemies) if (e.Alive) alive++;
            string network = "";
            if (session.InCombat && session.Donation.Active)
                foreach (var pair in session.Pairs) network += $"  [{pair.Charge.Count}/3 {PhaseText(pair.Charge)}]";
            if (session.InCombat && session.Donation.Law == EffectKind.Resina)
                foreach (var valve in session.Valves) network += $" [Válvula: {ValveText(valve.State)}]";
            goal.text = session.InCombat ? $"AMENAZAS: {alive} · Elimina el conjunto finito. {network}"
                : session.Phase == TrialPhase.Cleared ? "SALA RESUELTA · Rombo de salida: E para continuar. La integridad no se restaura."
                : session.CanEdit ? "ZONA SEGURA · Tab abre el bastidor; E junto al relé. F confirma e inicia. R reinicia todo el ensayo."
                : "R reinicia el ensayo · Esc pausa · Tab consulta el bastidor";
            if (session.IsJourney)
            {
                title.text = $"VIVERO · {session.Progress.ResolvedCount}/{session.journey.RoomCount} resueltas · {(int)session.Elapsed / 60:0}:{(int)session.Elapsed % 60:00}";
                if (session.InCombat) goal.text = $"{session.RoomName} · AMENAZAS: {alive} · Despeja la sala.{network}";
                else if (session.Phase == TrialPhase.Cleared)
                    goal.text = session.RoomIndex == session.journey.RoomCount - 1 ? "VIVERO DESPEJADO · E junto al rombo confirma la salida del tramo."
                        : "SALA RESUELTA · E junto al rombo continúa. Carga y recargas restauradas; integridad conservada.";
                else if (session.CanEdit) goal.text = "ZONA SEGURA · Tab / E en el relé: bastidor. F confirma y continúa. R reinicia todo Vivero.";
            }
            panel.SetActive(session.PanelOpen);
            if (session.Objective != null && session.InCombat)
            {
                title.text = $"{session.RoomIndex+1}/{session.journey.RoomCount} · {session.RoomName}";
                goal.fontSize = 16;
                goal.text = session.ObjectiveStatus + " · " + session.InteractionHint;
            }
            else goal.fontSize = 18;
            pausePanel.SetActive(session.Paused && !session.PanelOpen);
            bool showResults = !session.PanelOpen && (session.Phase == TrialPhase.Defeated || session.Phase == TrialPhase.Finished);
            results.SetActive(showResults);
            if (showResults)
            {
                summary.text = (session.Phase == TrialPhase.Finished ? "Ensayo completado. Efecto cedido recuperado.\n" : "Derrota. Últimos daños:\n" + session.Player.DamageHistory + "\n") + session.BuildSummary();
                if (session.IsJourney)
                    summary.text = (session.Phase == TrialPhase.Finished ? session.journey.Completion + "\n" : "Recorrido interrumpido. Últimos daños:\n" + session.Player.DamageHistory + "\n")
                        + $"Tiempo activo: {session.Elapsed:0.0} s · {session.Progress.ResolvedCount}/{session.journey.RoomCount} encuentros resueltos.\n" + session.BuildSummary();
                previous.text = session.PreviousResult;
            }
            if (!session.PanelOpen) return;
            bool edit = session.CanEdit;
            if (session.IsComparison) { PaintComparisonPlan(edit); return; }
            planTitle.text = !edit ? "BASTIDOR · CONSULTA PAUSADA" : session.Phase == TrialPhase.Workshop ? "TALLER DE ENSAYO · UNA REVISIÓN" : "ENTRADA SEGURA · EL PODER TIENE UN COSTE";
            planNote.text = edit ? "Previsualiza sin cambiar el estado real. Confirmar aplica la decisión y comienza el siguiente encuentro."
                : "Solo consulta durante el combate. Tab o Esc cierra el panel y reanuda exactamente el mismo estado.";
            if (session.IsJourney && edit)
            {
                planTitle.text = session.Phase == TrialPhase.Workshop ? "TALLER DE VIVERO · UNA REVISIÓN DE CESIÓN" : "VIVERO · ENTRADA SEGURA";
                planNote.text = session.Phase == TrialPhase.Workshop
                    ? "Revisa Chispa o Cruce/Borde para las dos salas siguientes. Conservar o cancelar es válido. No hay curación ni mejoras permanentes."
                    : "Cuatro encuentros y un taller. Prueba conservar o ceder Chispa; consulta aquí las dos primeras salas. F inicia el recorrido.";
            }
            if (session.IsJourney && edit && session.journey.RoomCount>4 && session.Phase==TrialPhase.Entry) planNote.text=session.journey.Introduction;
            planRule.text = session.PreviewDonation ? $"SELECCIÓN: Chispa cedida / {session.PreviewLayout}. Se sella la casilla; el canal conserva su forma y cuesta 6 menos."
                : "SELECCIÓN: conservar. Chispa marca 3 s; otro impacto directo propio descarga 8 a un enemigo a 70 px.";
            planA.text = PreviewDescription(session.Drafts[0], "A", edit); planB.text = PreviewDescription(session.Drafts[1], "B", edit);
            foreach (var option in planOptions) option.interactable = edit;
            confirm.interactable = edit; swapTriggers.interactable = swapShapes.interactable = edit;
            swapEffects.interactable = edit && !session.Donation.Active;
            if (session.IsJourney && session.journey.ExternalLoadout) swapTriggers.interactable=swapShapes.interactable=swapEffects.interactable=false;
            int first = session.IsJourney ? session.PreviewRoomIndex : session.Phase == TrialPhase.Workshop ? 1 : session.RoomIndex;
            if (session.IsJourney && edit && session.journey.GetEncounter(first) &&
                session.journey.GetEncounter(first).kind == NoSpark.Core.EncounterKind.Disconnect)
                planNote.text = "Previsualiza las dos salas pendientes. Ámbar: instalación local II; cian: red cedida. F confirma; cancelar restaura el borrador.";
            map1.Paint(first, session.PreviewLayout, session.PreviewDonation);
            map2.Paint(Mathf.Min(session.IsJourney ? session.journey.RoomCount - 1 : 2, first + 1), session.PreviewLayout, session.PreviewDonation);
            pairs.text = session.Donation.RevisionUsed ? "Revisión utilizada." : "3 impactos · aviso 0,8 s · arco 18";
        }
        void PaintComparisonPlan(bool edit)
        {
            planTitle.text = edit ? "B1 · CATÁLOGO DE ENSAYO" : "B1 · CONSULTA PAUSADA";
            planNote.text = edit ? "Botones de cada canal: siguiente pieza. Aguja: primer impacto básico; Paso: fin de esquiva. R repite con los mismos canales."
                : "Tab o Esc reanuda. La configuración solo cambia en la entrada segura; R regresa al ensayo.";
            string source = session.PreviewSource < 0 ? "EFECTO NO EQUIPADO" : session.PreviewSource == 0 ? "CANAL A" : "CANAL B";
            planRule.text = session.PreviewLaw == EffectKind.Chispa
                ? $"Chispa / {session.PreviewLayout}: {source} pierde marca y suplemento 6. Gana 2 parejas: 3 impactos, aviso 0,8 s, arco 18 a ambos bandos."
                : session.PreviewLaw == EffectKind.Resina
                ? $"Resina / {session.PreviewLayout}: {source} pierde Resina personal y suplemento 3. Gana 2 válvulas: charco 45 px / 4 s; tú -25%, enemigos con Resina."
                : "Conservar: mantiene efectos y suplementos; red apagada. Resina 15% / 4 s; Escarcha 25% / 2 s; Resina + Chispa crea Puente 30% / 1,5 s.";
            planA.text = PreviewDescription(session.Drafts[0], "A", edit);
            planB.text = PreviewDescription(session.Drafts[1], "B", edit);
            for (int i = 0; i < catalogButtons.Count; i++)
            {
                var channel = session.Drafts[i / 3]; int category = i % 3;
                string value = category == 0 ? channel.Trigger.ToString() : category == 1 ? channel.Shape.ToString() : channel.Effect.ToString();
                catalogButtons[i].GetComponentInChildren<Text>().text = value + " >";
                catalogButtons[i].interactable = edit && !(category == 2 && session.Donation.SourceChannel == i / 3);
            }
            foreach (var option in planOptions) option.interactable = edit;
            confirm.interactable = edit && (!session.PreviewDonation || session.PreviewSource >= 0);
            map1.Paint(0, LayoutKind.Cruce, session.PreviewDonation, session.PreviewLaw);
            map2.Paint(0, LayoutKind.Borde, session.PreviewDonation, session.PreviewLaw);
            pairs.text = "Selección: " + (session.PreviewDonation ? session.PreviewLaw + " / " + session.PreviewLayout : "conservar");
        }
        static string ValveText(ResinValveState state)
        {
            switch (state.Phase)
            {
                case ValvePhase.Active: return "CHARCO " + state.Remaining.ToString("0.0") + "s";
                case ValvePhase.Cooling: return "recarga " + state.Remaining.ToString("0.0") + "s";
                case ValvePhase.Ready: return "lista";
                default: return "apagada";
            }
        }
        static string PhaseText(ConductorCharge charge)
        {
            if (charge.Phase == ConductorPhase.Warning) return "AVISO " + charge.Remaining.ToString("0.0") + "s";
            if (charge.Phase == ConductorPhase.Cooling) return "recarga " + charge.Remaining.ToString("0.0") + "s";
            return charge.Phase == ConductorPhase.Off ? "apagado" : "listo";
        }
        static string Describe(ChannelState c, string key)
        {
            string status = c.Remaining > 0 ? c.Remaining.ToString("0.0") + "s" : c.Charge < c.Cost ? "SIN CARGA" : "LISTO";
            return $"{key}: {c.Trigger} / {c.Shape} / {(c.Sealed ? "SELLADO" : c.Effect.ToString())}\n{c.Charge:0}/{c.Capacity:0} · coste {c.Cost:0} · {status}";
        }
        string PreviewDescription(ChannelState c, string key, bool editable)
        {
            bool sealedSlot = editable ? session.PreviewSource == (key == "A" ? 0 : 1) : c.Sealed;
            float cost = AbilityCatalog.Shape(c.Shape).Cost + (sealedSlot ? 0 : AbilityCatalog.Supplement(c.Effect));
            return $"CANAL {key} · {c.Trigger} + {c.Shape} + {(sealedSlot ? "[SELLADO → RED]" : c.Effect.ToString())}\nCoste {cost:0} · recarga {c.Cooldown:0.0}s · reserva independiente";
        }
        RectTransform RectAt(Transform parent, string name, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform; r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h); return r;
        }
        Image Box(Transform parent, float x, float y, float w, float h, Color color, bool blocks = false)
        { var r = RectAt(parent, "Panel", x, y, w, h); var image = r.gameObject.AddComponent<Image>(); image.color = color; image.raycastTarget = blocks; return image; }
        Text Label(Transform parent, string text, float x, float y, float w, float h, int size, Color color, bool bold = false)
        {
            var r = RectAt(parent, "Texto", x, y, w, h); var t = r.gameObject.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.text = text; t.color = color; t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow; return t;
        }
        Button ButtonAt(Transform parent, string label, float x, float y, float w, float h, UnityEngine.Events.UnityAction action)
        {
            var image = Box(parent, x, y, w, h, new Color(.14f, .23f, .25f), true);
            var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image; button.onClick.AddListener(action);
            var colors = button.colors; colors.highlightedColor = new Color(.4f, .7f, .7f); colors.pressedColor = StageVisuals.Copper; colors.disabledColor = new Color(.22f, .25f, .26f); button.colors = colors;
            var text = Label(image.transform, label, 8, 6, w - 16, h - 8, 16, Color.white); text.alignment = TextAnchor.MiddleCenter;
            return button;
        }
        void OnDestroy() { foreach (var r in references) if (r) Destroy(r); }

        sealed class MiniMap
        {
            readonly StageHUD hud;
            readonly RectTransform root;
            readonly Image[] cover = new Image[3], lines = new Image[2];
            readonly Image[] nodes = new Image[4];
            readonly Text name;
            readonly Image[] puddles = new Image[2];
            public MiniMap(StageHUD hud, Transform parent, float x, float y)
            {
                this.hud = hud;
                root = hud.Box(parent, x, y, 340, 109, new Color(.075f, .12f, .13f)).rectTransform;
                name = hud.Label(parent, "", x, y - 23, 340, 22, 15, Color.white);
                for (int i = 0; i < 3; i++) cover[i] = hud.Box(root, 0, 0, 0, 0, new Color(.4f, .44f, .43f));
                for (int i = 0; i < 2; i++) lines[i] = hud.Box(root, 0, 0, 0, 0, StageVisuals.Cyan);
                for (int i = 0; i < 2; i++)
                {
                    puddles[i] = hud.Box(root, 0, 0, 0, 0, new Color(.64f, .86f, .32f, .25f));
                    puddles[i].sprite = hud.session.Visuals.Disc;
                    puddles[i].gameObject.SetActive(false);
                }
                for (int i = 0; i < 4; i++) nodes[i] = hud.Box(root, 0, 0, 5, 5, StageVisuals.Copper);
                hud.Box(root, 35, 85, 6, 6, StageVisuals.Amber);
                hud.Box(root, 305, 85, 6, 6, StageVisuals.Cyan);
            }
            static Vector2 P(Vector2 world) => new Vector2((world.x + 10) * 17, (3.8f - world.y) * 109 / 7.6f);
            public void Paint(int room, LayoutKind layout, bool enabled, EffectKind law = EffectKind.Chispa)
            {
                bool resin = hud.session.IsComparison && law == EffectKind.Resina;
                name.text = hud.session.IsComparison ? layout + (resin ? " · válvulas / radio real" : " · conductores")
                    : hud.session.RoomLabel(room) + (enabled ? " · " + layout : " · red apagada");
                var objective = hud.session.IsJourney ? hud.session.journey.GetEncounter(room) : null;
                if (objective) name.text = (objective.kind == NoSpark.Core.EncounterKind.Rescue ? "RESCATE · " : objective.kind == NoSpark.Core.EncounterKind.Disconnect ? "DESCONEXIÓN · " : "COMBATE · ") + hud.session.RoomLabel(room);
                var covers = hud.session.Covers(room);
                for (int i = 0; i < cover.Length; i++)
                {
                    cover[i].gameObject.SetActive(i < covers.Length);
                    if (i >= covers.Length) continue;
                    Vector2 at = P(new Vector2(covers[i].xMin, covers[i].yMax));
                    cover[i].rectTransform.anchoredPosition = new Vector2(at.x, -at.y);
                    cover[i].rectTransform.sizeDelta = new Vector2(covers[i].width * 17, covers[i].height * 109 / 7.6f);
                }
                Vector2[] n = hud.session.Conductors(room, layout);
                for (int i = 0; i < 2; i++)
                {
                    lines[i].gameObject.SetActive(!resin);
                    puddles[i].gameObject.SetActive(resin);
                    if (resin)
                    {
                        Vector2 center = P(hud.session.Config.comparison.Valves(layout)[i]);
                        Vector2 size = new Vector2(ResinValve.Radius * 2 * 17, ResinValve.Radius * 2 * 109 / 7.6f);
                        puddles[i].rectTransform.anchoredPosition = new Vector2(center.x - size.x / 2, -center.y + size.y / 2);
                        puddles[i].rectTransform.sizeDelta = size;
                    }
                    Vector2 a = P(n[i * 2]), b = P(n[i * 2 + 1]);
                    var r = lines[i].rectTransform; r.pivot = new Vector2(0, .5f); r.anchoredPosition = new Vector2(a.x, -a.y);
                    r.sizeDelta = new Vector2(Vector2.Distance(a, b), 2); r.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(a.y - b.y, b.x - a.x) * Mathf.Rad2Deg);
                    lines[i].color = enabled ? StageVisuals.Cyan : new Color(.24f, .31f, .32f);
                    if (objective && objective.kind == NoSpark.Core.EncounterKind.Disconnect && i == objective.localPair) lines[i].color = StageVisuals.Amber;
                }
                for (int i = 0; i < 4; i++)
                {
                    nodes[i].gameObject.SetActive(!resin || i < 2);
                    if (resin && i >= 2) continue;
                    Vector2 at = P(resin ? hud.session.Config.comparison.Valves(layout)[i] : n[i]);
                    nodes[i].rectTransform.anchoredPosition = new Vector2(at.x - 2.5f, -at.y + 2.5f);
                }
            }
        }
    }
}
