using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        internal const string CustodioArt = "NoSpark/Renacimiento/RenacerR18/";
        const int CustodioFramesPerRow=24;
        const int CustodioCell=128;
        Sprite[,] dockAtlas;
        SpriteRenderer dockBossSprite,dockShadow,dockWake,dockContrast;
        SpriteRenderer[] dockMarks;
        float dockFallen,dockHit,dockStride;
        V dockPrevious;
        static readonly Color DockGold=new Color(1f,.76f,.42f), DockMint=new Color(.64f,1f,.89f);

        void BuildCustodio()
        {
            dockBossSprite=dockShadow=dockWake=dockContrast=null;
            dockMarks=null;
            dockFallen=dockHit=dockStride=0;
            if (!FoundryExpeditionReview.RenacerR18Selected ||
                host.Session.State.Temporary.Space!=WorldGraph.DispatchDock) return;
            for (int i=0;i<4;i++)
                Image("Argolla del muelle",CustodioArt+"argolla",CombatWorld.CustodioAnchor(i),
                    new V(.54f,.41f),2);
            var pathA=CombatWorld.CustodioPathPoint(1);
            var pathB=CombatWorld.CustodioPathPoint(2);
            var path=(pathA+pathB)*.5f;
            Image("Huellas de arrastre",CustodioArt+"tablas",path,new V(11.2f,3.5f),0);
            var boss=host.Session.Combat.Custodio;
            if (boss==null) return;
            if (dockAtlas==null)
            {
                var atlas=TravesiaProfile.Load<Texture2D>(CustodioArt+"custodio");
                dockAtlas=new Sprite[4,CustodioFramesPerRow];
                for (int direction=0;direction<4;direction++)
                for (int pose=0;pose<CustodioFramesPerRow;pose++)
                {
                    var sprite=Sprite.Create(atlas,new Rect(pose*CustodioCell,(3-direction)*CustodioCell,
                        CustodioCell,CustodioCell),new Vector2(.5f,.35f),49,0,SpriteMeshType.FullRect);
                    dockAtlas[direction,pose]=sprite;
                    transient.Add(sprite);
                }
            }
            dockPrevious=boss.Position;
            dockShadow=Image("Sombra del Custodio","NoSpark/Renacimiento/Art/Menu/spark_glow",boss.Position,new V(2.05f,.64f),5);
            dockShadow.color=new Color(.03f,.05f,.055f,.75f);
            if (FoundryExpeditionReview.RenacerR20Selected)
            {
                dockContrast=Image("Silueta sobre el entablado","NoSpark/Renacimiento/Art/Menu/spark_glow",
                    boss.Position,new V(2.65f,1.57f),6);
                dockContrast.color=new Color(.075f,.13f,.17f,.88f);
            }
            dockWake=Image("Polvo de madera y cáñamo",CustodioArt+"estela",boss.Position,new V(2.1f,1.48f),9);
            dockWake.enabled=false;
            dockBossSprite=Image("Custodio de la baliza",null,boss.Position,new V(1,1),14);
            dockBossSprite.sprite=dockAtlas[2,0];
            dockBossSprite.transform.localScale=Vector3.one;
            dockMarks=new SpriteRenderer[80];
            for(int i=0;i<dockMarks.Length;i++)
            {
                dockMarks[i]=Image("Estacha señalada",null,V.zero,new V(1,1),8+i%2);
                dockMarks[i].enabled=false;
            }
        }

        void CustodioVisualFact(Fact fact)
        {
            if (fact.Detail!=CombatWorld.CustodioId) return;
            if (fact.Kind=="custodio.fallen") dockFallen=1.42f;
            if (fact.Kind=="enemy.damage") dockHit=.14f;
        }

        void TickCustodio(CombatWorld world,float dt)
        {
            if (!dockBossSprite || world.Custodio==null) return;
            var boss=world.Custodio;
            var state=world.CustodioState;
            bool reduced=ReviewProfiles.ReducedMotion;
            dockFallen=Mathf.Max(0,dockFallen-dt);
            dockHit=Mathf.Max(0,dockHit-dt);
            dockStride+=V.Distance(dockPrevious,boss.Position);
            dockPrevious=boss.Position;
            float remaining=boss.AttackRemaining;
            int pose=state switch
            {
                CustodioAction.Walk => reduced ? 3 : 2+(int)(dockStride*7)%6,
                CustodioAction.Haul => reduced ? 13 : 12+(int)(dockStride*8)%4,
                CustodioAction.RopeWarning => reduced ? 10 : 8+Mathf.Clamp((int)((1.2f-remaining)*3),0,2),
                CustodioAction.RopeStrike => 11,
                CustodioAction.Recovery or CustodioAction.Arrival => remaining>.4f ? 16 : 17,
                CustodioAction.Release => reduced ? 19 : remaining>.52f ? 18 : 19,
                CustodioAction.HaulWarning => 12,
                CustodioAction.Fallen => reduced ? 23 : 21+Mathf.Clamp((int)((1.42f-dockFallen)*3.1f),0,2),
                _ => reduced ? 0 : (int)(boss.Clock*1.8f)%2
            };
            if (dockHit>0 && boss.Alive && pose<18) pose=20;
            int direction=ActorReview.Direction4(boss.Aim);
            var position=UnityPhysics.ToUnity(boss.Position);
            dockBossSprite.sprite=dockAtlas[direction,pose];
            dockBossSprite.transform.position=position;
            dockBossSprite.enabled=boss.Alive||dockFallen>0;
            dockShadow.transform.position=position+new Vector2(0,-.19f);
            dockShadow.enabled=dockBossSprite.enabled;
            if (dockContrast)
            {
                dockContrast.transform.position=position+new Vector2(0,.02f);
                dockContrast.enabled=dockBossSprite.enabled;
            }
            dockWake.transform.position=UnityPhysics.ToUnity(boss.Position-boss.Aim*.55f);
            dockWake.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(boss.Aim.y,boss.Aim.x)*Mathf.Rad2Deg);
            dockWake.enabled=boss.Alive && !world.Defeated && (state==CustodioAction.RopeStrike ||
                state==CustodioAction.Haul && !reduced);
            foreach(var line in dockMarks) line.enabled=false;
            if (!boss.Alive || world.Defeated) return;
            Color color=ReviewProfiles.HighContrast?Color.white:DockGold;
            Color haul=ReviewProfiles.HighContrast?Color.white:DockMint;
            if (state is CustodioAction.RopeWarning or CustodioAction.RopeStrike)
                DockBand(world.CustodioRopeStart,world.CustodioRopeEnd,CombatWorld.CustodioRopeRadius,color,0,false);
            else if (state is CustodioAction.HaulWarning or CustodioAction.Haul)
            {
                int next=world.CustodioNextPoint, directionStep=world.CustodioDirection, slot=0;
                V from=boss.Position;
                for (int i=next;i>=0 && i<CombatWorld.CustodioPathCount;i+=directionStep)
                {
                    V to=CombatWorld.CustodioPathPoint(i);
                    DockBand(from,to,CombatWorld.CustodioRadius,haul,slot,true);
                    from=to;
                    slot+=12;
                }
            }
        }

        void DockBand(V a,V b,float halfWidth,Color color,int slot,bool arrows)
        {
            V direction=(b-a).normalized, edge=V.Perpendicular(direction)*halfWidth;
            bool emphasis=arrows && FoundryExpeditionReview.RenacerR20Selected;
            float width=emphasis?.092f:.046f;
            PaintRenacerLine(dockMarks,slot,a+edge,b+edge,color,width);
            PaintRenacerLine(dockMarks,slot+1,a-edge,b-edge,color,width);
            PaintRenacerLine(dockMarks,slot+2,a-edge,a+edge,color,width);
            PaintRenacerLine(dockMarks,slot+3,b-edge,b+edge,color,width);
            for(int i=0;i<4;i++)
            {
                V at=V.Lerp(a,b,(i+1)*.2f);
                V lead=at+direction*(emphasis?.40f:.24f);
                float span=emphasis?.77f:.58f;
                PaintRenacerLine(dockMarks,slot+4+i,at+edge*span,lead,color,width);
                if(arrows) PaintRenacerLine(dockMarks,slot+8+i,at-edge*span,lead,color,width);
            }
        }

        void DrawCustodioHUD(float width)
        {
            var world=host.Session.Combat;
            var boss=world.Custodio;
            if (boss==null || !boss.Alive || world.Defeated) return;
            float x=width*.5f-176;
            DrawFieldPlate(new Rect(x,96,352,55),FieldCopper);
            GUI.Label(new Rect(x+14,99,325,23),"Custodio de la baliza · "+(world.CustodioSecondPhase?"II":"I"),small);
            var old=GUI.color;
            GUI.color=new Color(.32f,.30f,.25f);
            GUI.DrawTexture(new Rect(x+14,128,324,6),Texture2D.whiteTexture);
            GUI.color=world.CustodioSecondPhase?DockMint:DockGold;
            GUI.DrawTexture(new Rect(x+14,128,324*boss.Health/CombatWorld.CustodioIntegrity,6),Texture2D.whiteTexture);
            GUI.color=old;
        }
    }
}
