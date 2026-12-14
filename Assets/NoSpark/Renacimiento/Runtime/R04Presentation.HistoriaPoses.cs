using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        sealed class Sheet
        {
            public string key; public int z,x,y;
            public Sheet(string key,int z,int x,int y){this.key=key;this.z=z;this.x=x;this.y=y;}
        }
        sealed class Pose
        {
            public string body; public int size; public int[] frames; public Sheet[] layers;
            public Pose(string body,int size,int[] frames,params Sheet[] layers)
            {this.body=body;this.size=size;this.frames=frames;this.layers=layers;}
        }
        sealed class Part
        {
            public string key; public int cell,px,py,z; public float x,y,angle,sx,sy;
            public Part(string key,int cell,int px,int py,float x,float y,float angle,float sx,float sy,int z)
            {this.key=key;this.cell=cell;this.px=px;this.py=py;this.x=x;this.y=y;this.angle=angle;this.sx=sx;this.sy=sy;this.z=z;}
        }
        readonly Dictionary<string,Part[]> storyParts=new();
        readonly Dictionary<string,Pose> storyPoses=new();
        readonly Dictionary<(string,int,int,int),Sprite> storyFrames=new();
        readonly List<SpriteRenderer> storyPool=new();
        readonly HashSet<string> emissions=new();
        readonly Dictionary<Combatant,(int state,float start)> poseState=new();
        int storyCount;
        float density;
        bool lotImpact;
        void PoseFact(Fact f)
        {
            if(f.Kind=="defense.hit") lotImpact=true;
            if(f.Kind=="enemy.cross" || f.Kind=="renacer.volley" || f.Kind=="r17.vent.next" ||
               f.Kind=="enemy.steam" || f.Kind=="enemy.steam.floor" || f.Kind=="enemy.lunge" ||
               f.Kind=="enemy.shot" || f.Kind=="r17.reel" || f.Kind=="campana.corridor.hit")
                emissions.Add(f.Detail);
        }
        SpriteRenderer Piece(string key,V at,int px,int py,int order,int cell=-1,float angle=0,float sx=1,float sy=1)
        {
            var k=(key,cell,px,py);
            if(!storyFrames.TryGetValue(k,out var sprite))
            {
                var t=StoryTexture(key);
                int w=cell<0?t.width:t.height;
                sprite=Sprite.Create(t,new Rect(Mathf.Max(cell,0)*w,0,w,t.height),
                    new Vector2((float)px/w,1-(float)py/t.height),1,0,SpriteMeshType.FullRect);
                transient.Add(sprite);
                storyFrames.Add(k,sprite);
            }
            if(storyCount==storyPool.Count)storyPool.Add(Image("Historia",null,V.zero,new V(1,1),order));
            var r=storyPool[storyCount++];
            r.enabled=true;r.sprite=sprite;r.sortingOrder=order;
            r.transform.position=UnityPhysics.ToUnity(at);
            r.transform.localRotation=Quaternion.Euler(0,0,angle);
            r.transform.localScale=new Vector3(sx/density,sy/density,1);
            return r;
        }
        void Segment(string key,int py,V a,V b,float sy=1)
        {
            V d=b-a;
            float length=d.magnitude*density;
            float angle=Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg;
            for(float x=0;x<length;x+=24)
                Piece(key,a+d.normalized*(x/density),0,py,9,-1,angle,Mathf.Min(1,(length-x)/24),sy);
        }
        void Mechanism(string id,V at,bool flip=false,float angle=0,bool upper=false)
        {
            if(!storyParts.TryGetValue(id,out var list))storyParts[id]=list=ReadParts(id);
            float sign=flip?-1:1;
            foreach(var part in list)
            {
                bool swap=upper&&(part.key=="campana_cierre"||part.key=="campana_hueco");
                var offset=V.Rotate(new V(sign*part.x,swap?part.y:-part.y)/density,angle);
                Piece(part.key,at+offset,part.px,part.py,10+part.z/3,part.cell,angle-sign*part.angle,sign*part.sx,part.sy);
            }
        }
        void ProjectPose(string id,int frame,V center,V target,V aim,bool hurtNow=false)
        {
            if(!storyPoses.TryGetValue(id,out var pose))storyPoses[id]=pose=ReadPose(id);
            int cell=pose.frames[frame];
            if(cell>=0)
            {
                float size=pose.size/64f;
                Piece(pose.body,center,32,32,10,hurtNow?5:cell,0,aim.x<0?-size:size,size);
            }
            bool fixedAxis=id=="D00_lote"||id=="F16_12"||id=="F17_12"||id=="T04_12"||id=="T05_12"||id=="V05_14"||id=="L08_31";
            float angle=fixedAxis?0:Mathf.Atan2(aim.y,aim.x)*Mathf.Rad2Deg;
            foreach(var p in pose.layers)
            {
                if(p.z==1 && (frame==0||frame>=5))continue;
                Piece(p.key,p.z==1?target:center,p.x,p.y,p.z==1?7:9+p.z,frame,p.z==1?0:angle);
            }
        }
        string PoseId(Combatant e) => PrimaryPose(e.Id) switch
        {
            "F04_09" when e.LiveFollowUp=>"F05_09",
            "R02_26" when e.AttackState==2=>"R03_26",
            "R04_20" when !e.LiveFollowUp=>"R05_20",
            "L11_18" when e.LiveFollowUp=>"L12_18",
            "F16_12" when e.Aim.y<-.5f=>"F17_12",
            "A03_16" when e.AttackState==4=>"A04_16",
            "C03_10" when e.AttackState==5||e.AttackState==4=>"C04_10",
            "P04_09" when e.Health<=63&&!e.LiveFollowUp=>"P05_09",
            "V04_14" when e.AttackState==4||e.AttackState==5=>"V05_14",
            var id=>id
        };
        int PoseFrame(Combatant e)
        {
            int state=e.AttackState;
            bool changed=!poseState.TryGetValue(e,out var last)||last.state!=state;
            float remaining=state==3?e.Recovery:e.AttackRemaining;
            if(changed||remaining>last.start)poseState[e]=last=(state,remaining);
            bool late=!ReviewProfiles.ReducedMotion && remaining<last.start*.5f;
            if(emissions.Contains(e.Id))return 3;
            if(state==0)return 0;
            if(state==1 || state==4&&e.Id=="vigilia.bisagra" || state==5&&e.Id=="cistern.bivalva" ||
               state==2&&e.Id=="r17.condensador")return late||ReviewProfiles.ReducedMotion?2:1;
            if(state==3)return late?6:5;
            return late?4:3;
        }
        bool StoryBody(Combatant e)=>PrimaryPose(e.Id)!=null||e.Id=="retorno.tensor"||e.Id=="retorno.cruceta"||
            e.Id=="foundry.campana"||e.Id==CombatWorld.CustodioId;
        void StoryActors(CombatWorld c)
        {
            if(!ProductionFieldHud(host.Session))return;
            density=360f/host.View.orthographicSize;
            storyCount=0;
            foreach(var v in expansionEnemyVisuals)if(StoryBody(v.Enemy))v.Body.gameObject.SetActive(false);
            foreach(var v in pilotVisuals)if(StoryBody(v.Enemy)&&v.Body)v.Body.enabled=false;
            foreach(var v in renacerEnemyViews)if(StoryBody(v.Actor)&&v.Sprite)v.Sprite.enabled=false;
            foreach(var v in repertoryViews)if(StoryBody(v.Actor)&&v.Body)v.Body.enabled=false;
            foreach(var v in windActors)if(StoryBody(v.actor))v.body.enabled=false;
            foreach(var v in cisternActors)if(StoryBody(v.actor))v.body.enabled=false;
            foreach(var v in pathsEnemies)if(StoryBody(v.actor))v.body.enabled=false;
            foreach(var v in vigiliaActors)if(StoryBody(v.actor))v.body.enabled=false;
            foreach(var v in atrioActors)if(StoryBody(v.actor))v.sprite.enabled=false;
            if(dockBossSprite)dockBossSprite.enabled=false;
            if(compasSprite)compasSprite.enabled=false;
            if(seedBody)seedBody.enabled=false;
            if(indexCase)indexCase.enabled=false;
            foreach(var e in c.Enemies)
            {
                if(!StoryBody(e))continue;
                if(enemies.TryGetValue(e.Id,out var old))old.enabled=false;
                if(!e.Alive)continue;
                int frame=c.Defeated?0:PoseFrame(e);
                var p=e.Position;
                if(e.Id==CombatWorld.CustodioId)
                {
                    var state=c.CustodioState;
                    bool rope=state==CustodioAction.RopeWarning||state==CustodioAction.RopeStrike;
                    string action=state switch{
                        CustodioAction.RopeWarning=>frame==1?"CusTomar estacha":"CusTensar",
                        CustodioAction.RopeStrike=>"CusGolpe",CustodioAction.Recovery=>"CusRecogida",
                        CustodioAction.HaulWarning=>"CusImpulso",CustodioAction.Haul=>Mathf.Abs(e.Aim.x)>.5f?"CusArrastre · travesía":e.Aim.y>0?"CusArrastre · subida":"CusArrastre · bajada",
                        CustodioAction.Arrival=>"CusLlegada",_=>"CusDescanso"};
                    Mechanism(action,p,rope?c.CustodioRopeEnd.x>p.x:e.Aim.x>0);
                    if(rope&&!c.Defeated)
                    {
                        var end=c.CustodioRopeEnd;
                        Segment("tramo_estacha",7,c.CustodioRopeStart,end);
                        Piece("muelle_ancla",end,23,25,8);
                        var d=end-c.CustodioRopeStart;
                        Piece("muelle_terminal",end,6,12,10,-1,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
                    }
                    continue;
                }
                if(e.Id=="retorno.cruceta")
                {
                    Mechanism(frame switch{1=>"CruDesplegar",2=>"CruCargar",3=>"CruDescarga",4=>"CruReplegar",5 or 6=>"CruLeva expuesta",_=>"CruEspera"},
                        p,false,Mathf.Atan2(e.Aim.y,e.Aim.x)*Mathf.Rad2Deg);
                    continue;
                }
                if(e.Id=="retorno.tensor")
                {
                    Mechanism(frame switch{1=>"TenPreparar",2=>"TenTensar",3=>"TenDescarga",4=>"TenSostener",5=>"TenAbrir leva",_=>"TenRearme"},p);
                    if(!c.Defeated&&(e.AttackState==1||e.AttackState==2))
                    {
                        V a=new V(-10.6f,e.AttackPoint.y),b=new V(9.9f,e.AttackPoint.y);
                        bool active=e.AttackState==2;
                        Segment(active?"tramo_descarga":"tramo_cable",active?12:6,a,b,active?.44f*density/20:1);
                        Piece("tensor_emisor",a,23,25,10);Piece("tensor_remate",b,11,20,10);Piece("tensor_mordaza",a,19,19,11);
                    }
                    continue;
                }
                if(e.Id=="foundry.campana")
                {
                    string action=c.CampanaSteamWarning?"CamPurgadores":c.CampanaSteamActive?"CamVapor":
                        e.AttackState==3?(e.PatternStep==1?"CamCierre inferior":"CamI · Cierre libre"):
                        e.AttackState==2?(e.PatternStep==0?"CamI · Golpe":e.PatternStep==2?"CamIII · Golpe":"CamPrimer golpe"):
                        e.AttackState==1?(e.PatternStep==0?"CamI · Corredor único":e.PatternStep==2?"CamIII · Corredor único":c.CampanaSecondaryWarning?"CamSegundo aviso":"CamPrimer aviso"):"CamApertura";
                    Mechanism(action,p,false,0,c.CampanaOpenFlank>0);
                    if(c.CampanaSteamActive&&!c.Defeated)
                    {
                        Piece("campana_vapor",c.CampanaSteamFirst,22,47,8);
                        Piece("campana_vapor",c.CampanaSteamSecond,22,47,8);
                    }
                    continue;
                }
                var id=PoseId(e);
                V remote=e.AttackPoint,aim=e.Aim;
                if(id=="L08_31")remote=c.SeedCenter(Mathf.Clamp(c.CurrentSeed,0,2));
                if(id=="V05_14")
                {
                    if(c.VigiliaWire<0||!c.VigiliaAnchorIntact(c.VigiliaWire)){id="V04_14";frame=0;}
                    else remote=c.VigiliaWireOrigin(c.VigiliaWire);
                }
                if(id=="R02_26"||id=="R03_26")
                    aim=c.VentEnd(e,e.PatternStep)-CombatWorld.VentStart(e,e.PatternStep);
                if(id=="T04_12")
                {
                    frame=0;
                    for(int j=0;j<2;j++)
                    {
                        var drum=c.AtrioDrumAt(j);
                        if(drum.Stage==CombatWorld.AtrioDrumStage.Idle)continue;
                        var current=drum.Stage==CombatWorld.AtrioDrumStage.Sweep?"T05_12":"T04_12";
                        ProjectPose(current,drum.Stage==CombatWorld.AtrioDrumStage.Warning?2:drum.Stage==CombatWorld.AtrioDrumStage.Lifting?5:3,p,drum.Position,aim);
                        frame=-1;
                    }
                    if(frame<0)continue;
                }
                bool impact=hit.TryGetValue(e.Id,out float left)&&left>0;
                ProjectPose(id,frame,p,remote,aim,impact);
                if(impact&&!enemies.ContainsKey(e.Id))hit[e.Id]=0;
            }
            if(host.Session.DefenseVisible)
            {
                if(defenseView)defenseView.gameObject.SetActive(false);
                var p=c.DefenseTarget;
                if(c.SortingDefense)Piece("mesa_lote",p,33,41,10);
                else ProjectPose("D00_lote",lotImpact?3:c.Defense==DefensePhase.Fighting?2:0,p,p,V.right);
                for(int i=0;i<c.DefenseIntegrity;i++)Piece("mesa_sello",p+new V((i-1)*15,c.SortingDefense?14:0)/density,8,8,12);
            }
            emissions.Clear();lotImpact=false;
            for(int j=storyCount;j<storyPool.Count;j++)storyPool[j].enabled=false;
        }
    }
}
