using UnityEngine;
namespace NoSpark.H19Presentation
{
    [CreateAssetMenu(menuName="No Spark/H19/Visual preset")]
    public sealed class H19VisualPreset : ScriptableObject
    {
        public string spriteId;
        public VisualMotion motion;
        public float suggestedVisualSeconds=.3f;
        // Explicit caller binding. Never creates collider, player or gameplay state.
        public H19Motion Attach(Transform parent)
        {
            var sprite=H19Resources.Sprite(spriteId);if(!sprite)return null;
            var go=new GameObject("H19 preset · "+name);go.transform.SetParent(parent,false);
            var sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.sortingOrder=10;
            var source=parent.GetComponentInChildren<SpriteRenderer>();if(source && source!=sr)sr.sharedMaterial=source.sharedMaterial;
            var motionView=go.AddComponent<H19Motion>();motionView.Play(motion);return motionView;
        }
    }
}
