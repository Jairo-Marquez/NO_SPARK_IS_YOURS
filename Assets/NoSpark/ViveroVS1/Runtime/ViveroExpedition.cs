using System.Collections.Generic;
using NoSpark.Core;
using NoSpark.StageA;
using NoSpark.Vivero;
using UnityEngine;

namespace NoSpark.ViveroVS1
{
    [CreateAssetMenu(menuName = "NO SPARK IS YOURS/Vivero/Expedición VS1")]
    public sealed class ViveroExpedition : JourneyDefinition
    {
        public ComparisonScenario[] rooms;
        public EncounterDefinition[] objectives;
        public ViveroPilotKit kit;
        public override int RoomCount => rooms == null ? 0 : rooms.Length;
        public override int WorkshopAfterRoom => 1;
        public override string Introduction => "VIVERO VS1 · Combate, rescata tres cierres, revisa en el taller y desconecta tres interruptores. E interactúa y confirma la salida.";
        public override string Completion => "VIVERO VS1 · Expedición terminada. Rescate y desconexión completados; efecto recuperado. R reinicia desde la entrada. Cierre provisional sin guardián ni progreso permanente.";
        public override ComparisonScenario GetRoom(int index) => index >= 0 && index < RoomCount ? rooms[index] : null;
        public override EncounterDefinition GetEncounter(int index) => objectives != null && index >= 0 && index < objectives.Length ? objectives[index] : null;
        public override void DressRoom(StageASession session) => kit.Dress(session);
        public override bool Validate(out string error)
        {
            error = null;
            if (RoomCount != 4 || objectives == null || objectives.Length != 4 || !kit || !kit.Valid)
            { error = "VS1 necesita cuatro salas, cuatro objetivos y el kit completo de 16 sprites."; return false; }
            var ids = new HashSet<string>();
            var expected = new[] { EncounterKind.Combat, EncounterKind.Rescue, EncounterKind.Disconnect, EncounterKind.Combat };
            for (int i = 0; i < 4; i++)
            {
                if (!rooms[i] || !objectives[i]) { error = "Referencia VS1 ausente."; return false; }
                if (!ViveroSafety.Validate(rooms[i], out error) || !objectives[i].Validate(rooms[i], out error)) return false;
                if (!ids.Add(rooms[i].StableId) || objectives[i].kind != expected[i])
                { error = "VS1 requiere identidades únicas y combate/rescate/desconexión/combate."; return false; }
            }
            return true;
        }
    }
}
