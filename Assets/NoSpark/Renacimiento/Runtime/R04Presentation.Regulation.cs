using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        internal const string RegulationArtPath = "NoSpark/Renacimiento/RenacerR16/";
        const string RegulationGlowPath = "NoSpark/Renacimiento/Art/Menu/spark_glow";
        SpriteRenderer regulationShutter, regulationGlassLight;

        void BuildRegulationArt(GameSession session)
        {
            floorSurface.sprite = Asset(RegulationArtPath + "chapa");
            Fit(floorSurface, new V(26,14));
            foreach (var kiln in foundryKilns) kiln.enabled=false;
            if (foundryDuct) foundryDuct.enabled=false;
            Image("Colector de equilibrado", RegulationArtPath + "colector",
                new V(.2f,5.21f), new V(16.2f,2.35f),7);
            Image("Zócalo de inspección", RegulationArtPath + "colector",
                new V(-5.35f,-5.13f), new V(6.15f,1.25f),6);
            Image("Reflejo del colector", RegulationGlowPath, new V(-4.95f,4.76f),
                new V(5.45f,2.38f),-8).color = new Color(1f,.58f,.27f,.34f);
            foreach (Box solid in session.Combat.Room.Solids)
            {
                V center=RoomFootprints.Center(solid);
                Image("Bancada refractaria", RegulationArtPath + "bancada",
                    center, RoomFootprints.Size(solid),8);
            }
            var sightGlass = new V(8.25f,3.78f);
            Image("Mirilla del circuito", RegulationArtPath + "mirilla",
                sightGlass, new V(1.85f,1.44f),6);
            regulationShutter=Image("Obturador del circuito", RegulationArtPath + "obturador",
                sightGlass, new V(1.35f,.66f),7);
            regulationGlassLight=Image("Luz del circuito confirmado", RegulationGlowPath,
                sightGlass, new V(2.72f,2.05f),-7);
            regulationGlassLight.color = new Color(.42f,.89f,.82f,.40f);
            TickRegulationArt(session);
        }

        void TickRegulationArt(GameSession session)
        {
            if (!regulationShutter) return;
            bool open = WorldGraph.Has(session.State.Restorations, WorldGraph.Circuit);
            regulationShutter.enabled = !open;
            regulationGlassLight.enabled = open;
            floorSurface.color = Color.white;
        }
    }
}
