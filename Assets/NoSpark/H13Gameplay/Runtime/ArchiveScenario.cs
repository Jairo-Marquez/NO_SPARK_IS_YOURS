using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.H13Gameplay
{
    public sealed class ArchiveScenario : ComparisonScenario
    {
        public ArchiveRoomSpec Spec {get;private set;}
        public void Configure(ArchiveRoomSpec spec)=>Spec=spec;
        public override string StableId=>"h13.archive."+Spec.Id;
        public override string DisplayName=>Spec.Name;
        public override Rect[] Cover=>Spec.Cover;
        public override Vector2[] Enemies=>Spec.Enemies;
        public override EnemyKind[] EnemyKinds=>Spec.Kinds;
        public override Vector2[] Conductors(LayoutKind layout)=>layout==LayoutKind.Cruce
            ?new[]{new Vector2(-7.5f,.12f),new Vector2(-2.75f,-.58f),new Vector2(1.27f,2.89f),new Vector2(5.95f,-.98f)}
            :new[]{new Vector2(-8.14f,2.56f),new Vector2(-3.2f,2.7f),new Vector2(.99f,-2.89f),new Vector2(6.24f,-2.86f)};
        public override Vector2[] Valves(LayoutKind layout)=>layout==LayoutKind.Cruce
            ?new[]{new Vector2(-6.45f,-.93f),new Vector2(5.8f,.63f)}
            :new[]{new Vector2(-8.18f,2.11f),new Vector2(5.6f,-2.93f)};
        public override bool Validate(out string error)
        {
            error=Spec!=null && Spec.Enemies.Length==Spec.Kinds.Length?null:"Plantilla del Archivo incompleta.";
            return error==null;
        }
    }
}
