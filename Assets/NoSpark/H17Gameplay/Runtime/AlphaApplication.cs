using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NoSpark.H14Gameplay;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace NoSpark.H17Gameplay
{
    [DefaultExecutionOrder(-500)]
    public sealed class AlphaApplication : MonoBehaviour
    {
        AlphaTitleSave title;
        CinematicTitleView cinematic; CinematicTitleAudio cinematicAudio;
        public string MenuError=>error;
        readonly AlphaArt art=new AlphaArt();
        OperationDirector owner;StageASession session;TramaRefuge refuge;
        bool loading,open,ownsPause,activate,sessionEnabled,attached,releasePending;int focus,button;Vector2 scroll;
        string page="main",error="";bool quit;int releaseFrame=-1;
        float scale=1,damage=1,tempo=1;bool flashes=true;
        public bool MenuOpen=>open;
        public bool Ready=>attached || title!=null;
        public static Func<OperationSaveStore> StoreOverride;
        public static Action QuitOverride;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;}
        static void Loaded(Scene scene,LoadSceneMode mode)
        {
            if(scene.path!=AlphaState.CampaignScene && scene.path!=AlphaState.StartScene)return;
            if(!FindAnyObjectByType<AlphaApplication>())new GameObject("H17 · Aplicación alfa").AddComponent<AlphaApplication>();
        }
        IEnumerator Start()
        {
            if(gameObject.scene.path==AlphaState.CampaignScene)
            {
                // H21 may suspend the campaign before this coroutine resumes. The scene,
                // not an active-only global lookup, determines which application to start.
                do
                {
                    foreach(var root in gameObject.scene.GetRootGameObjects())
                        foreach(var candidate in root.GetComponentsInChildren<StageASession>(true))
                        {
                            var director=candidate.GetComponent<OperationDirector>();
                            if(!director)continue;
                            session=candidate;owner=director;refuge=candidate.GetComponent<TramaRefuge>();break;
                        }
                    if(!owner || !session.Player || session.Input==null)yield return null;
                }while(!owner || !session.Player || session.Input==null);
                attached=true;TramaRefuge.AlphaHeader=Header;
                TramaRefuge.AlphaBlocksInput=()=>open || Time.frameCount==releaseFrame;
            }
            else
            {
                title=new AlphaTitleSave(StoreOverride?.Invoke()??new OperationSaveStore(Path.Combine(Application.persistentDataPath,"NoSpark","operation-v1.json")));
                if(title.Ready)ReadPreferences(title.Save);
                open=true;
                cinematicAudio=gameObject.AddComponent<CinematicTitleAudio>();
                cinematic=new CinematicTitleView(this,title,cinematicAudio);
                var camera=new GameObject("H17 · Cámara de portada").AddComponent<Camera>();
                camera.transform.SetParent(transform,false);
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.025f,.04f,.055f);
                if(!FindAnyObjectByType<AudioListener>())camera.gameObject.AddComponent<AudioListener>();
            }
        }
        void ReadPreferences(OperationSave save)
        {scale=save.textScale;damage=save.damageHelp;tempo=save.enemyTempo;flashes=save.reduceFlashes;ReadableUI.TextScale=scale;ReadableUI.ReduceFlashes=flashes;}
        void Update()
        {
            if(!owner && cinematic!=null){cinematic.HandleInput();return;}
            // Activation belongs to this input frame, including disabled choices.
            activate=false;
            var k=Keyboard.current;var pad=Gamepad.current;
            if(owner && (k?.f10Key.wasPressedThisFrame==true || pad?.startButton.wasPressedThisFrame==true)){if(open)Close();else Open();}
            if(!open)return;
            if(owner && (k?.escapeKey.wasPressedThisFrame==true || pad?.buttonEast.wasPressedThisFrame==true)){Close();return;}
            if(k?.upArrowKey.wasPressedThisFrame==true || pad?.dpad.up.wasPressedThisFrame==true)focus=Math.Max(0,focus-1);
            if(k?.downArrowKey.wasPressedThisFrame==true || k?.tabKey.wasPressedThisFrame==true || pad?.dpad.down.wasPressedThisFrame==true)focus=button==0?0:(focus+1)%button;
            if(k?.enterKey.wasPressedThisFrame==true || pad?.buttonSouth.wasPressedThisFrame==true)activate=true;
            if((k?.escapeKey.wasPressedThisFrame==true || pad?.buttonEast.wasPressedThisFrame==true) && !owner){page="main";focus=0;}
        }
        public void Open()
        {
            if(loading || open)return;
            open=true;page="main";focus=0;error="";
            if(owner){ReadPreferences(owner.Save);ownsPause=!session.Paused;if(ownsPause)session.TogglePause();session.Input.Flush();if(!releasePending)sessionEnabled=session.enabled;session.enabled=false;}
        }
        public void Close()
        {
            if(!owner || !open)return;
            open=false;page="main";releaseFrame=Time.frameCount;
            if(ownsPause && session.Paused)session.TogglePause();ownsPause=false;session.Input.Flush();releasePending=true;StartCoroutine(ReleaseInput());
        }
        IEnumerator ReleaseInput(){yield return null;if(session && !open)session.enabled=sessionEnabled;releasePending=false;}
        void OnDestroy()
        {
            if(attached){TramaRefuge.AlphaHeader=null;TramaRefuge.AlphaBlocksInput=null;}
        }
        void Header(string id)
        {
            if(string.IsNullOrEmpty(id))return;
            art.Banner(id);
            if(owner && id=="refuge_overview")
            {
                if(CampaignGuide.Restored(owner.Save.profile,CampaignOperation.Foundry))art.Banner("fx_foundry_embers",24);
                if(CampaignGuide.Restored(owner.Save.profile,CampaignOperation.Reservoir))art.Banner("fx_reservoir_water",24);
                if(CampaignGuide.Restored(owner.Save.profile,CampaignOperation.Archive))art.Banner("fx_archive_echo",24);
            }
            if(id=="refuge_overview")GUILayout.Label("WASD · mover | E · interactuar | Esc · pausa | F10 · menú de alfa. Mapa, Expediciones y Diario están señalados en el refugio.");
            if(owner && AlphaState.ContentComplete(owner.Save.profile) && id=="campaign_progress")
            {art.Banner("alpha_limit");GUILayout.Label("Has recorrido el contenido disponible de esta alfa. Puedes consultar registros o repetir expediciones. Consulta las cuatro estaciones en el Diario.");}
        }
        void OnGUI()
        {
            if(!open)
            {
                if(owner && owner.InRefuge){GUI.depth=-4500;using(var hint=new ReadableUI())GUI.Label(new Rect(8,45,hint.Width-16,44),"F10 · opciones y salida de la alfa");}
                return;
            }
            if(!owner && cinematic!=null)
            {
                int oldDepth=GUI.depth;GUI.depth=-9000;
                cinematic.Draw();
                if(Event.current.isMouse || Event.current.isKey)Event.current.Use();
                GUI.depth=oldDepth;return;
            }
            int depth=GUI.depth;GUI.depth=-9000;
            using(var ui=new ReadableUI())
            {
                ReadableUI.Backdrop(new Rect(0,0,ui.Width,ui.Height));
                GUILayout.BeginArea(new Rect(20,12,ui.Width-40,ui.Height-24));scroll=GUILayout.BeginScrollView(scroll);
                button=0;
                art.Banner(owner?"pause_background":"title_background",100);art.Banner("title_logo",65);
                ReadableUI.Title("NO SPARK IS YOURS · ALFA");
                if(page=="options")Options();
                else if(page=="exit")ExitReview();
                else if(page=="limit")Limit();
                else Main();
                GUILayout.Label(error);
                if(owner)GUILayout.Label(owner.Message);else if(title!=null)GUILayout.Label(title.Message);
                GUILayout.Label("↑ ↓ / Tab o cruceta · elegir | Enter / A · activar | Esc / B · volver | F10 / Start · menú");
                GUILayout.EndScrollView();GUILayout.EndArea();
            }
            if(Event.current.isMouse || Event.current.isKey)Event.current.Use();
            GUI.depth=depth;
        }
        void Choice(string id,string text,Action action,bool enabled=true)
        {
            int i=button++;art.Banner(id,30);
            bool previous=GUI.enabled;GUI.enabled=previous && enabled && !loading;
            GUI.SetNextControlName("alpha-"+i);
            if(focus==i && Event.current.type==EventType.Repaint)GUI.FocusControl("alpha-"+i);
            bool clicked=ReadableUI.Button((focus==i?"› ":"")+text);
            bool key=activate && focus==i && Event.current.type==EventType.Repaint;
            if((clicked || key) && GUI.enabled){activate=false;action();}
            GUI.enabled=previous;
        }
        void Main()
        {
            if(!owner)
            {
                GUILayout.Label("WASD mueve. E usa estaciones. Esc abre la pausa. En Expediciones se prepara Fundición; al regresar, consulta el Diario.");
                if(title!=null && title.Ready)GUILayout.Label(CampaignGuide.Next(title.Save.profile,title.Save.profile.foundryRestored,title.Save.profile.foundryRestored,true));
                Choice("menu_continue",title!=null && title.Ready && title.Save.run!=null?"Continuar · entrar al refugio con el intento conservado":"Entrar al refugio",Enter,title!=null && title.Ready);
                if(title!=null && title.Fresh)Choice("menu_new","Primera partida · entrar",Enter,title.Ready);
                else GUILayout.Label("El perfil existente se conserva. El reinicio de perfil no está habilitado en esta alfa.");
                if(title!=null && !title.Ready)Choice("menu_continue","Volver a comprobar el guardado",()=>title.Reload());
            }
            else
            {
                Choice("menu_continue","Volver al juego",Close);
                Choice("refuge_overview","Guardar y volver al refugio",()=>
                {
                    if(owner.ReturnToRefuge()){Close();}else error="No se pudo volver desde este punto. Conserva la sesión abierta y revisa el diagnóstico.";
                });
                if(owner.InRefuge)
                {
                    if(owner.HeartAvailable)Choice("menu_new","Preparar Interrumpir Quietud",()=>{Close();refuge.OpenCampaignPanel("prepare");});
                    if(owner.ViveroAvailable)Choice("menu_new","Preparar Abrir el Vivero",()=>{Close();refuge.OpenCampaignPanel("prepare");});
                    Choice("campaign_progress","Abrir Diario",()=>{Close();refuge.OpenCampaignPanel("records");});
                    Choice("menu_new","Preparar o repetir expedición",()=>{Close();refuge.OpenCampaignPanel("prepare");});
                }
                if(AlphaState.ContentComplete(owner.Save.profile))Choice("alpha_limit","Servicios H17 y siguiente objetivo",()=>{page="limit";focus=0;});
            }
            Choice("menu_options","Opciones y accesibilidad",()=>{page="options";focus=0;});
            Choice("menu_exit","Salir",()=>{page="exit";quit=true;focus=0;});
            if(owner)Choice("title_logo","Volver a la portada",()=>{page="exit";quit=false;focus=0;});
        }
        void Options()
        {
            ReadableUI.Title("Opciones y accesibilidad");
            Choice("menu_options","Texto · "+(scale*100).ToString("0")+" %",()=>scale=scale==1.5f?1:scale+.25f);
            Choice("menu_options","Destellos reducidos · "+(flashes?"sí":"no"),()=>flashes=!flashes);
            Choice("menu_options","Daño recibido · "+(damage*100).ToString("0")+" %",()=>damage=damage==.25f?1:damage-.25f);
            Choice("menu_options","Ritmo enemigo · "+(tempo*100).ToString("0")+" %",()=>tempo=tempo==1?.9f:tempo==.9f?.8f:1);
            bool allowed=owner?owner.InRefuge && owner.CanUseCampaign:title!=null && title.Ready;
            if(!allowed)GUILayout.Label("Guarda las opciones desde el refugio. El intento sigue conservado.");
            Choice("menu_options","Guardar opciones",()=>
            {
                bool ok=owner?owner.SaveAlphaPreferences(scale,flashes,damage,tempo):title.Preferences(scale,flashes,damage,tempo);
                if(ok){ReadableUI.TextScale=scale;ReadableUI.ReduceFlashes=flashes;error="Opciones guardadas.";}
                else error="No se guardaron las opciones. Conserva la sesión abierta.";
            },allowed);
            Choice("menu_continue","Volver",()=>{page="main";focus=0;});
        }
        void Limit()
        {
            art.Banner("alpha_limit",140);ReadableUI.Title(owner.Save.profile.HeartReady?"Cuatro servicios restaurados":"Tres servicios de la alfa H17 restaurados");
            GUILayout.Label(owner.Save.profile.HeartReady?"Corazón: requisitos cumplidos; Interrumpir Quietud disponible en Expediciones.":"Puedes preparar Abrir el Vivero. El acceso al Corazón requiere cuatro restauraciones confirmadas.");
            GUILayout.Label("El refugio, registros y expediciones siguen disponibles. La historia continúa abierta. Consulta el estado real de las cuatro estaciones en el Diario.");
            Choice("refuge_overview","Volver al refugio",Close);
            Choice("campaign_progress","Diario",()=>{Close();refuge.OpenCampaignPanel("records");});
            Choice("menu_new","Repetir expedición",()=>{Close();refuge.OpenCampaignPanel("prepare");});
            Choice("menu_exit","Salir",()=>{page="exit";quit=true;focus=0;});
        }
        void ExitReview()
        {
            ReadableUI.Title(quit?"Salir de la aplicación":"Volver a la portada");
            bool unsafePoint=owner && !owner.InRefuge && !session.CanEdit && session.Phase!=TrialPhase.Cleared && session.Phase!=TrialPhase.Defeated;
            GUILayout.Label(unsafePoint?"Estás entre puntos seguros. Volverás al último checkpoint guardado; se pierde el avance posterior a ese punto.":"Se conservarán el perfil y el último punto seguro. Un regreso no confirma la restauración de un servicio.");
            Choice("menu_continue","Cancelar · conservar sesión",()=>{page="main";focus=0;});
            Choice("menu_exit",unsafePoint?"Confirmar salida desde el último checkpoint":"Confirmar salida",()=>
            {
                ConfirmExit(quit);
            });
        }
        // Functional commands shared by the real menu and deterministic PlayMode tests.
        public bool ConfirmExit(bool quitApplication)
        {
            if(loading)return false;
            bool unsafePoint=owner && !owner.InRefuge && !session.CanEdit && session.Phase!=TrialPhase.Cleared && session.Phase!=TrialPhase.Defeated;
            if(owner && !owner.InRefuge && !unsafePoint && !owner.ReturnToRefuge())
            {error="La escritura falló. No se cierra la sesión.";return false;}
            if(quitApplication){if(QuitOverride!=null)QuitOverride();else Application.Quit();}
            else {loading=true;SceneManager.LoadSceneAsync(AlphaState.StartScene,LoadSceneMode.Single);}
            return true;
        }
        void Enter(){EnterCampaign();}
        public bool EnterCampaign()
        {
            if(loading || title==null || !title.Ready)return false;
            if(!Application.CanStreamedLevelBeLoaded(AlphaState.CampaignScene)){error="La campaña no está incluida en este build.";return false;}
            loading=true;SceneManager.LoadSceneAsync(AlphaState.CampaignScene,LoadSceneMode.Single);return true;
        }
    }
}
