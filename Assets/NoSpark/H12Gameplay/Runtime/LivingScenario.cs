using System;
using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.H12Gameplay
{
    public sealed class LivingScenario : ComparisonScenario
    {
        public RoomSpec Spec {get;private set;}
        public bool Flipped {get;private set;}
        public void Configure(RoomSpec spec,bool flipped){Spec=spec;Flipped=flipped;}
        public Vector2 Point(Vector2 p)=>Flipped?RoomSpec.Mirror(p):p;
        public Rect Area(Rect r)=>Flipped?RoomSpec.Mirror(r):r;
        public override string StableId=>"h12.embalse."+Spec.Id+(Flipped?".reflejo":".base");
        public override string DisplayName=>Spec.Name;
        public override Rect[] Cover=>Array.ConvertAll(Spec.Cover,Area);
        public override Vector2[] Enemies=>Array.ConvertAll(Spec.Enemies,Point);
        public override EnemyKind[] EnemyKinds=>Spec.Kinds;
        public override Vector2[] Conductors(LayoutKind layout)=>layout==LayoutKind.Cruce?
            new[]{P(-7.5f,-.65f),P(-5.9f,1.4f),P(5.9f,-1.1f),P(7.8f,1.15f)}:
            new[]{P(-8.3f,1.45f),P(-5.5f,2.6f),P(5.7f,-2.7f),P(8.6f,-1.1f)};
        public override Vector2[] Valves(LayoutKind layout)=>layout==LayoutKind.Cruce?
            new[]{P(-6.5f,.15f),P(6.55f,-.9f)}:new[]{P(-6.9f,2.9f),P(6.7f,-2.55f)};
        Vector2 P(float x,float y)=>Point(new Vector2(x,y));
        public override bool Validate(out string error)
        {
            error=Spec!=null && Spec.Enemies.Length==Spec.Kinds.Length?null:"Escenario H12 sin plantilla válida.";
            return error==null;
        }
    }
}
