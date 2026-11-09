using System;
using NoSpark.StageA;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NoSpark.H17Gameplay
{
    // The title screen lives in the existing H17 AlphaApplication. No new scene,
    // save writer, input action map or second global IMGUI host is created.
    internal sealed class CinematicTitleView
    {
        const string Root="NoSpark/CinematicMenu/";
        readonly AlphaApplication application;
        readonly AlphaTitleSave save;
        readonly CinematicTitleAudio audio;
        readonly Texture2D background,logo,mist,halo;
        readonly Texture2D normal,selected,hover,pressed,disabled;
        GUIStyle titleStyle,buttonStyle,smallStyle,statusStyle,infoStyle,transparent;
        string page="main",feedback="";
        int focus=1,count;
        bool activate;
        float lastActivation=-10,enteredAt;
        float textScale,damage,tempo,masterVolume;
        bool reduceFlashes;
        readonly string[] mainHelp={"Reanudar un intento existente y válido.","Entrar al refugio y preparar una expedición. No reinicia el perfil.","Preferencias guardadas y ajustes de sesión.","Cerrar el juego con confirmación."};
        public CinematicTitleView(AlphaApplication app,AlphaTitleSave title,CinematicTitleAudio sound)
        {
            application=app;save=title;audio=sound;
            background=Load("city_background");logo=Load("cinematic_logo");mist=Load("mist");halo=Load("spark_glow");
            normal=Load("button_normal");selected=Load("button_selected");hover=Load("button_hover");
            pressed=Load("button_pressed");disabled=Load("button_disabled");
            textScale=title.Ready?title.Save.textScale:1;
            reduceFlashes=title.Ready?title.Save.reduceFlashes:true;
            damage=title.Ready?title.Save.damageHelp:1;
            tempo=title.Ready?title.Save.enemyTempo:1;
            masterVolume=AudioListener.volume;
            focus=(title.Ready && !title.Fresh && title.Save.run!=null)?0:1;
            enteredAt=Time.unscaledTime;
        }
        static Texture2D Load(string id)
        {
            try{return Resources.Load<Texture2D>(Root+id);}catch(UnityException){return null;}
        }
        int ActionCount=>page=="main"?(save.Ready?4:5):page=="options"?8:2;
        void ChangePage(string value)
        {page=value;focus=0;activate=false;feedback="";audio.Back();}
        public void HandleInput()
        {
            var k=Keyboard.current;var p=Gamepad.current;
            bool up=k?.upArrowKey.wasPressedThisFrame==true || k?.wKey.wasPressedThisFrame==true || p?.dpad.up.wasPressedThisFrame==true;
            bool down=k?.downArrowKey.wasPressedThisFrame==true || k?.sKey.wasPressedThisFrame==true || k?.tabKey.wasPressedThisFrame==true || p?.dpad.down.wasPressedThisFrame==true;
            if(up || down)
            {
                int old=focus;focus=(focus+(up?-1:1)+ActionCount)%ActionCount;
                if(old!=focus)audio.Focus();
            }
            if(k?.enterKey.wasPressedThisFrame==true || k?.spaceKey.wasPressedThisFrame==true || p?.buttonSouth.wasPressedThisFrame==true)activate=true;
            if(k?.escapeKey.wasPressedThisFrame==true || p?.buttonEast.wasPressedThisFrame==true)
            {
                if(page!="main")ChangePage("main");else activate=false;
            }
        }
        void Styles()
        {
            if(titleStyle!=null)return;
            transparent=new GUIStyle(GUI.skin.button);
            transparent.normal.background=null;transparent.hover.background=null;
            transparent.active.background=null;transparent.focused.background=null;
            titleStyle=new GUIStyle(GUI.skin.label){fontSize=32,fontStyle=FontStyle.Bold,wordWrap=true};
            titleStyle.normal.textColor=new Color(.98f,.85f,.64f);
            buttonStyle=new GUIStyle(GUI.skin.label){fontSize=31,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleLeft,clipping=TextClipping.Clip};
            buttonStyle.normal.textColor=new Color(.98f,.89f,.77f);
            smallStyle=new GUIStyle(GUI.skin.label){fontSize=20,wordWrap=true};
            smallStyle.normal.textColor=new Color(.77f,.81f,.86f);
            statusStyle=new GUIStyle(GUI.skin.label){fontSize=23,fontStyle=FontStyle.Bold,wordWrap=true};
            statusStyle.normal.textColor=new Color(.91f,.73f,.48f);
            infoStyle=new GUIStyle(GUI.skin.label){fontSize=23,wordWrap=true};
            infoStyle.normal.textColor=new Color(.93f,.90f,.82f);
        }
        static void Tint(Texture texture,Rect rect,Color color)
        {
            Color old=GUI.color;GUI.color=color;GUI.DrawTexture(rect,texture?texture:Texture2D.whiteTexture,ScaleMode.StretchToFill,true);GUI.color=old;
        }
        static void Fill(Rect rect,Color color){Tint(Texture2D.whiteTexture,rect,color);}
        void Scene(float elapsed)
        {
            Fill(new Rect(0,0,1920,1080),new Color(.018f,.025f,.055f,1));
            if(background)Tint(background,new Rect(0,0,1920,1080),Color.white);
            // One slow foreground drift, stationary background, and sparse embers.
            if(mist)
            {
                float offset=reduceFlashes?0:Mathf.Sin(elapsed*.17f)*18;
                Tint(mist,new Rect(-70+offset,810,2060,270),new Color(.72f,.82f,1,.32f));
            }
            if(halo)
            {
                float pulse=reduceFlashes?0:Mathf.Sin(elapsed*.6f)*.09f;
                Tint(halo,new Rect(470,565,285,285),new Color(1,.78f,.44f,.28f+pulse));
            }
            if(!reduceFlashes)
            {
                for(int i=0;i<24;i++)
                {
                    float phase=(i*37.71f)%1079;
                    float y=(phase+elapsed*(2+i%4)*.7f)%1080;
                    float x=70+(i*91.31f)%980+Mathf.Sin(elapsed*.16f+i)*5;
                    Fill(new Rect(x,1080-y,2+i%2,2+i%2),new Color(1,.79f,.45f,.18f));
                }
            }
            // A subtle entrance rather than constant full-screen motion.
            float fade=1-Mathf.Clamp01(elapsed/1.05f);
            if(fade>0)Fill(new Rect(0,0,1920,1080),new Color(.008f,.013f,.027f,fade));
        }
        void Logo(float elapsed)
        {
            if(!logo)return;
            float alpha=Mathf.Clamp01((elapsed-.2f)/.95f);
            Tint(logo,new Rect(178,62,900,304),new Color(1,1,1,alpha));
        }
        Vector2 MouseLogical(float factor,float ox,float oy)
        {
            var mouse=Mouse.current;
            if(mouse==null)return new Vector2(-1000,-1000);
            Vector2 pos=mouse.position.ReadValue();
            return new Vector2((pos.x-ox)/factor,(Screen.height-pos.y-oy)/factor);
        }
        Vector2 pointer;
        void Button(int index,string label,bool enabled,Action callback,int y)
        {
            var rect=new Rect(1230,y,578,80);
            bool over=rect.Contains(pointer);
            if(over && Event.current.type==EventType.MouseMove && focus!=index){focus=index;audio.Focus();}
            bool highlighted=focus==index;
            bool held=over && Mouse.current!=null && Mouse.current.leftButton.isPressed;
            Texture2D plate=!enabled?disabled:held?pressed:over?hover:highlighted?selected:normal;
            Tint(plate,rect,Color.white);
            if(highlighted && enabled)Fill(new Rect(rect.x+15,rect.y+17,4,45),new Color(1,.79f,.46f,.95f));
            string prefix=highlighted?"▸  ":"   ";
            var old=buttonStyle.normal.textColor;
            buttonStyle.normal.textColor=enabled?new Color(.97f,.89f,.75f):new Color(.48f,.51f,.56f);
            GUI.Label(new Rect(rect.x+44,rect.y+14,rect.width-70,60),prefix+label,buttonStyle);
            buttonStyle.normal.textColor=old;
            bool previous=GUI.enabled;GUI.enabled=previous && enabled;
            GUI.SetNextControlName("alpha-"+index);
            bool click=GUI.Button(rect,GUIContent.none,transparent);
            if(highlighted && Event.current.type==EventType.Repaint)GUI.FocusControl("alpha-"+index);
            ReadableUI.ObserveButton(rect,GUI.enabled,index);
            GUI.enabled=previous;
            bool key=activate && highlighted && Event.current.type==EventType.Repaint;
            if((click || key) && enabled && Time.unscaledTime-lastActivation>.19f)
            {
                lastActivation=Time.unscaledTime;activate=false;audio.Accept();callback();
            }
            count++;
        }
        public void Draw()
        {
            Matrix4x4 oldMatrix=GUI.matrix;int oldDepth=GUI.depth;
            float factor=Mathf.Max(.01f,Mathf.Min(Screen.width/1920f,Screen.height/1080f));
            float ox=(Screen.width-1920*factor)*.5f,oy=(Screen.height-1080*factor)*.5f;
            // Letterbox without changing camera, UI scale, or URP settings.
            GUI.matrix=Matrix4x4.identity;
            Fill(new Rect(0,0,Screen.width,Screen.height),new Color(.008f,.012f,.027f,1));
            GUI.matrix=Matrix4x4.TRS(new Vector3(ox,oy,0),Quaternion.identity,new Vector3(factor,factor,1));
            Styles();pointer=MouseLogical(factor,ox,oy);count=0;
            float elapsed=Time.unscaledTime-enteredAt;
            Scene(elapsed);Logo(elapsed);
            GUI.Label(new Rect(1200,155,625,90),page=="main"?"LA CIUDAD AGUARDA":page=="options"?"OPCIONES Y ACCESIBILIDAD":page=="confirm"?"PREPARAR EXPEDICIÓN":"CONFIRMAR SALIDA",titleStyle);
            if(page=="main")Main();
            else if(page=="options")Options();
            else if(page=="confirm")Confirm();
            else Exit();
            GUI.Label(new Rect(1230,930,575,65),feedback.Length>0?feedback:(application.MenuError.Length>0?application.MenuError:save.Message),smallStyle);
            GUI.Label(new Rect(120,995,1500,44),"↑ ↓ / W S / cruceta   NAVEGAR      ENTER / A   CONFIRMAR      ESC / B   VOLVER",smallStyle);
            GUI.matrix=oldMatrix;GUI.depth=oldDepth;
            // Prevent an activation intended for a previous page leaking to the next one.
            if(Event.current.type==EventType.Repaint)activate=false;
        }
        void Main()
        {
            bool resumable=save.Ready && !save.Fresh && save.Save.run!=null;
            GUI.Label(new Rect(1230,250,585,100),resumable?"INTENTO CONSERVADO · LISTO PARA REANUDAR":save.Ready?(save.Fresh?"PRIMERA EXPEDICIÓN":"PERFIL CONSERVADO · SIN INTENTO ACTIVO"):"GUARDADO NO DISPONIBLE",statusStyle);
            Button(0,"Continuar",resumable,()=>application.EnterCampaign(),385);
            Button(1,save.Fresh?"Comenzar expedición":"Nueva expedición",save.Ready,()=>
            {
                if(save.Fresh)application.EnterCampaign();else ChangePage("confirm");
            },488);
            Button(2,"Opciones",true,()=>ChangePage("options"),591);
            Button(3,"Salir",true,()=>ChangePage("exit"),694);
            if(!save.Ready)Button(4,"Reintentar lectura del guardado",true,()=>{save.Reload();feedback=save.Message;},797);
            GUI.Label(new Rect(1230,818,575,72),mainHelp[Mathf.Clamp(focus,0,3)],smallStyle);
        }
        void Options()
        {
            GUI.Label(new Rect(1230,241,570,46),"Guardado: preferencias del juego · sesión: audio/pantalla",smallStyle);
            Button(0,"Tamaño de texto   "+(textScale*100).ToString("0")+" %",save.Ready,()=>textScale=textScale>=1.5f?1:textScale+.25f,298);
            Button(1,"Destellos reducidos   "+(reduceFlashes?"SÍ":"NO"),save.Ready,()=>reduceFlashes=!reduceFlashes,373);
            Button(2,"Daño recibido   "+(damage*100).ToString("0")+" %",save.Ready,()=>damage=damage<=.25f?1:damage-.25f,448);
            Button(3,"Ritmo enemigo   "+(tempo*100).ToString("0")+" %",save.Ready,()=>tempo=tempo==1?.9f:tempo==.9f?.8f:1,523);
            Button(4,"Volumen general   "+(masterVolume*100).ToString("0")+" %",true,()=>{masterVolume=masterVolume>=1?0:Mathf.Min(1,masterVolume+.25f);AudioListener.volume=masterVolume;},598);
            Button(5,"Pantalla   "+(Screen.fullScreen?"COMPLETA":"VENTANA"),true,()=>Screen.fullScreen=!Screen.fullScreen,673);
            Button(6,"Guardar preferencias",save.Ready,()=>
            {
                bool ok=save.Preferences(textScale,reduceFlashes,damage,tempo);
                if(ok){ReadableUI.TextScale=textScale;ReadableUI.ReduceFlashes=reduceFlashes;feedback="Preferencias guardadas. Volumen y pantalla: solo esta sesión.";}
                else feedback="No se pudieron guardar las preferencias. No se ha confirmado ningún cambio.";
            },748);
            Button(7,"Volver",true,()=>ChangePage("main"),823);
        }
        void Confirm()
        {
            GUI.Label(new Rect(1230,335,560,175),"Entrarás al Refugio para preparar una nueva expedición. El perfil y el intento guardado NO se eliminan ni reemplazan. No existe reinicio de perfil desde este menú.",infoStyle);
            Button(0,"Conservar progreso y entrar",save.Ready,()=>application.EnterCampaign(),580);
            Button(1,"Cancelar",true,()=>ChangePage("main"),685);
        }
        void Exit()
        {
            GUI.Label(new Rect(1230,345,560,120),"La aplicación se cerrará. Los datos confirmados en el último punto seguro permanecen conservados.",infoStyle);
            Button(0,"Confirmar salida",true,()=>
            {
#if UNITY_EDITOR
                if(AlphaApplication.QuitOverride!=null)application.ConfirmExit(true);
                else UnityEditor.EditorApplication.isPlaying=false;
#else
                application.ConfirmExit(true);
#endif
            },580);
            Button(1,"Cancelar",true,()=>ChangePage("main"),685);
        }
    }
}
