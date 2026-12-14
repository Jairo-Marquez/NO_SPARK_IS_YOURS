using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        internal const string RepertoryArt = "NoSpark/Renacimiento/RenacerR17/";

        sealed class RepertoryView
        {
            public Combatant Actor;
            public SpriteRenderer Body;
            public SpriteRenderer Shadow;
            public SpriteRenderer[] Marks;
            public Sprite[] Frames;
            public V Previous;
            public float StrikeLeft, FallLeft;
            public int LastLane;
        }

        readonly List<RepertoryView> repertoryViews = new List<RepertoryView>();
        readonly Dictionary<EnemyRole,Sprite[]> repertoryAtlas = new Dictionary<EnemyRole,Sprite[]>();

        internal static string RepertoryAsset(EnemyRole role) => role switch
        {
            EnemyRole.Horquilla => "horquilla",
            EnemyRole.Condensador => "condensador",
            _ => "bobinador"
        };

        Sprite[] RepertoryFrames(EnemyRole role)
        {
            if (repertoryAtlas.TryGetValue(role,out var frames)) return frames;
            string path=RepertoryArt+RepertoryAsset(role);
            var texture=TravesiaProfile.Load<Texture2D>(path);
            if (!texture || texture.width!=96*12 || texture.height!=96)
                throw new System.InvalidOperationException("Atlas R-17 inválido: "+path);
            frames=new Sprite[12];
            for (int i=0;i<frames.Length;i++)
            {
                frames[i]=Sprite.Create(texture,new Rect(i*96,0,96,96),new Vector2(.50f,.37f),58);
                transient.Add(frames[i]);
            }
            repertoryAtlas.Add(role,frames);
            return frames;
        }

        void BuildRepertoryViews(CombatWorld world)
        {
            repertoryViews.Clear();
            if (!world.RepertoryEncounter) return;
            foreach (var actor in world.Enemies)
            {
                if (!CombatWorld.IsRepertoryEnemy(actor.Role)) continue;
                string name=RepertoryAsset(actor.Role);
                var frames=RepertoryFrames(actor.Role);
                var bodyView=Image(name+" · cuerpo",null,actor.Position,new V(1,1),14);
                bodyView.sprite=frames[0];
                bodyView.transform.localScale=Vector3.one;
                var drop=Image(name+" · sombra","NoSpark/Renacimiento/Art/Menu/spark_glow",
                    actor.Position+new V(0,-.13f),new V(1.45f,.55f),5);
                drop.color=new Color(.04f,.03f,.035f,.63f);
                int segments=actor.Role==EnemyRole.Bobinador ? 12 : 24;
                var marks=new SpriteRenderer[segments*2];
                for (int i=0;i<marks.Length;i++)
                {
                    marks[i]=Image(name+" · señal",null,V.zero,new V(1,1),8+i%2);
                    marks[i].enabled=false;
                }
                repertoryViews.Add(new RepertoryView { Actor=actor, Body=bodyView, Shadow=drop,
                    Previous=actor.Position, Frames=frames, Marks=marks });
            }
        }

        void RepertoryVisualFact(Fact fact)
        {
            if (fact.Kind!="r17.strike" && fact.Kind!="r17.reel" && fact.Kind!="enemy.defeated") return;
            foreach (var view in repertoryViews)
            {
                if (view.Actor.Id!=fact.Detail) continue;
                if (fact.Kind=="enemy.defeated") view.FallLeft=.50f;
                else
                {
                    view.StrikeLeft=.19f;
                    view.LastLane=(int)fact.Amount;
                }
                break;
            }
        }

        void TickRepertoryViews(CombatWorld world,float dt)
        {
            bool reduced=ReviewProfiles.ReducedMotion;
            foreach (var view in repertoryViews)
            {
                Combatant actor=view.Actor;
                bool moving=V.Distance(actor.Position,view.Previous)>.002f;
                view.Previous=actor.Position;
                view.StrikeLeft=Mathf.Max(0,view.StrikeLeft-dt);
                view.FallLeft=Mathf.Max(0,view.FallLeft-dt);
                view.Body.enabled=actor.Alive||view.FallLeft>0;
                view.Shadow.enabled=view.Body.enabled;
                foreach (var mark in view.Marks) mark.enabled=false;
                if (!view.Body.enabled) continue;

                int frame=0;
                if (!actor.Alive) frame=reduced||view.FallLeft<.23f ? 11 : 10;
                else if (view.StrikeLeft>0) frame=6;
                else if (actor.AttackState==1 || actor.AttackState==2)
                    frame=reduced||actor.AttackRemaining<.36f ? 5 : 4;
                else if (hit.TryGetValue(actor.Id,out float left) && left>0)
                {
                    frame=9;
                    hit[actor.Id]=Mathf.Max(0,left-dt);
                }
                else if (actor.AttackState==3) frame=actor.Recovery>.65f ? 7 : 8;
                else if (moving && !reduced) frame=1+(int)(actor.Clock*8)%3;
                view.Body.sprite=view.Frames[frame];
                view.Body.flipX=actor.Role==EnemyRole.Horquilla && actor.Aim.x>.12f;
                view.Body.transform.position=UnityPhysics.ToUnity(actor.Position);
                view.Shadow.transform.position=UnityPhysics.ToUnity(actor.Position+new V(0,-.13f));
                if (!actor.Alive||world.Defeated) continue;
                DrawRepertoryWarning(world,view);
            }
        }

        static void DrawRepertoryWarning(CombatWorld world, RepertoryView view)
        {
            Combatant actor=view.Actor;
            bool warning=actor.AttackState==1 || actor.AttackState==2;
            bool strike=view.StrikeLeft>0;
            bool polished=FoundryExpeditionReview.RenacerR20Selected;
            bool contrast=ReviewProfiles.HighContrast;
            Color amber=contrast ? Color.white : new Color(1f,.75f,.38f);
            Color steam=contrast ? Color.white : new Color(.81f,.95f,1f);
            Color teal=contrast ? Color.white : new Color(.57f,1f,.78f);
            if (!warning&&!strike)
            {
                if (polished && actor.AttackState==3)
                {
                    V p=actor.Position+new V(0,-.27f);
                    PaintRenacerLine(view.Marks,0,p+new V(-.57f,-.08f),p+new V(-.29f,-.08f),teal,.066f);
                    PaintRenacerLine(view.Marks,1,p+new V(.29f,-.08f),p+new V(.57f,-.08f),teal,.066f);
                }
                return;
            }
            if (actor.Role==EnemyRole.Horquilla)
            {
                const int segments=18;
                for (int i=0;i<segments;i++)
                {
                    var p=actor.AttackPoint;
                    float r=CombatWorld.HorquillaRadius;
                    float start=i*360f/segments;
                    PaintRenacerLine(view.Marks,i,p+V.Rotate(V.right,start)*r,
                        p+V.Rotate(V.right,start+(polished && i%3==2 ? 9f : 20f))*r,amber,polished?.064f:.046f);
                }
                V side=V.Perpendicular(actor.Aim)*.32f;
                V crossed=actor.Aim*.17f;
                PaintRenacerLine(view.Marks,18,actor.AttackPoint-side-crossed,actor.AttackPoint+side+crossed,amber);
                PaintRenacerLine(view.Marks,19,actor.AttackPoint+side-crossed,actor.AttackPoint-side+crossed,amber);
            }
            else if (actor.Role==EnemyRole.Condensador)
            {
                int lane=strike ? view.LastLane : actor.PatternStep;
                V start=CombatWorld.VentStart(actor,lane);
                V end=world.VentEnd(actor,lane);
                V edge=new V(0,CombatWorld.CondensadorHalfWidth);
                PaintRenacerLine(view.Marks,0,start+edge,end+edge,steam);
                PaintRenacerLine(view.Marks,1,start-edge,end-edge,steam);
                for (int i=0;i<8;i++)
                {
                    float angle=-90f+i*45f;
                    V center=i<4 ? start : end;
                    PaintRenacerLine(view.Marks,2+i,center+V.Rotate(edge,angle-90),
                        center+V.Rotate(edge,angle-45),steam);
                }
                for (int i=0;i<10;i++)
                {
                    V at=V.Lerp(start,end,(i+.5f)/10);
                    V tip=at-new V(strike ? .48f : .23f,0);
                    PaintRenacerLine(view.Marks,10+i,at+edge*.54f,tip,steam);
                    if (i<4) PaintRenacerLine(view.Marks,20+i,at-edge*.54f,tip,steam);
                }
            }
            else if (actor.LiveFollowUp && world.ReelAlly is Combatant ally && ally.Alive)
            {
                V destination=world.ReelDestination;
                V last=ally.Position;
                if (polished)
                {
                    V tether=last-actor.Position;
                    V bracket=V.Perpendicular(tether.normalized)*.19f;
                    PaintRenacerLine(view.Marks,7,actor.Position,last,new Color(.22f,.68f,.57f),.053f);
                    PaintRenacerLine(view.Marks,8,last-bracket,last+bracket,teal,.088f);
                    PaintRenacerLine(view.Marks,9,actor.Position-bracket,actor.Position+bracket,teal,.088f);
                }
                for (int i=0;i<4;i++)
                {
                    float fraction=(i+.5f)/4;
                    PaintRenacerLine(view.Marks,i,V.Lerp(actor.Position,last,fraction-.085f),
                        V.Lerp(actor.Position,last,fraction+.085f),teal,polished?.082f:.046f);
                }
                V head=(destination-last).normalized;
                V flank=V.Perpendicular(head)*.22f;
                float width=polished?.083f:.046f;
                PaintRenacerLine(view.Marks,4,last,destination,teal,width);
                PaintRenacerLine(view.Marks,5,destination,destination-head*.35f+flank,teal,width);
                PaintRenacerLine(view.Marks,6,destination,destination-head*.35f-flank,teal,width);
            }
            else if (!actor.LiveFollowUp)
            {
                V step=actor.Aim;
                for (int i=0;i<5;i++)
                    PaintRenacerLine(view.Marks,i,actor.Position+step*(.38f+i*.76f),
                        actor.Position+step*(.79f+i*.76f),amber);
            }
        }
    }
}
