using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

public static class RenacerR08Art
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
        // Continuous tracks run along the viable side of each collapse.
        float[] xs={0,10,15,19,24,29,34,38,45,50,54,61,67,72,79,86,91,99};
        float[] ys={0,0,3,3,0,-2,-3.1f,-3,0,2.8f,2.8f,0,-2.8f,-2.6f,0,0,0,0};
        for(int j=0;j<xs.Length-1;j++) {
            for(int s=0;s<8;s++){
                float t=s/8f,wx=xs[j]+(xs[j+1]-xs[j])*t;
                double sway=Math.Sin(wx*.91)*.23;
                float wy=ys[j]+(ys[j+1]-ys[j])*t+(float)sway;
                float xx=(wx-x0)*40, yy=480-wy*40;
                if(xx<0 || xx>960) continue;
                Glow(g,A(tile<3?"f79c60":"b9e4a3",97),xx-23,yy-9,46,18);
                Poly(g,A(tile<3?"f9ae70":"d8eead",166),xx-4,yy,xx+5,yy-2,xx+12,yy,xx+4,yy+2);
            }
        }
    }
    static void Creature(Graphics g)
    {
        var random=new Random(382);
        Glow(g,A("0a071a",228),-56,16,790,695);
        Poly(g,C("141123"),-2,39,179,39,258,69,340,84,425,148,472,215,526,230,612,269,689,364,622,386,578,461,514,473,463,514,365,531,317,586,195,618,-5,600);
        Poly(g,C("262033"),0,53,137,64,223,97,298,103,392,162,449,237,393,267,327,245,257,300,187,270,86,313,0,271);
        Poly(g,C("382735"),242,110,345,104,418,152,456,209,408,235,344,219,320,183,266,164);
        Poly(g,C("302637"),469,215,534,234,581,258,630,294,658,333,682,355,610,351,573,311,532,299,477,299,453,267);
        Poly(g,C("0d101f"),457,313,531,309,576,327,610,355,681,362,614,390,566,441,501,454,464,410,499,372);
        Poly(g,C("221923"),562,344,608,359,654,364,612,388,580,412,530,418,553,383);
        for(int i=0;i<53;i++) {
            float x=20+random.Next(510), y=172+random.Next(309);
            if(x>423 && y>415) continue;
            Line(g,A(i%4==0?"ac594d":"5f404c",51+random.Next(66)),1+random.Next(3),x-25,y+17,x,y,x+14,y+3,x+33,y+11);
        }
        for(int i=0;i<7;i++) {
            float x=495+i*17,y=300+(float)Math.Sin(i*.6f)*24;
            Glow(g,A("e5593e",160),x-12,y-8,24,16);
            Line(g,C("eb7653"),2.2f,x-5,y,x+7,y+1);
        }
        Line(g,A("f2a582",139),4,322,112,371,127,413,159,440,195);
        Line(g,A("c67662",162),3,470,220,529,239,583,267,628,304);
    }
    static void Limb(Graphics g)
    {
        Poly(g,A("100d21",152),-8,49,115,25,223,52,274,133,363,154,425,216,493,209,464,260,394,280,285,236,178,152,57,137);
        Poly(g,C("1b172c"),-8,39,118,19,216,43,278,128,366,145,425,200,492,198,471,225,430,239,400,257,322,228,284,187,186,134,79,133);
        Poly(g,C("3c2a39"),-5,39,114,19,180,32,244,92,270,139,362,155,400,184,327,190,252,147,197,100,112,88,42,101);
        Line(g,A("e58b71",142),3,78,26,113,22,176,35,221,69,246,105);
        Line(g,A("bf796d",105),2,277,137,361,153,402,185);
        for(int i=0;i<4;i++) Poly(g,C("493345"),393+i*18,206-i*2,419+i*18,205-i*3,450+i*13,196-i*4,428+i*14,222-i*3);
    }
    static void Gate(Graphics g)
    {
        Glow(g,A("7cdbb7",213),80,20,340,430);
        Poly(g,A("172730",180),74,285,185,119,328,116,443,272,457,423,88,425);
        Poly(g,C("3a5255"),130,314,139,175,190,105,238,68,274,68,330,104,371,173,377,314,325,340,301,171,268,126,229,127,190,171,179,340);
        Poly(g,C("90aa87"),136,176,191,103,235,68,257,91,209,127,164,188,159,315,130,312);
        Poly(g,C("769783"),275,68,331,103,371,173,377,314,351,307,338,181,305,129,254,91);
        Poly(g,C("c6d8a3"),185,323,193,190,227,145,253,128,279,146,312,191,320,323,302,351,216,353);
        Glow(g,A("f7ffdb",244),162,122,184,269);
        Line(g,C("fff8d4"),3,250,150,250,310);
        for(int i=0;i<5;i++){
            float y=338+i*15;
            Plate(g,146-i*9,y,214+i*18,16,Blend(C("95b491"),C("4d6a66"),i/5.0));
        }
        for(int i=0;i<11;i++){
            float yy=178+i*13;
            Line(g,A("c7d19e",117),2,142,yy,170,yy+2);
            Line(g,A("c7d19e",104),2,342,yy+2,366,yy-1);
        }
    }
    static void Hills(Graphics g,int w,int h,int seed,bool green)
    {
        var random=new Random(seed);
        for(int layer=0;layer<4;layer++){
            float y=h*(.46f+layer*.10f);
            var pts=new float[52];
            pts[0]=-10;pts[1]=h;
            for(int k=0;k<24;k++){
                pts[2+2*k]=w*k/23f;
                pts[3+2*k]=y+(float)Math.Sin(k*.65+layer)*h*.09f-random.Next((int)(h*.08f));
            }
            pts[50]=w+10;pts[51]=h;
            Poly(g,green?Blend(C("969a78"),C("29474d"),layer/3.0):Blend(C("8f584f"),C("352637"),layer/3.0),pts);
        }
    }
    static void Building(Graphics g,float x,float y,float w,float h,int seed,bool green)
    {
        var random=new Random(seed);
        Color face=green?C("b39e73"):C("58404a");
        Color shadow=green?C("556461"):C("36283a");
        Color roof=green?C("446665"):C("653f47");
        Poly(g,shadow,x-w*.46f,y-h*.71f,x+w*.49f,y-h*.62f,x+w*.43f,y,x-w*.45f,y+h*.1f);
        Poly(g,face,x-w*.46f,y-h*.71f,x+w*.20f,y-h*.65f,x+w*.17f,y+h*.09f,x-w*.45f,y+h*.1f);
        Poly(g,roof,x-w*.53f,y-h*.67f,x-w*.15f,y-h,x+w*.28f,y-h*.91f,x+w*.51f,y-h*.57f,x+w*.18f,y-h*.60f);
        Line(g,A(green?"f7cf91":"c5836c",160),2.5f,x-w*.49f,y-h*.69f,x-w*.15f,y-h,x+w*.26f,y-h*.91f);
        for(int i=0;i<3;i++) {
            float wx=x-w*.33f+i*w*.17f;
            Rect(g,shadow,wx,y-h*.49f,w*.085f,h*.21f);
            if(green && random.Next(2)==0) Rect(g,C("f0c376"),wx+w*.017f,y-h*.46f,w*.046f,h*.135f);
        }
        for(int i=0;i<8;i++){
            float yy=y-h*.62f+i*h*.085f;
            Line(g,A(green?"524a48":"1e1b30",63),1.7f,x-w*.42f,yy,x+w*.16f,yy+h*.02f);
        }
    }
    static void Illustration(Graphics g,int panel)
    {
        bool green=panel>0;
        Gradient(g,new Rectangle(0,0,1280,720),green?C("426c76"):C("2a253b"),green?C("d0bd82"):C("bb755e"));
        Glow(g,A(green?"fce7aa":"e99b6c",212),385,-240,970,970);
        Oval(g,A(green?"f5e8ba":"e7a478",green?218:116),824,85,108,108);
        Hills(g,1280,540,82+panel,green);
        var random=new Random(193+panel);
        for(int i=0;i<17;i++){
            float x=27+i*79+random.Next(35),y=348+random.Next(132),width=44+random.Next(52),height=52+random.Next(108);
            Building(g,x,y,width,height,i,green);
            if(!green && i%3==1) {
                Poly(g,C("37283b"),x-width*.46f,y-height*.9f,x-width*.10f,y-height*1.15f,x+width*.01f,y-height*.7f,x-width*.32f,y-height*.48f);
                Line(g,A("e6a173",123),3,x-width*.4f,y-height*.9f,x-width*.19f,y-height*1.07f);
                Glow(g,A("ef7648",119),x-55,y-97,103,102);
            }
        }
        if(panel==0) {
            Poly(g,C("292233"),0,463,110,402,275,427,383,475,474,505,603,536,760,718,0,720);
            Poly(g,C("302331"),1280,394,1114,398,1022,463,910,474,799,557,740,720,1280,720);
            for(int i=0;i<90;i++) Rubble(g,random.Next(1280),510+random.Next(190),12+random.Next(189),random,i%8==0);
            Glow(g,A("f4b27e",125),594,429,98,87);
            Poly(g,C("1c1a27"),612,491,622,462,620,438,637,448,650,447,668,438,664,467,675,491,667,527,623,527);
            Line(g,C("b67a68"),2,621,442,639,451,650,451,667,441);
            Line(g,A("ffd197",187),3,635,468,642,467);Line(g,A("ffd197",187),3,652,467,658,468);
        } else if(panel==1) {
            Poly(g,C("263f46"),0,451,297,391,460,425,611,478,771,431,1030,387,1280,418,1280,720,0,720);
            g.TranslateTransform(385,84);Gate(g);g.ResetTransform();
            Poly(g,C("354f5b"),0,0,262,0,226,91,163,221,143,371,60,504,0,523);
            Poly(g,C("354f5b"),1280,0,1035,0,1089,132,1116,282,1171,408,1280,509);
        } else {
            Poly(g,C("3f6763"),0,389,289,363,501,426,646,409,828,423,1053,373,1280,419,1280,720,0,720);
            Poly(g,C("789e85"),584,420,668,420,735,472,662,511,763,558,802,720,551,720,575,575,530,523,606,472);
            Line(g,A("e6e7b0",150),4,628,434,676,461,677,472,635,498,625,514,663,542,704,569,731,717);
            Building(g,855,478,258,244,7,true);
            Glow(g,A("ffcc78",218),735,246,120,120);
            Oval(g,C("ffdb8e"),788,295,12,18);
            for(int i=0;i<13;i++) Foliage(g,random.Next(1280),480+random.Next(255),.5f+(float)random.NextDouble()*.85f,i);
        }
        for(int i=0;i<2300;i++) {
            int x=random.Next(1280),y=random.Next(720);
            Rect(g,A(i%2==0?"ffdcb5":"1b182a",12+random.Next(14)),x,y,1+random.Next(4),1);
        }
    }
    static void Foliage(Graphics g,float x,float y,float scale,int seed)
    {
        var random=new Random(867+seed);
        for(int i=0;i<27;i++){
            float dx=((float)random.NextDouble()-.5f)*200*scale;
            float dy=-random.Next(12,91)*scale;
            Line(g,A("173c43",180),Math.Max(1,1.5f*scale),x,y,x+dx*.47f,y+dy*.44f,x+dx,y+dy);
            float sz=(9+random.Next(26))*scale;
            Poly(g,Blend(C("244d4e"),C("9da663"),random.NextDouble()),x+dx-sz,y+dy+sz*.3f,x+dx-sz*.28f,y+dy-sz*.38f,x+dx+sz*.84f,y+dy-sz*.62f,x+dx+sz*.52f,y+dy+sz*.22f);
            if(i%6==1) Oval(g,C("d6b976"),x+dx-2,y+dy-4,5*scale,5*scale);
        }
    }
    public static void ExportRouteEdges(string output)
    {
        Export(output,"road-start",960,960,g=>Road(g,-1));
        Export(output,"road-end",960,960,g=>Road(g,5));
    }
    public static void Generate(string output)
    {
        Directory.CreateDirectory(output);
        ExportRouteEdges(output);
        for(int i=0;i<5;i++){ int tile=i; Export(output,"road-"+i,960,960,g=>Road(g,tile));}
        Export(output,"gate",500,500,Gate);
        Export(output,"creature",700,650,Creature);
        Export(output,"limb",500,290,Limb);
        Export(output,"world-lost",1280,720,g=>Illustration(g,0));
        Export(output,"crossing",1280,720,g=>Illustration(g,1));
        Export(output,"trama-vista",1280,720,g=>Illustration(g,2));
        Export(output,"patio-paving",1140,540,g=>{
            Gradient(g,new Rectangle(0,0,1140,540),C("4c6766"),C("9a815d"));
            var rnd=new Random(938);
            for(int yy=8,row=0;yy<540;yy+=34,row++)
                for(int xx=-49+(row%2)*48;xx<1140;xx+=97){
                    var tile=Blend(C("536b69"),C("bfa077"),rnd.NextDouble()*.86);
                    Plate(g,xx,yy,94,32,tile);
                    if(rnd.Next(3)==0) Line(g,A("19383d",131),2,xx+10,yy+5,xx+24,yy+17,xx+30,yy+31);
                }
            for(int i=0;i<2500;i++){
                int xx=rnd.Next(1140),yy=rnd.Next(540);
                Oval(g,A(i%2==0?"e9d18e":"2a5251",26),xx,yy,2+rnd.Next(11),2+rnd.Next(3));
            }
            for(int i=0;i<22;i++){
                float x=23+i*51,y=270+(float)Math.Sin(i*.18)*36;
                Poly(g,A("d7be85",178),x,y,x+9,y-4,x+19,y,x+9,y+4);
            }
            Glow(g,A("eac584",83),-115,0,1100,510);
        });
        Export(output,"patio-distance",1120,243,g=>{
            Gradient(g,new Rectangle(0,0,1120,243),C("243f50"),C("9f9c76"));Hills(g,1120,215,529,true);
            for(int i=0;i<12;i++) Building(g,24+i*99,170+i%3*20,50+i%4*13,50+i%4*23,i,true);
        });
        Export(output,"patio-bank",550,190,g=>{
            Poly(g,C("45615d"),40,135,75,84,490,83,519,128,510,159,64,165);
            Line(g,C("9c9b78"),5,46,136,504,131);
            for(int i=0;i<4;i++) Foliage(g,102+i*111,128,.72f,i);
        });
        Export(output,"patio-eave",720,150,g=>{
            Poly(g,C("273f49"),0,108,37,54,663,61,720,128,720,150,0,150);
            for(int i=0;i<13;i++) Plate(g,12+i*53,64+i%3*3,56,59,Blend(C("456369"),C("7a6859"),i/15.0));
            Line(g,C("adb081"),4,31,62,660,65,714,121);
            Foliage(g,42,135,.75f,32);Foliage(g,664,135,.59f,45);
        });
        Export(output,"patio-leaves",690,160,g=>{
            Poly(g,C("203f43"),0,146,207,109,493,118,690,151,690,160,0,160);
            for(int i=0;i<6;i++) Foliage(g,51+i*118,159,.69f,i+11);
        });
    }
}
