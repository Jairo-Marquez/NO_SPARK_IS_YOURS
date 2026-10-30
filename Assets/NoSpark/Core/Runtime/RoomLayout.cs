using UnityEngine;

namespace NoSpark.StageA
{
    // Three fixed fixtures, not campaign generation. Spawn order and both layouts stay identical between trials.
    public static class RoomLayout
    {
        public static readonly string[] Names = { "01 · La intersección", "02 · Los flancos", "03 · Fuego cruzado" };
        public static readonly string[] Lessons = {
            "Agrupa a los perseguidores cerca del eje; el arco también corta tu retirada.",
            "Las coberturas cambian las líneas de tiro. Lleva las amenazas hacia el lateral.",
            "Los disparos originales del Artillero también cargan la red. Lee los tres indicadores."
        };
        public static Vector2 Spawn => new Vector2(-7.8f, -2.65f);
        public static Vector2 Relay => new Vector2(-7.8f, 2.6f);
        public static Vector2 Exit => new Vector2(8.2f, -2.65f);
        public static Vector2[] EnemyPositions(int room)
        {
            if (room == 0) return new[] { new Vector2(.6f, .6f), new Vector2(2.2f, 1), new Vector2(4.5f, -1.3f) };
            if (room == 1) return new[] { new Vector2(1, 2.4f), new Vector2(4, -1.7f), new Vector2(6, 1.8f) };
            return new[] { new Vector2(1.2f, 1.8f), new Vector2(5, -1.5f), new Vector2(6.5f, 1.3f), new Vector2(3, -.8f) };
        }
        public static EnemyKind[] Kinds(int room)
        {
            return room == 2 ? new[] { EnemyKind.Podador, EnemyKind.Artillero, EnemyKind.Artillero, EnemyKind.Corredor }
                : new[] { EnemyKind.Podador, EnemyKind.Artillero, EnemyKind.Corredor };
        }
        public static Rect[] Cover(int room)
        {
            if (room == 0) return new[] { new Rect(-4.5f, 1.6f, 1.2f, 1.1f), new Rect(3.2f, -2.6f, 1.2f, 1.1f) };
            if (room == 1) return new[] { new Rect(-2.8f, .6f, 1.4f, 1.4f), new Rect(1.8f, -2, 1.4f, 1.4f) };
            return new[] { new Rect(-3.2f, 1.4f, 1.1f, 1.2f), new Rect(3.5f, -2.7f, 1.1f, 1.2f), new Rect(.5f, -1.6f, 1.3f, .7f) };
        }
        public static Vector2[] Nodes(int room, LayoutKind layout)
        {
            if (layout == LayoutKind.Borde)
                return new[] { new Vector2(-5.5f, 2.85f), new Vector2(5.8f, 2.85f), new Vector2(6.7f, -2.1f), new Vector2(6.7f, 2.05f) };
            if (room == 0) return new[] { new Vector2(-4.4f, -.25f), new Vector2(4.4f, -.25f), new Vector2(.1f, -2.4f), new Vector2(.1f, 2.4f) };
            if (room == 1) return new[] { new Vector2(-4.6f, 0), new Vector2(4.7f, 0), new Vector2(.1f, -2.4f), new Vector2(.1f, 2.4f) };
            return new[] { new Vector2(-4.5f, .25f), new Vector2(5.3f, .25f), new Vector2(-.4f, -2.4f), new Vector2(-.4f, 2.4f) };
        }
    }
}
