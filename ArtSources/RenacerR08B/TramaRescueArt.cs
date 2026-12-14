using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

public static class TramaRescueArt
{
    const int Width=1690, Height=1040;
    const float Unit=65;
    static PointF W(float x,float y) { return new PointF(Width/2f+x*Unit,Height/2f-y*Unit); }
    static Color C(string hex) { return ColorTranslator.FromHtml("#"+hex); }
    static Color A(string hex,int alpha) { return Color.FromArgb(alpha,C(hex)); }
    static Color Shade(Color baseColor,int amount)
    {
        return Color.FromArgb(Math.Max(0,Math.Min(255,baseColor.R+amount)),
            Math.Max(0,Math.Min(255,baseColor.G+amount)),Math.Max(0,Math.Min(255,baseColor.B+amount)));
    }
    static void Fill(Graphics g,Color c,params PointF[] points)
    { using(var brush=new SolidBrush(c)) g.FillPolygon(brush,points); }
    static void Rect(Graphics g,Color c,float x,float y,float w,float h)
    { using(var brush=new SolidBrush(c)) g.FillRectangle(brush,x,y,w,h); }
    static void Oval(Graphics g,Color c,float x,float y,float w,float h)
    { using(var brush=new SolidBrush(c)) g.FillEllipse(brush,x,y,w,h); }
    static void Stroke(Graphics g,Color c,float width,params PointF[] points)
    { using(var pen=new Pen(c,width)) { pen.LineJoin=LineJoin.Round; g.DrawLines(pen,points); } }
    static void Line(Graphics g,Color c,float thick,float x,float y,float x2,float y2)
    { Stroke(g,c,thick,new PointF(x,y),new PointF(x2,y2)); }
    static void Glow(Graphics g,string color,int alpha,float x,float y,float w,float h)
    {
        using(var shape=new GraphicsPath())
        {
            shape.AddEllipse(x-w/2,y-h/2,w,h);
            using(var b=new PathGradientBrush(shape))
            {
                b.CenterColor=A(color,alpha);
                b.SurroundColors=new[]{A(color,0)};
                g.FillPath(b,shape);
            }
        }
    }
    static GraphicsPath Outline(float[] outline)
    {
        var path=new GraphicsPath();
        path.AddPolygon(Enumerable.Range(0,outline.Length/2)
            .Select(i=>W(outline[2*i],outline[2*i+1])).ToArray());
        return path;
    }

    static void DistantTrama(Graphics g,string key,int seed)
    {
        bool sky=key=="gallery"||key=="passage";
        using(var wash=new LinearGradientBrush(new Rectangle(0,0,Width,Height),
            C(sky?"24464a":"111b28"),C(sky?"12232c":"0b1420"),90))
            g.FillRectangle(wash,0,0,Width,Height);
        var rd=new Random(seed);
        Glow(g,sky?"d5c586":"254e57",sky?190:155,1110,215,1450,600);
        for(int layer=0;layer<4;layer++)
        {
            string color=(new[]{"668280","4d7270","385956","294745"})[layer];
            for(int i=0;i<26;i++)
            {
                float x=i*69+rd.Next(-35,35), baseY=331+layer*34+rd.Next(-29,31);
                float w=31+rd.Next(52), top=baseY-45-rd.Next(120)/(1+layer*.23f);
                if (!sky)
                {
                    float y=85+layer*240+rd.Next(-36,37);
                    Fill(g,A("294452",70-layer*10),new PointF(x-75,y+70),new PointF(x+9,y),
                        new PointF(x+w,y+34),new PointF(x+w+52,y+119),new PointF(x+45,y+145));
                    Line(g,A("607e82",24),2,x+9,y,x+w,y+34);
                    continue;
                }
                Fill(g,A(color,sky?182:86),new PointF(x-13,baseY),new PointF(x,top+18),
                    new PointF(x+w*.31f,top),new PointF(x+w*.73f,top+14),new PointF(x+w,baseY));
                Rect(g,A("f1c381",sky?88:31),x+w*.36f,top+35,4,10);
            }
        }
        for(int i=0;i<2900;i++)
        {
            int x=rd.Next(Width), y=rd.Next(Height);
            Rect(g,A(i%3==0?"b4ad8b":"071823",rd.Next(9,28)),x,y,rd.Next(1,5),1+rd.Next(3));
        }
    }

