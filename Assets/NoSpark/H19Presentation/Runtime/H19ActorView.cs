using UnityEngine;
using NoSpark.StageA;
using NoSpark.H18Gameplay;
namespace NoSpark.H19Presentation
{
    [DisallowMultipleComponent]
    public sealed class H19ActorView : MonoBehaviour
    {
        EnemyActor actor;
        StageASession session;
        Transform visualRoot;
        SpriteRenderer visual;
        SpriteRenderer inherited;
        bool inheritedEnabled;
        H19Motion motion;
        string key;
        float health, responseUntil, warningUntil, spawnedUntil;
        int shown=-1;
        public void Bind(StageASession owner,EnemyActor target)
        {
            if(visualRoot)return;
            session=owner; actor=target;
            key=Key(target.kind); if(key==null)return;
            var sprite=H19Resources.Sprite(key+"_idle"); if(!sprite)return;
            foreach(var r in target.GetComponentsInChildren<SpriteRenderer>())
                if(r.gameObject.name.StartsWith("H18 arte")) { inherited=r; inheritedEnabled=r.enabled; break; }
            var go=new GameObject("H19 visual · "+key); visualRoot=go.transform;visualRoot.SetParent(target.transform,false);
            visual=go.AddComponent<SpriteRenderer>();visual.sprite=sprite;visual.sortingOrder=10;
            if(inherited) { visual.sharedMaterial=inherited.sharedMaterial; inherited.enabled=false; }
            else { var source=target.GetComponentInChildren<SpriteRenderer>();if(source)visual.sharedMaterial=source.sharedMaterial; }
            float side=target.kind==EnemyKind.Jardinero || target.kind==EnemyKind.Quietud?1.6f:.9f;
            visualRoot.localScale=Vector3.one*(side/Mathf.Max(sprite.bounds.size.x,sprite.bounds.size.y));
            motion=go.AddComponent<H19Motion>();motion.Play(VisualMotion.SpawnAssemble);
            health=target.Health;spawnedUntil=Time.unscaledTime+.25f;
        }
        public void ShowWarning() { warningUntil=Time.unscaledTime+.15f; } // explicit per-actor adapter only; no timing authority
        public void SetWarningActive(bool active) { warningUntil=active?float.PositiveInfinity:0; }
        void LateUpdate()
        {
            if(!actor || !visual)return;
            if(actor.Health<health) { responseUntil=Time.unscaledTime+.18f; motion.Play(VisualMotion.DamageSettle); }
            health=actor.Health;
            int state=Time.unscaledTime<responseUntil?2:Time.unscaledTime<warningUntil?1:0;
            if(state==0 && Time.unscaledTime<spawnedUntil)state=3;
            if(state!=shown)
            {
                var sprite=H19Resources.Sprite(key+(state==2?"_hit":state==1?"_alert":"_idle"));
                if(sprite)visual.sprite=sprite;
                if(state==0)motion.Play(VisualMotion.IdleBreath);
                if(state==1)motion.Play(VisualMotion.AlertHold);
                shown=state;
            }
            // Public phase and posture are read only. Never infer attack geometry.
            var quiet=actor.GetComponent<QuietudGuardian>();
            if(quiet)motion.reduced=quiet.Transitioning || ReadableUI.ReduceFlashes;
        }
        void OnDisable() { if(inherited)inherited.enabled=inheritedEnabled; if(visualRoot)visualRoot.gameObject.SetActive(false); }
        void OnEnable() { if(visualRoot) { visualRoot.gameObject.SetActive(true); if(inherited)inherited.enabled=false; } }
        void OnDestroy() { if(inherited)inherited.enabled=inheritedEnabled; if(visualRoot)Destroy(visualRoot.gameObject); }
        public static string Key(EnemyKind kind)
        {
            switch(kind)
            {
                case EnemyKind.Podador:return "podador";case EnemyKind.Sembrador:return "sembrador";
                case EnemyKind.Corredor:return "corredor";case EnemyKind.Nido:return "nido";
                case EnemyKind.Brote:return "brote";case EnemyKind.Jardinero:return "jardinero";
                case EnemyKind.Quietud:return "quietud";default:return null;
            }
        }
    }
}
