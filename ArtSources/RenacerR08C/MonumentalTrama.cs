using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

public static class MonumentalTrama
{
    const float Meter=64;
    const int Slice=896, Height=1536;
    static Color C(string hex,int alpha=255) { return Color.FromArgb(alpha,ColorTranslator.FromHtml("#"+hex)); }
    static PointF W(float x,float y) { return new PointF(x*Meter,768-y*Meter); }
    static void Fill(Graphics g,Color color,params PointF[] points)
    { using(var paint=new SolidBrush(color)) g.FillPolygon(paint,points); }
    static void R(Graphics g,Color c,float x,float y,float w,float h)
    { using(var b=new SolidBrush(c))g.FillRectangle(b,x,y,w,h); }
    static void E(Graphics g,Color c,float x,float y,float w,float h)
    { using(var b=new SolidBrush(c))g.FillEllipse(b,x,y,w,h); }
    static void L(Graphics g,Color c,float w,params PointF[] points)
    { using(var p=new Pen(c,w)) { p.LineJoin=LineJoin.Round; g.DrawLines(p,points); } }
    static Color Tone(Color c,int add)
    { return Color.FromArgb(Math.Max(0,Math.Min(255,c.R+add)),Math.Max(0,Math.Min(255,c.G+add)),Math.Max(0,Math.Min(255,c.B+add))); }
    static void Glow(Graphics g,PointF center,string color,int alpha,float width,float height)
    {
        using(var shape=new GraphicsPath())
        {
            shape.AddEllipse(center.X-width/2,center.Y-height/2,width,height);
            using(var fade=new PathGradientBrush(shape))
            {
                fade.CenterColor=C(color,alpha);
                fade.SurroundColors=new[]{C(color,0)};
                g.FillPath(fade,shape);
            }
        }
    }

    static void City(Graphics g,float left,float right, string key,int seed)
    {
        bool outside=key=="gallery"||key=="passage";
        var sky=new RectangleF(left,0,right-left,Height);
        using(var gradient=new LinearGradientBrush(sky,C(outside?"3a7374":"1b2637"),C("101e29"),90))
            g.FillRectangle(gradient,sky);
        var rand=new Random(seed);
        for(int area=0;area<4;area++)
            Glow(g,new PointF(left+(area+.6f)*(right-left)/4,315),outside?"ecd7a8":"4d9297",outside?167:115,1800,770);
        for(int layer=0;layer<5;layer++)
        for(float x=left-70;x<right;x+=38+layer*6)
        {
            float y=400+layer*116+rand.Next(-23,91), h=50+rand.Next(23,136), w=32+rand.Next(21,83);
            var shade=C((new[]{"88a49c","789893","5c827d","375665","233744"})[layer],outside?140:64);
            Fill(g,shade,new PointF(x-17,y+70),new PointF(x+15,y-h),new PointF(x+w*.63f,y-h-14),
                new PointF(x+w,y-7),new PointF(x+w+21,y+66));
            if(outside)
            {
                for(int i=0;i<3;i++) R(g,C("ecdca9",55+layer*6),x+22+i*11,y-h+27,3,9);
                if(rand.Next(5)==0) L(g,C("b6c2a8",65),3,new PointF(x+19,y-h),new PointF(x+19,y-h-28));
            }
        }
        for(int i=0;i<7500;i++)
        {
            float x=left+(float)rand.NextDouble()*(right-left), y=rand.Next(Height);
            R(g,C(i%2==0?"dde0b1":"0b1924",17),x,y,rand.Next(1,5),rand.Next(1,4));
        }
    }