    static void Paving(Graphics g,string key,int seed)
    {
        var rd=new Random(seed);
        Color clay=C(key=="dungeon"?"544239":key=="refuge"?"68554c":key=="water"?"526363":"626a60");
        int pitch=key=="passage"?32:38;
        for(int row=0;row<34;row++)
        {
            int y=row*pitch, x=row%2==0?-58:-19;
            while(x<Width)
            {
                int w=rd.Next(39,103), h=pitch-rd.Next(2,6);
                var a=new PointF(x+2,y+3);var b=new PointF(x+w-4,y+1);
                var c=new PointF(x+w-1,y+h-4);var d=new PointF(x+5,y+h);
                Fill(g,Shade(clay,rd.Next(-21,21)),a,b,c,d);
                Stroke(g,A("d6bc91",54),1.55f,a,b);
                Stroke(g,A("121d24",132),1.55f,c,d);
                for(int i=0;i<6;i++)
                {
                    float px=x+7+rd.Next(w-15), py=y+5+rd.Next(h-10);
                    Line(g,A(i%3==0?"e2c598":"222b2b",rd.Next(12,43)),1,px,py,px+rd.Next(1,15),py+rd.Next(-1,2));
                }
                if(rd.Next(5)==0)
                    Stroke(g,A("171e22",91),1.2f,new PointF(x+w*.57f,y+1),new PointF(x+w*.65f,y+h*.47f),
                        new PointF(x+w*.52f,y+h*.72f),new PointF(x+w*.7f,y+h));
                x+=w;
            }
        }
        using(var gradient=new LinearGradientBrush(new Rectangle(0,0,Width,Height),
            A("92a9a1",38),A("0f1928",98),90))
            g.FillRectangle(gradient,0,0,Width,Height);
    }

    static void Rail(Graphics g,PointF a,PointF b,bool tall)
    {
        int count=Math.Max(1,(int)((b.X-a.X)/26));
        float elevation=tall?23:12;
        Line(g,A("030d15",155),13,a.X,a.Y+7,b.X,b.Y+7);
        for(int i=0;i<=count;i++)
        {
            float x=a.X+(b.X-a.X)*i/count;
            Line(g,C("4a5552"),9,x,a.Y+1,x,a.Y-elevation);
            Line(g,A("ddc492",91),2,x-2,a.Y,x-2,a.Y-elevation);
        }
        Line(g,C("242e39"),12,a.X,a.Y-elevation,b.X,b.Y-elevation);
        Line(g,C("758376"),3,a.X,a.Y-elevation-4,b.X,b.Y-elevation-4);
    }

