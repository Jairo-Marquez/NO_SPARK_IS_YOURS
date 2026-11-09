using UnityEngine;

namespace NoSpark.StageA
{
    public sealed class ReactionShield : MonoBehaviour
    {
        CircleCollider2D circle;
        public int Remaining { get; private set; }
        public float Expires { get; private set; }

        internal void Initialize(float radius, int capacity, float expires)
        {
            Remaining = capacity;
            Expires = expires;
            circle = gameObject.AddComponent<CircleCollider2D>();
            circle.radius = radius;
            circle.isTrigger = true;
            Physics2D.SyncTransforms();
        }

        internal void Consume()
        {
            Remaining--;
            if (Remaining == 0)
            {
                circle.enabled = false;
                gameObject.SetActive(false);
            }
        }
    }
}
