using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.Core
{
    public enum EncounterKind { Combat, Rescue, Disconnect }
    [CreateAssetMenu(menuName = "NO SPARK IS YOURS/Objetivo de encuentro")]
    public sealed class EncounterDefinition : ScriptableObject
    {
        public EncounterKind kind;
        public Vector2[] interactions = new Vector2[0];
        public int removableCover = -1;
        public int localPair = -1;
        public bool Validate(ComparisonScenario room, out string error)
        {
            error = null;
            if (!room || !room.Validate(out error)) return false;
            if (kind != EncounterKind.Combat && kind != EncounterKind.Rescue && kind != EncounterKind.Disconnect)
            { error = "Objetivo desconocido."; return false; }
            if (kind == EncounterKind.Combat) return true;
            if (interactions == null || interactions.Length != 3)
            { error = "Rescate y desconexión necesitan tres interacciones distintas."; return false; }
            for (int i = 0; i < 3; i++)
            {
                var p = interactions[i];
                if (float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsInfinity(p.x) || float.IsInfinity(p.y) || Mathf.Abs(p.x)>8.8f || Mathf.Abs(p.y)>3.1f)
                { error = "Interacción fuera de sala."; return false; }
                foreach (var cover in room.Cover)
                    if (p.x > cover.xMin-.5f && p.x < cover.xMax+.5f && p.y > cover.yMin-.5f && p.y < cover.yMax+.5f)
                    { error = "Interacción dentro de cobertura."; return false; }
                if (Vector2.Distance(p, RoomLayout.Exit) < 1.8f)
                { error = "Separa la extracción de los interruptores."; return false; }
                for (int j = 0; j < i; j++) if (Vector2.Distance(p, interactions[j]) < 2)
                { error = "Interacciones superpuestas."; return false; }
            }
            if (kind == EncounterKind.Disconnect && (removableCover < 0 || removableCover >= room.Cover.Length || localPair < 0 || localPair >= 2))
            { error = "Desconexión necesita cobertura e instalación local válidas."; return false; }
            return true;
        }
    }
}
