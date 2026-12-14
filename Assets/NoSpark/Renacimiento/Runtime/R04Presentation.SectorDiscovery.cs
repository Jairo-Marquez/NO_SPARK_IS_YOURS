using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        const string DiscoveryArt = "NoSpark/Renacimiento/SectorDiscoveryP11/ornamento";
        const float DiscoveryFade = .5f;
        const float DiscoveryDuration = 3.5f;
        string discoveryName = "";
        float discoveryAt;
        GUIStyle discoveryHeading, discoveryCaption;
        Texture2D discoveryOrnament;
        FoundrySector discoverySector;
        SectorDiscoveryVariant discoveryVariant;
        bool discoveryIntro;
        float discoveryElapsed;
        bool CinematicDiscovery => FoundryExpeditionReview.RenacerR05Selected;
        bool DiscoveryBlocked => host.Session.Paused || host.Session.Defeated || Modal || host.Session.LoomChoicePending;

        void TickSectorDiscovery(float dt)
        {
            if (!CinematicDiscovery || discoveryName.Length == 0) return;
            bool blocked = DiscoveryBlocked;
            Audio?.SetDiscoveryCueHidden(blocked);
            if (!blocked) discoveryElapsed += dt;
            if (discoveryElapsed >= 4.2f) discoveryName = "";
        }

        void SectorDiscoveryFact(Fact fact)
        {
            if (fact.Kind == "space.entered")
            {
                if (!CinematicDiscovery || WorldGraph.C08Sector(fact.Space)!=discoverySector)
                {
                    discoveryName = "";
                    Audio?.SetDiscoveryCueHidden(false);
                }
                return;
            }
            if ((fact.Kind != "sector.discovered" && !(CinematicDiscovery && fact.Kind=="sector.introduction")) ||
                fact.Generation != host.Session.Generation || fact.SessionId != host.Session.Id) return;
            discoveryName = fact.Detail;
            discoveryAt = clock;
            discoveryElapsed = 0;
            discoveryIntro = fact.Kind=="sector.introduction";
            discoverySector = WorldGraph.C08Sector(fact.Space);
            if (CinematicDiscovery) discoveryVariant = SectorDiscoveryVariant.For(discoverySector);
        }

        static float SectorDiscoveryOpacity(float elapsed, bool reduced)
        {
            if (elapsed < 0 || elapsed >= DiscoveryDuration) return 0;
            if (reduced) return 1;
            return Mathf.Clamp01(Mathf.Min(elapsed, DiscoveryDuration-elapsed) / DiscoveryFade);
        }

        void DrawSectorDiscovery(float width, float height)
        {
            var session = host.Session;
            if (Event.current.type != EventType.Repaint || discoveryName.Length == 0 ||
                session.Paused || session.Defeated || map || bank ||
                session.PendingArchivePrompt != ArchivePrompt.None) return;
            bool cinematic = CinematicDiscovery;
            if (cinematic && DiscoveryBlocked) return;
            float elapsed = discoveryElapsed;
            float entry = Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/.63f));
            float exit = Mathf.SmoothStep(0,1,Mathf.Clamp01((4.2f-elapsed)/.85f));
            float opacity = cinematic ? (ReviewProfiles.ReducedMotion ? 1 : entry*exit)
                : SectorDiscoveryOpacity(clock-discoveryAt, ReviewProfiles.ReducedMotion);
            if (opacity <= 0) return;

            if (discoveryHeading == null)
            {
                var serif = TravesiaProfile.Load<Font>("NoSpark/Renacimiento/MenuAtardecer/DejaVuSerif");
                discoveryOrnament = TravesiaProfile.Load<Texture2D>(DiscoveryArt);
                discoveryHeading = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter, font = serif, fontSize = 55,
                    fontStyle = FontStyle.Normal, wordWrap = false, clipping = TextClipping.Overflow
                };
                discoveryCaption = new GUIStyle(small)
                {
                    alignment = TextAnchor.MiddleCenter, fontSize = 16,
                    fontStyle = FontStyle.Bold, wordWrap = false
                };
            }

            if (ProductionFieldHud(session))
            {
                var player = HudWorldPoint(session.Combat.Player.Position,height,Screen.width/width);
                float left = (width-384)*.5f;
                Rect plate = new Rect(left,14,384,46);
                var clear = new Rect(player.x-36,player.y-47,72,88);
                if (!FieldTextClear(plate,clear,FieldMiniRect(width,height,player),session,height,Screen.width/width))
                    plate.y=95;
                var previous = GUI.color;
                GUI.color = new Color(1f,1f,1f,opacity);
                discoveryHeading.fontSize = Mathf.RoundToInt(Mathf.Clamp(25*ReviewProfiles.TextScale,21,31));
                var name = new GUIContent(discoveryName);
                while(discoveryHeading.fontSize>16 && discoveryHeading.CalcSize(name).x>plate.width-12)
                    discoveryHeading.fontSize--;
                DrawDiscoveryText(plate,discoveryName,discoveryHeading,Color.white);
                GUI.color = previous;
                return;
            }
            if (cinematic)
            {
                DrawCinematicDiscovery(width,height,opacity,entry);
                return;
            }

            float cx = width * .5f, cy = height * .5f;
            float frameWidth = Mathf.Min(640, width - 64);
            Color old = GUI.color;
            GUI.color = new Color(1, 1, 1, opacity);
            if (discoveryOrnament)
                GUI.DrawTexture(new Rect(cx-frameWidth*.5f, cy-81, frameWidth, 162), discoveryOrnament);
            var ink = ReviewProfiles.HighContrast ? Color.white : new Color(1f, .94f, .81f);
            DrawDiscoveryText(new Rect(16, cy-39, width-32, 76), discoveryName, discoveryHeading, ink);
            var copper = ReviewProfiles.HighContrast ? Color.white : new Color(1f, .79f, .60f);
            DrawDiscoveryText(new Rect(16, cy+36, width-32, 28), "SECTOR DESCUBIERTO", discoveryCaption, copper);
            GUI.color = old;
        }

        void DrawCinematicDiscovery(float width, float height, float opacity, float entry)
        {
            var old = GUI.color;
            var session = host.Session;
            bool turnsCombat = FoundryExpeditionReview.RenacerIntegratedSelected &&
                session.State.Temporary.Space == WorldGraph.EchoTurns && !session.Combat.Completed;
            // In Turnos the first warning arrives while the sector name is still visible.
            float cx = width*.5f, cy = height*(turnsCombat ? .2275f : .49f);
            float frame = turnsCombat ? Mathf.Min(width*.74f,500) : Mathf.Min(width*.83f,940);
            float rise = turnsCombat || ReviewProfiles.ReducedMotion ? 0 : (1-entry)*12;
            var ink = ReviewProfiles.HighContrast ? Color.white : new Color(1f,.945f,.815f);
            var accent = discoveryVariant?.Tint ?? new Color(1f,.8f,.58f);
            if (ReviewProfiles.HighContrast) accent = Color.white;
            var ornament = discoveryVariant?.Texture;
            if (!ornament) ornament = discoveryOrnament;
            // Transparent margins preserve sight of the arena under the engraving.
            GUI.color = new Color(1,1,1,opacity);
            GUI.DrawTexture(new Rect(cx-frame*.5f,cy-frame*.126f-rise,frame,frame*.252f),ornament,ScaleMode.ScaleToFit);
            discoveryHeading.fontSize = turnsCombat
                ? Mathf.RoundToInt(Mathf.Clamp(38*ReviewProfiles.TextScale,32,45))
                : Mathf.RoundToInt(Mathf.Clamp(57*ReviewProfiles.TextScale,43,68));
            var name = new GUIContent(discoveryName);
            while (discoveryHeading.fontSize>29 && discoveryHeading.CalcSize(name).x > frame*.73f)
                discoveryHeading.fontSize--;
            var titleRect = turnsCombat ? new Rect(cx-frame*.5f,cy-30,frame,57)
                : new Rect(cx-frame*.5f,cy-46-rise,frame,85);
            DrawDiscoveryText(titleRect,discoveryName,discoveryHeading,ink);
            string caption = discoveryIntro ? "COMIENZO DE LA PARTIDA" : "SECTOR DESCUBIERTO";
            float captionY = turnsCombat ? cy+20 : cy+30-rise;
            DrawDiscoveryText(new Rect(cx-frame*.5f,captionY,frame,28),caption,discoveryCaption,accent);
            GUI.color = old;
        }

        static void DrawDiscoveryText(Rect region, string value, GUIStyle style, Color color)
        {
            // Outlined glyphs keep the center transparent between letters.
            style.normal.textColor = new Color(.085f, .073f, .064f);
            for (int i = 0; i < 4; i++)
            {
                var offset = region;
                offset.x += i < 2 ? 1.4f : -1.4f;
                offset.y += i % 2 == 0 ? 1.4f : -1.4f;
                GUI.Label(offset, value, style);
            }
            style.normal.textColor = color;
            GUI.Label(region, value, style);
        }
    }
}

