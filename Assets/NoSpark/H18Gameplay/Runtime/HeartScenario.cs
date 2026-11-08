using NoSpark.Core;
using NoSpark.StageA;
using UnityEngine;
namespace NoSpark.H18Gameplay
{
    public sealed class HeartScenario:ComparisonScenario
    {
        public string stableId,displayName;
        public Rect[] cover;
        public Vector2[] enemies,cruceConductors,bordeConductors;
        public EnemyKind[] enemyKinds;
        public override string StableId=>stableId;
        public override string DisplayName=>displayName;
        public override Rect[] Cover=>cover;
        public override Vector2[] Enemies=>enemies;
        public override EnemyKind[] EnemyKinds=>enemyKinds;
        public override Vector2[] Conductors(LayoutKind layout)=>layout==LayoutKind.Cruce?cruceConductors:bordeConductors;
        public override Vector2[] Valves(LayoutKind layout)=>new[]{Conductors(layout)[0],Conductors(layout)[2]};
        public override bool Validate(out string error)
        {
            error=null;
            if(string.IsNullOrEmpty(stableId) || cover==null || enemies==null || enemyKinds==null || enemies.Length==0 || enemies.Length>8 || enemies.Length!=enemyKinds.Length || cruceConductors==null || cruceConductors.Length!=4 || bordeConductors==null || bordeConductors.Length!=4){error="Perfil del Corazón incompleto.";return false;}
            foreach(var p in enemies)if(Mathf.Abs(p.x)>8.8f || Mathf.Abs(p.y)>3.1f){error="Enemigo fuera del recinto.";return false;}
            return true;
        }
    }
}