    static void Walls(Graphics g,string key,float[] boundary,int seed,bool foreground)
    {
        var rd=new Random(seed);
        for(int i=0;i<boundary.Length;i+=2)
        {
            var a=W(boundary[i],boundary[i+1]);int next=(i+2)%boundary.Length;
            var b=W(boundary[next],boundary[next+1]);
            if(a.Y==b.Y && a.X>b.X && !foreground)
            {
                bool open=key=="gallery" || key=="passage"&& b.X<660 && a.X-b.X>210;
                if(open) { Rail(g,b,a,true); continue; }
                float rise=key=="refuge"?124:key=="dungeon"?100:key=="water"?137:112;
                Rect(g,C("262d33"),b.X,b.Y-rise,a.X-b.X,rise);
                for(int y=0;y<rise;y+=21)
                for(float x=b.X+(y%2==0?-18:0);x<a.X;x+=45)
                {
                    float left=Math.Max(b.X,x), width=Math.Min(a.X,x+43)-left;
                    if(width<=0) continue;
                    Rect(g,Shade(C(key=="dungeon"?"574c48":"454d4e"),rd.Next(-12,12)),left,b.Y-y-21,width,18);
                    Line(g,A("b7a386",42),1,left,b.Y-y-21,left+width,b.Y-y-21);
                }
                Line(g,C("757c72"),6,b.X,b.Y-rise,a.X,b.Y-rise);
                Line(g,A("10161d",165),13,b.X,b.Y+6,a.X,b.Y+6);
            }
            if(a.Y==b.Y && a.X<b.X && foreground)
            {
                Rail(g,a,b,key!="dungeon");
                for(float xx=a.X+13;xx<b.X-3;xx+=82)
                    if(rd.Next(3)!=0) Leaves(g,xx,a.Y-3,rd.Next(10,26),rd.Next(),"66765b","a09f66",.70f);
            }
            if(a.X==b.X && !foreground)
            {
                Line(g,C("222c33"),20,a.X,a.Y,b.X,b.Y);
                Line(g,C("6d7469"),4,a.X-5,a.Y,b.X-5,b.Y);
            }
        }
    }

    static void Arch(Graphics g,PointF center,float w,float h,bool window)
    {
        float x=center.X-w/2, y=center.Y-h;
        using(var arch=new GraphicsPath())
        {
            arch.AddArc(x,y,w,h*.63f,180,180);
            arch.AddLine(x+w,y+h*.31f,x+w,center.Y);
            arch.AddLine(x+w,center.Y,x,center.Y);
            arch.CloseFigure();
            if (!window)
                using(var brush=new SolidBrush(A("1d2d33",192))) g.FillPath(brush,arch);
            using(var shadow=new Pen(A("121a21",200),22)) g.DrawPath(shadow,arch);
            using(var stone=new Pen(C("797b6d"),15)) g.DrawPath(stone,arch);
            using(var edge=new Pen(A("d8c59b",115),2)) g.DrawPath(edge,arch);
        }
        for(int i=1;i<9;i++)
        {
            double t=Math.PI*i/9d;
            float xx=center.X+(float)Math.Cos(t)*w*.5f, yy=y+h*.315f-(float)Math.Sin(t)*h*.315f;
            Line(g,A("19232b",150),2,xx-4,yy+4,xx+4,yy-4);
        }
        Rect(g,C("434c47"),x-12,center.Y-6,25,12);
        Rect(g,C("434c47"),x+w-12,center.Y-6,25,12);
    }

    static void Lantern(Graphics g,PointF p,float scale)
    {
        Glow(g,"ffb366",163,p.X,p.Y,220*scale,152*scale);
        Rect(g,C("382c28"),p.X-7*scale,p.Y-12*scale,14*scale,24*scale);
        Rect(g,C("ffbc5e"),p.X-4*scale,p.Y-8*scale,8*scale,14*scale);
        Rect(g,C("ffe4a7"),p.X-1*scale,p.Y-7*scale,3*scale,12*scale);
        Rect(g,C("78563d"),p.X-9*scale,p.Y-12*scale,18*scale,3*scale);
    }

    static void Leaves(Graphics g,float x,float y,float radius,int seed,string deep,string light,float oval)
    {
        var rd=new Random(seed);
        for(int i=0;i<320;i++)
        {
            double a=rd.NextDouble()*Math.PI*2,s=Math.Sqrt(rd.NextDouble())*radius;
            float px=x+(float)(Math.Cos(a)*s), py=y+(float)(Math.Sin(a)*s)*oval;
            float size=rd.Next(3,10)*radius/44f;
            Oval(g,A(i%5==0?"d7ac85":i%3==0?light:deep,rd.Next(95,233)),px,py,size*1.9f,size);
        }
    }

