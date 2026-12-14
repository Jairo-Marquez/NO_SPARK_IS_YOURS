using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Menu
    {
        const string FocusCue = "NoSpark/Renacimiento/Audio/Menu/ui_focus";
        const string BackCue = "NoSpark/Renacimiento/Audio/Menu/ui_back";
        const string AcceptCue = "NoSpark/Renacimiento/Audio/Menu/ui_accept";
        static readonly Color Ivory = new Color(.97f,.93f,.85f);
        static readonly Color Gold = new Color(1,.78f,.48f);
        static readonly string[] Home = {"Historia","Supervivencia · 67 oleadas","Opciones","Créditos","Salir"};
        static readonly string[] History = {"Continuar","Nueva partida","Volver"};
        static readonly string[] Options = {"Volumen general","Música y ambiente","Movimiento reducido","Volver"};
        static readonly string[] Return = {"Volver"};
        static readonly string[] Exit = {"Salir","Cancelar"};
        static readonly string[] Begin = {"Comenzar","Cancelar"};
        TramaMenuScenery tramaScenery;
        Font tramaFont;
        GUIStyle headingStyle, bodyStyle, smallStyle;
        bool menuSilent;
        float focusAt = -1, pageAt = -1, fromY, toY;
        int TramaInitialFocus => 0;
        int StoryFocus => Available == null ? 1 : 0;
        string[] Items => page switch {
            "main" => Home, "history" => History, "options" => Options,
            "new" => Begin, "quit" => Exit, _ => Return
        };

        void LoadTramaMenu()
        {
            UmbralOptions.Load();
            tramaScenery = new TramaMenuScenery();
            // Keep the original typeface for RenacerPrologue.
            tramaFont = Resources.Load<Font>(TramaMenuScenery.Root+"DejaVuSerif");
        }

        void LateUpdate()
        {
            tramaScenery?.SetReducedMotion(ReviewProfiles.ReducedMotion);
            // Renacer owns the sound while its prologue runs.
            if (prologue!=null) menuSilent=false;
        }

        void ReleaseTramaMenu()
        {
            CloseNoria(false);
            tramaScenery?.Dispose();
            tramaScenery=null;
            if (tramaFont) Resources.UnloadAsset(tramaFont);
            tramaFont=null;
            headingStyle=bodyStyle=smallStyle=null;
        }

        void ShowCityPage(string next,int row)
        {
            if (page=="options") UmbralOptions.Save();
            page=next;
            focus=row;
            pageAt=elapsed;
            focusAt=-1;
        }

        void CityBack()
        {
            Audio.Cue(BackCue);
            switch(page)
            {
                case "new": ShowCityPage("history",1); break;
                case "main": ShowCityPage("quit",1); break;
                default: ShowCityPage("main",page switch {
                    "options"=>2,"credits"=>3,"quit"=>4,_=>0 }); break;
            }
        }

        void AdjustCity(int direction)
        {
            UmbralOptions.Adjust(focus==2?3:focus,direction,focus==2);
            Audio.Cue(AcceptCue,.23f);
        }

        void SelectCity(int row)
        {
            if (row==focus || (page=="history" && row<StoryFocus)) return;
            fromY=CityY(focus);
            toY=CityY(row);
            focus=row;
            focusAt=elapsed;
            Audio.Cue(FocusCue,.14f);
        }

        void HandleTramaInput()
        {
            if(noria!=null){ UpdateNoria(); return; }
            int d=(Input.UINext?1:0)-(Input.UIPrevious?1:0);
            if (Input.UIBack) { CityBack(); return; }
            if (d!=0) SelectCity(Mathf.Clamp(focus+d,page=="history"?StoryFocus:0,Items.Length-1));
            if (page=="options" && focus<3 && Input.UIAdjust!=0) { AdjustCity(Input.UIAdjust); return; }
            if (Input.UIConfirm && Time.unscaledTime-lastSubmit>.2f)
            {
                lastSubmit=Time.unscaledTime;
                SubmitTrama(focus);
            }
        }

        void SubmitTrama(int row)
        {
            if (leaving || prologue!=null) return;
            if (page=="main")
            {
                Audio.Cue(AcceptCue);
                switch(row)
                {
                    case 0: ShowCityPage("history",StoryFocus); break;
                    case 1: OpenNoria(); break;
                    case 2: ShowCityPage("options",0); break;
                    case 3: ShowCityPage("credits",0); break;
                    case 4: ShowCityPage("quit",1); break;
                }
            }
            else if (page=="history" && row<2)
            {
                Audio.Cue(AcceptCue);
                if (row==0)
                {
                    if (Available!=null && !Continue()) focus=StoryFocus;
                }
                else ShowCityPage("new",0);
            }
            else if (page=="options" && row<3)
            {
                if (row==2) AdjustCity(0);
            }
            else if ((page=="new" || page=="quit") && row==0) Activate(0);
            else CityBack();
        }

        float CityY(int row) => page=="main"?542+row*78:
            (page=="options"?505:page=="history"?540:page=="credits"?714:626)+row*74;

        void InitCityStyles()
        {
            if (headingStyle!=null) return;
            var actionStyle=new GUIStyle(GUI.skin.label){font=tramaFont,fontSize=36,alignment=TextAnchor.MiddleLeft,
                padding=new RectOffset(),wordWrap=false};
            headingStyle=new GUIStyle(actionStyle){font=tramaFont,fontSize=54};
            bodyStyle=new GUIStyle(actionStyle){fontSize=30,wordWrap=true};
            smallStyle=new GUIStyle(actionStyle){fontSize=24};
        }

        static void Text(Rect r,string s,GUIStyle style,Color c)
        {
            if (Event.current.type!=EventType.Repaint) return;
            style.normal.textColor=c;
            GUI.Label(r,s,style);
        }

        static bool Click(Rect bounds)
        {
            bool up=Event.current.type==EventType.MouseUp && Event.current.button==0;
            return GUI.Button(bounds,GUIContent.none,GUIStyle.none) && up;
        }

        static readonly string[] Percent=System.Array.ConvertAll(System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Range(0,101)),n=>n+" %");

        void DrawTramaMenu()
        {
            // Quit can release textures before the final IMGUI repaint.
            if (Released || tramaScenery==null) return;
            var matrix=GUI.matrix;
            Color old=GUI.color;
            float scale=Mathf.Min(Screen.width/1920f,Screen.height/1080f);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1920*scale)/2,(Screen.height-1080*scale)/2,0),
                Quaternion.identity,new Vector3(scale,scale,1));
            try
            {
                InitCityStyles();
                if(noria!=null){ DrawNoria(); return; }
                tramaScenery.Paint(elapsed,page=="main");
                if (leaving)
                {
                    Text(new Rect(150,540,900,80),"Entrando en la ciudad…",bodyStyle,Ivory);
                    return;
                }
                bool reduced=ReviewProfiles.ReducedMotion;
                GUI.color=new Color(1,1,1,reduced?1:Mathf.Lerp(.45f,1,(elapsed-pageAt)/.22f));
                DrawCityContent();
                GUI.color=old;
                string problem=string.IsNullOrEmpty(Error)?UmbralOptions.Error:Error;
                if (!string.IsNullOrEmpty(problem))
                {
                    Draw(null,new Rect(96,911,1728,145),new Color(.01f,.02f,.03f,.94f));
                    Text(new Rect(119,920,1680,121),problem,bodyStyle,Ivory);
                }
            }
            finally {GUI.matrix=matrix;GUI.color=old;}
        }

        void DrawCityContent()
        {
            if (page=="main")
            {
                tramaScenery.Label(menuSilent?16:14,1753,1020,Ivory);
                tramaScenery.Label(15,1833,1020,Ivory);
                if (Click(new Rect(1736,988,66,64)))
                {
                    menuSilent=!menuSilent;
                    Audio.SetPaused(menuSilent);
                    return;
                }
                if (Click(new Rect(1815,988,66,64)))
                {
                    Screen.fullScreen=!Screen.fullScreen;
                    return;
                }
            }
            if (page!="main")
            {
                string titleText=page switch {"history"=>"Historia","options"=>"Opciones",
                    "credits"=>"Créditos","new"=>"Nueva partida",_=>"Salir"};
                Text(new Rect(150,317,980,84),titleText,headingStyle,Ivory);
                Draw(null,new Rect(150,416,550,1),new Color(.91f,.71f,.43f,.6f));
                string description=page switch {
                    "new"=>Available!=null?"Al comenzar, Continuar abrirá tu partida nueva. Cancelar mantiene la actual.":"Se creará una partida nueva.",
                    "quit"=>"¿Salir del juego? Las restauraciones confirmadas se conservan.",
                    "history"=>Available==null?"No hay partida para continuar.":"Elige cómo entrar en la ciudad.",
                    "credits"=>"NO SPARK IS YOURS\nCiudad viva · Ilustración y rotulación con IA\nMúsica · Las luces de Trama  /  Creditos.txt",
                    _=>""};
                if (description.Length>0) Text(new Rect(150,438,850,page=="history"?56:144),description,bodyStyle,Ivory);
                Text(new Rect(150,967,1170,54),Input.LastInputWasGamepad?
                    (page=="options"?"Cruceta   Ajustar       A   Confirmar       B   Volver":"A   Confirmar       B   Volver"):
                    (page=="options"?"← →   Ajustar       Intro   Confirmar       Esc   Volver":"Intro   Confirmar       Esc   Volver"),smallStyle,Ivory);
            }
            string[] rows=Items;
            for(int i=0;i<rows.Length;i++)
            {
                float y=CityY(i);
                bool locked=page=="history" && i<StoryFocus;
                Rect area=new Rect(102,y-35,page=="options"?920:page=="main"&&i==1?760:427,70);
                if (!locked && area.Contains(Event.current.mousePosition) &&
                    (Event.current.type==EventType.MouseMove || Event.current.type==EventType.MouseDown)) SelectCity(i);
                Color ink=locked?new Color(.61f,.63f,.63f):focus==i||ReviewProfiles.HighContrast?Ivory:new Color(.87f,.85f,.82f);
                int label=page switch {
                    "main"=>i, "history"=>5+i, "options"=>i==3?7:8+i,
                    "new"=>11+i, "quit"=>i==0?13:12, _=>7
                };
                tramaScenery.Label(label,150,y,ink);
                if (locked) continue;
                if (page=="options" && i<3)
                {
                    string value=i==2?(ReviewProfiles.ReducedMotion?"Activado":"Desactivado"):
                        Percent[Mathf.Clamp(Mathf.RoundToInt(100*(i==0?ReviewProfiles.Master:ReviewProfiles.Ambience)),0,100)];
                    Text(new Rect(607,y-35,60,70),"−",bodyStyle,Gold);
                    Text(new Rect(681,y-35,256,70),value,bodyStyle,Gold);
                    Text(new Rect(953,y-35,64,70),"+",bodyStyle,Gold);
                    bool left=Event.current.mousePosition.x<815;
                    if (Click(area)){SelectCity(i);AdjustCity(left?-1:1);return;}
                }
                else if (Click(area)){SelectCity(i);SubmitTrama(i);return;}
            }
            if (Event.current.type==EventType.Repaint)
            {
                float age=elapsed-focusAt;
                float y=ReviewProfiles.ReducedMotion || age>.22f?CityY(focus):Mathf.SmoothStep(fromY,toY,age/.22f);
                tramaScenery.Spark(112,y,age,1);
            }
        }
    }
}
