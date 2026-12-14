using System;
using System.IO;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    internal sealed partial class RenacerPrologue
    {
        readonly bool theatre=FoundryExpeditionReview.RenacerOrientationSelected;
        static readonly float[] FilmTimes={0,6,12,19,24,30};
        BinaryReader sequence;
        readonly int[] offsets=new int[901];
        Texture2D current;
        AudioClip theatreMusic;
        bool fallback;
        int shown=-1;
        static string Media(string file)=>Path.Combine(Application.streamingAssetsPath,"TeatroD",file);
        Texture2D[] LoadTheatre()
        {
            var pictures=new Texture2D[5];
            for(int i=0;i<5;i++)
            {
                var tex=new Texture2D(2,2,TextureFormat.RGB24,false);
                tex.LoadImage(File.ReadAllBytes(Media($"0{i+1}.png")),true);
                pictures[i]=tex;
            }
            theatreMusic=Resources.Load<AudioClip>(CutArt+"audio/teatro-v2");
            current=new Texture2D(1280,720,TextureFormat.RGB24,false);
            try
            {
                sequence=new BinaryReader(File.OpenRead(Media("Teatro.frames")));
                for(int i=0;i<offsets.Length;i++) offsets[i]=sequence.ReadInt32();
                if(offsets[900]!=sequence.BaseStream.Length)throw new InvalidDataException("Secuencia incompleta");
            }
            catch(Exception ex) { MovieError(ex.Message); }
            return pictures;
        }
        void MovieError(string message)
        {
            fallback=true;
            Debug.LogWarning("[Teatro] Láminas de respaldo: "+message);
        }
        void ShowFrame()
        {
            if(fallback)return;
            int index=Mathf.Clamp((int)((FilmTimes[panel]+beat)*30),0,899);
            if(index==shown)return;
            try
            {
                int size=offsets[index+1]-offsets[index];
                if(size<=0||size>2000000)throw new InvalidDataException("Índice de imagen");
                if(sequence.BaseStream.Position!=offsets[index])sequence.BaseStream.Position=offsets[index];
                if(!current.LoadImage(sequence.ReadBytes(size),false))throw new InvalidDataException("Imagen "+index);
                if(shown<0||shown/30!=index/30)Report("Fotograma "+index);
                shown=index;
            }
            catch(Exception ex){MovieError(ex.Message);}
        }
        void StartFilm(int index)
        {
            stage=Stage.Story;
            root.gameObject.SetActive(false);
            score.Stop();chaseAccent.Stop();cue.Stop();ambience.Stop();
            panel=index;beat=0;
            lastPausedAt=Time.unscaledTime;
            ShowFrame();
            score.loop=false;
            score.clip=theatreMusic;
            MixFilm(ReviewProfiles.Master*ReviewProfiles.Ambience);
            if(theatreMusic){score.time=FilmTimes[index];score.Play();}
            Report("Teatro "+panel);
        }
        void MixFilm(float volume)
        {
            float at=FilmTimes[panel]+beat;
            score.volume=volume*.82f*Mathf.Clamp01(((panel<3?19:30)-at)*4);
        }
        void ReleaseFilm()
        {
            sequence?.Dispose();
            if(current)UnityEngine.Object.Destroy(current);
            if(ring)UnityEngine.Object.Destroy(ring);
            foreach(var tex in panels)if(tex)UnityEngine.Object.Destroy(tex);
        }
        void TickFilm()
        {
            // La carga inicial y los bloqueos largos no deben consumir escenas.
            float elapsed=Time.unscaledDeltaTime;
            if(elapsed>.2f)
            {
                elapsed=1f/30f;
                if(theatreMusic && beat < FilmTimes[panel+1]-FilmTimes[panel])
                {
                    score.time=FilmTimes[panel]+beat;
                    if(!score.isPlaying)score.Play();
                }
            }
            beat+=elapsed;
            bool skip=input.UIConfirm&&beat>1.15f;
            float duration=FilmTimes[panel+1]-FilmTimes[panel];
            if(!skip&&beat<duration){ShowFrame();return;}
            if(panel==2){score.Stop();score.loop=true;ResetEscape();return;}
            if(panel==4){score.Stop();Report("handoff");complete();return;}
            if(skip){StartFilm(panel+1);return;}
            panel++;beat-=duration;ShowFrame();Report("Teatro "+panel);
        }
        void DrawFilm(Rect frame)
        {
            GUI.DrawTexture(frame,fallback?panels[panel]:current,ScaleMode.ScaleToFit);
        }

        string FilmCaption()=>panel switch {
            0=>"En la ciudad junto al agua, cada gesto de cariño encendía una chispa.",
            1=>"El odio acumulado durante años cobró forma y arrasó la ciudad.",
            2=>beat<3?"Solo Miga sobrevivió.":"Entre los escombros, una chispa la encontró.",
            3=>"La criatura volvió. Miga siguió a la chispa hasta las Puertas.",
            _=>beat<3.1f?"Al otro lado, Miga oyó correr el agua.":"Había llegado a Trama."
        };

        static Vector4[] StreetWalls()=>new Vector4[]{
            new(-2,0,1,15),new(115,7.15f,242,1),new(115,-7.15f,242,1),
            new(16,0,3,5),new(37,-3.3f,4,7.5f),new(54,3,4,8),new(72,0,5,6),
            new(90,3,4,8),new(107,-3,5,8),new(125,0,6,6),
            new(143,4.7f,19,5.2f),new(143,-4.7f,19,5.2f),
            new(176,0,4,5),new(192,-3,4,8),new(208,3,4,8),
            new(226,4.5f,6,5),new(226,-4.5f,6,5),new(232,0,1,6)};
        const string Halo="NoSpark/Renacimiento/Art/Menu/spark_glow";
        readonly float[] drops=new float[12];
        readonly SpriteRenderer[] lamps=new SpriteRenderer[34];
        readonly SpriteRenderer[] grit=new SpriteRenderer[48];
        readonly SpriteRenderer[] slabs=new SpriteRenderer[14];
        readonly SpriteRenderer[] beams=new SpriteRenderer[5];
        readonly Vector2[] origin=new Vector2[48];
        readonly float[] launched=new float[48];
        int cursor;
        float closing,oldAge,shake;
        Vector2 guide;
        Texture2D ring;
        void InitStreet()
        {
            miga.transform.localScale=Vector3.one*1.46f;
            for(int i=0;i<lamps.Length;i++)
            {
                float side=i%2==0?1:-1;
                float x=i*7+2;
                lamps[i]=Piece("Reflejo",Halo,new Vector2(x,side*5.4f),new Vector2(12,8),-18);
                bool wet=x<46||x>125&&x<170||i%4==0;
                lamps[i].color=wet?new Color(.35f,.58f,.95f,.24f):new Color(.96f,.46f,.2f,.22f);
                for(int j=0;j<5;j++)Piece("Piedra",RubblePath+"fragmento",new Vector2(x+j*.68f,side*(6.6f+.6f*Mathf.Sin(i*21+j))),Vector2.one*(.33f+j*.12f),-16);
            }
            for(int i=0;i<2;i++)
            {
                Piece("Umbral",PaintedRoad+"barrera-"+i,new Vector2(226,i==0?4.5f:-4.5f),new Vector2(7,6.8f),-20);
                for(int j=0;j<5;j++)Piece("Pasaje",PaintedRoad+"barrera-"+j,new Vector2(135.4f+j*3.8f,i==0?4.7f:-4.7f),new Vector2(5.6f,6.2f),-19);
            }
            for(int i=0;i<grit.Length;i++)grit[i]=Piece("Impacto",RubblePath+"fragmento",Vector2.zero,Vector2.one*(.28f+i%4*.19f),11);
            for(int i=0;i<slabs.Length;i++)slabs[i]=Piece("Grieta",RubblePath+"fragmento",Vector2.zero,new Vector2(3,2),-9);
            for(int i=0;i<beams.Length;i++)
            {
                beams[i]=Piece("Sombra del paso",Halo,new Vector2(134+4*i,0),new Vector2(5,24),1);
                beams[i].color=new Color(.04f,.035f,.11f,.76f);
            }
            ring=new Texture2D(192,192,TextureFormat.RGBA32,false);
            var pixels=new Color32[192*192];
            for(int i=0;i<pixels.Length;i++)
            {
                float d=new Vector2(i%192-95.5f,i/192-95.5f).magnitude;
                pixels[i]=new Color32(255,182,111,(byte)(d>95?0:d>91?255:27));
            }
            ring.SetPixels32(pixels);ring.Apply(false,true);
        }
        void ResetStreet()
        {
            miga.color=Color.white;guide=new Vector2(5,0);closing=shake=0;oldAge=-1;
            for(int i=0;i<grit.Length;i++)launched[i]=-10;
            for(int i=0;i<drops.Length;i++)
            {
                bool dynamicWall=i>=2&&i!=7&&i!=8;
                drops[i]=dynamicWall?-1:2;
                rubble[i].Collider.enabled=!dynamicWall;
                rubble[i].Intact.enabled=!dynamicWall&&i!=7&&i!=8;
            }
            Physics2D.SyncTransforms();
        }
        void Impact(Vector2 center)
        {
            PlayPhysicalCue(warningRumble,.46f);
            shake=.25f;
            for(int i=0;i<16;i++)
            {
                int j=cursor++%grit.Length;
                origin[j]=center;
                launched[j]=time;
            }
        }
        void StreetStep(float dt)
        {
            float f=escape.Progress;
            float nextY=0;
            var p=escape.Position;
            bool found=false;
            for(int i=0;i<drops.Length;i++)
            {
                var wall=rubble[i];
                Vector2 pos=wall.Collider.transform.position;
                float half=wall.Collider.size.x*.5f;
                if(drops[i]<0&&f>pos.x-13){drops[i]=0;PlayPhysicalCue(warningRumble,.21f);}
                if(drops[i]>=0&&drops[i]<1)
                {
                    drops[i]+=dt;
                    if(drops[i]>=1){wall.Collider.enabled=true;Impact(pos);}
                }
                if(i==7||i==8)continue;
                if(wall.Collider.enabled&&escape.Threat>pos.x+half)
                {
                    SetRubbleBroken(wall,true);
                    Impact(pos);
                }
                if(!found&&float.IsNegativeInfinity(wall.BrokenAt)&&pos.x+half+.55f>p.x&&pos.x-p.x<12.9f)
                {
                    nextY=pos.y==0?(p.y>.4f?4.6f:p.y<-.4f?-4.6f:guide.y>0?4.6f:-4.6f):pos.y>0?-3.35f:3.35f;
                    found=true;
                }
            }
            var age=escape.ClawAge;
            if(oldAge<1.16f&&age>=1.16f)Impact(UnityPhysics.ToUnity(escape.Claw));
            oldAge=age;
            if(age>=0&&age<1.16f&&Mathf.Abs(nextY-escape.Claw.y)<2.25f)
            {
                for(int i=0;i<2;i++)
                {
                    float y=escape.Claw.y+(escape.Claw.y>0?-1:1)*(i==0?2.85f:-2.85f);
                    if(Mathf.Abs(y)>6.2f)continue;
                    bool clear=true;
                    foreach(var wall in rubble)
                    {
                        Vector2 center=wall.Collider.transform.position;
                        if(!float.IsNegativeInfinity(wall.BrokenAt))continue;
                        if(Mathf.Abs(center.x-escape.Claw.x)<wall.Collider.size.x/2+1.4f&&
                            Mathf.Abs(center.y-y)<wall.Collider.size.y/2+.4f)clear=false;
                    }
                    if(clear){nextY=y;break;}
                }
            }
            guide.x=Mathf.Lerp(guide.x,Mathf.Min(230,p.x+5.5f),dt*5);
            guide.y=Mathf.Lerp(guide.y,nextY,dt*(age>=0?12:4));
            if(age>=0&&age<1.16f&&Vector2.Distance(guide,UnityPhysics.ToUnity(escape.Claw))<2.3f)
                guide.x=escape.Claw.x-2.35f;
        }
        void MixStreet(float volume)
        {
            float f=escape.Progress;
            bool quiet=escape.Phase==3;
            float mix=quiet?0:Mathf.Clamp01((f-(f>=157?157:20))/5);
            float rate=Time.unscaledDeltaTime*3;
            ambience.volume=volume*(quiet?.07f+.045f*Mathf.Sin(time*5):.38f);
            score.volume=Mathf.MoveTowards(score.volume,volume*.7f*mix,rate);
            chaseAccent.volume=Mathf.MoveTowards(chaseAccent.volume,volume*mix*Mathf.Lerp(.2f,.86f,f/230),rate);
        }
        void PoseStreet(bool reduced)
        {
            shake=Mathf.Max(0,shake-Time.unscaledDeltaTime);
            if(!reduced&&shake>0)view.transform.position+=new Vector3(0,.45f*shake*Mathf.Sin(time*68),0);
            for(int i=0;i<drops.Length;i++)
            {
                if(i==7||i==8)continue;
                var wall=rubble[i];
                var art=wall.Intact;
                float t=drops[i];
                art.enabled=t>=.62f&&float.IsNegativeInfinity(wall.BrokenAt);
                float h=reduced?0:Mathf.Clamp01((1-t)/.38f);
                art.transform.position=wall.Collider.transform.position+Vector3.up*(6*h*h);
                art.color=new Color(1,1,1,1-h);
            }
            for(int i=0;i<grit.Length;i++)
            {
                float age=time-launched[i];
                var node=grit[i];
                node.enabled=!reduced&&age<1.2f;
                if(!node.enabled)continue;
                float rise=Mathf.Max(0,age*(4+i%6-13*age));
                node.transform.position=origin[i]+new Vector2(Mathf.Sin(i*2.4f),Mathf.Cos(i*2.4f))*
                    (1+i%4)*Mathf.Clamp01(age*2)+Vector2.up*rise;
                node.transform.rotation=Quaternion.Euler(0,0,age*270+i*53);
                node.color=new Color(1,1,1,Mathf.Clamp01((1.2f-age)*2));
            }
            for(int i=0;i<slabs.Length;i++)
            {
                slabs[i].enabled=escape.Progress>188;
                slabs[i].transform.position=new Vector2(escape.Threat+1+Mathf.Sin(i*39),-8+i*1.25f);
            }
            float a=escape.ClawAge;
            limbNear.enabled=escape.Reached||a>.8f;
            if(!limbNear.enabled)return;
            float reach=escape.Reached?Mathf.SmoothStep(0,1,closing/.6f)*(1-Mathf.SmoothStep(0,1,(closing-.66f)/.47f)):
                Mathf.SmoothStep(0,1,(a-.8f)/.36f)*(1-Mathf.SmoothStep(0,1,(a-1.27f)/.46f));
            Vector2 target=escape.Reached?new Vector2(230,0):UnityPhysics.ToUnity(escape.Claw);
            Vector2 tip=Vector2.Lerp(new Vector2(escape.Threat-3,0),target,reach);
            limbNear.transform.position=tip+new Vector2(-8,-1.3f);
            limbNear.transform.localScale=new Vector3(16/limbNear.sprite.rect.width,6/limbNear.sprite.rect.height,1);
        }
        void CloseStreet()
        {
            float previous=closing;
            closing+=Time.unscaledDeltaTime;
            if(previous<.69f&&closing>=.69f){Impact(new Vector2(229,0));PlayPhysicalCue(stepWeightAlt,.76f);}
            UpdateWorld();
            miga.color=new Color(1,1,1,1-Mathf.Clamp01((closing-.39f)/.28f));
            miga.transform.position=Vector2.Lerp(UnityPhysics.ToUnity(escape.Position),new Vector2(230.7f,0),closing/.64f);
            if(closing>=1.48f)StartFilm(3);
        }
        Vector2 ScreenPoint(Vector2 world)
        {
            var p=view.WorldToScreenPoint(world);
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            return new Vector2(640+(p.x-Screen.width*.5f)/scale,360-(p.y-Screen.height*.5f)/scale);
        }
        void DrawStreet()
        {
            float unit=ScreenPoint(Vector2.right).x-ScreenPoint(Vector2.zero).x;
            float a=escape.ClawAge;
            if(a>=0&&a<1.16f&&!escape.Reached)
            {
                var p=ScreenPoint(UnityPhysics.ToUnity(escape.Claw));
                float d=3.8f*unit;
                GUI.DrawTexture(new Rect(p.x-d/2,p.y-d/2,d,d),ring);
                d*=1-a/1.16f;
                GUI.DrawTexture(new Rect(p.x-d/2,p.y-d/2,d,d),ring);
            }
            for(int i=0;i<drops.Length;i++)
            {
                if(drops[i]<0||drops[i]>=1)continue;
                var wall=rubble[i].Collider;
                var p=ScreenPoint(wall.transform.position);
                var size=wall.size*unit;
                var r=new Rect(p-size*.5f,size);
                Fill(r,new Color(.14f,.04f,.02f,.53f));
                for(float x=r.x;x<r.xMax;x+=23)
                {
                    Fill(new Rect(x,r.y,12,3),Gold);Fill(new Rect(x,r.yMax,12,3),Gold);
                }
                for(float y=r.y;y<r.yMax;y+=23)
                {
                    Fill(new Rect(r.x,y,3,12),Gold);Fill(new Rect(r.xMax,y,3,12),Gold);
                }
            }
            if(escape.Reached)
            {
                var p=ScreenPoint(new Vector2(230,0));
                float w=2*unit*Mathf.SmoothStep(0,1,(closing-.44f)/.29f);
                for(int j=-1;j<=1;j+=2)
                {
                    float x=p.x+j*2*unit-(j>0?w:0);
                    Fill(new Rect(x,p.y-3*unit,w,5.4f*unit),new Color(.16f,.14f,.21f));
                    Fill(new Rect(x+(j<0?w:0),p.y-3*unit,2,5.4f*unit),Gold);
                }
                Fill(new Rect(0,0,1280,720),new Color(.04f,.07f,.13f,Mathf.Clamp01((closing-.95f)/.53f)));
            }
        }
    }
}