    static void Tree(Graphics g,PointF basePoint,int seed)
    {
        float x=basePoint.X,y=basePoint.Y;
        var transform=g.Save();
        g.TranslateTransform(x,y);
        g.ScaleTransform(.90f,.72f);
        g.TranslateTransform(-x,-y);
        Glow(g,"092325",173,x,y,400,110);
        Stroke(g,C("372b33"),19,new PointF(x,y),new PointF(x-18,y-56),new PointF(x+9,y-112),new PointF(x-9,y-196));
        Stroke(g,C("9d6a54"),4,new PointF(x+4,y-7),new PointF(x-13,y-61),new PointF(x+15,y-113));
        for(int i=0;i<7;i++)
        {
            var tip=new PointF(x-110+i*36,y-166-(i%3)*26);
            Stroke(g,C("594039"),7,new PointF(x-11,y-71),new PointF(x+i*8-20,y-124),tip);
            Leaves(g,tip.X,tip.Y,55+i%3*8,seed+i,"795361","d8968a",.68f);
        }
        g.Restore(transform);
    }

    static void FloorDesign(Graphics g,string key,int seed)
    {
        var rd=new Random(seed);
        if(key=="water")
        {
            PointF p=W(-8.1f,-.60f);float w=6.6f*Unit,h=2.8f*Unit;
            Rect(g,C("293d42"),p.X-11,p.Y-11,w+22,h+22);
            using(var brush=new LinearGradientBrush(new RectangleF(p.X,p.Y,w,h),C("346e71"),C("143a47"),90))
                g.FillRectangle(brush,p.X,p.Y,w,h);
            for(int i=0;i<340;i++)
            {
                float x=p.X+5+rd.Next((int)w-37),y=p.Y+2+rd.Next((int)h-4);
                Line(g,A(i%3==0?"a6cbaa":"406c70",rd.Next(16,98)),i%5==0?2:1,x,y,x+rd.Next(4,31),y+1);
            }
            for(int i=0;i<5;i++) Lantern(g,new PointF(p.X+25+i*92,p.Y-16),.72f);
            for(int i=0;i<4;i++) Line(g,A("a1cbc0",102),2,p.X+26+i*33,p.Y,p.X+32+i*33,p.Y+65);
            var step=W(.52f,-1.36f);
            for(int i=0;i<8;i++) Rect(g,A("978c76",142-i*9),step.X-26,step.Y+i*8,44-i*2,4);
        }
        else if(key=="passage" || key=="gallery")
        {
            PointF a=W(-10,-.54f), b=W(10,-.54f);
            Line(g,A("d5ac70",98),2,a.X,a.Y,b.X,b.Y);
            Line(g,A("b7bca0",76),2,a.X,a.Y-13,b.X,b.Y-13);
            for(int i=0;i<19;i++)
            {
                float x=a.X+i*(b.X-a.X)/18;
                Fill(g,A("c8b58a",118),new PointF(x-8,a.Y-6),new PointF(x,a.Y-11),
                    new PointF(x+8,a.Y-6),new PointF(x,a.Y-2));
            }
            for(int i=0;i<(key=="gallery"?5:3);i++)
            {
                PointF ray=W(-5.5f+i*2.55f,key=="gallery"?4.2f:2.65f);
                for(int layer=0;layer<9;layer++)
                {
                    float offset=layer*8;
                    Fill(g,A(key=="gallery"?"ffdc9b":"ffe4aa",6),
                        new PointF(ray.X-31-offset,ray.Y-15),new PointF(ray.X+38+offset,ray.Y-15),
                        new PointF(ray.X+316+offset,ray.Y+325),new PointF(ray.X+166-offset,ray.Y+325));
                }
            }
        }
        if(key=="refuge")
        {
            var p=W(-2.42f,2.35f);
            Oval(g,A("2b1f25",178),p.X-83,p.Y-17,194,91);
            for(int i=0;i<9;i++)
                Line(g,A("b99970",83),2,p.X-69+i*17,p.Y+13,p.X-57+i*17,p.Y+49);
            Lantern(g,W(-3.18f,2.7f),1.18f);
            Lantern(g,W(2.05f,-3.48f),.90f);
        }
        if(key=="dungeon")
        {
            for(int x=-4;x<=7;x+=3) Lantern(g,W(x,1.10f),.68f);
            var child=W(6.6f,.58f);
            Glow(g,"e5ac79",145,child.X,child.Y-25,240,214);
            var s=W(5.25f,-.95f);
            Stroke(g,A("d0a775",125),3,new PointF(s.X,s.Y),new PointF(s.X+90,s.Y-9),new PointF(s.X+150,s.Y));
        }
    }

