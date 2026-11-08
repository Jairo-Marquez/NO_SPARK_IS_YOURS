using UnityEngine;
using NoSpark.StageA;
namespace NoSpark.H19Presentation
{
    public enum VisualMotion { IdleBreath, AlertHold, DamageSettle, SpawnAssemble, DefeatFade, Foliage, Service, Depot, RoomEnter, Restoration, UIFocus, EndingFlow }
    // Own visual transform only. Never use on Rigidbody2D/Collider2D transforms.
    public sealed class H19Motion : MonoBehaviour
    {
        public VisualMotion motion;
        public bool reduced;
        Vector3 position, scale;
        Quaternion rotation;
        SpriteRenderer visual;
        Color color;
        float elapsed;
        void Awake() { position=transform.localPosition; scale=transform.localScale; rotation=transform.localRotation; visual=GetComponent<SpriteRenderer>(); if(visual)color=visual.color; }
        public void Play(VisualMotion value) { ResetVisual(); motion=value; elapsed=0; }
        void Update()
        {
            if(reduced || ReadableUI.ReduceFlashes) { ResetVisual(); return; }
            elapsed+=Time.unscaledDeltaTime;
            float t=elapsed;
            ResetVisual();
            switch(motion)
            {
                case VisualMotion.IdleBreath: transform.localScale=Vector3.Scale(scale,new Vector3(1,1+.012f*Mathf.Sin(t*1.8f),1)); break;
                case VisualMotion.AlertHold: break; // stable contour, no flashing
                case VisualMotion.DamageSettle: transform.localPosition=position+Vector3.right*(.025f*Mathf.Sin(t*36)*Mathf.Clamp01(1-t/.18f)); break;
                case VisualMotion.SpawnAssemble: transform.localScale=scale*Mathf.Lerp(.92f,1,Mathf.Clamp01(t/.25f)); break;
                case VisualMotion.DefeatFade: if(visual)visual.color=new Color(color.r,color.g,color.b,color.a*(1-Mathf.Clamp01(t/.25f))); break;
                case VisualMotion.Foliage: transform.localRotation=rotation*Quaternion.Euler(0,0,1.2f*Mathf.Sin(t*.8f)); break;
                case VisualMotion.Service: transform.localScale=scale*(1+.007f*Mathf.Sin(t*1.1f)); break;
                case VisualMotion.Depot: transform.localPosition=position+Vector3.up*(.025f*Mathf.Sin(Mathf.Clamp01(t/.3f)*Mathf.PI)); break;
                case VisualMotion.RoomEnter: if(visual)visual.color=new Color(color.r,color.g,color.b,color.a*Mathf.Clamp01(t/.35f)); break;
                case VisualMotion.Restoration: transform.localScale=scale*(1+.025f*Mathf.Sin(Mathf.Clamp01(t/.6f)*Mathf.PI)); break;
                case VisualMotion.UIFocus: transform.localScale=scale*(1+.015f*Mathf.Clamp01(t/.12f)); break;
                case VisualMotion.EndingFlow: transform.localPosition=position+Vector3.right*(.012f*Mathf.Sin(t*.55f)); break;
            }
        }
        void ResetVisual() { transform.localPosition=position; transform.localScale=scale; transform.localRotation=rotation; if(visual)visual.color=color; }
        void OnDisable() { ResetVisual(); }
    }
}
