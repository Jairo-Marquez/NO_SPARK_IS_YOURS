using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Menu
    {
        bool integrated; // Set once in Awake, before resources/input/audio.
        void DrawIntegratedMenu()
        {
            Styles();float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);var old=GUI.matrix;GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*scale)/2,(Screen.height-720*scale)/2,0),Quaternion.identity,new Vector3(scale,scale,1));
            Draw(background,new Rect(0,0,1280,720),Color.white);
            Draw(null,new Rect(716,0,564,720),new Color(.025f,.035f,.045f,.92f));
            GUI.Label(new Rect(766,95,470,62),"NO SPARK",title);GUI.Label(new Rect(768,151,470,62),"IS YOURS",title);
            GUI.Label(new Rect(770,224,440,56),"La ciudad conserva pequeñas luces.",small);
            if(page=="main"){
                FinalMenuButton(0,"Nueva partida",328);FinalMenuButton(1,"Continuar",391,Available!=null);FinalMenuButton(2,"Opciones",454);FinalMenuButton(3,"Salir",517);
            }else if(page=="new"){
                GUI.Label(new Rect(770,310,435,98),"Una tarea espera. Tu progreso anterior se conserva en su propia partida.",small);FinalMenuButton(0,"Comenzar",454);FinalMenuButton(1,"Volver",517);
            }else if(page=="quit"){
                GUI.Label(new Rect(770,310,435,98),"¿Dejar la ciudad por ahora? Los servicios confirmados permanecen.",small);FinalMenuButton(0,"Salir",454);FinalMenuButton(1,"Volver",517);
            }else{
                GUI.Label(new Rect(770,306,440,32),"Volumen general",small);ReviewProfiles.Master=GUI.HorizontalSlider(new Rect(774,351,420,25),ReviewProfiles.Master,0,1);
                GUI.Label(new Rect(770,394,440,32),"Ambientes y música",small);ReviewProfiles.Ambience=GUI.HorizontalSlider(new Rect(774,435,420,25),ReviewProfiles.Ambience,0,1);
                ReviewProfiles.ReducedMotion=GUI.Toggle(new Rect(770,477,440,40),ReviewProfiles.ReducedMotion," Reducir movimiento ambiental",small);FinalMenuButton(0,"Volver",552);
            }
            GUI.Label(new Rect(768,652,440,30),FinalReview.Selected?"LATIDO FINAL · primera campaña candidata":EcosReview.Selected?"ECOS · Archivo de ecos · candidata acumulativa":"TRAMA · r08.1 / T06.5 · revisión",small);
            if(Error!="")GUI.Label(new Rect(40,625,660,70),Error,small);GUI.matrix=old;
        }
        void FinalMenuButton(int id,string value,float y,bool available=true)
        {
            Color color=GUI.color;GUI.color=available?Color.white:new Color(.5f,.5f,.5f);Draw(null,new Rect(767,y,440,49),focus==id?new Color(.28f,.22f,.16f,.85f):new Color(.10f,.13f,.14f,.8f));GUI.Label(new Rect(781,y+6,414,38),(focus==id?"› ":"  ")+value,small);
            bool enabled=GUI.enabled;GUI.enabled=enabled&&available;if(GUI.Button(new Rect(767,y,440,49),GUIContent.none,GUIStyle.none)){focus=id;Activate(id);}GUI.enabled=enabled;GUI.color=color;
        }
    }
}
