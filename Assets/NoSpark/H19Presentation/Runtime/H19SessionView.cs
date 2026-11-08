using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using NoSpark.StageA;
using NoSpark.Operation;
using NoSpark.H18Signals;
using NoSpark.H18Gameplay;
namespace NoSpark.H19Presentation
{
    [DisallowMultipleComponent]
    public sealed class H19SessionView : MonoBehaviour
    {
        StageASession session;
        OperationDirector owner;
        Transform room;
        readonly HashSet<EnemyActor> actors=new HashSet<EnemyActor>();
        readonly List<GameObject> owned=new List<GameObject>();
        string transitionSprite="ui_restored";
        Transform refugeRoot;
        GameObject refugeAccent;
        float transitionUntil;
        void OnEnable() { session=GetComponent<StageASession>();H18SignalBus.OnCue+=Cue; }
        void LateUpdate()
        {
            if(!session)return;
            if(!owner)owner=GetComponent<OperationDirector>();
            if(!owner || owner.Session!=session)return;
            if(owner.InRefuge)
            {
                ClearRoom();
                var root=session.transform.Find("Refugio físico · sin combate");
                if(root && root!=refugeRoot)
                {
                    refugeRoot=root;
                    if(refugeAccent)Destroy(refugeAccent);
                    if(owner.Save.profile.viveroRestored)
                    {
                        refugeAccent=Create("refuge_leaf",root,new Vector2(-7,2.8f),new Vector2(.5f,.5f),6);
                        if(refugeAccent) { owned.Remove(refugeAccent);refugeAccent.AddComponent<H19Motion>().Play(VisualMotion.Foliage); }
                    }
                }
                return;
            }
            if(refugeAccent)Destroy(refugeAccent);
            refugeRoot=null;
            if(room!=session.RoomRoot)
            {
                ClearRoom();room=session.RoomRoot;
                if(room)Dress();
            }
            foreach(var actor in session.Enemies)
            {
                if(!actor || !actor.Alive || H19ActorView.Key(actor.kind)==null || !actors.Add(actor))continue;
                var view=actor.GetComponent<H19ActorView>();if(!view)view=actor.gameObject.AddComponent<H19ActorView>();view.enabled=true;view.Bind(session,actor);
            }
        }
        void Dress()
        {
            string id=owner.IsHeart && session.RoomIndex>=16?
                new[]{"heart_copper","heart_ceramic","heart_pulse","heart_core"}[Mathf.Clamp(session.RoomIndex-16,0,3)]:
                owner.IsVivero && session.RoomIndex>=8?"vivero":null;
            if(id==null)return;
            var floor=Create("floor_"+id,room,Vector2.zero,new Vector2(19,7.6f),-90);
            if(floor)floor.AddComponent<H19Motion>().Play(VisualMotion.RoomEnter);
            if(id=="vivero")
            {
                var leaf=Create("refuge_leaf",room,new Vector2(-8.7f,2.8f),new Vector2(.5f,.5f),-80);
                if(leaf)leaf.AddComponent<H19Motion>().Play(VisualMotion.Foliage);
            }
            // Approved obstacle parents/scale/colliders are never changed.
            foreach(var cover in session.CoverObjects)
                if(cover)Create("cover_cap",cover.transform,Vector2.zero,Vector2.one,1);
        }
        GameObject Create(string id,Transform parent,Vector2 pos,Vector2 size,int order)
        {
            var sprite=H19Resources.Sprite(id);if(!sprite)return null;
            var go=new GameObject("H19 · "+id);go.transform.SetParent(parent,false);go.transform.localPosition=pos;
            var sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.sortingOrder=order;
            var source=parent.GetComponentInChildren<SpriteRenderer>();if(source && source!=sr)sr.sharedMaterial=source.sharedMaterial;
            go.transform.localScale=new Vector3(size.x/sprite.bounds.size.x,size.y/sprite.bounds.size.y,1);
            owned.Add(go);return go;
        }
        void Cue(string id)
        {
            if(!session || !owner)return;
            if(id.StartsWith("jardinero_") && id.EndsWith("_warn"))Warn(EnemyKind.Jardinero);
            if(id=="quietud_attack_warn")Warn(EnemyKind.Quietud);
            if(id=="heart_pair_transition" || id=="vivero_restored" || id=="vivero_depot_unlock" || id=="quietud_defeated"){ transitionUntil=Time.unscaledTime+.6f;transitionSprite=id=="vivero_depot_unlock"?"ui_load":id=="quietud_defeated"?"ui_ending_choice":"ui_restored"; }
        }
        void Warn(EnemyKind kind)
        {
            foreach(var actor in session.Enemies)
                if(actor && actor.kind==kind) { var view=actor.GetComponent<H19ActorView>();if(view)view.ShowWarning(); }
        }
        void OnGUI()
        {
            if(!session || !owner)return;
            if(Time.unscaledTime<transitionUntil)
            {
                // Cosmetic stamp only after an existing semantic cue, never a modal panel.
                var stamp=H19Resources.Sprite(transitionSprite);
                if(stamp)GUI.DrawTexture(new Rect(Screen.width-48,8,32,32),stamp.texture,ScaleMode.ScaleToFit,true);
            }
            if(owner.InRefuge || !session.InCombat)return;
            QuietudGuardian quiet=null;
            foreach(var actor in session.Enemies)if(actor && actor.kind==EnemyKind.Quietud) { quiet=actor.GetComponent<QuietudGuardian>();break; }
            if(!quiet)return;
            // Small optional identification strip, never covers world attack shapes.
            int old=GUI.depth;GUI.depth=50;
            var s=H19Resources.Sprite("quietud_pair_"+(quiet.CurrentPhase+1));
            if(s)GUI.DrawTexture(new Rect(Screen.width-140,Screen.height-72,128,64),s.texture,ScaleMode.ScaleToFit,true);
            GUI.depth=old;
        }
        void ClearRoom()
        {
            foreach(var go in owned)if(go)Destroy(go);
            owned.Clear();actors.Clear();room=null;
        }
        void OnDisable()
        {
            H18SignalBus.OnCue-=Cue;ClearRoom();if(refugeAccent)Destroy(refugeAccent);refugeRoot=null;
            if(session)foreach(var actor in session.Enemies)
                if(actor) { var view=actor.GetComponent<H19ActorView>();if(view)view.enabled=false; }
        }
    }
    static class H19PresentationBootstrap
    {
        public const string Campaign="Assets/NoSpark/H13Gameplay/Scenes/NoSpark_H13_El_Archivo_Recuerda.unity";
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() { SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Initial() { Install(); }
        static void Loaded(Scene scene,LoadSceneMode mode) { Install(); }
        static void Install()
        {
            foreach(var s in Object.FindObjectsByType<StageASession>(FindObjectsSortMode.None))
                if(s.gameObject.scene.path==Campaign && !s.GetComponent<H19SessionView>())s.gameObject.AddComponent<H19SessionView>();
        }
    }
}
