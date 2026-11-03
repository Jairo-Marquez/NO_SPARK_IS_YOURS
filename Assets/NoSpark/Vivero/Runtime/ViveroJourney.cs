using System.Collections.Generic;
using NoSpark.Core;
using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.Vivero
{
    [CreateAssetMenu(menuName = "NO SPARK IS YOURS/Vivero/Recorrido VS0")]
    public sealed class ViveroJourney : JourneyDefinition
    {
        public ComparisonScenario[] rooms;
        public override int RoomCount => rooms == null ? 0 : rooms.Length;
        public override int WorkshopAfterRoom => 1;
        public override string Introduction => "VIVERO · Recorre cuatro encuentros. Después del segundo, un taller permite revisar una vez tu cesión. Conservar también es válido.";
        public override string Completion => "VIVERO VS0 COMPLETADO · Salida del tramo alcanzada. Chispa recuperada. Cierre provisional, sin progreso permanente. R inicia un recorrido nuevo.";
        public override ComparisonScenario GetRoom(int index)
            => rooms != null && index >= 0 && index < rooms.Length ? rooms[index] : null;

        public override bool Validate(out string error)
        {
            error = null;
            if (RoomCount != 4) { error = "VS0 necesita cuatro encuentros y un taller intermedio."; return false; }
            var ids = new HashSet<string>();
            for (int i = 0; i < rooms.Length; i++)
            {
                var room = rooms[i];
                if (!room) { error = "Falta el perfil de sala " + (i + 1); return false; }
                if (!room.Validate(out error)) return false;
                if (!ids.Add(room.StableId)) { error = "Identidad de sala duplicada: " + room.StableId; return false; }
                if (!ViveroSafety.Validate(room, out error)) return false;
            }
            return true;
        }
    }
}
