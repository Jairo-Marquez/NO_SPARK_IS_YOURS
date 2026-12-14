using System;
using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        internal const string VigiliaArtPath="NoSpark/Renacimiento/RenacerR24/";
        const string VigiliaGlow="NoSpark/Renacimiento/Art/Menu/spark_glow";
        static readonly Color vigiliaGold=new(.99f,.76f,.36f);
        static readonly Color vigiliaCopper=new(.34f,.87f,.74f);
        readonly List<(Connection edge,SpriteRenderer flag)> vigiliaDoors=new();
        readonly List<(Combatant actor,SpriteRenderer body,SpriteRenderer[] signal,SpriteRenderer[] leaves)> vigiliaActors=new();
        readonly List<(SpriteRenderer glow,float phase)> vigiliaLamps=new();
        readonly SpriteRenderer[] vigiliaMirrors=new SpriteRenderer[2], vigiliaTestLights=new SpriteRenderer[4],
            vigiliaAnchors=new SpriteRenderer[2], vigiliaDiscs=new SpriteRenderer[12];
        SpriteRenderer vigiliaSiraInk;
        Sprite vigiliaSiraOriginal;
        float vigiliaSiraGesture;
        string vigiliaNotice;
        float vigiliaNoticeLeft;

        SpriteRenderer VigiliaImage(string name,string asset,V at,V size,int order)=>Image(name,VigiliaArtPath+asset,at,size,order);

        void BuildVigiliaArt()
        {
            vigiliaDoors.Clear();vigiliaActors.Clear();vigiliaLamps.Clear();
            Array.Clear(vigiliaMirrors,0,2);Array.Clear(vigiliaAnchors,0,2);Array.Clear(vigiliaTestLights,0,4);
            Array.Clear(vigiliaDiscs,0,vigiliaDiscs.Length);
            vigiliaSiraInk=null;
            vigiliaSiraOriginal=null;
            vigiliaSiraGesture=0;
            vigiliaNoticeLeft=0;
            var s=host.Session;
            if(!s.VigiliaEdition)return;
            string room=s.State.Temporary.Space;
            if(room==WorldGraph.Delivery&&s.State.VigiliaRecordRead)
            {
                VigiliaImage("Copia del registro para Sira","registro",GameSession.VigiliaSira+new V(.28f,.37f),new V(2.16f,1.07f),10);
                vigiliaSiraInk=VigiliaImage("Insignia del Atrio de las Dos Torres","mapa",GameSession.VigiliaSira+new V(.42f,.46f),new V(1.21f,.76f),12);
                vigiliaSiraInk.enabled=s.State.VigiliaMapMarked;
                var gate=Array.Find(s.Connections,e=>e.From==room&&e.To==WorldGraph.VigiliaExit);
                if(gate!=null)VigiliaImage("Dintel del paso a Vigilia","dintel",gate.Door+new V(0,.25f),new V(1.92f,1.20f),10);
            }
            if(room==WorldGraph.PathsGlass&&s.State.PathsSecretRead)
                VigiliaImage("Calco del paso de Ceniza","mapa",new V(9.75f,.6f),new V(1.4f,1.05f),10);
            if(room==WorldGraph.PathsOverlook&&s.State.PathsMainClear)
                VigiliaImage("Marca de la escalera de guardia","dintel",new V(1,4.10f),new V(1.46f,1.04f),10);
            if(!s.InVigilia)return;

            floorSurface.enabled=false;
            bool inside=WorldGraph.VigiliaInterior(room), archival=room==WorldGraph.VigiliaRest||room==WorldGraph.VigiliaSide||room==WorldGraph.VigiliaExit;
            var footprint=s.Combat.Footprint;
            V center=RoomFootprints.Center(footprint.Bounds),size=RoomFootprints.Size(footprint.Bounds);
            var ambience=VigiliaImage("Profundidad pictórica de Vigilia",archival?"archivo":inside?"interior":"exterior",
                center+new V(0,.65f),new V(size.x+14,size.y+13),-44);
            ambience.color=room switch
            {
                WorldGraph.VigiliaAsh=>new Color(.78f,.80f,.83f),
                WorldGraph.VigiliaBoss=>new Color(.79f,.83f,.89f),
                WorldGraph.VigiliaRest=>new Color(1,.91f,.81f),
                _=>Color.white
            };
            int index=0;
            foreach(var tile in footprint.Floors)
            {
                var surface=AddPathsFloor(room,inside?"solera":"losa",index++,tile,footprint.Bounds,VigiliaArtPath);
                surface.color=archival?new Color(1,.94f,.83f,.43f):inside?new Color(.94f,.94f,.93f,.47f):new Color(1,.98f,.93f,.37f);
            }
            int edgeNumber=0;
            foreach(var edge in footprint.Perimeter)
            {
                V point=(edge.Start+edge.End)*.5f, axis=edge.End-edge.Start;
                var border=VigiliaImage("Borde de arenisca","liston",point,new V(axis.magnitude,.46f),-9);
                border.transform.rotation=Quaternion.Euler(0,0,Angle(axis));
                border.color=inside?new Color(.63f,.70f,.74f):new Color(.80f,.79f,.73f);
                V p=point+edge.Inward*.67f;
                if(axis.magnitude<3.85f||Array.Exists(s.Connections,door=>door.From==room&&V.Distance(door.Door,p)<2.1f))continue;
                bool lamp=edgeNumber%2==0;
                VigiliaImage(lamp?"Pieza de guardia":"Marca del umbral",inside?lamp?"lampara":"registro":lamp?"hierba":"dintel",
                    p,new V(lamp?1.38f:1.83f,lamp?1.10f:.94f),2);
                if(lamp&&inside)
                {
                    var light=Image("Luz de la lámpara",VigiliaGlow,p,new V(4.7f,2.65f),-5);
                    vigiliaLamps.Add((light,edgeNumber*.91f));
                }
                edgeNumber++;
            }

            foreach(var connection in s.Connections)
            {
                if(connection.From!=room)continue;
                V inward=WorldGraph.DoorInward(connection);
                var portal=VigiliaImage("Dintel hacia "+s.SpaceLabel(connection.To),"dintel",connection.Door,
                    new V(2.08f,1.42f),8);
                if(inward.x!=0)portal.transform.rotation=Quaternion.Euler(0,0,90);
                var flag=VigiliaImage("Tira del paso","mapa",connection.Door+inward*.68f,new V(.72f,.49f),10);
                vigiliaDoors.Add((connection,flag));
            }
            foreach(var box in WorldGraph.VigiliaObstacles(room))
                VigiliaImage("Pila de contrapeso","piedra",RoomFootprints.Center(box),RoomFootprints.Size(box),8);

            switch(room)
            {
                case WorldGraph.VigiliaAtrium:
                    VigiliaImage("Dintel con muescas enfrentadas","dintel",GameSession.VigiliaTally+new V(0,.62f),new V(4.1f,1.9f),8);
                    VigiliaImage("Marcas de cierre y de paso","mapa",GameSession.VigiliaTally,new V(1.02f,.67f),10);
                    break;
                case WorldGraph.VigiliaRest:
                    VigiliaImage("Banco de los turnos","banco",GameSession.VigiliaRestPoint+new V(.25f,.46f),new V(3,1.26f),8);
                    break;
                case WorldGraph.VigiliaSide:
                    VigiliaImage("Cajón de turnos","registro",GameSession.VigiliaCopies+new V(.13f,.5f),new V(2.30f,1.50f),8);
                    break;
                case WorldGraph.VigiliaExit:
                    VigiliaImage("Registro preservado","registro",GameSession.VigiliaRecord+new V(.13f,.59f),new V(3.3f,1.77f),8);
                    VigiliaImage("Vista hacia las dos torres","dintel",new V(0,4.38f),new V(3.0f,1.61f),7);
                    break;
            }
            if(WorldGraph.VigiliaHasMirrors(room))
            {
                for(int i=0;i<2;i++)
                {
                    V at=WorldGraph.VigiliaLamp(i);
                    VigiliaImage("Lámpara de orientación","lampara",at,new V(1,.91f),8);
                    vigiliaMirrors[i]=VigiliaImage("Cara rotatoria de cobre","placa",WorldGraph.VigiliaMirrorCenter(i),
                        new V(WorldGraph.VigiliaMirrorSize.x,.38f),9);
                    vigiliaTestLights[i*2]=Image("Línea de orientación",null,V.zero,new V(1,1),5);
                    vigiliaTestLights[i*2+1]=Image("Respuesta del deflector",null,V.zero,new V(1,1),5);
                    if(room==WorldGraph.VigiliaBoss)
                    {
                        vigiliaAnchors[i]=VigiliaImage("Anclaje de la Bisagra","anclaje",WorldGraph.VigiliaAnchor(i),new V(1.26f,1.45f),10);
                        VigiliaImage("Alcayata de la puerta","anclaje",s.Combat.VigiliaWireOrigin(i),new V(1.05f,1.26f),8);
                    }
                }
            }

            if(!s.Calm)
                for(int i=0;i<vigiliaDiscs.Length;i++)
                {
                    vigiliaDiscs[i]=VigiliaImage("Disco proyectado","disco",V.zero,new V(.46f,.46f),17);
                    vigiliaDiscs[i].enabled=false;
                }
            foreach(var actor in s.Combat.Enemies)
            {
                if(!CombatWorld.IsVigiliaEnemy(actor.Role))continue;
                string key=actor.Role switch {EnemyRole.BlindHinge=>"bisagra",EnemyRole.Broncista=>"broncista",
                    EnemyRole.Cimbra=>"cimbra",_=>"rasante"};
                bool boss=actor==s.Combat.VigiliaHinge;
                var body=VigiliaImage("Silueta de "+key,key,actor.Position,boss?new V(3.65f,2.88f):new V(1.62f,1.55f),14);
                var signal=new SpriteRenderer[28];
                for(int i=0;i<signal.Length;i++)
                {
                    signal[i]=Image("Señal de trayectoria",null,V.zero,new V(1,1),9);
                    signal[i].enabled=false;
                }
                var leaves=new SpriteRenderer[boss?2:0];
                for(int i=0;i<leaves.Length;i++)
                    leaves[i]=VigiliaImage("Hoja de cobre articulada","placa",actor.Position,new V(1.47f,.41f),15);
                vigiliaActors.Add((actor,body,signal,leaves));
            }
            TickVigiliaArt(0);
        }

        static float Angle(V direction)=>Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg;

        void VigiliaFactArt(Fact fact)
        {
            if(fact.Kind=="vigilia.cinematic")
            {
                BeginVigiliaCut();
                return;
            }
            vigiliaNotice=fact.Kind switch
            {
                "vigilia.talk"=>fact.Detail,
                "vigilia.lamp"=>fact.Amount>0?"El deflector apunta al anclaje.": "El deflector desvía hacia el paso central.",
                "vigilia.chalk"=>"Una muesca registra el paso. Dos, el cierre. Corresponden a la misma hora.",
                "vigilia.anchor"=>"El disco cortó el anclaje "+fact.Detail+".",
                "vigilia.rest"=>"Miga descansa donde esperaban los relevos.",
                "vigilia.copies"=>"Los turnos prueban que tres calles compartieron la guardia.",
                "vigilia.sira"=>"Sira incorpora el Atrio de las Dos Torres al mapa de Trama.",
                _=>vigiliaNotice
            };
            if(fact.Kind=="vigilia.sira"&&archiveSira&&!ReviewProfiles.ReducedMotion)
            {
                vigiliaSiraOriginal=archiveSira.sprite;
                vigiliaSiraGesture=2.25f;
            }
            if(fact.Kind is "vigilia.talk" or "vigilia.lamp" or "vigilia.chalk" or "vigilia.anchor" or "vigilia.rest" or "vigilia.copies" or "vigilia.sira")
                vigiliaNoticeLeft=6.4f;
        }

        void TickVigiliaArt(float dt)
        {
            var session=host.Session;
            if(!session.VigiliaEdition)return;
            vigiliaNoticeLeft=Mathf.Max(0,vigiliaNoticeLeft-dt);
            if(vigiliaSiraInk)
            {
                vigiliaSiraInk.enabled=session.State.VigiliaMapMarked;
                if(vigiliaSiraInk.enabled)vigiliaSiraInk.transform.rotation=Quaternion.Euler(0,0,
                    ReviewProfiles.ReducedMotion?0:Mathf.Sin(clock*2.0f)*2);
            }
            if(vigiliaSiraGesture>0&&archiveSira)
            {
                vigiliaSiraGesture=Mathf.Max(0,vigiliaSiraGesture-dt);
                Sprite pose=vigiliaSiraGesture<=0||ReviewProfiles.ReducedMotion?vigiliaSiraOriginal:
                    EvolutionSira(vigiliaSiraGesture>1.55f?1:2);
                if(archiveSira.sprite!=pose)
                {
                    archiveSira.sprite=pose;
                    Fit(archiveSira,new V(1.18f,1.18f));
                }
            }
            if(!session.InVigilia)return;
            var world=session.Combat;
            bool lowMotion=ReviewProfiles.ReducedMotion;
            foreach(var (edge,flag) in vigiliaDoors)
                flag.color=WorldDoorLit(session,edge)?new Color(.81f,.95f,.73f):new Color(.67f,.44f,.36f);
            foreach(var (glow,phase) in vigiliaLamps)
                glow.color=new Color(1,.69f,.32f,lowMotion?.22f:.22f+.035f*Mathf.Sin(clock*2.4f+phase));
            for(int i=0;i<2;i++)
            {
                if(!vigiliaMirrors[i])continue;
                bool aimed=world.VigiliaMirrorAimed(i);
                V axis=WorldGraph.VigiliaMirrorAxis(i,aimed);
                vigiliaMirrors[i].transform.rotation=Quaternion.Euler(0,0,Angle(axis));
                vigiliaMirrors[i].color=aimed?vigiliaCopper:vigiliaGold;
                if(vigiliaAnchors[i])
                    vigiliaAnchors[i].color=world.VigiliaAnchorIntact(i)?vigiliaGold:new Color(.38f,.54f,.52f);
                var beam=vigiliaTestLights[i*2];
                var reply=vigiliaTestLights[i*2+1];
                beam.enabled=reply.enabled=session.State.Temporary.Space==WorldGraph.VigiliaBench;
                if(beam.enabled)
                {
                    V center=WorldGraph.VigiliaMirrorCenter(i), origin=WorldGraph.VigiliaBossOrigin;
                    V normal=V.Perpendicular(axis),incoming=(center-origin).normalized;
                    V outward=incoming-normal*(2*V.Dot(incoming,normal));
                    PlaceSignalLine(beam,origin,center,.048f);
                    PlaceSignalLine(reply,center,center+outward*4.25f,.058f);
                    beam.color=new Color(.95f,.68f,.31f,.45f);
                    reply.color=aimed?vigiliaCopper:vigiliaGold;
                }
            }
            int visibleDiscs=0;
            foreach(var shot in world.Projectiles)
            {
                if(!shot.Active||!shot.VigiliaDisc||visibleDiscs>=vigiliaDiscs.Length||!vigiliaDiscs[visibleDiscs])continue;
                var sr=vigiliaDiscs[visibleDiscs++];
                sr.enabled=true;
                sr.transform.position=UnityPhysics.ToUnity(shot.Position);
                sr.transform.rotation=Quaternion.Euler(0,0,lowMotion?Angle(shot.Direction):clock*255f+visibleDiscs*19);
                sr.color=shot.Deflected?vigiliaCopper:vigiliaGold;
            }
            for(int i=visibleDiscs;i<vigiliaDiscs.Length;i++)if(vigiliaDiscs[i])vigiliaDiscs[i].enabled=false;
            foreach(var (actor,body,lines,leaves) in vigiliaActors)
            {
                foreach(var line in lines) line.enabled=false;
                body.enabled=actor.Alive;
                foreach(var leaf in leaves)leaf.enabled=actor.Alive;
                if(!actor.Alive)continue;
                bool boss=actor==world.VigiliaHinge,warning=actor.AttackState==1;
                float tremor=lowMotion?0:Mathf.Sin(actor.Clock*(warning?9:2.7f));
                body.transform.position=UnityPhysics.ToUnity(actor.Position+(warning&&!boss ? -actor.Aim*.12f : V.zero)+new V(0,.07f*tremor));
                body.flipX=!boss&&actor.Aim.x>.10f;
                body.transform.rotation=Quaternion.Euler(0,0,tremor*(warning?4:1.6f)+(warning&&!boss?actor.Aim.x*11:0));
                float damage=hit.TryGetValue(actor.Id,out float hitTime)?hitTime:0;
                hit[actor.Id]=Mathf.Max(0,damage-dt);
                body.color=damage>0?new Color(1,.69f,.61f):Color.white;
                for(int i=0;i<leaves.Length;i++)
                {
                    int side=i==0?-1:1;
                    bool taut=world.VigiliaWire==i;
                    leaves[i].transform.position=UnityPhysics.ToUnity(actor.Position+new V(side*1.04f,.68f+.18f*tremor));
                    leaves[i].transform.rotation=Quaternion.Euler(0,0,side*(taut?54:warning?30:13)+tremor*4);
                    leaves[i].color=taut?vigiliaGold:world.VigiliaAnchorIntact(i)?Color.white:vigiliaCopper;
                }
                if(warning && (boss || actor.Role==EnemyRole.Broncista))
                {
                    V destination=world.VigiliaRayEnd(actor.Position,actor.Aim,CombatWorld.VigiliaDiscRange);
                    PaintRenacerLine(lines,0,actor.Position,destination,ReviewProfiles.HighContrast?Color.white:vigiliaGold,.095f);
                    V brace=V.Perpendicular(actor.Aim)*.21f;
                    for(int i=1;i<=4;i++)
                    {
                        V p=V.Lerp(actor.Position,destination,i*.18f);
                        PaintRenacerLine(lines,i,p+brace,p+actor.Aim*.21f, vigiliaGold,.061f);
                    }
                }
                if(boss&&world.VigiliaWire>=0&&actor.AttackState is 4 or 5)
                {
                    V a=world.VigiliaWireOrigin(world.VigiliaWire),b=world.VigiliaWireEnd(a,world.VigiliaWire);
                    V side=V.Perpendicular((b-a).normalized)*CombatWorld.VigiliaWireHalfWidth;
                    Color c=ReviewProfiles.HighContrast?Color.white:actor.AttackState==5?vigiliaGold:new Color(.95f,.50f,.39f);
                    PaintRenacerLine(lines,7,a+side,b+side,c,.105f);
                    PaintRenacerLine(lines,8,a-side,b-side,c,.105f);
                    for(int i=1;i<=3;i++)
                    {
                        V p=V.Lerp(a,b,i*.25f);
                        PaintRenacerLine(lines,8+i,p-side,p+side,c,.067f);
                    }
                }
            }
        }

        void DrawVigiliaHud(float width,float height)
        {
            if(!host.Session.VigiliaEdition||host.Session.Paused||map||bank)return;
            var boss=host.Session.Combat.VigiliaHinge;
            if(boss?.Alive==true)
            {
                float x=width*.5f-153;
                Panel(new Rect(x,98,306,49));
                GUI.Label(new Rect(x+12,101,278,24),"La Bisagra Ciega",small);
                Bar(new Rect(x+12,128,282,7),boss.Health/CombatWorld.VigiliaBossIntegrity,Warm);
            }
            if(vigiliaNoticeLeft>0)
            {
                Panel(new Rect(40,height-181,width-80,62));
                GUI.Label(new Rect(54,height-173,width-108,47),vigiliaNotice,text);
            }
        }
    }
}
