using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        sealed class RenacerEnemyView
        {
            public Combatant Actor;
            public SpriteRenderer Sprite;
            public Sprite[,] Atlas;
            public SpriteRenderer[] Warning;
            public V Previous;
            public int Facing;
        }

        readonly List<RenacerEnemyView> renacerEnemyViews = new List<RenacerEnemyView>();
        readonly Dictionary<EnemyRole,Sprite[,]> renacerEnemyAtlases = new Dictionary<EnemyRole,Sprite[,]>();
        static readonly Color SealWarning = new Color(1f,.59f,.69f);
        GUIStyle renacerTagStyle;

        void BuildRenacerExpansionViews(CombatWorld world)
        {
            renacerEnemyViews.Clear();
            foreach (var actor in world.Enemies)
            {
                if (!CombatWorld.IsRenacerExpansionRole(actor.Role)) continue;
                if (!renacerEnemyAtlases.TryGetValue(actor.Role, out var frames))
                {
                    string asset = actor.Role == EnemyRole.CinderPress ? "r04_prensa" :
                        actor.Role == EnemyRole.RotarySieve ? "r04_criba" : "r04_lacrador";
                    frames = LoadEnemyAtlas(asset, 4, 8);
                    renacerEnemyAtlases.Add(actor.Role,frames);
                }
                string name = ActorRenacerRole(actor.Role);
                var sprite = Image(name, null, actor.Position, new V(1,1), 13);
                sprite.sprite = frames[0,0];
                sprite.transform.localScale = Vector3.one;
                var warning = actor.Role==EnemyRole.WaxSealer ? new SpriteRenderer[48] : System.Array.Empty<SpriteRenderer>();
                for (int i = 0; i < warning.Length; i++)
                {
                    warning[i] = Image("Aviso de " + name,null,V.zero,new V(1,1),i % 2 == 0 ? 8 : 9);
                    warning[i].enabled = false;
                }
                renacerEnemyViews.Add(new RenacerEnemyView
                {
                    Actor = actor, Sprite = sprite, Atlas = frames, Warning = warning, Previous = actor.Position
                });
            }
        }

        static string ActorRenacerRole(EnemyRole role) => role == EnemyRole.CinderPress ? "Prensa errante" :
            role == EnemyRole.RotarySieve ? "Criba giratoria" : "Lacrador";

        void DisposeRenacerExpansionViews()
        {
            foreach (var atlas in renacerEnemyAtlases.Values)
                foreach (var sprite in atlas) if (sprite) UnityEngine.Object.Destroy(sprite);
            renacerEnemyAtlases.Clear();
        }

        void TickRenacerExpansionViews(CombatWorld world,float dt)
        {
            foreach (var view in renacerEnemyViews)
            {
                var actor = view.Actor;
                view.Sprite.enabled = actor.Alive;
                foreach (var line in view.Warning) line.enabled = false;
                if (!actor.Alive) continue;
                bool moving = V.Distance(view.Previous,actor.Position) > .0001f;
                view.Previous = actor.Position;
                bool strike = actor.AttackState == 2 || actor.AttackState == 3 && actor.Recovery >
                    (actor.Role == EnemyRole.WaxSealer ? 1.78f : 1.48f);
                int frame;
                if (actor.AttackState == 1) frame = ReviewProfiles.ReducedMotion || actor.AttackRemaining < .5f ? 4 : 3;
                else if (strike) frame = 5;
                else if (hit.TryGetValue(actor.Id,out float impact) && impact > 0)
                {
                    frame = 7;
                    hit[actor.Id] = Mathf.Max(0,impact-dt);
                }
                else if (actor.AttackState == 3) frame = 6;
                else frame = moving && !ReviewProfiles.ReducedMotion ? 1 + (int)(actor.Clock * 8) % 2 : 0;
                if (actor.Aim.sqrMagnitude > .0001f) view.Facing = ActorReview.Direction4(actor.Aim);
                view.Sprite.sprite = view.Atlas[view.Facing,frame];
                view.Sprite.transform.position = UnityPhysics.ToUnity(actor.Position);
                if (world.Defeated || actor.AttackState!=1 || actor.Role!=EnemyRole.WaxSealer) continue;
                const int pieces = 24;
                V center = actor.AttackPoint;
                for (int i = 0; i < pieces; i++)
                    PaintRenacerLine(view.Warning,i,center + V.Rotate(V.right,i*360f/pieces)*CombatWorld.FoundrySealRadius,
                        center + V.Rotate(V.right,(i+1)*360f/pieces)*CombatWorld.FoundrySealRadius,SealWarning);
            }
        }

        static void PaintRenacerLine(SpriteRenderer[] lines,int slot,V from,V to,Color color,float width=.046f)
        {
            V delta = to-from;
            var position = UnityPhysics.ToUnity((from+to)*.5f);
            var rotation = Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
            for (int i = 0; i < 2; i++)
            {
                var line = lines[slot*2+i];
                line.enabled = delta.sqrMagnitude > .0001f;
                line.color = i == 0 ? new Color(.13f,.08f,.14f) : color;
                line.transform.SetPositionAndRotation(position,rotation);
                line.transform.localScale = new Vector3(delta.magnitude + .018f,i == 0 ? width+.044f : width,1);
            }
        }

        void DrawRenacerNew(Rect rect)
        {
            renacerTagStyle ??= new GUIStyle(small)
            {
                alignment = TextAnchor.MiddleCenter, fontSize = 12, fontStyle = FontStyle.Bold
            };
            Panel(rect);
            renacerTagStyle.normal.textColor = ChartGold;
            GUI.Label(rect,"NUEVO",renacerTagStyle);
        }
    }
}