    static void SetDressing(Graphics g,string key)
    {
        if(key=="passage")
        {
            for(int i=0;i<5;i++)
            {
                var p=W(-6+i*2.50f,3.6f);
                Arch(g,p,115,145,i==0||i==4);
                Lantern(g,new PointF(p.X+72,p.Y-18),.85f);
                if(i%2==0) Leaves(g,p.X-51,p.Y-106,45,80+i,"33463e","8b9862",.74f);
            }
            for(int i=0;i<4;i++)
            {
                PointF urn=W(-6.75f+i*3.15f,2.50f);
                Oval(g,A("1e2828",141),urn.X-20,urn.Y-10,48,18);
                Oval(g,C("70594a"),urn.X-11,urn.Y-28,25,28);
                Oval(g,C("a47d5d"),urn.X-10,urn.Y-30,22,7);
                Oval(g,C("433b35"),urn.X-7,urn.Y-29,16,4);
                Leaves(g,urn.X+3,urn.Y-35,21,332+i,"3f593f","9f9e64",.70f);
            }
            var t=W(.0f,2.58f);
            Fill(g,C("643f46"),new PointF(t.X-27,t.Y-115),new PointF(t.X+26,t.Y-115),
                new PointF(t.X+25,t.Y-15),new PointF(t.X,t.Y),new PointF(t.X-25,t.Y-15));
            Stroke(g,A("edbd79",149),2,new PointF(t.X,t.Y-95),new PointF(t.X+13,t.Y-65),
                new PointF(t.X,t.Y-38),new PointF(t.X-13,t.Y-65),new PointF(t.X,t.Y-95));
        }
        if(key=="gallery")
        {
            for(int i=0;i<4;i++)
            {
                var p=W(-2.9f+i*2.47f,4.9f);
                Arch(g,p,132,159,true);
            }
            Tree(g,W(.42f,4.93f),983);
            Leaves(g,W(-5.5f,2.65f).X,W(-5.5f,2.65f).Y,61,432,"314c43","8c9c66",.53f);
            for(int i=0;i<4;i++)
            {
                PointF ledge=W(-2.1f+i*1.8f,-4.72f);
                Leaves(g,ledge.X,ledge.Y,36,961+i,"304b42","a89a71",.76f);
            }
        }
        if(key=="water")
        {
            var a=W(-5.8f,4.3f);
            Arch(g,a,148,186,false);
            for(int i=0;i<23;i++)
            {
                float x=a.X-47+i*4.2f;
                Line(g,A("75aeb0",22+i%4*19),3,x,a.Y-122-i%3*4,x+i%3,a.Y-7);
            }
            Glow(g,"74bbb6",113,a.X,a.Y,328,179);
            Lantern(g,W(3.0f,2.75f),.8f);
        }
        if(key=="refuge")
        {
            var p=W(-2.6f,4.46f);
            Arch(g,p,112,137,false);
            Leaves(g,p.X-118,p.Y-26,51,276,"374332","768457",.65f);
            Lantern(g,W(6.4f,2.62f),.75f);
        }
        if(key=="dungeon")
        {
            Arch(g,W(.4f,3.4f),156,139,false);
            Arch(g,W(6.25f,2.64f),132,138,false);
            var light=W(6.9f,2.45f);
            Fill(g,A("e6b27e",36),new PointF(light.X-31,light.Y-112),new PointF(light.X+31,light.Y-112),
                new PointF(light.X+164,light.Y+99),new PointF(light.X-100,light.Y+91));
            PointF debris=W(1.75f,-2.52f);
            var rd=new Random(721);
            for(int i=0;i<97;i++)
            {
                float x=debris.X+rd.Next(-63,52),y=debris.Y+rd.Next(-21,31),size=rd.Next(3,18);
                Fill(g,Shade(C("62544d"),rd.Next(-15,20)),new PointF(x-size,y+size*.22f),
                    new PointF(x-size*.53f,y-size*.49f),new PointF(x+size*.43f,y-size*.23f),new PointF(x+size,y+size*.33f));
            }
        }
    }

