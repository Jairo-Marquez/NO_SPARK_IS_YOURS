using System;
using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        readonly List<SpriteRenderer> finalHidden=new List<SpriteRenderer>();SpriteRenderer finalGuardian,finalRegulator,finalLocalJun,finalLocalSira;
        SpriteRenderer FinalImage(string id,V p,V size,int order)=>Image("LATIDO · "+id,"NoSpark/Renacimiento/Final/"+id,p,size,order);
        void BuildFinalArt(){
            finalHidden.Clear();finalGuardian=finalRegulator=finalLocalJun=finalLocalSira=null;var s=host.Session;
            if(!s.FinalCampaign||!WorldGraph.FinalSpace(s.State.Temporary.Space))return;
            foreach(var r in root.GetComponentsInChildren<SpriteRenderer>()){
                string n=r.name;
                if(n.StartsWith("Pieza de cobre ·",StringComparison.Ordinal)||n.StartsWith("V07 · horno",StringComparison.Ordinal)||n=="V07 · conducción térmica"||n=="Conducción de aire"||n=="Luminaria"||n=="Luz cálida"||n=="Tela del Lavadero")finalHidden.Add(r);
            }
            foreach(var r in tramaDecor)if(r!=tramaFactMark&&r!=tramaNeedleMark)finalHidden.Add(r);foreach(var r in circuitPipes)finalHidden.Add(r);
            floorSurface.sprite=Asset("NoSpark/Renacimiento/Final/floor");Fit(floorSurface,new V(26,14));floorSurface.color=Color.white;
            foreach(var b in s.Combat.Room.Solids)FinalImage("buttress",new V((b.xMin+b.xMax)*.5f,(b.yMin+b.yMax)*.5f),new V(b.xMax-b.xMin,b.yMax-b.yMin),4);
            for(int i=0;i<5;i++){
                var v=Image("LATIDO · trama vertical",null,new V(-8+i*4,5.6f),new V(.07f,1.8f),2);v.color=Copper;
                FinalImage("regulator",new V(-8+i*4,6),new V(.8f,.8f),3);
            }
            string space=s.State.Temporary.Space;
            if(space!=WorldGraph.FinalQuiet){
                FinalImage("regulator",GameSession.FinalConsole,new V(1.2f,1.2f),9);
                if(space==WorldGraph.FinalLoom)FinalImage("loom",new V(0,3.2f),new V(6,5),6);
                if(space==WorldGraph.FinalThreshold)FinalImage("loom",new V(7,3.9f),new V(3,2.5f),3);
                if(space==WorldGraph.FinalRegulators){for(int i=0;i<4;i++)FinalImage("regulator",new V(-6+i*4,3.4f),new V(1.5f,1.5f),6);finalLocalJun=Image("LATIDO · Jun en estación segura",null,GameSession.FinalConsole+new V(1,0),new V(1,1),10);finalLocalJun.sprite=ActorSprite("jun",0,0);Fit(finalLocalJun,new V(1.25f,1.25f));}
                if(space==WorldGraph.FinalLoom){finalLocalSira=Image("LATIDO · Sira certifica localmente",null,GameSession.FinalConsole+new V(1,0),new V(1,1),10);var t=Resources.Load<Texture2D>("NoSpark/Renacimiento/Ecos/sira");var sp=Sprite.Create(t,new Rect(0,0,724,724),new Vector2(.5f,.5f),32);transient.Add(sp);finalLocalSira.sprite=sp;Fit(finalLocalSira,new V(1.4f,1.4f));}
            }else{
                finalGuardian=FinalImage("quietud_closed",new V(6,0),new V(3.4f,3.4f),11);
                finalRegulator=FinalImage("regulator",GameSession.FinalRegulatorPosition,new V(1.2f,1.2f),9);
                foreach(var e in s.Combat.Enemies)if(enemies.TryGetValue(e.Id,out var r))finalHidden.Add(r);
            }
            TickFinalArt();
        }
        void TickFinalArt(){
            var s=host.Session;if(!s.FinalCampaign)return;
            foreach(var r in finalHidden)if(r)r.enabled=false;
            if(finalGuardian){var e=s.Combat.Enemies.Find(a=>a.Role==EnemyRole.Quietud);string id=e==null||!e.Alive?"quietud_rest":e.AttackState==3?"quietud_open":e.AttackState==1?"quietud_warning":"quietud_closed";finalGuardian.sprite=Asset("NoSpark/Renacimiento/Final/"+id);Fit(finalGuardian,new V(3.4f,3.4f));}
            if(finalRegulator)finalRegulator.color=s.State.FinalRestored?Cyan:WorldGraph.Has(s.State.Restorations,WorldGraph.FinalReleased)?Warm:Color.white;
            if(s.FinalSitting&&body){body.transform.localRotation=Quaternion.Euler(0,0,-8);body.transform.position=UnityPhysics.ToUnity(s.Combat.Player.Position+new V(0,-.12f));}
        }
        static string MiniSymbol(GameSession s,string id)=>id==s.State.Temporary.Space?"◆":id==WorldGraph.Canal?"Canal":ExplorationMapView.Visited(s,id)?"●":"□";
        static string MinimapKind(Connection edge)=>WorldGraph.TransitionKind(edge)=="escalera"?"E":WorldGraph.TransitionKind(edge)=="giro"?"G":WorldGraph.TransitionKind(edge)=="atajo"?"A":"P";
        static string ExpeditionMinimapExit(string id)
        {
            if (id == StableIds.Beyond) return "Galería";
            if (id == WorldGraph.Regulator) return "Ventil.";
            if (id == WorldGraph.FoundryMain) return "Campana";
            return null;
        }
        void DrawFinalMinimap(float w,float y=126){
            var s=host.Session;if(!s.FinalCampaign&&!s.FoundryExpedition)return;
            if(s.ArchiveRun){if(FoundryExpeditionReview.RoomPlanSelected)DrawRoomPlanMini(s,w,y);else DrawCompactMinimap(s,w,y);return;}
            float x=w-245;float legendHeight=Mathf.Max(23,small.CalcHeight(new GUIContent("◆ M · ● vista · □ pendiente"),219));float headingHeight=Mathf.Max(23,small.CalcHeight(new GUIContent("Salidas locales · esquema"),219));Panel(new Rect(x,y,233,headingHeight+123+legendHeight+8));FinalLabel(new Rect(x+7,y+3,219,headingHeight),"Salidas locales · esquema");
            var center=new Vector2(x+116,y+headingHeight+62);var current=new Rect(center.x-27,center.y-15,54,30);var nodes=new List<Tuple<Connection,Rect>>();
            foreach(var e in s.Connections){if(e.From!=s.State.Temporary.Space||ExplorationMapView.Hidden(e,s)||!ExplorationMapView.Known(s,e.To))continue;
                float dx=e.Door.x,dy=e.Door.y;bool horizontal=dy==0;var offset=horizontal?new Vector2(Mathf.Sign(dx)*77,0):new Vector2(Mathf.Clamp(dx*10,-77,77),-Mathf.Sign(dy)*39);
                var p=center+offset;var r=new Rect(p.x-25,p.y-14,50,28);nodes.Add(Tuple.Create(e,r));bool open=NavigationDoorOpen(s,e);NavigationLine(center,p,open?Cyan:Warm,!open);
            }
              var namedExit = new GUIStyle(small) { fontSize = 11, alignment = TextAnchor.MiddleCenter, wordWrap = false };
              foreach(var node in nodes){var e=node.Item1;var r=node.Item2;var prev=GUI.color;GUI.color=ExplorationMapView.Visited(s,e.To)?new Color(.48f,.55f,.53f):new Color(.18f,.23f,.25f);GUI.DrawTexture(r,Texture2D.whiteTexture);if(!ExplorationMapView.Visited(s,e.To)){GUI.color=new Color(.65f,.7f,.7f);GUI.DrawTexture(new Rect(r.x,r.y,r.width,1),Texture2D.whiteTexture);GUI.DrawTexture(new Rect(r.x,r.yMax-1,r.width,1),Texture2D.whiteTexture);GUI.DrawTexture(new Rect(r.x,r.y,1,r.height),Texture2D.whiteTexture);GUI.DrawTexture(new Rect(r.xMax-1,r.y,1,r.height),Texture2D.whiteTexture);}GUI.color=prev;
                string name = s.FoundryExpedition ? ExpeditionMinimapExit(e.To) : null;
                string label=(name ?? MiniSymbol(s,e.To))+(NavigationDoorOpen(s,e)?"":"×");GUI.Label(r,label,name == null ? small : namedExit);
            }
            Bar(current,1,Cyan);var color=GUI.color;GUI.color=Color.black;GUI.Label(current,"◆ M",small);GUI.color=color;
            FinalLabel(new Rect(x+7,y+headingHeight+123,219,legendHeight),"◆ M · ● vista · □ pendiente");
        }

        void DrawCompactMinimap(GameSession session,float width,float top)
        {
            float x=width-168;
            float alpha=ReviewProfiles.HighContrast?.72f:.27f;
            ExpeditionMapFill(new Rect(x,top,152,116),new Color(.025f,.045f,.055f,alpha));
            var center=new Vector2(x+76,top+59);
            var layout=new List<(Connection edge,Vector2 center)>();
            foreach(var edge in session.Connections)
            {
                if(edge.From!=session.State.Temporary.Space||ExplorationMapView.Hidden(edge,session))continue;
                var offset=edge.Door.y==0?new Vector2(Mathf.Sign(edge.Door.x)*49,0):
                    new Vector2(Mathf.Clamp(edge.Door.x*5.4f,-47,47),-Mathf.Sign(edge.Door.y)*35);
                Vector2 end=center+offset;
                layout.Add((edge,end));
                bool open=NavigationDoorOpen(session,edge);
                NavigationLine(center,end,open?Cyan:Warm,!open||WorldGraph.TransitionKind(edge)=="atajo");
            }
            var style=new GUIStyle(small){fontSize=11,alignment=TextAnchor.MiddleCenter,wordWrap=false};
            style.normal.textColor=new Color(1,.98f,.88f);
            foreach(var (edge,end) in layout)
            {
                bool open=NavigationDoorOpen(session,edge);
                var box=new Rect(end.x-21,end.y-9,42,18);
                ExpeditionMapFill(box,new Color(.048f,.10f,.12f,.53f));
                ExpeditionMapFrame(box,open?new Color(.36f,.71f,.68f,.66f):new Color(.93f,.57f,.34f,.73f),1);
                string label=edge.To==WorldGraph.Grafts?"Inj.":edge.To==StableIds.Bank?"Patio":
                    edge.To==StableIds.Encounter?"Ent.":edge.To==StableIds.Beyond?"Gal.":
                    edge.To==WorldGraph.Passage?"Paso":edge.To==WorldGraph.FirstDeliveryHall?"Rep.":
                    edge.To==WorldGraph.FirstDeliveryAntechamber?"Telar":WorldGraph.ArchiveRoom(edge.To)?"Fichas":
                    edge.To==WorldGraph.Delivery?"Jun":edge.To==WorldGraph.Canal?"Canal":ExpeditionMinimapExit(edge.To)??MiniSymbol(session,edge.To);
                GUI.Label(box,MinimapKind(edge)+" "+label+(open?"":"×"),style);
            }
            var current=new Rect(center.x-15,center.y-9,30,18);
            ExpeditionMapFill(current,new Color(.10f,.32f,.35f,.77f));
            ExpeditionMapFrame(current,Cyan,1);
            GUI.Label(current,"M",style);
        }
    }
}
