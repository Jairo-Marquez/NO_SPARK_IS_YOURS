using System;
using NoSpark.StageA;
using UnityEngine;
namespace NoSpark.H21Gameplay
{
    // Neutral technical layouts, not narrative canon. Seed chooses mirrored cover positions.
    public sealed class H21RoomProfile:ComparisonScenario
    {
        string id,label;Rect[] cover;Vector2[] enemies,nodes,valves;
        readonly EnemyKind[] kinds={EnemyKind.Podador,EnemyKind.Corredor,EnemyKind.Artillero};
        public void Bind(H21Recipe recipe,int room)
        {
            id=recipe.Id+"/"+room;label=recipe.Title+" · "+(room+1);
            bool upper=((recipe.Seed>>(room+1))&1)==0;
            cover=new[]{new Rect(-2.9f,upper?.55f:-1.95f,1.25f,1.4f),new Rect(2.0f,upper?-1.95f:.55f,1.25f,1.4f)};
            enemies=new[]{new Vector2(-4.4f,.5f),new Vector2(4.6f,-1.1f),new Vector2(6.8f,1.7f)};
            nodes=new[]{new Vector2(-5.5f,1.15f),new Vector2(-1.2f,2.7f),new Vector2(1.1f,-1.1f),new Vector2(6.4f,-2.65f)};
            if(recipe.Id==NoSpark.Operation.H21Ids.Vivero2)
            {
                cover=new[]{new Rect(-1,1.6f,2,1),new Rect(-1,-2.6f,2,1)};
                nodes=new[]{new Vector2(-5,0),new Vector2(-1,0),new Vector2(1,0),new Vector2(5,0)};
                enemies=new[]{new Vector2(-3,0),new Vector2(3,0),new Vector2(6,1.5f)};
            }
            else if(recipe.Id==NoSpark.Operation.H21Ids.Foundry2)
            {
                cover=new[]{new Rect(-1.2f,-.7f,2.4f,1.4f)};
                nodes=new[]{new Vector2(-5,1.8f),new Vector2(-1.8f,2.5f),new Vector2(5,-1.8f),new Vector2(1.8f,-2.5f)};
                enemies=new[]{new Vector2(-3,0),new Vector2(3,0),new Vector2(6,1.7f)};
            }
            else if(recipe.Id==NoSpark.Operation.H21Ids.Reservoir2)
            {
                cover=new[]{new Rect(-3.5f,-.65f,1.3f,1.3f),new Rect(2.2f,-.65f,1.3f,1.3f)};
                nodes=new[]{new Vector2(-5,1.7f),new Vector2(-1,1.7f),new Vector2(1,-1.7f),new Vector2(5,-1.7f)};
            }
            else if(recipe.Id==NoSpark.Operation.H21Ids.Archive2)
            {
                cover=new[]{new Rect(-2,-1.4f,1.2f,1.4f),new Rect(2,-2.6f,1.2f,1.4f)};
                nodes=new[]{new Vector2(-4,1.7f),new Vector2(-1,1.7f),new Vector2(3,1.7f),new Vector2(5,1.7f)};
                enemies=new[]{new Vector2(-4,-1.4f),new Vector2(4,-.5f),new Vector2(6.8f,1.7f)};
            }
            // Both law devices lie outside the entry/exit keep-out zone.
            valves=new[]{new Vector2(-4.9f,-1.65f),new Vector2(4.8f,1.45f)};
        }
        public override string StableId=>id;
        public override string DisplayName=>label;
        public override Rect[] Cover=>cover;
        public override Vector2[] Enemies=>enemies;
        public override EnemyKind[] EnemyKinds=>kinds;
        public override Vector2[] Conductors(LayoutKind layout)=>nodes;
        public override Vector2[] Valves(LayoutKind layout)=>valves;
        public override bool Validate(out string error)
        {
            error=null;
            if(string.IsNullOrEmpty(id) || cover==null || enemies==null || nodes?.Length!=4 || valves?.Length!=2 || enemies.Length!=kinds.Length){error="Perfil técnico H21 incompleto";return false;}
            foreach(var point in nodes)foreach(var solid in cover)if(solid.Contains(point)){error="Nodo en cobertura";return false;}
            return true;
        }
    }
}