    static void Pave(Graphics g,string key,float left,float right,int seed)
    {
        var rand=new Random(seed+311);
        R(g,C("253238"),left,0,right-left,Height);
        for(int row=0,y=0;y<Height;row++)
        {
            int h=24+(row%8<3?6:20)+(int)(6*Math.Abs(Math.Sin(row*.78)));
            float x=left-(row%2==0?40:12);
            while(x<right)
            {
                int w=rand.Next(43,row%8<2?84:133);
                double region=Math.Sin(x*.0035+Math.Cos(row*.13));
                string baseColor=key=="water"?"546a66":key=="crossing"||key=="cell"?"62524d":
                    region>.38?"746957":region<-.38?"506662":"636c60";
                Color top=Tone(C(baseColor),rand.Next(-19,19));
                var a=new PointF(x+rand.Next(2,5),y+rand.Next(2,4));
                var b=new PointF(x+w-5,y+2);
                var c=new PointF(x+w-1,y+h-5);
                var d=new PointF(x+7,y+h);
                Fill(g,top,a,b,c,d);
                L(g,C("d6c496",76),1.8f,a,b);
                L(g,C("171d2a",142),2,c,d);
                for(int k=0;k<6;k++)
                {
                    float sx=x+7+rand.Next(w-14),sy=y+7+rand.Next(h-13);
                    L(g,C(k%3==1?"dec396":"203333",rand.Next(13,48)),.9f,new PointF(sx,sy),
                        new PointF(sx+rand.Next(1,15),sy+rand.Next(-1,2)));
                }
                if(rand.Next(6)==0)
                    L(g,C("283338",98),1.5f,new PointF(x+w*.4f,y+1),new PointF(x+w*.52f,y+h*.24f),
                        new PointF(x+w*.43f,y+h*.71f),new PointF(x+w*.64f,y+h));
                x+=w;
            }
            y+=h;
        }
    }

    static void Branch(Graphics g,PointF point,float scale,int seed,bool flowers)
    {
        var rand=new Random(seed);
        float x=point.X,y=point.Y;
        Glow(g,point,"0b252c",109,225*scale,71*scale);
        for(int i=0;i<430;i++)
        {
            double a=rand.NextDouble()*Math.PI*2,u=Math.Sqrt(rand.NextDouble());
            float sx=x+(float)(Math.Cos(a)*u)*95*scale,sy=y+(float)(Math.Sin(a)*u)*64*scale;
            float sz=(rand.Next(6,27)*scale);
            string color=i%5==0?(flowers?"ddaa9a":"c6c893"):i%3==0?"8b9e69":i%3==1?"526d55":"304f49";
            Fill(g,C(color,rand.Next(101,229)),new PointF(sx,sy),new PointF(sx+sz*.73f,sy-sz*.35f),
                new PointF(sx+sz,sy-sz*.04f),new PointF(sx+sz*.43f,sy+sz*.31f));
        }
    }

    static void Arch(Graphics g,PointF p,float width,float height,bool open)
    {
        float x=p.X-width/2,y=p.Y-height;
        using(var arch=new GraphicsPath())
        {
            arch.AddArc(x,y,width,height*.68f,180,180);
            arch.AddLine(x+width,y+height*.34f,x+width,p.Y);
            arch.AddLine(x+width,p.Y,x,p.Y);
            arch.CloseFigure();
            if(!open)
                using(var brush=new SolidBrush(C("182d39",173)))g.FillPath(brush,arch);
            using(var border=new Pen(C("172b36",210),25)) g.DrawPath(border,arch);
            using(var border=new Pen(C("869082"),17)) g.DrawPath(border,arch);
            using(var ridge=new Pen(C("e4d3ab",136),2)) g.DrawPath(ridge,arch);
        }
        for(int i=0;i<8;i++)
        {
            double t=Math.PI*(i+.5)/8;
            float ax=p.X+(float)Math.Cos(t)*width*.5f,ay=y+height*.34f-(float)Math.Sin(t)*height*.34f;
            L(g,C("334240",179),2,new PointF(ax-5,ay-3),new PointF(ax+4,ay+4));
        }
    }

    static void Lamp(Graphics g,PointF p,float strength)
    {
        Glow(g,p,"f1a565",170,285*strength,198*strength);
        R(g,C("4b3731"),p.X-8,p.Y-14,16,26);
        R(g,C("ffc66c"),p.X-4,p.Y-9,8,17);
        R(g,C("fff4c4"),p.X-1,p.Y-7,2,14);
    }

