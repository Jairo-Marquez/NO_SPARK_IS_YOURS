using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        internal const string WindArtPath="NoSpark/Renacimiento/RenacerR21/";
        const string SoftLight="NoSpark/Renacimiento/Art/Menu/spark_glow";
        readonly List<(SpriteRenderer sprite,V size,float stagger)> windCloth=new();
        readonly List<(Combatant actor,SpriteRenderer body,SpriteRenderer sail,SpriteRenderer[] lines)> windActors=new();
        SpriteRenderer windLua,windNilo,windSupply,windControl;
        string windNotice;
        float windNoticeLeft;

        void BuildWindArt()
        {
            windCloth.Clear();
            windActors.Clear();
            windLua=windNilo=windSupply=windControl=null;
            windNotice=null;
            windNoticeLeft=0;
            var session=host.Session;
            if (!session.WindEdition) return;
            var room=session.State.Temporary.Space;
            if (room==WorldGraph.Delivery && session.ArchiveCampaignCompleted && session.State.RescueGift)
            {
                var pennant=Image("Paño hacia el Alto",WindArtPath+"pano",new V(1.7f,-4.76f),new V(1.9f,.70f),11);
                pennant.color=new Color(.95f,.88f,.69f);
            }
            if (!session.InWindRegion) return;

            var footprint=session.Combat.Footprint;
            bool outside=room==WorldGraph.WindEscarpment||room==WorldGraph.WindCourt||room==WorldGraph.WindLookout;
            var center=RoomFootprints.Center(footprint.Bounds);
            var size=RoomFootprints.Size(footprint.Bounds);
            floorSurface.enabled=false;
            var backdrop=Image("Silencio de la ladera",WindArtPath+"ladera",center,new V(size.x+12,size.y+9),-40);
            backdrop.color=outside?new Color(.80f,.77f,.80f):new Color(.46f,.42f,.60f,.70f);
            foreach(var floor in footprint.Floors)
            {
                var ground=Image("Superficie del Alto",WindArtPath+(outside?"caliza":"tarima"),
                    RoomFootprints.Center(floor),RoomFootprints.Size(floor),-19);
                ground.color=outside?new Color(.85f,.87f,.87f):new Color(.89f,.86f,.89f);
            }
            foreach(var border in footprint.Perimeter)
            {
                V middle=(border.Start+border.End)*.5f;
                var rim=Image("Borde de terraza",null,middle,new V(V.Distance(border.Start,border.End),.16f),-10);
                PlaceSignalLine(rim,border.Start,border.End,.16f);
                rim.color=outside?new Color(.71f,.58f,.46f):new Color(.58f,.49f,.47f);
                var sceneShadow=Image("Sombra al pie del muro",SoftLight,middle+border.Inward*.29f,
                    new V(V.Distance(border.Start,border.End),.79f),-13);
                V direction=border.End-border.Start;
                sceneShadow.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);
                sceneShadow.color=new Color(.13f,.10f,.16f,.48f);
                if (outside && V.Distance(border.Start,border.End)>3.65f)
                {
                    var spot=middle+border.Inward*.61f;
                    if (System.Array.Exists(session.Connections,e=>e.From==room&&V.Distance(e.Door,spot)<2.05f))
                        continue;
                    var grass=Image("Espartillo de la ladera",WindArtPath+"hierbas",spot,new V(1.65f,1.39f),3);
                    grass.flipX=direction.x<0;
                }
            }
            int lampIndex=0;
            foreach(var border in footprint.Perimeter)
            {
                if (border.Start.y!=border.End.y || V.Distance(border.Start,border.End)<5.5f) continue;
                var spot=V.Lerp(border.Start,border.End,.31f)+border.Inward*.63f;
                var warm=Image("Luz rasante entre paños",SoftLight,spot,new V(5.65f,3.45f),-11);
                warm.color=lampIndex++%2==0?new Color(.99f,.74f,.46f,.27f):new Color(.51f,.73f,.84f,.24f);
                AddWindCloth(spot,new V(1.50f,.53f),lampIndex*.74f);
            }
            foreach(var edge in session.Connections)
            {
                if (edge.From!=room) continue;
                V inward=WorldGraph.DoorInward(edge);
                V side=V.Perpendicular(inward);
                V at=edge.Threshold+inward*.39f;
                var gate=Image("Travesaño de umbral",WindArtPath+"bastidor",at,new V(1.92f,.77f),4);
                gate.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(side.y,side.x)*Mathf.Rad2Deg);
                gate.color=session.RouteOpen(edge)?Color.white:new Color(.53f,.49f,.55f);
            }

            int solidIndex=0;
            foreach(var solid in WorldGraph.WindObstacles(room))
            {
                var spot=RoomFootprints.Center(solid);
                var extent=RoomFootprints.Size(solid);
                var contact=Image("Sombra del bastidor",SoftLight,spot+new V(0,-.13f),extent+new V(.7f,.58f),4);
                contact.color=new Color(.12f,.09f,.14f,.73f);
                var clothFrame=Image("Bastidor transversal",WindArtPath+"bastidor",spot,extent,7);
                clothFrame.color=solidIndex++%2==0?Color.white:new Color(.79f,.89f,.96f);
            }

            switch(room)
            {
                case WorldGraph.WindCourt:
                    windLua=WindPerson("Lúa",GameSession.WindLua,"lua");
                    windNilo=WindPerson("Nilo",GameSession.WindNilo,"nilo");
                    Image("Mesa de costura",WindArtPath+"bastidor",GameSession.WindLua+new V(-.15f,-.62f),new V(2.5f,1.01f),10);
                    AddWindCloth(new V(-1.5f,2.4f),new V(3.72f,1.25f),1.4f);
                    AddWindCloth(new V(4.3f,-3.18f),new V(2.18f,.72f),2.1f);
                    break;
                case WorldGraph.WindLookout:
                    windSupply=Image("Reserva de abrigo",WindArtPath+"bastidor",GameSession.WindSupply,new V(2.05f,1.35f),8);
                    AddWindCloth(GameSession.WindSupply+new V(-.5f,.38f),new V(1.26f,.46f),.8f);
                    break;
                case WorldGraph.WindPortal:
                    Image("Portal del Telar",WindArtPath+"bastidor",new V(1.4f,3.36f),new V(5.3f,1.02f),8);
                    AddWindCloth(new V(1.9f,3.25f),new V(3.42f,1.05f),.7f);
                    break;
                case WorldGraph.WindCounterweight:
                    windControl=Image("Bastidor de señales",WindArtPath+"bastidor",GameSession.WindControl,new V(2.2f,1.55f),9);
                    AddWindCloth(GameSession.WindControl+new V(-.1f,.88f),new V(3.0f,1.12f),1.3f);
                    break;
            }
            foreach(var actor in session.Combat.Enemies)
            {
                if(!CombatWorld.IsWindEnemy(actor.Role)) continue;
                bool guardian=actor==session.Combat.WindGuardian;
                string art=actor.Role==EnemyRole.Velero?"velero":guardian?"desanudadora":"tirabrida";
                V scale=guardian?new V(3.92f,3.45f):new V(1.72f,1.50f);
                var body=Image(art,WindArtPath+art,actor.Position,scale,14);
                var sail=Image("Paño del mecanismo",WindArtPath+"pano",actor.Position+new V(-.1f,.6f),
                    guardian?new V(2.46f,.86f):new V(.91f,.38f),15);
                var lines=new SpriteRenderer[36];
                for(int i=0;i<lines.Length;i++)
                {
                    lines[i]=Image("Hilo de aviso",null,V.zero,new V(1,1),8+i%2);
                    lines[i].enabled=false;
                }
                windActors.Add((actor,body,sail,lines));
            }
        }

        SpriteRenderer WindPerson(string name,V place,string asset)
        {
            var shadow=Image("Sombra de "+name,SoftLight,place+new V(0,-.27f),new V(1.23f,.56f),8);
            shadow.color=new Color(.11f,.08f,.13f,.81f);
            return Image(name,WindArtPath+asset,place,new V(1.39f,1.5f),12);
        }

        void AddWindCloth(V spot,V size,float stagger)
        {
            var prop=Image("Paño cosido de señal",WindArtPath+"pano",spot,size,5);
            windCloth.Add((prop,size,stagger));
        }

        void WindFact(Fact fact)
        {
            if (fact.Kind=="wind.conversation" || fact.Kind=="wind.restored")
            {
                windNotice=fact.Detail;
                windNoticeLeft=7;
            }
        }

        void TickWindArt(float dt)
        {
            var session=host.Session;
            if (!session.InWindRegion) return;
            if (!session.Paused) windNoticeLeft=Mathf.Max(0,windNoticeLeft-dt);
            bool reduced=ReviewProfiles.ReducedMotion;
            bool restored=session.State.SignalRestored;
            foreach(var (clothSprite,size,shift) in windCloth)
            {
                float flutter=reduced||!restored ? 0 : Mathf.Sin(clock*3.2f+shift);
                Fit(clothSprite,restored?new V(size.x*(1+.07f*flutter),size.y):size*.72f);
                clothSprite.transform.rotation=Quaternion.Euler(0,0,restored?5*flutter:-21f);
                clothSprite.color=restored?new Color(.97f,.99f,1):new Color(.60f,.54f,.57f,.90f);
            }
            if (windLua) windLua.transform.rotation=Quaternion.Euler(0,0,reduced?0:Mathf.Sin(clock*2.5f)*2.4f);
            if (windNilo) windNilo.transform.rotation=Quaternion.Euler(0,0,reduced?0:Mathf.Sin(clock*1.7f)*2.2f);
            if (windSupply) windSupply.color=session.State.LookoutSuppliesUsed?new Color(.48f,.46f,.52f):Color.white;
            if (windControl) windControl.color=restored?new Color(.67f,.98f,.88f):Color.white;
            foreach(var view in windActors)
            {
                var actor=view.actor;
                var world=session.Combat;
                bool guardian=actor==world.WindGuardian;
                view.body.enabled=view.sail.enabled=actor.Alive;
                foreach(var line in view.lines) line.enabled=false;
                if(!actor.Alive) continue;
                float phase=reduced?0:Mathf.Sin(actor.Clock*(actor.AttackState==1?12:3.2f));
                bool open=actor.AttackState==3;
                bool charged=actor.AttackState==1;
                int active=world.ActiveWindLane(actor);
                var position=UnityPhysics.ToUnity(actor.Position);
                view.body.transform.position=position;
                view.body.transform.rotation=Quaternion.Euler(0,0,(charged?actor.Aim.x*9:0)+phase*(charged?4:1.75f));
                view.body.flipX=actor.Aim.x>.16f;
                view.body.color=hit.TryGetValue(actor.Id,out float impact)&&impact>0?new Color(1,.72f,.65f):Color.white;
                if (impact>0) hit[actor.Id]=Mathf.Max(0,impact-dt);
                view.sail.transform.position=position+new Vector2(-.16f,(guardian?.86f:.42f)+(open?-.35f:phase*.10f));
                view.sail.transform.rotation=Quaternion.Euler(0,0,open?-27f:charged?actor.Aim.x*-24f+8*phase:8*phase);
                view.sail.color=open?new Color(.52f,.97f,.85f,.79f):new Color(.95f,.83f,.68f,.91f);
                if(guardian && (charged||active>=0)) PaintWindRays(world,actor,active,view.lines);
                if(open)
                {
                    var p=actor.Position+new V(0,-.48f);
                    PaintRenacerLine(view.lines,0,p+new V(-.72f,0),p+new V(-.32f,.08f),new Color(.55f,1f,.81f),.075f);
                    PaintRenacerLine(view.lines,1,p+new V(.32f,.08f),p+new V(.72f,0),new Color(.55f,1f,.81f),.075f);
                }
            }
        }

        static void PaintWindRays(CombatWorld world,Combatant actor,int active,SpriteRenderer[] lines)
        {
            bool guardian=actor==world.WindGuardian;
            for(int i=0;i<world.WindLaneCount(actor);i++)
            {
                if(active==1&&i==0) continue;
                var (origin,direction)=world.WindRay(actor,i);
                V end=world.WindRayEnd(actor,i);
                Color tint=ReviewProfiles.HighContrast?Color.white:i==1&&guardian?
                    new Color(.67f,.78f,1):new Color(1,.78f,.43f);
                if(active==i)tint=ReviewProfiles.HighContrast?Color.white:new Color(1,.92f,.64f);
                int slot=i*6;
                PaintRenacerLine(lines,slot,origin,end,tint,active==i?.11f:.043f);
                V side=V.Perpendicular(direction)*(guardian?.38f:.17f);
                for(int j=0;j<4;j++)
                {
                    V point=V.Lerp(origin,end,.19f*(j+1));
                    PaintRenacerLine(lines,slot+j+1,point-side,point+side+direction*.24f,tint,.045f);
                }
            }
        }

        void DrawWindHud(float width,float height)
        {
            if (!host.Session.InWindRegion || map || bank || host.Session.Paused) return;
            var boss=host.Session.Combat.WindGuardian;
            if (boss?.Alive==true)
            {
                float x=width*.5f-172;
                Panel(new Rect(x,98,344,51));
                GUI.Label(new Rect(x+13,102,294,24),"Desanudadora"+(host.Session.Combat.WindGuardianSecondPhase?" · dos corrientes":""),small);
                var old=GUI.color;
                GUI.color=new Color(.3f,.25f,.34f);
                GUI.DrawTexture(new Rect(x+13,130,318,6),Texture2D.whiteTexture);
                GUI.color=boss.AttackState==3?Cyan:Warm;
                GUI.DrawTexture(new Rect(x+13,130,318*boss.Health/CombatWorld.WindGuardianIntegrity,6),Texture2D.whiteTexture);
                GUI.color=old;
            }
            if(windNoticeLeft>0)
            {
                Panel(new Rect(40,height-184,width-80,68));
                GUI.Label(new Rect(54,height-178,width-108,57),windNotice,text);
            }
        }
    }
}
