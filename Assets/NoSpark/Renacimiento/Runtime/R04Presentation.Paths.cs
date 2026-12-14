using System;
using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        internal const string PathsArtPath="NoSpark/Renacimiento/RenacerR23/";
        const string PathsSoftLight="NoSpark/Renacimiento/Art/Menu/spark_glow";
        readonly List<(Connection edge,SpriteRenderer tag)> pathsDoors=new();
        readonly List<(Combatant actor,SpriteRenderer body)> pathsEnemies=new();
        readonly List<(SpriteRenderer sprite,V home,V size,float phase)> pathsDust=new();
        readonly List<(SpriteRenderer sprite,V home,float phase)> pathsLeaves=new();
        readonly Dictionary<(string room,string material,int cell),Sprite> pathsFloorTiles=new();
        readonly Sprite[][] pathsPeopleFrames={new Sprite[6],new Sprite[6]};
        SpriteRenderer pathPerson,pathShutterNorth,pathShutterSouth,pathTray;
        int pathPersonIndex;
        string pathsNotice;
        float pathsNoticeTime;

        SpriteRenderer PathImage(string name,string id,V at,V size,int layer)=>
            Image(name,PathsArtPath+id,at,size,layer);

        void BuildPathsArt()
        {
            pathsDoors.Clear();
            pathsEnemies.Clear();
            pathsDust.Clear();
            pathsLeaves.Clear();
            pathPerson=pathShutterNorth=pathShutterSouth=pathTray=null;
            pathsNotice=null;
            pathsNoticeTime=0;
            var s=host.Session;
            if(!s.PathsEdition) return;
            string room=s.State.Temporary.Space;
            if(room==WorldGraph.CisternRefuge&&s.State.CisternReopened)
                PathImage("Señal de Teo hacia Mojones","mojon",new V(3.39f,4.84f),new V(1.18f,1.52f),9);
            if(room==WorldGraph.WindLookout&&s.State.PathsMainClear)
                PathImage("Piedras repuestas por Teo","mojon",new V(7.21f,.38f),new V(1.25f,1.57f),9);
            if(room==WorldGraph.Grafts&&s.State.PathsPlantsSafe)
            {
                PathImage("Bandeja de Mara para Jun","plantones",GameSession.PathsJun,new V(2.3f,1.32f),11);
                PathImage("Mojones de la Hondonada","mojon",new V(6.9f,.9f),new V(1.11f,1.21f),10);
            }
            if(!s.InPathsRegion) return;

            bool garden=WorldGraph.PathsGardenSpace(room), interior=WorldGraph.PathsDungeon(room)||room==WorldGraph.PathsGlass;
            floorSurface.enabled=false;
            var shape=s.Combat.Footprint;
            V center=RoomFootprints.Center(shape.Bounds),size=RoomFootprints.Size(shape.Bounds);
            string landscape=garden?(interior?"invernadero":"huertos"):interior?"interior":"cantera";
            var depth=PathImage("Paisaje de "+landscape,landscape,center+new V(.3f,.55f),new V(size.x+15,size.y+15),-43);
            depth.color=room==WorldGraph.PathsSeedroom?new Color(.77f,.92f,.78f):Color.white;
            int tile=0;
            foreach(var cell in shape.Floors)
            {
                string material=garden?(interior?"barro":"senda"):(interior?"solera":"caliza");
                var floor=AddPathsFloor(room,material,tile++,cell,shape.Bounds);
                floor.color=room==WorldGraph.PathsBoss?new Color(.92f,.87f,1):room==WorldGraph.PathsGlass?new Color(.75f,.90f,.87f):Color.white;
            }
            int i=0;
            foreach(var edge in shape.Perimeter)
            {
                V line=edge.End-edge.Start, middle=(edge.Start+edge.End)*.5f;
                bool horizontal=Mathf.Abs(line.x)>Mathf.Abs(line.y);
                var lip=PathImage("Canto en sombra","liston",middle,new V(line.magnitude,.38f),-10);
                if(!horizontal) lip.transform.rotation=Quaternion.Euler(0,0,90);
                lip.color=garden?new Color(.57f,.68f,.52f):new Color(.81f,.70f,.57f);
                V p=middle+edge.Inward*.65f;
                if(line.magnitude<3.7f||Array.Exists(s.Connections,e=>e.From==room&&V.Distance(e.Door,p)<2.0f)) continue;
                string material=garden?(interior?(i%2==0?"cajon":"helecho"):"helecho"):
                    interior?(i%2==0?"roca":"herramientas"):(i%2==0?"romero":"roca");
                V facing=new(1.8f+(i%3)*.33f,1.19f+(i%2)*.40f);
                var accent=PathImage("Borde · "+material,material,p,facing,2);
                accent.flipX=i%2==0;
                if(garden&&!interior) pathsLeaves.Add((accent,p,i*.75f));
                if(interior&&i%2==0)
                {
                    var lamp=PathImage("Lámpara de taller","lampara",p+edge.Inward*.3f,new V(.64f,.84f),5);
                    lamp.color=garden?new Color(.86f,.91f,.64f):new Color(1,.87f,.70f);
                    var glow=Image("Luz difusa de taller",PathsSoftLight,p+edge.Inward*.5f,new V(4.1f,2.1f),-8);
                    glow.color=new Color(1,.74f,.38f,.31f);
                }
                i++;
            }

            foreach(var edge in s.Connections)
            {
                if(edge.From!=room) continue;
                V inside=WorldGraph.DoorInward(edge);
                V p=edge.Door+inside*.32f;
                var post=PathImage("Umbral de "+s.SpaceLabel(edge.To),garden?"postigo":"mojon",p,new V(1.92f,1.41f),7);
                if(inside.x!=0) post.transform.rotation=Quaternion.Euler(0,0,90);
                var flag=PathImage("Marca de paso","marca",p+inside*.65f,new V(.80f,.42f),11);
                pathsDoors.Add((edge,flag));
            }

            foreach(var box in WorldGraph.PathsObstacles(room))
                PathImage("Tope sólido de cal","roca",RoomFootprints.Center(box),RoomFootprints.Size(box),9);

            switch(room)
            {
                case WorldGraph.PathsJunction:
                    PathImage("Miliario de los dos itinerarios","mojon",new V(.8f,1.22f),new V(2.04f,2.28f),8);
                    PathImage("Marca orienta a la cantera","marca",new V(1.2f,3.55f),new V(1.2f,.61f),5);
                    PathImage("Marca orienta a los huertos","plantones",new V(7.3f,.88f),new V(1.9f,.87f),4);
                    break;
                case WorldGraph.PathsMarks:
                    AddPathsPerson("teo",0,GameSession.PathsTeo);
                    PathImage("Banco de Teo","herramientas",GameSession.PathsTeo+new V(.3f,-.57f),new V(2.51f,1.38f),8);
                    PathImage("Mojones en proceso","roca",new V(4.8f,2.05f),new V(2.16f,1.43f),6);
                    if(s.State.PathsMainClear)
                        PathImage("Marca repuesta para la cornisa","marca",new V(6.75f,.51f),new V(1.2f,.57f),7);
                    break;
                case WorldGraph.PathsRun:
                    PathImage("Cantera cortada en escalones","herramientas",new V(-4.7f,2.75f),new V(3.15f,1.35f),5);
                    break;
                case WorldGraph.PathsBoss:
                    for(int k=0;k<6;k++)
                    {
                        V p=new(-7.8f+k*3.36f,k%2==0?-3.65f:3.65f);
                        V radius=new(3.9f,1.5f);
                        var sprite=Image("Polvo periférico",PathsSoftLight,p,radius,-6);
                        pathsDust.Add((sprite,p,radius,k*.95f));
                    }
                    break;
                case WorldGraph.PathsOrchard:
                    AddPathsPerson("mara",1,GameSession.PathsMara);
                    PathImage("Banco de injertos","cajon",GameSession.PathsMara+new V(.3f,-.61f),new V(2.58f,1.03f),8);
                    for(int k=0;k<4;k++)
                        PathImage("Hilera de plantines","plantones",new V(k*2.6f-1.4f,-2.4f),new V(1.74f,.86f),4);
                    if(s.State.PathsPlantsSafe)
                        PathImage("Plantones etiquetados","plantones",new V(.45f,2.33f),new V(3.1f,1.25f),8);
                    break;
                case WorldGraph.PathsGlass:
                    PathImage("Calco protegido por el vidrio","calco",GameSession.PathsPrint,new V(2.12f,1.38f),7);
                    PathImage("Manija del postigo","marca",GameSession.PathsLatch,new V(1.11f,.60f),10);
                    break;
                case WorldGraph.PathsSeedroom:
                    pathShutterNorth=AddPathsShutter(true);
                    pathShutterSouth=AddPathsShutter(false);
                    pathTray=PathImage("Bandeja protegida","plantones",GameSession.PathsTray,new V(2.35f,1.24f),9);
                    PathImage("Manivela de las contraventanas","herramientas",GameSession.PathsCrank,new V(1.29f,1.38f),8);
                    break;
                case WorldGraph.PathsTerrace:
                    PathImage("Plantones de Mara","plantones",new V(2,1.65f),new V(5.9f,2.55f),7);
                    PathImage("Cajas marcadas para Jun","cajon",new V(5.4f,-1.6f),new V(2.7f,1.3f),7);
                    break;
            }
            foreach(var actor in s.Combat.Enemies)
            {
                if(!CombatWorld.IsPathsEnemy(actor.Role)) continue;
                string name=actor.Role switch
                {
                    EnemyRole.Caballete=>"caballete",EnemyRole.Pesero=>"pesero",EnemyRole.SeedComb=>"peine",_=>"tizador"
                };
                var body=PathImage("Cuerpo de "+name,name,actor.Position,
                    actor.Role==EnemyRole.Caballete?new V(3.6f,2.5f):new V(1.52f,1.50f),14);
                pathsEnemies.Add((actor,body));
            }
        }

        SpriteRenderer AddPathsFloor(string room,string material,int index,Box cell,Box bounds,string folder=PathsArtPath)
        {
            var key=(room,material,index);
            if(!pathsFloorTiles.TryGetValue(key,out Sprite sprite))
            {
                var texture=Asset(folder+material).texture;
                V span=RoomFootprints.Size(bounds);
                float sx=texture.width/span.x,sy=texture.height/span.y;
                float firstX=(cell.xMin-bounds.xMin)*sx,firstY=(cell.yMin-bounds.yMin)*sy;
                var crop=new Rect(firstX,firstY,Mathf.Min(texture.width-firstX,(cell.xMax-cell.xMin)*sx),
                    Mathf.Min(texture.height-firstY,(cell.yMax-cell.yMin)*sy));
                sprite=Sprite.Create(texture,crop,new Vector2(.5f,.5f),32,0,SpriteMeshType.FullRect);
                pathsFloorTiles.Add(key,sprite);
                transient.Add(sprite);
            }
            var floor=Image("Trama de material",null,RoomFootprints.Center(cell),new V(1,1),-16);
            floor.sprite=sprite;
            Fit(floor,RoomFootprints.Size(cell));
            return floor;
        }

        void AddPathsPerson(string key,int id,V position)
        {
            position+=new V(.63f,.45f);
            var ground=Image("Sombra de "+key,PathsSoftLight,position-new V(0,.6f),new V(1.4f,.58f),8);
            ground.color=new Color(.22f,.17f,.11f,.70f);
            pathPerson=PathImage(key,key+"_0",position,new V(1.65f,1.82f),12);
            pathPersonIndex=id;
            var frames=pathsPeopleFrames[id];
            for(int k=0;k<frames.Length;k++)
                if(!frames[k]) frames[k]=PathsSprite(key+"_"+k);
            pathPerson.sprite=frames[0];
            Fit(pathPerson,new V(1.65f,1.82f));
        }

        Sprite PathsSprite(string id)=>Asset(PathsArtPath+id);

        SpriteRenderer AddPathsShutter(bool north)
        {
            var box=WorldGraph.SeedShutter(north);
            return PathImage("Contraventana con sólido","contraventana",RoomFootprints.Center(box),RoomFootprints.Size(box),8);
        }

        void PathsPresentationFact(Fact fact)
        {
            switch(fact.Kind)
            {
                case "paths.talk": pathsNotice=fact.Detail; break;
                case "paths.secret": pathsNotice="El calco une la Galería con la estación de Teo. El postigo tiene una manija interior."; break;
                case "paths.shortcut": pathsNotice="Postigo levantado. La Galería y la estación quedan comunicadas."; break;
                case "paths.plants": pathsNotice="Bandeja recuperada. Se abren las contraventanas y la terraza queda comunicada con Injertos."; break;
                case "paths.marker": pathsNotice="El tope corta la segunda embestida."; break;
                default: return;
            }
            pathsNoticeTime=6.4f;
        }

        void TickPathsArt(float dt)
        {
            var s=host.Session;
            if(!s.PathsEdition) return;
            if(!s.Paused) pathsNoticeTime=Mathf.Max(0,pathsNoticeTime-dt);
            if(!s.InPathsRegion) return;
            var combat=s.Combat;
            bool reduced=ReviewProfiles.ReducedMotion;
            foreach(var (edge,tag) in pathsDoors)
                tag.color=WorldDoorLit(s,edge)?new Color(.85f,.98f,.72f):new Color(.59f,.35f,.30f);
            if(pathPerson)
            {
                float beat=Mathf.Repeat(clock*(pathPersonIndex==0?1f:.89f),5.6f);
                int pose=beat<.70f?0:beat<1.33f?1:beat<2.12f?2:beat<2.86f?3:beat<3.74f?4:beat<4.62f?5:0;
                var frame=pathsPeopleFrames[pathPersonIndex][reduced?0:pose];
                if(frame&&pathPerson.sprite!=frame) pathPerson.sprite=frame;
            }
            foreach(var (sprite,home,phase) in pathsLeaves)
            {
                float sway=reduced?0:Mathf.Sin(clock*1.6f+phase);
                sprite.transform.position=UnityPhysics.ToUnity(home+new V(.055f*sway,0));
                sprite.transform.rotation=Quaternion.Euler(0,0,2.6f*sway);
            }
            foreach(var (sprite,home,size,phase) in pathsDust)
            {
                float sway=Mathf.Sin(clock*1.05f+phase);
                sprite.enabled=!reduced;
                sprite.color=new Color(.91f,.82f,.66f,.08f+.025f*sway);
                sprite.transform.position=UnityPhysics.ToUnity(home+new V(.32f*sway,0));
            }
            if(pathShutterNorth&&pathShutterSouth)
            {
                bool free=s.State.PathsPlantsSafe,north=combat.SeedNorthClosed;
                pathShutterNorth.enabled=north&&!free;
                pathShutterSouth.enabled=!north&&!free;
                pathTray.color=free?Color.white:combat.Completed?new Color(.91f,1,.72f):new Color(.63f,.72f,.51f);
            }
            foreach(var (actor,body) in pathsEnemies)
            {
                body.enabled=actor.Alive;
                if(!actor.Alive) continue;
                float motion=reduced?0:Mathf.Sin(actor.Clock*(actor.AttackState==2?14f:3.2f));
                bool preparing=actor.AttackState==1 && !combat.Defeated;
                V stance=preparing ? -actor.Aim*(actor==combat.PathsCaballete?.23f:.11f) : V.zero;
                body.transform.position=UnityPhysics.ToUnity(actor.Position+stance+new V(0,.04f*motion));
                float brace=preparing ? actor.Aim.x*(actor.Role==EnemyRole.Pesero?14f:-12f) : 0f;
                body.transform.rotation=Quaternion.Euler(0,0,brace+1.3f*motion+
                    (actor==combat.PathsCaballete&&actor.AttackState==2?actor.Aim.y*9:0));
                body.flipX=actor.Aim.x>.12f;
                float injury=hit.TryGetValue(actor.Id,out float value)?value:0;
                hit[actor.Id]=Mathf.Max(0,injury-dt);
                body.color=injury>0?new Color(1,.72f,.63f):Color.white;
            }
        }

        void DrawPathsHud(float width,float height)
        {
            var s=host.Session;
            if(!s.PathsEdition||s.Paused||map||bank) return;
            var boss=s.Combat.PathsCaballete;
            if(boss?.Alive==true)
            {
                float x=width*.5f-154;
                Panel(new Rect(x,98,308,48));
                GUI.Label(new Rect(x+12,101,282,24),"Caballete de Cal",small);
                var color=GUI.color;
                GUI.color=Warm;
                GUI.DrawTexture(new Rect(x+12,127,284*boss.Health/CombatWorld.PathsBossIntegrity,6),Texture2D.whiteTexture);
                GUI.color=color;
            }
            if(pathsNoticeTime>0)
            {
                Panel(new Rect(40,height-181,width-80,62));
                GUI.Label(new Rect(54,height-173,width-108,47),pathsNotice,text);
            }
        }
    }
}