    static void Edges(Graphics g,string key,float[] poly,bool front,int seed)
    {
        for(int i=0;i<poly.Length;i+=2)
        {
            int next=(i+2)%poly.Length;
            var a=W(poly[i],poly[i+1]);var b=W(poly[next],poly[next+1]);
            if(a.Y!=b.Y)
            {
                if(!front) L(g,C("263740"),13,a,b);
                continue;
            }
            if(a.X>b.X)
            {
                if(front) continue;
                bool railing=key=="gallery"||key=="passage"&&poly[i+1]>=4.8f;
                if(!railing)
                {
                    float rise=key=="water"?103:71;
                    R(g,C("31434a"),b.X,b.Y-rise,a.X-b.X,rise);
                    for(int row=0;row<4;row++)
                    for(float x=b.X-15*(row%2);x<a.X;x+=46)
                    {
                        float start=Math.Max(x,b.X),w=Math.Min(a.X,x+43)-start;
                        if(w<=0)continue;
                        R(g,C(row%2==0?"596362":"49595b"),start,b.Y-rise+row*18,w,16);
                    }
                    L(g,C("a9a38b",166),4,new PointF(b.X,b.Y-rise),new PointF(a.X,b.Y-rise));
                }
                else
                {
                    L(g,C("495d5b"),12,b,a);
                    for(float x=b.X+10;x<a.X-4;x+=27)
                        L(g,C("788e7d"),5,new PointF(x,b.Y),new PointF(x,b.Y-29));
                    L(g,C("b5a988"),6,new PointF(b.X,b.Y-29),new PointF(a.X,a.Y-29));
                }
                L(g,C("12232c",162),8,new PointF(b.X,b.Y+4),new PointF(a.X,a.Y+4));
            }
            else if(front)
            {
                L(g,C("192c35",219),12,a,b);
                L(g,C("808779",229),3,new PointF(a.X,a.Y-4),new PointF(b.X,b.Y-4));
                for(float x=a.X+30;x<b.X-15;x+=114+(i%6)*6)
                {
                    float v=.28f+.13f*(float)Math.Abs(Math.Sin(x*.011));
                    Branch(g,new PointF(x,a.Y+3),v,seed+i+(int)x,key=="gallery");
                }
            }
        }
    }

    static void Sun(Graphics g,PointF p,int strength)
    {
        for(int j=0;j<12;j++)
        {
            float spread=j*10;
            Fill(g,C("ffd49a",strength),new PointF(p.X-20-spread,p.Y-16),new PointF(p.X+28+spread,p.Y-20),
                new PointF(p.X+280+spread,p.Y+350),new PointF(p.X+94-spread,p.Y+292));
        }
    }

    static void Basin(Graphics g,float[] boxes,int seed)
    {
        var rand=new Random(seed);
        for(int i=0;i<boxes.Length;i+=4)
        {
            var center=W(boxes[i],boxes[i+1]);float w=boxes[i+2]*Meter,h=boxes[i+3]*Meter;
            var r=new RectangleF(center.X-w/2,center.Y-h/2,w,h);
            R(g,C("243d43"),r.X-9,r.Y-8,r.Width+18,r.Height+16);
            using(var water=new LinearGradientBrush(r,C("4a8586"),C("184958"),65))
                g.FillRectangle(water,r);
            L(g,C("9ab6a1",153),2,new PointF(r.X,r.Y-2),new PointF(r.Right,r.Y-2));
            for(int k=0;k<540;k++)
            {
                float x=r.X+3+rand.Next((int)w-38),y=r.Y+3+rand.Next((int)h-8);
                L(g,C(k%3==1?"ade0ce":"2f7d83",rand.Next(29,105)),k%7==0?2:1,new PointF(x,y),
                    new PointF(x+rand.Next(5,34),y));
            }
            for(int j=0;j<4;j++) Lamp(g,new PointF(r.X+34+j*(w-59)/3,r.Y-16),.80f);
        }
    }

    static void CollidableDressing(Graphics g,string key,float[] boxes,int seed)
    {
        for(int i=0;i<boxes.Length;i+=4)
        {
            var center=W(boxes[i],boxes[i+1]);float w=boxes[i+2]*Meter,h=boxes[i+3]*Meter;
            float x=center.X-w/2,y=center.Y-h/2;
            R(g,C("202c31"),x-3,y+4,w+7,h+7);
            R(g,C("928575"),x,y,w,h);
            R(g,C(key=="gallery"?"263e3c":"51473e"),x+9,y+8,w-18,h-16);
            L(g,C("baae90"),2,new PointF(x,y),new PointF(x+w,y));
            if(key!="gallery") continue;
            Branch(g,center,Math.Min(1.16f,boxes[i+2]*.29f),seed+i,true);
        }
    }

