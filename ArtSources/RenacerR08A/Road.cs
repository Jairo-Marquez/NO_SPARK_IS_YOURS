using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

public static class RenacerR08ARoad
{
    static Color C(string hex) { return ColorTranslator.FromHtml("#"+hex); }
    static Color A(string hex,int opacity) { return Color.FromArgb(opacity, C(hex)); }
    static Color Blend(Color a,Color b,double t)
    {
        t=Math.Max(0,Math.Min(1,t));
        return Color.FromArgb((int)(a.R+(b.R-a.R)*t),(int)(a.G+(b.G-a.G)*t),(int)(a.B+(b.B-a.B)*t));
    }
    static void Poly(Graphics g,Color c,params float[] xy)
    {
        var points = new PointF[xy.Length/2];
        for(int i=0;i<points.Length;i++) points[i]=new PointF(xy[2*i],xy[2*i+1]);
        using(var brush=new SolidBrush(c)) g.FillPolygon(brush,points);
    }
    static void Line(Graphics g,Color c,float w,params float[] xy)
    {
        var points = new PointF[xy.Length/2];
        for(int i=0;i<points.Length;i++) points[i]=new PointF(xy[2*i],xy[2*i+1]);
        using(var p=new Pen(c,w)) {p.LineJoin=LineJoin.Round;g.DrawLines(p,points);}
    }
    static void Oval(Graphics g,Color color,float x,float y,float w,float h)
    {
        using(var b=new SolidBrush(color)) g.FillEllipse(b,x,y,w,h);
    }
    static void Rect(Graphics g,Color c,float x,float y,float w,float h)
    {
        using(var b=new SolidBrush(c)) g.FillRectangle(b,x,y,w,h);
    }
    static void Glow(Graphics g,Color c,float x,float y,float w,float h)
    {
        using(var gp=new GraphicsPath()) {
            gp.AddEllipse(x,y,w,h);
            using(var b=new PathGradientBrush(gp)) {
                b.CenterColor=c;
                b.SurroundColors=new[]{Color.FromArgb(0,c.R,c.G,c.B)};
                g.FillPath(b,gp);
            }
        }
    }
    static void Gradient(Graphics g,Rectangle r,Color a,Color b,float angle=90f)
    {
        using(var brush=new LinearGradientBrush(r,a,b,angle)) g.FillRectangle(brush,r);
    }
    static void Export(string output,string name,int w,int h,Action<Graphics> composite)
    {
        using(var image=new Bitmap(w,h,PixelFormat.Format32bppArgb))
        using(var g=Graphics.FromImage(image)) {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            composite(g);
            image.Save(Path.Combine(output,name+".png"),ImageFormat.Png);
        }
    }
    static void Rubble(Graphics g,float x,float y,float size,Random random,bool glint)
    {
        float h=size*(.28f+(float)random.NextDouble()*.30f);
        Poly(g,A("100d1c",118),x-size*.67f,y+h*.38f,x-size*.29f,y+h,x+size*.61f,y+h,x+size*.66f,y+h*.2f);
        Poly(g,C("443038"),x-size*.53f,y+h*.19f,x-size*.33f,y-h*.59f,x+size*.18f,y-h*.86f,x+size*.49f,y-h*.14f,x+size*.42f,y+h*.45f,x-size*.15f,y+h*.55f);
        Poly(g,C("6e4544"),x-size*.53f,y+h*.19f,x-size*.33f,y-h*.59f,x+size*.18f,y-h*.86f,x+size*.49f,y-h*.14f,x-size*.14f,y+h*.14f);
        Poly(g,C("2c2331"),x-size*.14f,y+h*.14f,x+size*.49f,y-h*.14f,x+size*.42f,y+h*.45f,x-size*.15f,y+h*.55f);
        if(glint) Line(g,A("de8360",130),Math.Max(1,size*.022f),x-size*.34f,y-h*.55f,x+size*.18f,y-h*.82f,x+size*.38f,y-h*.37f);
    }
    static void Ruin(Graphics g,float x,float y,float w,float h,int seed)
    {
        var random = new Random(seed);
        Poly(g,A("100b1a",180),x-w*.48f,y-h*.4f,x+w*.55f,y-h*.34f,x+w*.74f,y+h*.53f,x-w*.42f,y+h*.57f);
        Poly(g,C("211827"),x-w*.5f,y-h*.47f,x-w*.18f,y-h*.52f,x-w*.10f,y-h*.45f,x+w*.38f,y-h*.50f,x+w*.51f,y-h*.32f,x+w*.44f,y+h*.44f,x-w*.5f,y+h*.50f);
        for(int i=0;i<25;i++) {
            float xx=x+((float)random.NextDouble()-.5f)*w*.83f;
            float yy=y+((float)random.NextDouble()-.5f)*h*.83f;
            Rubble(g,xx,yy,Math.Min(w,h)*(.13f+(float)random.NextDouble()*.28f),random,i%3==0);
        }
        Line(g,A("f19561",120),2,x-w*.42f,y-h*.38f,x-w*.28f,y-h*.44f,x+w*.37f,y-h*.43f);
        Line(g,A("12303b",170),3,x-w*.20f,y+h*.39f,x+w*.22f,y+h*.36f,x+w*.41f,y+h*.25f);
    }
    static void Plate(Graphics g,float x,float y,float w,float h,Color tile)
    {
        Poly(g,A("121c22",125),x+2,y+h*.12f,x+w-5,y,x+w,y+h*.7f,x+w*.83f,y+h,x+5,y+h-1);
        Poly(g,tile,x+2,y+h*.08f,x+w-6,y,x+w-3,y+h*.64f,x+w*.83f,y+h-4,x+5,y+h-5);
        Line(g,A("ebbe80",62),1.5f,x+6,y+h*.12f,x+w-6,y+1);
    }
    static readonly float[][] Walls = {
        new float[]{16,-2.6f,3.2f,8.5f},new float[]{34,2.6f,3.2f,8.5f},new float[]{51,-2.8f,4.5f,7.7f},
        new float[]{68,3,4.5f,7.5f},new float[]{86,-4.2f,4.3f,5.2f}
    };
    static void Road(Graphics g,int tile)
    {
        const int unit=40;
        int x0=tile*24-7;
        var random=new Random(8127+tile);
        for(int x=0;x<960;x++) {
            float wx=x0+x/(float)unit;
            Color mid=Blend(C("4e373c"),C("435452"),(wx-46)/61);
            Color edge=Blend(C("242135"),C("182a33"),(wx-62)/48);
            using(var b=new LinearGradientBrush(new Rectangle(0,0,960,960),edge,edge,90f)) {
                var stops=new ColorBlend();
                stops.Positions=new[]{0f,.19f,.28f,.56f,.72f,.83f,1f};
                stops.Colors=new[]{C("151321"),edge,Blend(edge,mid,.54f),mid,Blend(edge,mid,.65f),edge,C("12131e")};
                b.InterpolationColors=stops;
                g.FillRectangle(b,x,0,1,960);
            }
        }
        for(int i=0;i<4400;i++) {
            float px=random.Next(960), py=random.Next(960);
            Color speck=i%3==0?A("d8a082",17+random.Next(18)):A("100f1c",18+random.Next(24));
            Oval(g,speck,px,py,1+random.Next(9),1+random.Next(3));
        }
        int grid0=(int)Math.Floor(x0/1.42)-2;
        for(int row=0;row<20;row++) for(int k=grid0;k<grid0+21;k++) {
            var cell=new Random((row+1)*98321+(k+23)*5431);
            float xx=(k*1.42f-x0)*unit+(row%2)*24;
            float yy=283+row*21.4f;
            Plate(g,xx,yy,56,19, A(tile>=3?"8d8c74":"a46c59",27+cell.Next(34)));
            if(cell.Next(5)==1) Line(g,A("191321",105),1.3f,xx+8,yy+3,xx+19,yy+13,xx+33,yy+18);
        }
        for(int i=0;i<78;i++) {
            float x=random.Next(960), y=480+(random.Next(2)==0?-1:1)*random.Next(195,466);
            Rubble(g,x,y,25+random.Next(92),random,i%4==0);
        }
        for(int i=0;i<31;i++){
            float x=random.Next(960), y=random.Next(265,692);
            float l=7+random.Next(45);
            Line(g,A("221728",100),2.1f,x,y,x+l,y-6,x+l*1.28f,y+1,x+l*1.84f,y-4);
            if(i<13) Rubble(g,x,y,10+random.Next(15),random,true);
        }
        if(tile==0 || tile==2 || tile==3)
            for(int i=0;i<6;i++) {
                float x=110+146*i+(float)random.NextDouble()*50,y=i%2==0?233:758;
                Ruin(g,x,y,75+random.Next(47),62+random.Next(53),tile*93+i);
                Poly(g,C("252032"),x-30,y+10,x-13,y-61,x+3,y-92,x+14,y-89,x+26,y-14,x+33,y+11);
                Line(g,A("c58068",91),2,x-11,y-56,x+3,y-90,x+13,y-87,x+17,y-70);
            }
        foreach(var obs in Walls) {
            float x=(obs[0]-x0)*unit,y=480-obs[1]*unit;
            if(x+130>0 && x-130<960) Ruin(g,x,y,obs[2]*unit,obs[3]*unit,(int)obs[0]);
        }
        // Worn curb and pale masonry are structural cues at each collapse.
        foreach(var obs in Walls)
        {
            float x=(obs[0]-x0)*unit;
            if(x<0 || x>960) continue;
            float edge=obs[1]>0 ? 480-(obs[1]-obs[3]/2)*unit : 480-(obs[1]+obs[3]/2)*unit;
            for(int i=0;i<6;i++) Rubble(g,x-obs[2]*unit*.45f+i*obs[2]*unit*.18f,edge,19,random,i%2==0);
        }
    }
    public static void Generate(string output)
    {
        Directory.CreateDirectory(output);
        Export(output,"road-start",960,960,g=>Road(g,-1));
        for(int i=0;i<5;i++){int tile=i; Export(output,"road-"+i,960,960,g=>Road(g,tile));}
        Export(output,"road-end",960,960,g=>Road(g,5));
    }
}
