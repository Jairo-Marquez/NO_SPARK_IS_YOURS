using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Menu
    {
        Texture2D panorama, canalLight, panoramaWheel, panoramaMiga;
        GUIStyle panoramaHeading, panoramaRow;
        static readonly Rect WheelFrame = new Rect(1184, 508, 248, 248);
        bool TramaWaterVisible => page != "new" && Available != null && ReviewProfiles.LatestCanalFlow;

        void LoadTramaMenu()
        {
            UmbralOptions.Load();
            panorama = TravesiaProfile.Load<Texture2D>("NoSpark/Renacimiento/TramaC03/roofs");
            canalLight = TravesiaProfile.Load<Texture2D>("NoSpark/Renacimiento/TramaC03/flow");
            panoramaWheel = TravesiaProfile.Load<Texture2D>("NoSpark/Renacimiento/TramaC03/wheel");
            // C05 Player uses the TramaFoundry atlas before the generic fallback.
            panoramaMiga = TravesiaProfile.Load<Texture2D>("NoSpark/Renacimiento/TramaC03/miga");
        }

        void DrawTramaMenu()
        {
            Styles();
            if (panoramaHeading == null)
            {
                panoramaHeading = new GUIStyle(title) { fontSize = 69, wordWrap = false };
                panoramaHeading.normal.textColor = new Color(.98f, .87f, .67f);
                panoramaRow = new GUIStyle(label) { fontSize = 29, alignment = TextAnchor.MiddleLeft };
            }
            float scale = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);
            var matrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1920 * scale) / 2, (Screen.height - 1080 * scale) / 2, 0),
                Quaternion.identity, new Vector3(scale, scale, 1));

            Draw(panorama, new Rect(0, 0, 1920, 1080), Color.white);
            if (TramaWaterVisible)
            {
                float reflection = ReviewProfiles.ReducedMotion ? 1 : .91f + Mathf.Sin(elapsed * 1.7f) * .09f;
                Draw(canalLight, new Rect(0, 0, 1920, 1080), new Color(1, 1, 1, reflection));
            }
            var wheelMatrix = GUI.matrix;
            if (TramaWaterVisible && !ReviewProfiles.ReducedMotion)
            {
                Vector3 pivot = WheelFrame.center;
                var rotation = Quaternion.Euler(0, 0, elapsed * 19);
                GUI.matrix = wheelMatrix * Matrix4x4.TRS(pivot, rotation, Vector3.one) * Matrix4x4.Translate(-pivot);
            }
            Draw(panoramaWheel, WheelFrame, TramaWaterVisible ? Color.white : new Color(.61f,.63f,.65f));
            GUI.matrix = wheelMatrix;

            if (panoramaMiga)
            {
                const int tiles = 17;
                var pose = new Rect(0, 7f / 8, 1f / tiles, 1f / 8);
                GUI.DrawTextureWithTexCoords(new Rect(152, 708, 265, 265), panoramaMiga, pose, true);
            }
            GUI.Label(new Rect(99, 57, 840, 90), "NO SPARK", panoramaHeading);
            GUI.Label(new Rect(100, 125, 840, 90), "IS YOURS", panoramaHeading);
            Draw(null, new Rect(1480, 286, 360, 466), new Color(.026f, .048f, .062f, .91f));
            Draw(null, new Rect(1480, 286, 360, 3), new Color(.64f,.47f,.24f));
            if(leaving)
            {
                GUI.Label(new Rect(1504,420,315,56),"Entrando en Trama…",panoramaRow);
                GUI.matrix=matrix;
                return;
            }
            switch (page)
            {
                case "main":
                    TramaButton(0, "Nueva", 345);
                    TramaButton(1, "Continuar", 430, Available != null);
                    TramaButton(2, "Opciones", 515);
                    TramaButton(3, "Salir", 600);
                    break;
                case "new":
                    GUI.Label(new Rect(1504, 325, 325, 56), "Una nueva partida", label);
                    TramaButton(0, "Comenzar", 453);
                    TramaButton(1, "Volver", 538);
                    break;
                case "quit":
                    GUI.Label(new Rect(1504, 325, 325, 56), "¿Salir del juego?", label);
                    TramaButton(0, "Salir", 453);
                    TramaButton(1, "Volver", 538);
                    break;
                default:
                    DrawTramaOptions();
                    break;
            }
            string problem = Error != "" ? Error : UmbralOptions.Error;
            GUI.Label(new Rect(1485, 724, 355, 32), "Ratón · flechas / WASD · mando", small);
            if (problem != "") GUI.Label(new Rect(1485, 768, 355, 108), problem, small);
            GUI.matrix = matrix;
        }

        void TramaButton(int row, string caption, int y, bool enabled = true)
        {
            var rect = new Rect(1502, y, 317, 62);
            Draw(null, rect, focus == row && enabled ? new Color(.30f,.25f,.16f,.9f) : new Color(.09f,.14f,.15f,.7f));
            if (focus == row && enabled) Draw(null, new Rect(rect.x,rect.y,4,rect.height), new Color(.97f,.73f,.36f));
            panoramaRow.normal.textColor = enabled ? MenuTextColor : new Color(.60f,.65f,.66f);
            GUI.Label(new Rect(rect.x + 17, rect.y, rect.width - 23, rect.height), caption, panoramaRow);
            bool previous = GUI.enabled;
            GUI.enabled = previous && enabled;
            if (GUI.Button(rect, GUIContent.none, GUIStyle.none)) { focus = row; Activate(row); }
            GUI.enabled = previous;
        }

        void LeaveTramaOptions()
        {
            UmbralOptions.Save();
            page = "main";
            focus = 2;
        }

        void HandleTramaOptions()
        {
            if (Input.UIBack) { LeaveTramaOptions(); return; }
            if (Input.UINext) focus = Mathf.Min(3, focus + 1);
            if (Input.UIPrevious) focus = Mathf.Max(0, focus - 1);
            if (focus == 3) { if (Input.UIConfirm) LeaveTramaOptions(); return; }
            UmbralOptions.Adjust(focus == 2 ? 3 : focus, Input.UIAdjust, Input.UIConfirm);
        }

        void DrawTramaOptions()
        {
            GUI.Label(new Rect(1504, 310, 325, 50), "Opciones", label);
            for (int row = 0; row < 3; row++)
            {
                int y = 376 + row * 71;
                string caption = row == 0 ? $"Volumen {ReviewProfiles.Master:P0}" :
                    row == 1 ? $"Música {ReviewProfiles.Ambience:P0}" :
                    ReviewProfiles.ReducedMotion ? "Movimiento reducido" : "Movimiento normal";
                if (focus == row) Draw(null, new Rect(1502,y,317,44), new Color(.25f,.22f,.15f));
                GUI.Label(new Rect(1509,y,226,44),caption,small);
                if (row < 2)
                {
                    if (GUI.Button(new Rect(1740,y,34,44),"−")) { focus=row; UmbralOptions.Adjust(row,-1,false); }
                    if (GUI.Button(new Rect(1782,y,34,44),"+")) { focus=row; UmbralOptions.Adjust(row,1,false); }
                }
                else if (GUI.Button(new Rect(1731,y,85,44),"Cambiar")) { focus=row; UmbralOptions.Adjust(3,0,true); }
            }
            var back = new Rect(1502, 610, 317, 53);
            if (GUI.Button(back,focus == 3 ? "›  Volver" : "Volver")) LeaveTramaOptions();
        }
    }
}
