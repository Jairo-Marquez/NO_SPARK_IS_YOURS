using UnityEngine;
using NoSpark.StageA;
using NoSpark.H19Presentation;
namespace NoSpark.H20Presentation
{
    // LAPTOP's explicit interface. CELULAR must bind only from canonical results.
    // These methods change presentation only; never grant a gameplay state.
    public static class H20PresentationPort
    {
        public static bool SetActorWarning(EnemyActor actor,bool active)
        {
            if(!actor)return false;
            var view=actor.GetComponent<H19ActorView>();if(!view || !view.isActiveAndEnabled)return false;
            view.SetWarningActive(active);return true;
        }
        public static void DrawUiState(Rect bounds,string existingId)
        {
            H19VisualWidgets.DrawState(bounds,existingId);
        }
        public static void DrawTransition(Rect bounds)
        {
            var sprite=H20LayerSet.Load("transition_edge");if(sprite)GUI.DrawTexture(bounds,sprite.texture,ScaleMode.ScaleToFit,true);
        }
        public static void DrawFocus(Rect bounds)
        {
            var sprite=Resources.Load<Sprite>("NoSpark/H20Presentation/focus_line");
            if(sprite)GUI.DrawTexture(bounds,sprite.texture,ScaleMode.ScaleToFit,true);
        }
    }
}
