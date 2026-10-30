using UnityEngine;

namespace NoSpark.StageA
{
    public static class StagePhysics
    {
        public static int Cast(Vector2 origin, float radius, Vector2 direction, float distance, RaycastHit2D[] hits, bool triggers)
        {
            var filter = new ContactFilter2D { useTriggers = triggers, useLayerMask = false, useDepth = false };
            return Physics2D.CircleCast(origin, radius, direction, filter, hits, distance);
        }
        public static Vector2 Move(Vector2 origin, float radius, Vector2 delta, RaycastHit2D[] hits, bool slide = true)
        {
            Vector2 position = origin;
            // Swept circle with two slide iterations: dashes cannot tunnel through a wall.
            for (int step = 0; step < 3 && delta.sqrMagnitude > .0000001f; step++)
            {
                float length = delta.magnitude, allowed = length;
                Vector2 normal = Vector2.zero;
                int count = Cast(position, radius, delta / length, length + .01f, hits, false);
                for (int i = 0; i < count; i++)
                {
                    if (!hits[i].collider.GetComponent<SolidWall>() || hits[i].distance > allowed + .01f) continue;
                    allowed = Mathf.Max(0, hits[i].distance - .01f); normal = hits[i].normal;
                }
                position += delta.normalized * Mathf.Min(length, allowed);
                if (normal == Vector2.zero || !slide) break;
                Vector2 remaining = delta.normalized * (length - Mathf.Min(length, allowed));
                delta = remaining - normal * Mathf.Min(0, Vector2.Dot(remaining, normal));
            }
            return position;
        }
        public static bool Visible(Vector2 from, Vector2 to, RaycastHit2D[] hits)
        {
            int count = Cast(from, .01f, (to - from).normalized, Vector2.Distance(from, to), hits, false);
            for (int i = 0; i < count; i++) if (hits[i].collider.GetComponent<SolidWall>()) return false;
            return true;
        }
    }
}
