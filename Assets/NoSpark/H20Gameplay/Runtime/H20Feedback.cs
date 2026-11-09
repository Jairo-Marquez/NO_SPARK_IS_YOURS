using System;
using System.Collections.Generic;
using NoSpark.H18Gameplay;
using NoSpark.H19Presentation;
using NoSpark.StageA;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace NoSpark.H20Gameplay
{
    // Conservative consumer; no animation, audio, controls, colliders, progression or save calls.
    [DisallowMultipleComponent,DefaultExecutionOrder(-50)]
    public sealed class H20Feedback:MonoBehaviour
    {
        H20SessionObserver source;
        readonly Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>();
        readonly HashSet<H19ActorView> held=new HashSet<H19ActorView>();
        GameObject markerRoot;SpriteRenderer depot,service;
        Transform gardenTarget;
        bool sceneTransitioning;
        static readonly string[] GutterIds={"ui_continue","ui_mission_locked","ui_workshop","ui_save_ok","ui_save_error"};
        Func<string,Sprite> loader;
        public Func<string,Sprite> Loader {get=>loader;set{loader=value;sprites.Clear();}}
        public int FocusFrame {get;private set;}=-1;
        public int DisabledFrame {get;private set;}=-1;
        public void Bind(H20SessionObserver observer){source=observer;}
        void OnEnable()
        {
            ReadableUI.ButtonObserved+=Button;
            SceneManager.activeSceneChanged+=ActiveSceneChanged;
            SceneManager.sceneUnloaded+=SceneUnloaded;
            sceneTransitioning=false;
            sceneTransitioning=!CanCreateMarkers();
        }
        void OnDisable()
        {
            ReadableUI.ButtonObserved-=Button;
            SceneManager.activeSceneChanged-=ActiveSceneChanged;
            SceneManager.sceneUnloaded-=SceneUnloaded;
            foreach(var view in held)if(view)view.SetWarningActive(false);held.Clear();FocusFrame=DisabledFrame=-1;
            if(markerRoot){markerRoot.SetActive(false);Destroy(markerRoot);}markerRoot=null;depot=service=null;
        }
        bool CanCreateMarkers()
        {
            var destination=gameObject.scene;
            var active=SceneManager.GetActiveScene();
            return destination.IsValid() && destination.isLoaded && active.IsValid() && active.isLoaded &&
                destination.handle==active.handle && !sceneTransitioning;
        }
        void ActiveSceneChanged(Scene previous,Scene next)
        {
            if(previous.handle==gameObject.scene.handle)
            {
                sceneTransitioning=true;
                if(markerRoot)markerRoot.SetActive(false);
            }
            if(next.handle==gameObject.scene.handle)sceneTransitioning=false;
        }
        void SceneUnloaded(Scene scene)
        {
            if(scene.handle!=gameObject.scene.handle)return;
            sceneTransitioning=true;
            if(markerRoot)markerRoot.SetActive(false);
        }
        public Sprite Sprite(string id)
        {
            if(sprites.TryGetValue(id,out var found))return found;
            try{found=Loader!=null?Loader("NoSpark/H19Presentation/"+id):Resources.Load<Sprite>("NoSpark/H19Presentation/"+id);}catch(UnityException){found=null;}catch(ArgumentException){found=null;}
            sprites[id]=found;return found;
        }
        void LateUpdate()
        {
            foreach(var view in held)if(view)view.SetWarningActive(false);held.Clear();
            if(!CanCreateMarkers() || !source || !source.isActiveAndEnabled || !source.Session){if(markerRoot)markerRoot.SetActive(false);return;}
            if(markerRoot)markerRoot.SetActive(true);
            Markers();
            foreach(var actor in source.Session.Enemies)
            {
                if(H20Snapshot.ActorWarning(actor)==null)continue;
                var view=actor.GetComponent<H19ActorView>();if(!view || !view.isActiveAndEnabled)continue;
                view.SetWarningActive(true);held.Add(view);
            }
        }
        SpriteRenderer Marker(string id)
        {
            if(!CanCreateMarkers())return null;
            var sprite=Sprite(id);if(!sprite)return null;
            if(!markerRoot)
            {
                var destination=gameObject.scene;
                if(!destination.IsValid() || !destination.isLoaded || destination.handle!=SceneManager.GetActiveScene().handle)return null;
                markerRoot=new GameObject("H20 · marcadores estáticos sin física");
                if(!markerRoot || markerRoot.scene.handle!=destination.handle)
                {if(markerRoot)Destroy(markerRoot);markerRoot=null;return null;}
            }
            var go=new GameObject(id);go.transform.SetParent(markerRoot.transform,false);var renderer=go.AddComponent<SpriteRenderer>();renderer.sprite=sprite;renderer.sortingOrder=8;
            float side=Mathf.Max(sprite.bounds.size.x,sprite.bounds.size.y);if(side>0)go.transform.localScale=Vector3.one/side;
            return renderer;
        }
        void Markers()
        {
            var session=source.Session;
            if(source.State.Depot)
            {
                if(!depot)depot=Marker("depot_frame");
                if(depot){depot.gameObject.SetActive(true);depot.transform.position=session.RoomRoot.TransformPoint(GardenOperation.Depot);}
            }
            else if(depot)depot.gameObject.SetActive(false);
            Transform garden=null;
            if(source.State.Service)
            {
                if(!gardenTarget)
                {
                    var refuge=session.transform.Find("Refugio físico · sin combate");
                    if(refuge && refuge.gameObject.activeInHierarchy)foreach(var value in refuge.GetComponentsInChildren<SpriteRenderer>())
                        if(value.name.StartsWith("Jardín del Vivero",StringComparison.Ordinal)){gardenTarget=value.transform;break;}
                }
                if(gardenTarget && gardenTarget.gameObject.activeInHierarchy)garden=gardenTarget;
            }
            if(garden)
            {
                if(!service)service=Marker("service_glow");
                if(service){service.gameObject.SetActive(true);service.transform.position=garden.position;}
            }
            else if(service)service.gameObject.SetActive(false);
        }
        void Button(Rect rect,bool enabled,int ordinal,string focused)
        {
            if(!source || !source.isActiveAndEnabled || !source.Application)return;
            bool focus=source.Application.MenuOpen && focused=="alpha-"+ordinal;
            if(focus)FocusFrame=Time.frameCount;
            if(!enabled)DisabledFrame=Time.frameCount;
            if(!focus && enabled)return;
            // Use a left gutter accent within the same GUI.matrix and clipping scope.
            var icon=Sprite(enabled?"ui_focus":"ui_disabled");
            Color old=GUI.color;GUI.color=Color.white;
            if(icon)GUI.DrawTexture(new Rect(rect.x-3,rect.y+2,3,Mathf.Min(16,rect.height-4)),icon.texture,ScaleMode.StretchToFill,true);
            GUI.color=old; // native focus prefix and disabled controls remain the text fallback.
        }
        void OnGUI()
        {
            if(!source || !source.isActiveAndEnabled || !source.Session || source.Session.InCombat)return;
            // Existing panels leave a right gutter. Static 14 px stamps cannot intercept input.
            float y=10;var matrix=GUI.matrix;var color=GUI.color;int depth=GUI.depth;
            GUI.matrix=Matrix4x4.identity;GUI.depth=-9500;GUI.color=Color.white;
            foreach(var id in GutterIds)if(source.State.Active(id))
            {var sprite=Sprite(id);if(sprite)GUI.DrawTexture(new Rect(Screen.width-17,y,14,14),sprite.texture,ScaleMode.ScaleToFit,true);y+=18;}
            GUI.matrix=matrix;GUI.depth=depth;GUI.color=color;
        }
    }
}