    static void Landmarks(Graphics g,string key,int seed)
    {
        if(key=="passage")
        {
            var xs=new[]{-26f,-19f,-14.8f,-10.1f,.3f,5.7f,14.8f,22.4f,27f};
            for(int i=0;i<xs.Length;i++)
            {
                float y=xs[i]>=13&&xs[i]<=25?5.64f:xs[i]>=-13&&xs[i]<=-2?4.77f:3.05f;
                var p=W(xs[i],y);
                Arch(g,p,133+(i%3)*25,168+(i%2)*46,i%3!=1);
                if(i%3==0) Lamp(g,new PointF(p.X+86,p.Y-23),1.1f);
                if(i%3==2) Branch(g,new PointF(p.X-65,p.Y+17),.57f,seed+i,false);
            }
        }
        else if(key=="gallery")
        {
            var xs=new[]{-18f,-13.8f,-9.8f,-5.1f,4.6f,9.2f,14.8f,19.5f};
            for(int i=0;i<xs.Length;i++)
            {
                var p=W(xs[i],i==0||i==1||i==7?4.6f:i==4?6.5f:9.2f);
                Arch(g,p,155+(i%3)*31,135+(i%2)*59,true);
                if(i%2==1) Branch(g,new PointF(p.X,p.Y-16),.83f,seed+i,true);
            }
            foreach(var root in new[]{W(-11,5.4f),W(12.1f,4.1f)})
            {
                L(g,C("59463e"),17,root,new PointF(root.X+8,root.Y-62),new PointF(root.X-5,root.Y-139));
                L(g,C("9f725b"),4,new PointF(root.X+2,root.Y-6),new PointF(root.X+11,root.Y-64),
                    new PointF(root.X-2,root.Y-136));
                Branch(g,new PointF(root.X-6,root.Y-139),1.12f,seed+(int)root.X,true);
            }
        }
        else if(key=="water")
        {
            foreach(float x in new[]{-23f,-8.6f,5.4f,15.3f,23f})
            {
                var p=W(x,x< -7 ? 7.7f : x>5&&x<19 ?7.2f:4.7f);
                Arch(g,p,145,174,false);
                Glow(g,p,"83c2bf",131,285,189);
                for(int j=0;j<19;j++) L(g,C("98d2c4",33+j%4*17),2,
                    new PointF(p.X-38+j*4,p.Y-116-j%5),new PointF(p.X-38+j*4,p.Y-2));
            }
        }
        else
        {
            Arch(g,W(.7f,key=="crossing"?4:3.06f),156,139,false);
            Lamp(g,W(-3,1.8f),.95f);
            Lamp(g,W(4.75f,key=="cell"?1.9f:1.7f),1.2f);
            if(key=="cell") Glow(g,W(4.8f,.7f),"d7aa73",147,252,208);
        }
    }

    public static void Render(string folder,string key,float[] poly,float[] boxes,int seed)
    {
        float min=Enumerable.Range(0,poly.Length/2).Min(i=>poly[i*2]);
        float max=Enumerable.Range(0,poly.Length/2).Max(i=>poly[i*2]);
        int count=(int)Math.Ceiling((max-min+4)/14);
        float left=(min-2)*Meter,right=left+count*Slice;
        using(var image=new Bitmap(count*Slice,Height,PixelFormat.Format32bppArgb))
        using(var g=Graphics.FromImage(image))
        using(var shape=new GraphicsPath())
        {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TranslateTransform(-left,0);
            shape.AddPolygon(Enumerable.Range(0,poly.Length/2).Select(i=>W(poly[i*2],poly[i*2+1])).ToArray());
            City(g,left,right,key,seed);
            using(var shadow=new Pen(C("0c1822",153),37))g.DrawPath(shadow,shape);
            var state=g.Save();
            g.SetClip(shape);
            Pave(g,key,left,right,seed);
            if(key=="passage"||key=="gallery")
            {
                foreach(float x in new[]{-26f,-17f,-9f,-2f,7f,15f,22f})Sun(g,W(x,3.45f),key=="gallery"?7:5);
                var a=W(min+.8f,-.63f);var b=W(max-.8f,-.63f);
                L(g,C("bfaf7d",103),2,a,b);
                for(float x=a.X;x<b.X;x+=67) Fill(g,C("dec38e",148),
                    new PointF(x-7,a.Y),new PointF(x,a.Y-5),new PointF(x+7,a.Y),new PointF(x,a.Y+5));
            }
            if(key=="water") Basin(g,boxes,seed);
            else CollidableDressing(g,key,boxes,seed);
            g.Restore(state);
            Edges(g,key,poly,false,seed);
            Landmarks(g,key,seed);
            for(int i=0;i<count;i++) SaveSlice(image,folder,key+"-"+i,i);
            g.Clear(Color.Transparent);
            Edges(g,key,poly,true,seed);
            for(int i=0;i<count;i++) SaveSlice(image,folder,key+"-front-"+i,i);
        }
    }

    static void SaveSlice(Bitmap src,string folder,string name,int index)
    {
        using(var part=src.Clone(new Rectangle(index*Slice,0,Slice,Height),PixelFormat.Format32bppArgb))
            part.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
    }
}
