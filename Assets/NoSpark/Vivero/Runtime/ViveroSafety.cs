using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.Vivero
{
    // Authoring checks for these four fixed rooms, not a procedural generator.
    public static class ViveroSafety
    {
        const float Clearance = .65f;
        public static bool Validate(ComparisonScenario room, out string error)
        {
            error = null;
            if (!room || !room.Validate(out error)) return false;
            if (room.Cover.Length > 3 || room.Enemies.Length > 8)
            { error = "VS0 admite hasta tres coberturas y ocho enemigos simultáneos."; return false; }
            foreach (var rect in room.Cover)
                if (!Finite(rect.x) || !Finite(rect.y) || !Finite(rect.width) || !Finite(rect.height) ||
                    rect.width <= 0 || rect.height <= 0 || rect.xMin < -9.4f || rect.xMax > 9.4f || rect.yMin < -3.6f || rect.yMax > 3.6f)
                { error = "Cobertura inválida o fuera de sala."; return false; }
            var safe = new[] { RoomLayout.Spawn, RoomLayout.Relay, RoomLayout.Exit };
            foreach (var point in safe)
                if (!Free(point, room, Clearance)) { error = "Entrada, relé o salida bloqueada."; return false; }
            for (int i = 0; i < room.Enemies.Length; i++)
            {
                var point = room.Enemies[i];
                if ((room.EnemyKinds[i] != EnemyKind.Podador && room.EnemyKinds[i] != EnemyKind.Corredor) || !Free(point, room, .4f))
                { error = "Enemigo no disponible en Vivero o posición inválida."; return false; }
                foreach (var p in safe) if (Vector2.Distance(point, p) < 2)
                { error = "Amenaza demasiado cerca de un punto seguro."; return false; }
                for (int j = 0; j < i; j++) if (Vector2.Distance(point, room.Enemies[j]) < .8f)
                { error = "Enemigos superpuestos."; return false; }
            }
            foreach (LayoutKind layout in new[] { LayoutKind.Cruce, LayoutKind.Borde })
            {
                var nodes = room.Conductors(layout);
                if (nodes == null || nodes.Length != 4)
                { error = "Se requieren exactamente dos parejas por trazado."; return false; }
                foreach (var enemy in room.Enemies) foreach (var node in nodes)
                    if (Vector2.Distance(enemy, node) < .75f)
                    { error = "Un enemigo aparece sobre un conductor."; return false; }
                for (int i = 0; i < nodes.Length; i += 2)
                {
                    if (!Free(nodes[i], room, .36f) || !Free(nodes[i+1], room, .36f) || Vector2.Distance(nodes[i], nodes[i+1]) < 1)
                    { error = "Pareja de conductores inválida."; return false; }
                    foreach (var p in safe) if (StageRules.SegmentDistance(p, nodes[i], nodes[i+1]) <= Clearance)
                    { error = "Un arco atraviesa un punto seguro."; return false; }
                }
            }
            return true;
        }
        static bool Finite(float n) => !float.IsNaN(n) && !float.IsInfinity(n);
        static bool Free(Vector2 p, ComparisonScenario room, float margin)
        {
            if (!Finite(p.x) || !Finite(p.y) || Mathf.Abs(p.x) + margin >= 9.5f || Mathf.Abs(p.y) + margin >= 3.7f) return false;
            foreach (var r in room.Cover)
                if (p.x > r.xMin-margin && p.x < r.xMax+margin && p.y > r.yMin-margin && p.y < r.yMax+margin) return false;
            return true;
        }
    }
}
