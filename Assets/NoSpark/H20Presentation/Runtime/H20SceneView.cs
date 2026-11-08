using UnityEngine;
using UnityEngine.SceneManagement;
using NoSpark.StageA;
using NoSpark.Operation;
using NoSpark.H19Presentation;
namespace NoSpark.H20Presentation
{
    [DisallowMultipleComponent]
    public sealed class H20SceneView : MonoBehaviour
    {
        static readonly string[] HeartSkins={"heart_copper","heart_ceramic","heart_pulse","heart_core"};
        StageASession session;
        OperationDirector owner;
        H20LayerSet layers;
        void OnEnable()
        {
            session=GetComponent<StageASession>();owner=GetComponent<OperationDirector>();
            layers=GetComponent<H20LayerSet>();if(!layers)layers=gameObject.AddComponent<H20LayerSet>();layers.enabled=true;
        }
        void LateUpdate()
        {
            if(!session)return;
            if(!owner)owner=GetComponent<OperationDirector>();if(!owner || owner.Session!=session)return;
            Transform parent=owner.InRefuge?session.transform.Find("Refugio físico · sin combate"):session.RoomRoot;
            if(!parent) {layers.Clear();return;}
            string context=owner.InRefuge?"refuge":owner.IsHeart && session.RoomIndex>=16?
                HeartSkins[Mathf.Clamp(session.RoomIndex-16,0,3)]:owner.IsVivero && session.RoomIndex>=8?"vivero":null;
            if(context==null){layers.Clear();return;}
            var renderer=parent.GetComponentInChildren<SpriteRenderer>();
            layers.SetContext(parent,context,renderer?renderer.sharedMaterial:null,owner.InRefuge && owner.Save.profile.viveroRestored,
                owner.IsVivero && !owner.InRefuge && session.RoomIndex==15,owner.Garden.depotReleased);
            if(!owner.InRefuge)foreach(var actor in session.Enemies)
                if(actor && actor.Alive && H19ActorView.Key(actor.kind)!=null)
                {
                    var view=actor.GetComponent<H20ActorAccent>();if(!view){view=actor.gameObject.AddComponent<H20ActorAccent>();view.Bind(actor);}
                    view.enabled=true;
                }
        }
        void OnDisable()
        {
            if(layers)layers.Clear();
            if(session)foreach(var actor in session.Enemies)if(actor){var view=actor.GetComponent<H20ActorAccent>();if(view)view.enabled=false;}
        }
    }
    static class H20PresentationBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Initial(){Install();}
        static void Loaded(Scene scene,LoadSceneMode mode){Install();}
        static void Install()
        {
            foreach(var session in Object.FindObjectsByType<StageASession>(FindObjectsSortMode.None))
                if(session.gameObject.scene.path=="Assets/NoSpark/H13Gameplay/Scenes/NoSpark_H13_El_Archivo_Recuerda.unity" && !session.GetComponent<H20SceneView>())
                    session.gameObject.AddComponent<H20SceneView>();
        }
    }
}