    public static void Room(string directory,string key,float[] boundary,int seed)
    {
        using(var image=new Bitmap(Width,Height,PixelFormat.Format32bppArgb))
        using(var g=Graphics.FromImage(image))
        using(var outline=Outline(boundary))
        {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            DistantTrama(g,key,seed);
            using(var shadow=new Pen(A("080e18",170),31)) g.DrawPath(shadow,outline);
            var state=g.Save();
            g.SetClip(outline);
            Paving(g,key,seed);
            FloorDesign(g,key,seed);
            g.Restore(state);
            Walls(g,key,boundary,seed,false);
            SetDressing(g,key);
            image.Save(Path.Combine(directory,key+".png"),ImageFormat.Png);
            g.Clear(Color.Transparent);
            Walls(g,key,boundary,seed,true);
            image.Save(Path.Combine(directory,key+"-front.png"),ImageFormat.Png);
        }
    }

    public static void Props(string directory)
    {
        foreach(string key in new[]{"parent","child","descent"})
        {
            using(var image=new Bitmap(160,160,PixelFormat.Format32bppArgb))
            using(var g=Graphics.FromImage(image))
            {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                if(key=="descent")
                {
                    for(int i=0;i<6;i++)
                    {
                        var door=new Rectangle(24+i*5,24+i*5,112-i*10,117-i*10);
                        using(var brush=new SolidBrush(C(i==0?"272a31":i%2==0?"483632":"6d5042")))
                            g.FillRectangle(brush,door);
                    }
                    for(int i=0;i<7;i++) Rect(g,Shade(C("b79268"),-i*11),54+i*3,56+i*8,51-i*6,3);
                    Lantern(g,new PointF(35,65),.34f);
                    Lantern(g,new PointF(126,65),.34f);
                }
                else
                {
                    bool child=key=="child";
                    Oval(g,A("09141c",145),31,115,97,30);
                    Fill(g,C("24232c"),new PointF(48,82),new PointF(58,66),new PointF(104,67),
                        new PointF(115,87),new PointF(128,123),new PointF(104,134),new PointF(38,128));
                    Fill(g,C(child?"6d6d4e":"4c5968"),new PointF(49,83),new PointF(58,66),new PointF(102,69),
                        new PointF(116,91),new PointF(113,120),new PointF(70,131),new PointF(42,121));
                    Oval(g,C(child?"75524b":"594748"),53,28,55,61);
                    Oval(g,C(child?"d8b390":"c6a484"),61,42,39,40);
                    Fill(g,C(child?"8a6157":"645355"),new PointF(56,65),new PointF(50,45),new PointF(64,27),
                        new PointF(98,30),new PointF(109,55),new PointF(76,48),new PointF(61,70));
                    Line(g,C("393039"),4,68,64,75,66);
                    Line(g,C("393039"),4,87,64,94,64);
                    Stroke(g,A("ddba97",150),3,new PointF(62,50),new PointF(70,42),new PointF(87,40));
                    if(child) Lantern(g,new PointF(101,116),.33f);
                    else
                    {
                        Oval(g,C("c1947a"),46,66,30,16);
                        Oval(g,C("c1947a"),91,69,21,17);
                    }
                }
                image.Save(Path.Combine(directory,key+".png"),ImageFormat.Png);
            }
        }
    }
}
