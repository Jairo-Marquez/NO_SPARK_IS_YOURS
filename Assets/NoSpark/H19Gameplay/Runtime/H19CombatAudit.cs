using System;
using System.Collections.Generic;
using NoSpark.StageA;
using UnityEngine;
namespace NoSpark.H19Gameplay
{
    public static class H19CombatAudit
    {
        [Serializable] public sealed class Actor
        {public string kind;public float health,radius,colliderRadius;public bool valid;public Vector2 position;}
        public static Actor[] Capture(StageASession session)
        {
            var rows=new List<Actor>();
            foreach(var e in session.Enemies)if(e && e.Alive)
            {
                var circle=e.GetComponent<CircleCollider2D>();
                rows.Add(new Actor{kind=e.kind.ToString(),health=e.Health,radius=e.Radius,colliderRadius=circle?circle.radius:-1,position=e.Position,
                    valid=circle && circle.isTrigger && e.Radius>0 && Mathf.Approximately(circle.radius,e.Radius) && !float.IsNaN(e.Health)});
            }
            return rows.ToArray();
        }
    }
}
