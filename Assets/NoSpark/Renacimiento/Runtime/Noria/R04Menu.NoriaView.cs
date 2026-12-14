using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Menu
    {
        static readonly Color NInk=new Color(.092f,.039f,.115f,.95f),NFire=new Color(1,.42f,.23f),
            NCyan=new Color(.45f,.96f,.89f),NViolet=new Color(.86f,.59f,1);
        static readonly Color[] NRanks={new Color(.5f,.89f,.76f),new Color(.42f,.76f,1),NViolet,new Color(1,.76f,.31f)};
        Color NCrest=>(noria.Leader?.FromWave??noria.Wave) switch{7=>NFire,14=>NViolet,21=>NCyan,28=>Gold,35=>new Color(1,.57f,.32f),
            42=>new Color(1,.45f,.67f),49=>new Color(.4f,.8f,1),55=>Color.cyan,61=>NViolet,_=>noria.Phase==1?NCyan:noria.Phase==2?NViolet:NFire};
        static Color FadeN(Color c,float a){c.a=a;return c;}
        static Rect NBox(float x,float y,float w,float h)=>new Rect(x-w*.5f,y-h*.5f,w,h);
        static Rect NSquare(Vector2 p,float w)=>NBox(p.x,p.y,w,w);
        Vector2 NP(V p)=>new Vector2(640+(p.x-noriaCenter.x)*NoriaUnit,360-(p.y-noriaCenter.y)*NoriaUnit);
        static Vector2 Orbit(float a,float r)=>new Vector2(Mathf.Cos(a)*r,Mathf.Sin(a)*r);
        static void NFrame(Rect r,Color c,float width=1)
        {
            Draw(null,new Rect(r.x,r.y,r.width,width),c);
            Draw(null,new Rect(r.x,r.yMax-width,r.width,width),c);
            Draw(null,new Rect(r.x,r.y,width,r.height),c);
            Draw(null,new Rect(r.xMax-width,r.y,width,r.height),c);
        }
        static void NPanel(Rect r,Color edge){
            Draw(null,r,NInk);NFrame(r,edge);
        }
        GUIStyle noriaText;
        void NT(string text,float x,float y,int size,Color c,float w=780,float h=52)
        {
            if(Event.current.type!=EventType.Repaint)return;
            noriaText??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,padding=new RectOffset(),wordWrap=true,richText=false};
            noriaText.font=size>=24?tramaFont:null;noriaText.fontSize=size;
            Text(NBox(x,y,w,h),text,noriaText,c);
        }
        static void NRot(Texture tex,Rect r,float degrees,Color c){
            var mat=GUI.matrix;GUIUtility.RotateAroundPivot(degrees,r.center);
            Draw(tex,r,c);GUI.matrix=mat;
        }
        static void NLine(Vector2 a,Vector2 b,float width,Color c){
            var d=b-a;
            NRot(null,NBox((a.x+b.x)*.5f,(a.y+b.y)*.5f,d.magnitude,width),Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,c);
        }
        static void NBar(float x,float y,float width,float height,float f,Color color){
            Draw(null,new Rect(x-2,y-2,width+4,height+4),NInk);
            Draw(null,new Rect(x,y,width*Mathf.Clamp01(f),height),color);
        }
        static void NStamp(Texture2D sheet,Rect dst,Rect uv,Color tint){
            Color old=GUI.color;GUI.color=tint;
            GUI.DrawTextureWithTexCoords(dst,sheet,uv);GUI.color=old;
        }
        static void NActor(Texture2D sheet,Vector2 center,int frame,int dir,float size,Color tint){
            float dx=64f/sheet.width,dy=64f/sheet.height;
            NStamp(sheet,NSquare(center,size),new Rect(frame*dx,1-(dir+1)*dy,dx,dy),tint);
        }
        void NIcon(int id,float x,float y,float size){
            var sheet=noriaArt.Sheets[id/20];int i=id%20;
            float gapX=2f/sheet.width,gapY=2f/sheet.height;
            NStamp(sheet,NBox(x,y,size,size),new Rect(i%5*.2f+gapX,.75f-i/5*.25f+gapY,.2f-gapX*2,.25f-gapY*2),Color.white);
        }
        static void NOrbit(Vector2 p,float radius,Color color,float age,int count=16,float size=5){
            if(ReviewProfiles.ReducedMotion)age=0;
            for(int j=0;j<count;j++)Draw(null,NSquare(p+Orbit(j*6.283185f/count+age,radius),size),color);
        }
        void NTile(Rect r,int x,int y,int w,int h){
            NStamp(noriaArt.Life,r,new Rect(x/1024f,1-(y+h)/1024f,w/1024f,h/1024f),Color.white);
        }
        void NMark(int id,Vector2 p,float size)=>NTile(NSquare(p,size),id*32,96,32,32);
        void NHearts(){
            float t=noria.PlayTime;
            Color border=noria.LastLife||t-noria.HurtFlash<.24f?NFire:t-noria.HealFlash<.25f?NCyan:Gold;
            NPanel(new Rect(16,14,278,53),border);
            for(int i=0;i<9;i++){
                int fill=noria.CatFill(i);
                float lift=0;
                if(!ReviewProfiles.ReducedMotion&&fill>0&&(i==8||noria.CatFill(i+1)==0)){
                    float age=t-Mathf.Max(noria.HealFlash,noria.HurtFlash);
                    if(age<.25f)lift=3*Mathf.Sin(age*12.56f);
                }
                NTile(new Rect(21+30*i,21-lift,27,26),fill*32,noria.LastLife?32:0,27,26);
            }
            NBar(24,54,262,5,1-noria.World.DodgeCooldown/noria.DodgeTime,Gold);
            int n=Mathf.Min(9,noria.Shields);
            if(n>0){
                NPanel(new Rect(16,68,12+n*19+(noria.Shields>9?52:0),26),t-noria.ShieldFlash<.25f?Ivory:NCyan);
                for(int i=0;i<n;i++)NTile(new Rect(23+19*i,74,14,13),0,64,14,13);
                if(noria.Shields>9)NT("+"+(noria.Shields-9),222,81,14,NCyan,48);
            }
        }
        void NProjectile(Projectile s,Vector2 pos){
            var d=new Vector2(s.Direction.x,-s.Direction.y);
            float scale=s.IsSplinter?.59f:1;
            var saved=GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,pos);
            NTile(NBox(pos.x-8*scale,pos.y,60*scale,26*scale),64*noria.Threads,128+28*noria.NeedleBody,64,28);
            GUI.matrix=saved;
            if(!ReviewProfiles.ReducedMotion&&noria.Threads!=0&&!s.IsSplinter){
                float t=Mathf.Repeat(noria.PlayTime*4+s.Execution*.113f,1);
                var p=pos-d*(32+12*t)+new Vector2(-d.y,d.x)*Mathf.Sin(t*6.28f)*4;
                var c=noria.HasFire?NFire:noria.HasFrost?NCyan:noria.HasVenom?Color.green:NViolet;
                Draw(null,NSquare(p,4-t*2),FadeN(c,1-t));
            }
        }
        void DrawNoria()
        {
            GUI.matrix=GUI.matrix*Matrix4x4.Scale(new Vector3(1.5f,1.5f,1));
            GUI.BeginGroup(new Rect(0,0,1280,720));
            try{
                if(Event.current.type==EventType.Repaint){
                    PaintNoriaArena();
                    if(!NoriaDialog&&!noriaBook&&!noria.Choosing)PaintNoriaHud();
                }
                if(NoriaDialog)PaintNoriaDialog();
                else if(noriaBook)PaintNoriaBook();
                else if(noria.Choosing)PaintNoriaChoices();
            }finally{GUI.EndGroup();}
        }
        void PaintNoriaArena()
        {
            var world=noria.World;
            float t=ReviewProfiles.ReducedMotion?0:noria.PlayTime;
            float w=NoriaFloor.ViewWidth/NoriaFloor.Width,h=NoriaFloor.ViewHeight/NoriaFloor.Height;
            NStamp(noriaArt.Plaza,new Rect(0,0,1280,720),new Rect(.5f+noriaCenter.x/NoriaFloor.Width-w/2,.5f+noriaCenter.y/NoriaFloor.Height-h/2,w,h),Color.white);
            if(noriaBook||noria.Choosing)return;
            if(!ReviewProfiles.ReducedMotion){
                var water=NP(NoriaFloor.Map(906,94));
                if(water.y>-100&&water.y<720)
                    for(int j=0;j<15;j++)Draw(null,new Rect(water.x+Mathf.Sin(j*4)*12,water.y+(j*31+t*177)%75,2,7),FadeN(NCyan,.32f));
                for(int j=0;j<27;j++){
                    float x=(j*271+Mathf.Sin(j+t)*9+10)%1280,y=720-Mathf.Repeat(j*167+t*14,720);
                    Draw(null,new Rect(x,y,2,2),FadeN(Gold,.45f));
                }
            }
            foreach(var fx in noria.Effects){
                var a=NP(fx.From);
                if(fx.Radius==0&&(a.x< -400||a.x>1680||a.y< -400||a.y>1120))continue;
                float life=Mathf.Clamp01((fx.End-noria.PlayTime)*4);
                var ink=FadeN(fx.Style switch{0=>NFire,1=>NCyan,2=>Color.green,3=>NViolet,5=>Color.cyan,6=>NFire,_=>Gold},life*.82f);
                if(fx.Radius>0){
                    if(fx.Radius>50)continue;
                    float rad=fx.Radius*NoriaUnit*(ReviewProfiles.ReducedMotion?1:1-.65f*life*life);
                    NOrbit(a,rad,ink,life*.5f,12+Mathf.Min(noria.Synergies,8),3+life*2);
                }else{
                    Vector2 b=NP(fx.To),k=Vector2.Lerp(a,b,.56f)+new Vector2(7,-7);
                    NLine(a,k,2,ink);NLine(k,b,2,ink);
                    if(noria.Synergies>0)Draw(noriaArt.Glow,NSquare(b,62),ink);
                }
            }
            foreach(var sign in noria.Warnings)MarkTide(sign);
            occupiedEdges=0;
            for(int pass=0;pass<2;pass++)
                foreach(var e in noria.Entries)if(e.Guardian==(pass==0))PaintNoriaFoe(e,t);
            var foot=NP(world.Player.Position);
            bool moving=noriaWalk.sqrMagnitude>.000001f;
            V facing=world.Needle.Phase==NeedlePhase.Preparation?world.NeedleDirection:moving?noriaWalk:world.Player.Aim;
            int frame=world.Defeated?15:ActorReview.MigaFrame(world,moving,noriaStride,world.Integrity.Protection>.47f,false);
            bool busy=noria.State==NoriaState.Combat&&(noria.Remaining>=20||world.Projectiles.Count>=20||noria.BossesAlive>0);
            if(busy)Draw(noriaArt.Glow,NSquare(foot-Vector2.up*16,100),Gold);
            if(noria.Shields>0)NOrbit(foot,29,NCyan,t,10,3);
            NActor(noriaArt.Miga,foot-Vector2.up*18,frame,ActorReview.Direction8(facing),74,Color.white);
            if(!NoriaDialog&&!noria.TitleVisible){
                var cursor=foot+new Vector2(world.Player.Aim.x,-world.Player.Aim.y)*60;
                Draw(null,NSquare(cursor,10),NInk);Draw(null,NSquare(cursor,6),NCyan);
            }
            foreach(var shot in world.Projectiles){
                if(!shot.Active)continue;
                Vector2 pos=NP(shot.Position);
                if(pos.x< -50||pos.x>1330||pos.y< -50||pos.y>770)continue;
                if(shot.Team==Team.Player)NProjectile(shot,pos);
                else{
                    int style=NoriaRun.ShotStyle(shot);
                    Color tint=shot.BreaksBarrier?NViolet:style is 21 or 25?Gold:style is 27 or 30 or 32?new Color(1,.53f,.45f):NFire;
                    if(style is 21 or 25 or 27 or 30 or 32 or 36)
                        NLine(pos,pos-new Vector2(shot.Direction.x,-shot.Direction.y)*15,4,FadeN(tint,.6f));
                    NRot(null,NSquare(pos,15),45,NInk);NRot(null,NSquare(pos,11),45,tint);
                    Draw(null,shot.BreaksBarrier?NBox(pos.x,pos.y,4,11):NSquare(pos,6),Ivory);
                }
            }
            if(busy){
                var tip=foot-Vector2.up*51;
                for(int side=-1;side<=1;side+=2){
                    var end=tip+new Vector2(9*side,-7);
                    NLine(end,tip,8,NInk);NLine(end,tip,4,Gold);
                }
                float radius=world.Player.Radius*NoriaUnit;
                Color ink=world.Invulnerable||world.Integrity.Protection>0?NCyan:Ivory;
                for(int i=0;i<4;i++){
                    Vector2 mark=foot+Orbit(i*Mathf.PI*.5f,radius);
                    Draw(null,NSquare(mark,7),NInk);Draw(null,NSquare(mark,4),ink);
                }
            }
        }
        void MarkTide(NoriaRun.Sign m){
            var p=NP(m.Center);float r=Mathf.Max(2,m.Radius*NoriaUnit);
            if(p.x+r<0||p.y+r<0||p.x-r>1280||p.y-r>720)return;
            bool ring=m.Shape is NoriaRun.Pattern.Ring or NoriaRun.Pattern.Collapse;
            Color c=m.Shape switch{NoriaRun.Pattern.Seed=>new Color(1,.69f,.86f),NoriaRun.Pattern.Pool=>new Color(.69f,1,.27f),
                NoriaRun.Pattern.Collapse=>NViolet,NoriaRun.Pattern.Ring=>Gold,_=>NFire};
            int n=Mathf.Clamp((int)(r*.38f),16,72);
            if(!ring)Draw(noriaArt.Glow,NSquare(p,2*r),FadeN(c,m.Live?.95f:.4f));
            if(m.Live||ring){
                Vector2 from=p+Vector2.right*r;
                for(int j=1;j<=n;j++){
                    var to=p+Orbit(6.283185f*j/n,r);
                    NLine(from,to,m.Live?5:2,m.Live?Ivory:c);from=to;
                }
            }else NOrbit(p,r,c,0,n,4);
            if(m.Live)return;
            if(ring){
                float side=m.Shape==NoriaRun.Pattern.Ring?1:-1;
                NOrbit(p,r+side*m.Progress*19,c,0,12,6);
            }else{
                NOrbit(p,r*(1-m.Progress),c,0,14,4);
                NRot(null,NSquare(p,12),45,NInk);NRot(null,NSquare(p,8),45,c);
            }
        }
        ulong occupiedEdges;
        void PaintNoriaFoe(NoriaRun.Entry entry,float t)
        {
            var a=entry.Actor;if(a!=null&&!a.Alive)return;
            Vector2 p=NP(a==null?entry.Point:a.Position);
            Color ink=entry.Guardian?NCrest:NFire;
            if(p.x<20||p.x>1260||p.y<20||p.y>700){
                Vector2 d=p-new Vector2(640,360);
                Vector2 edge=new Vector2(640,360)+d*Mathf.Min(610/Mathf.Max(.01f,Mathf.Abs(d.x)),265/Mathf.Max(.01f,Mathf.Abs(d.y)));
                if(edge.y<160){
                    float margin=edge.x<310?(noria.Shields>0?146:120):Mathf.Abs(edge.x-640)<233&&noria.BossesAlive>0?158:95;
                    if(edge.y<margin)edge=new Vector2(640,360)+d*((360-margin)/-d.y);
                }
                int sector=(int)((Mathf.Atan2(d.y,d.x)+Mathf.PI)*7);
                ulong mask=1UL<<sector;
                if((occupiedEdges&mask)==0){
                    occupiedEdges|=mask;
                    NRot(null,NSquare(edge,17),45,NInk);NRot(null,NSquare(edge,13),45,entry.Guardian?NViolet:ink);
                    Draw(null,NSquare(edge+d.normalized*8,6),Ivory);
                }
                if(p.x< -90||p.x>1370||p.y< -90||p.y>810)return;
            }
            if(a==null){
                NOrbit(p,entry.Guardian?54:28,ink,t*2);
                if(entry.Guardian)NIcon(entry.FromWave==67?noria.Crest:entry.Crested,p.x,p.y,55);
                else NRot(null,NSquare(p,12),45,ink);
                return;
            }
            float size=entry.Span;
            if(entry.Guardian&&entry.NextBurst<.8f)NOrbit(p,ReviewProfiles.ReducedMotion?65:52+entry.NextBurst*23,ink,-t,16);
            if(entry.Conductor&&entry.NextBurst<1)NOrbit(p,38,NCyan,-t,10,4);
            if(entry.Dashing&&!ReviewProfiles.ReducedMotion)
                NLine(p,p-new Vector2(a.Aim.x,-a.Aim.y)*28,10,FadeN(Gold,.63f));
            if(entry.Diver&&entry.Charging){
                var cue=p+new Vector2(a.Aim.x,-a.Aim.y)*37;
                NRot(null,NSquare(cue,12),45,NInk);NRot(null,NSquare(cue,8),45,Gold);
            }
            if(entry.Charging)Draw(noriaArt.Glow,NSquare(p+new Vector2(a.Aim.x,-a.Aim.y)*20,size),NFire);
            Draw(null,NBox(p.x,p.y+size*.27f,size*.46f,5),FadeN(NInk,.5f));
            int pose=entry.Pose(t);
            var uv=new Rect(pose/6f,1-(entry.Look+1f)/NoriaRun.Figures,1f/6,1f/NoriaRun.Figures);
            if(a.Aim.x<0){uv.x+=uv.width;uv.width=-uv.width;}
            NStamp(noriaArt.Bestiary,NSquare(p,size),uv,Color.white);
            if(entry.Armored)NOrbit(p,size*.39f,NCyan,t,9,3);
            if(entry.Marked&&(entry.Elite||entry.Guardian||entry.Breaker||entry.Charging))
                NMark(entry.Breaker?(int)Omen.Rend:entry.Badge,p-Vector2.up*(size*.43f+12),entry.Guardian?27:20);
            if(entry.Elite)NRot(null,NSquare(p+new Vector2(-14,-size*.43f-10),7),45,Gold);
            if(entry.Veteran)NT("»",p.x+size*.39f,p.y-8,22,NViolet,28);
            if(entry.Burn>noria.PlayTime||entry.Poison>noria.PlayTime||entry.Chill>noria.PlayTime)
                NOrbit(p,entry.Guardian?44:25,entry.Chill>noria.PlayTime?NCyan:entry.Burn>noria.PlayTime?NFire:Color.green,t,9,4);
            if(a.Health<entry.Maximum||entry.Guardian)
                NBar(p.x-size*.32f,p.y-size*.43f,size*.64f,5,a.Health/entry.Maximum,entry.Guardian?NViolet:entry.Elite?Gold:NFire);
        }
    }
}