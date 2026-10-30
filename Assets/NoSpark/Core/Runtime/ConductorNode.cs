using UnityEngine;

namespace NoSpark.StageA
{
    [RequireComponent(typeof(CircleCollider2D))]
    public sealed class ConductorNode : MonoBehaviour
    {
        public ConductorPair Pair { get; private set; }
        public void Initialize(ConductorPair pair)
        {
            Pair = pair;
            var circle = GetComponent<CircleCollider2D>(); circle.radius = .32f; circle.isTrigger = true;
        }
    }
}
