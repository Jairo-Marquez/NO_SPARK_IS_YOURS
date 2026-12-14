using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        internal const string CisternArtPath="NoSpark/Renacimiento/RenacerR22/";
        const string CisternGlow="NoSpark/Renacimiento/Art/Menu/spark_glow";
        readonly List<(SpriteRenderer sprite,V center,V size,float offset)> cisternWater=new();
        readonly List<(Connection edge,SpriteRenderer lamp)> cisternDoors=new();
        readonly List<(Combatant actor,SpriteRenderer body,SpriteRenderer[] marks)> cisternActors=new();
        SpriteRenderer cisternAda,cisternIvo,cisternGate,cisternNorth,cisternSouth,cisternWheel,cisternLedger,cisternCrank;
        string cisternNotice;
        float cisternNoticeLeft,cisternRise;

        SpriteRenderer CisternImage(string label,string id,V p,V size,int layer)=>
            Image(label,CisternArtPath+id,p,size,layer);

        void BuildCisternArt()
        {
            cisternWater.Clear();cisternDoors.Clear();cisternActors.Clear();
            cisternAda=cisternIvo=cisternGate=cisternNorth=cisternSouth=cisternWheel=cisternLedger=cisternCrank=null;
            cisternNotice=null;cisternNoticeLeft=0;
            var s=host.Session;
            if (!s.CisternEdition) return;
            string room=s.State.Temporary.Space;
            if (room==WorldGraph.Delivery&&s.State.CisternReopened)
                CisternImage("Respuesta de Ada","cuenta",GameSession.CisternReply,new V(1.42f,1.06f),12);
            if (room==WorldGraph.WindCourt&&s.State.SignalRestored)
                CisternImage("Cinta blanca hacia la Acequia","cinta",new V(-1.7f,-4.55f),new V(1.8f,.62f),11);
            if (!s.InCisternRegion) return;

            bool interior=room==WorldGraph.CisternArch||room==WorldGraph.CisternVessels||room==WorldGraph.CisternSpillway||room==WorldGraph.CisternWell;
            var shape=s.Combat.Footprint;
            V center=RoomFootprints.Center(shape.Bounds), size=RoomFootprints.Size(shape.Bounds);
            floorSurface.enabled=false;
            cisternRise=s.State.CisternWaterLow?0:1;
            var distant=CisternImage("Terrazas sobre la quebrada","quebrada",center,new V(size.x+21,size.y+19),-40);
            distant.color=interior?new Color(.37f,.49f,.58f,.91f):new Color(.88f,.94f,.83f);
            foreach(var tile in shape.Floors)
            {
                var baseStone=CisternImage("Pavimento mineral",interior?"basalto":"caliza",
                    RoomFootprints.Center(tile),RoomFootprints.Size(tile),-17);
                baseStone.color=interior?new Color(.78f,.89f,.90f):Color.white;
            }

            int edgeIndex=0;
            foreach(var edge in shape.Perimeter)
            {
                V p=(edge.Start+edge.End)*.5f;
                V vector=edge.End-edge.Start;
                float length=vector.magnitude;
                var lip=Image("Canto de piedra cortada",null,p,new V(length,.2f),-7);
                PlaceSignalLine(lip,edge.Start,edge.End,.18f);
                lip.color=interior?new Color(.46f,.59f,.52f):new Color(.75f,.73f,.56f);
                var fringe=Image("Recorte de luz entre terrazas",CisternGlow,p+edge.Inward*.25f,
                    new V(length+.3f,1.02f),-9);
                fringe.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(vector.y,vector.x)*Mathf.Rad2Deg);
                fringe.color=interior?new Color(.34f,.85f,.73f,.23f):new Color(.98f,.86f,.59f,.30f);
                if (length>=3.8f&&(edgeIndex++%2==0))
                {
                    V side=p+edge.Inward*.66f;
                    bool doorway=System.Array.Exists(s.Connections,e=>e.From==room&&V.Distance(e.Door,side)<1.8f);
                    if (doorway) continue;
                    if(interior) CisternImage("Placa de aforo","cuenta",side,new V(.86f,.65f),3);
                    else CisternImage("Juncia al borde de la caliza","juncos",side,new V(1.55f,1.26f),3);
                }
            }
            foreach(var edge in s.Connections)
            {
                if(edge.From!=room)continue;
                V inward=WorldGraph.DoorInward(edge);
                V p=edge.Door+inward*.12f;
                var portal=CisternImage("Marca de umbral","arco",p,new V(2.14f,1.46f),8);
                if (inward.x!=0) portal.transform.rotation=Quaternion.Euler(0,0,90);
                var lamp=CisternImage("Ojo de la cancela","cinta",p+inward*.54f,new V(.72f,.27f),9);
                cisternDoors.Add((edge,lamp));
            }

            foreach(var box in WorldGraph.CisternObstacles(room))
                AddCisternStone("Pilar de aforo",box,"arco");

            switch(room)
            {
                case WorldGraph.CisternTrail:
                    AddWater(new V(-3,-3.17f),new V(6.0f,.9f),.3f);
                    AddWater(new V(3.25f,3.38f),new V(4.6f,.88f),1.5f);
                    break;
                case WorldGraph.CisternRefuge:
                    cisternAda=CisternPerson("Ada","ada",GameSession.CisternAda);
                    if (s.State.CisternIvoSafe) cisternIvo=CisternPerson("Ivo","ivo",new V(3.4f,1.95f));
                    CisternImage("Mesa de cántaros","cantaros",GameSession.CisternAda+new V(.19f,-.73f),new V(3.2f,1.21f),10);
                    CisternImage("Lienzo de respuesta","cinta",new V(0,3.15f),new V(3.35f,1.08f),5);
                    AddWater(new V(1.1f,-2.18f),new V(8.0f,1.36f),1.0f);
                    if(s.State.CisternReopened)
                    {
                        CisternImage("Cántaros llenos para los refugios","cantaros",new V(2.80f,2.65f),new V(3.18f,1.05f),10);
                        AddWater(new V(3.4f,1.45f),new V(2.7f,.58f),1.62f);
                    }
                    CisternImage("Bajo de alfarería","cantaros",new V(4.8f,-3.07f),new V(3.31f,1.22f),7);
                    break;
                case WorldGraph.CisternDrying:
                    cisternLedger=CisternImage("Tablillas bajo el alero","cuenta",GameSession.CisternLedger,new V(2.0f,1.48f),10);
                    CisternImage("Secado al sol","cinta",new V(0,4.0f),new V(4.5f,.76f),8);
                    break;
                case WorldGraph.CisternArch:
                    CisternImage("Cámara del aforo","arco",new V(-.15f,3.48f),new V(5.8f,1.46f),6);
                    AddWater(new V(.1f,-2.65f),new V(3.8f,2.0f),.7f);
                    break;
                case WorldGraph.CisternVessels:
                    cisternNorth=AddCisternStone("Vaso norte",WorldGraph.CisternFloodBarrier(true),"agua");
                    cisternSouth=AddCisternStone("Vaso sur",WorldGraph.CisternFloodBarrier(false),"agua");
                    cisternCrank=CisternImage("Manivela de nivel","rueda",GameSession.CisternCrank,new V(1.46f,1.46f),10);
                    CisternImage("Regla de nivel","cuenta",new V(-5.9f,2.05f),new V(.9f,1.22f),7);
                    AddWater(new V(5.0f,-3.80f),new V(3.7f,1.12f),.6f);
                    break;
                case WorldGraph.CisternWell:
                    if (!s.State.CisternIvoSafe) cisternIvo=CisternPerson("Ivo","ivo",GameSession.CisternIvo);
                    cisternGate=CisternImage("Pasador de la escala","arco",GameSession.CisternLatch,new V(2.7f,1.12f),13);
                    AddWater(new V(1.2f,4.57f),new V(4.3f,1.06f),1.2f);
                    break;
                case WorldGraph.CisternSpillway:
                    cisternNorth=AddCisternStone("Hoja norte",WorldGraph.CisternHinge(true),"arco");
                    cisternSouth=AddCisternStone("Hoja sur",WorldGraph.CisternHinge(false),"arco");
                    cisternWheel=CisternImage("Rueda del rebosadero","rueda",GameSession.CisternWheel,new V(1.98f,1.98f),10);
                    AddWater(new V(.5f,-4.04f),new V(10.0f,1.45f),.9f);
                    break;
                case WorldGraph.CisternGallery:
                    AddWater(new V(.2f,1.86f),new V(11.2f,1.21f),.6f);
                    CisternImage("Cántaros del relevo","cantaros",new V(-3.5f,2.44f),new V(2.9f,1.23f),9);
                    break;
            }

            foreach(var actor in s.Combat.Enemies)
            {
                if(!CombatWorld.IsCisternEnemy(actor.Role))continue;
                bool bivalva=actor.Role==EnemyRole.Bivalva;
                string id=bivalva?"bivalva":actor.Role==EnemyRole.Cucharero?"cucharero":"decantador";
                var body=CisternImage(id,id,actor.Position,bivalva?new V(4.8f,3.7f):new V(1.9f,1.66f),14);
                var lines=new SpriteRenderer[bivalva?96:actor.Role==EnemyRole.Decantador?48:s.ClosingEdition?48:0];
                for(int i=0;i<lines.Length;i++)
                {
                    lines[i]=Image("Aviso de las Cisternas",null,V.zero,new V(1,1),10);
                    lines[i].enabled=false;
                }
                cisternActors.Add((actor,body,lines));
            }
        }

        SpriteRenderer AddCisternStone(string name,Box box,string art)=>
            CisternImage(name,art,RoomFootprints.Center(box),RoomFootprints.Size(box),art=="agua"?4:9);

        void AddWater(V p,V size,float offset)
        {
            var water=CisternImage("Lámina bajo el reborde","agua",p,size,-6);
            cisternWater.Add((water,p,size,offset));
        }

        SpriteRenderer CisternPerson(string label,string art,V p)
        {
            Image("Sombra de "+label,CisternGlow,p-new V(0,.22f),new V(1.60f,.52f),8).color=new Color(.10f,.14f,.16f,.76f);
            return CisternImage(label,art+"_0",p,new V(1.50f,1.67f),12);
        }

        void CisternPresentationFact(Fact fact)
        {
            string message=fact.Kind switch
            {
                "cistern.conversation"=>fact.Detail,
                "cistern.level"=>host.Session.State.CisternWaterLow?"Nivel bajo · se abre el paso sur y se hunde la pasarela norte."
                    :"Nivel alto · se abre la pasarela norte y se inunda el paso sur.",
                "cistern.ledger"=>"Bajo el techo hay tablillas con turnos de agua. El dibujo muestra una pasarela alta entre el Secadero y los Vasos.",
                "cistern.rescued"=>"Ivo: Ya puedo subir. Toma agua de mi reserva. El rebosadero sigue atascado.",
                "cistern.restored"=>"El agua vuelve a los patios. La galería lleva la tablilla de respuesta al Vivero.",
                _=>null
            };
            if(message==null)return;
            cisternNotice=message;
            cisternNoticeLeft=7.0f;
            if(fact.Kind=="cistern.rescued"&&cisternIvo) cisternIvo.enabled=false;
        }

        void TickCisternArt(float dt)
        {
            var s=host.Session;
            if (!s.CisternEdition) return;
            cisternNoticeLeft=Mathf.Max(0,cisternNoticeLeft-dt);
            if (!s.InCisternRegion)return;
            bool reduced=ReviewProfiles.ReducedMotion;
            bool low=s.State.CisternWaterLow, flowing=s.State.CisternReopened;
            cisternRise=reduced?low?0:1:Mathf.MoveTowards(cisternRise,low?0:1,dt*2.7f);
            foreach(var water in cisternWater)
            {
                float sway=reduced?0:Mathf.Sin(clock*(flowing?2.3f:1.1f)+water.offset);
                Fit(water.sprite,new V(water.size.x,water.size.y*(.74f+.22f*cisternRise+sway*.06f)));
                water.sprite.color=flowing?new Color(.61f,.98f,.83f,.93f):new Color(.62f,.77f,.78f,.59f);
            }
            foreach(var door in cisternDoors)
            {
                bool open=s.RouteOpen(door.edge);
                door.lamp.color=open?new Color(.83f,1,.76f):new Color(.59f,.34f,.28f);
            }
            int frame=reduced?0:(int)(clock*3f)%3;
            if(cisternAda)cisternAda.sprite=Asset(CisternArtPath+"ada_"+frame);
            if(cisternIvo)cisternIvo.sprite=Asset(CisternArtPath+"ivo_"+frame);
            if(cisternGate)cisternGate.color=s.State.CisternIvoSafe?new Color(.48f,.70f,.62f,.55f):Color.white;
            if(cisternLedger)cisternLedger.color=s.State.CisternLedgerRead?new Color(.78f,.93f,.77f):Color.white;
            if(cisternCrank)cisternCrank.transform.rotation=Quaternion.Euler(0,0,cisternRise*80f);
            if(cisternWheel)cisternWheel.transform.rotation=Quaternion.Euler(0,0,flowing&&!reduced?clock*29f:flowing?34f:0);

            if(cisternNorth&&cisternSouth)
            {
                bool vessels=s.State.Temporary.Space==WorldGraph.CisternVessels;
                bool north=vessels?low:s.Combat.CisternHingeNorth;
                Color open=vessels?new Color(.37f,.69f,.68f,.30f):new Color(.64f,.77f,.74f,.25f);
                cisternNorth.color=north?Color.white:open;
                cisternSouth.color=north?open:Color.white;
                cisternNorth.sortingOrder=north?8:-4;
                cisternSouth.sortingOrder=!north?8:-4;
            }
            foreach(var view in cisternActors) TickCisternActor(s.Combat,view.actor,view.body,view.marks,reduced,dt);
        }

        void TickCisternActor(CombatWorld world,Combatant enemy,SpriteRenderer body,SpriteRenderer[] marks,bool reduced,float dt)
        {
            foreach(var mark in marks)mark.enabled=false;
            body.enabled=enemy.Alive;
            if(!enemy.Alive)return;
            bool boss=enemy==world.Bivalva,open=enemy.AttackState==3;
            V scale=boss?new V(open?4.86f:4.45f,open?4.12f:3.43f):new V(1.9f,open?1.44f:1.66f);
            bool bracing=enemy.AttackState==1 && !world.Defeated;
            if (bracing && enemy.Role!=EnemyRole.Decantador) scale=new V(scale.x*1.09f,scale.y*.82f);
            Fit(body,scale);
            body.transform.position=UnityPhysics.ToUnity(enemy.Position);
            float arc=reduced?0:Mathf.Sin(enemy.Clock*(enemy.AttackState==1?8f:2.4f));
            body.transform.rotation=Quaternion.Euler(0,0,arc*(boss?2.8f:5.5f)+(bracing&&!boss?enemy.Aim.x*14:0));
            if(!boss)body.flipX=enemy.Aim.x>0;
            hit.TryGetValue(enemy.Id,out float impact);
            body.color=impact>0?new Color(1,.70f,.57f):open?new Color(.82f,1,.87f):Color.white;
            if(impact>0)hit[enemy.Id]=Mathf.Max(0,impact-dt);
            var tint=ReviewProfiles.HighContrast?Color.white:new Color(1f,.72f,.37f);
            if(bracing && enemy.Role==EnemyRole.Cucharero && marks.Length>0)
            {
                // Locked aim. The early, stronger shot has a continuous centre line.
                for(int ray=0;ray<2;ray++)
                {
                    V end=world.CisternLineEnd(enemy,ray==0?0f:17f);
                    V span=end-enemy.Position;
                    float length=span.magnitude;
                    if(length<.05f)continue;
                    V dir=span*(1f/length);
                    int slot=ray*12;
                    if(ray==0)
                        PaintRenacerLine(marks,slot,enemy.Position,end,tint,.082f);
                    else
                        for(int i=0;i<10;i++)
                            PaintRenacerLine(marks,slot+i,enemy.Position+span*(i*.1f),
                                enemy.Position+span*((i+.69f)*.1f),tint,.063f);
                    if(length<1.2f)continue;
                    V tip=enemy.Position+span*.78f;
                    V tail=tip-dir*.26f, flank=V.Perpendicular(dir)*.15f;
                    PaintRenacerLine(marks,slot+10,tail+flank,tip,tint,.058f);
                    PaintRenacerLine(marks,slot+11,tail-flank,tip,tint,.058f);
                }
            }
            else if(boss)
            {
                if(enemy.AttackState==5)
                    PaintCisternRing(world,marks,enemy.Position,8.1f,tint,.055f,true);
                else if(enemy.AttackState==2||enemy.AttackState==4)
                    PaintCisternRing(world,marks,enemy.Position,world.CisternWaveRadius(enemy),
                        ReviewProfiles.HighContrast?Color.white:new Color(.74f,1f,.90f),.15f,false);
                else if(open)
                    PaintCisternRing(world,marks,enemy.Position,.68f,ReviewProfiles.HighContrast?Color.white:Cyan,.09f,false);
            }
            else if(enemy.AttackState==1 && enemy.Role==EnemyRole.Decantador)
                PaintCisternRing(world,marks,enemy.AttackPoint,1.45f,tint,.065f,true);
        }

        static void PaintCisternRing(CombatWorld world,SpriteRenderer[] marks,V origin,float radius,Color tint,float width,bool broken)
        {
            if(radius<.05f)return;
            int segments=marks.Length/2;
            for(int i=0;i<segments;i++)
            {
                if(broken&&i%4==3)continue;
                float start=i*360f/segments, end=(i+1)*360f/segments;
                V a=origin+V.Rotate(V.right,start)*radius,b=origin+V.Rotate(V.right,end)*radius;
                if(!world.CisternVisible(origin,(a+b)*.5f))continue;
                PaintRenacerLine(marks,i,a,b,tint,width);
            }
        }

        void DrawCisternHud(float width,float height)
        {
            var s=host.Session;
            if (!s.CisternEdition||map||bank||s.Paused) return;
            if(cisternNoticeLeft>0)
            {
                Panel(new Rect(40,height-184,width-80,68));
                GUI.Label(new Rect(54,height-178,width-108,57),cisternNotice,text);
            }
            if(!s.InCisternRegion)return;
            if(s.State.Temporary.Space==WorldGraph.CisternVessels)
                GUI.Label(new Rect(18,149,300,27),s.State.CisternWaterLow?"Nivel bajo · paso sur":"Nivel alto · pasarela norte",small);
            var boss=s.Combat.Bivalva;
            if(boss?.Alive!=true)return;
            float x=width*.5f-153;
            Panel(new Rect(x,97,307,51));
            GUI.Label(new Rect(x+13,101,283,25),boss.LiveFollowUp?"La Bivalva · oleaje y reflujo":"La Bivalva",small);
            Color old=GUI.color;
            GUI.color=new Color(.24f,.27f,.24f);
            GUI.DrawTexture(new Rect(x+13,131,282,6),Texture2D.whiteTexture);
            GUI.color=boss.AttackState==3?Cyan:Warm;
            GUI.DrawTexture(new Rect(x+13,131,282*boss.Health/CombatWorld.BivalvaIntegrity,6),Texture2D.whiteTexture);
            GUI.color=old;
        }
    }
}
