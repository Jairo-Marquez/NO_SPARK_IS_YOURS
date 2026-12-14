using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

public static class TramaEntryArt
{
    static Color C(string s) { return ColorTranslator.FromHtml("#"+s); }
    static Color A(string s,int alpha) { return Color.FromArgb(alpha,C(s)); }
    static Color Mix(Color a,Color b,float t) {
        t=Math.Max(0,Math.Min(1,t));
        return Color.FromArgb((int)(a.R+(b.R-a.R)*t),(int)(a.G+(b.G-a.G)*t),(int)(a.B+(b.B-a.B)*t));
    }
    static void P(Graphics g,Color c,params float[] xy) {
        var q=new PointF[xy.Length/2];
        for(int i=0;i<q.Length;i++) q[i]=new PointF(xy[2*i],xy[2*i+1]);
        using(var b=new SolidBrush(c)) g.FillPolygon(b,q);
    }
    static void L(Graphics g,Color c,float width,params float[] xy) {
        var q=new PointF[xy.Length/2];
        for(int i=0;i<q.Length;i++) q[i]=new PointF(xy[2*i],xy[2*i+1]);
        using(var p=new Pen(c,width)) g.DrawLines(p,q);
    }
    static void R(Graphics g,Color c,float x,float y,float w,float h) {
        using(var b=new SolidBrush(c)) g.FillRectangle(b,x,y,w,h);
    }
    static void E(Graphics g,Color c,float x,float y,float w,float h) {
        using(var b=new SolidBrush(c)) g.FillEllipse(b,x,y,w,h);
    }
    static void Glow(Graphics g,Color c,float x,float y,float w,float h) {
        using(var shape=new GraphicsPath()) {
            shape.AddEllipse(x,y,w,h);
            using(var b=new PathGradientBrush(shape)) {
                b.CenterColor=c;
                b.SurroundColors=new[]{Color.FromArgb(0,c.R,c.G,c.B)};
                g.FillPath(b,shape);
            }
        }
    }
    static void Grad(Graphics g,string a,string b,int w,int h) {
        using(var fill=new LinearGradientBrush(new Rectangle(0,0,w,h),C(a),C(b),90f)) g.FillRectangle(fill,0,0,w,h);
    }
    static void Tile(Graphics g,float x,float y,float w,float h,Color c,Random rd) {
        float k=rd.Next(3,12),l=rd.Next(2,9);
        P(g,A("111823",150),x-2,y+k,x+w-7,y,x+w,y+h-2,x+w-11,y+h+4,x+l,y+h);
        P(g,c,x,y+k,x+w-10,y+1,x+w-2,y+h-7,x+w-11,y+h,x+l,y+h-3);
        L(g,A("d8c0a0",53),1.8f,x+3,y+k,x+w-10,y+2,x+w-6,y+5);
        L(g,A("222523",91),2,x+3,y+k+2,x+8,y+h-5,x+w-14,y+h-2);
        for(int i=0;i<13;i++) {
            float sx=x+9+rd.Next((int)w-19),sy=y+7+rd.Next((int)h-12);
            L(g,A(i%3==0?"e4c59a":"203237",14+rd.Next(20)),1,sx,sy,sx+rd.Next(1,13),sy+rd.Next(-1,2));
        }
        if(rd.Next(7)==0) L(g,A("24302c",161),1.3f,x+w*.2f,y+3,x+w*.29f,y+h*.45f,x+w*.38f,y+h*.64f,x+w*.43f,y+h-5);
    }
    static void Foliage(Graphics g, float x,float y,float scale,int seed) {
        var rd=new Random(seed);
        Glow(g,A("14241e",140),x-scale*68,y-scale*36,scale*142,scale*64);
        for(int i=0;i<30;i++){
            float dx=rd.Next(-84,85)*scale,dy=-rd.Next(18,94)*scale;
            L(g,A("172e27",200),Math.Max(1,scale*2.1f),x,y,x+dx*.37f,y+dy*.60f,x+dx,y+dy);
            float w=rd.Next(10,31)*scale,h=rd.Next(7,17)*scale;
            Color body=Mix(C("28534a"),C("b2a96b"),(float)rd.NextDouble()*.77f);
            P(g,body,x+dx-w*.64f,y+dy+h*.12f,x+dx-w*.13f,y+dy-h*.66f,x+dx+w*.58f,y+dy-h*.36f,
                x+dx+w*.21f,y+dy+h*.39f,x+dx-w*.26f,y+dy+h*.63f);
            L(g,A("bea76a",108),Math.Max(.7f,scale),x+dx-w*.57f,y+dy+h*.12f,x+dx+w*.34f,y+dy-h*.24f);
            if(i%7==0) E(g,A("f0cf98",204),x+dx-2,y+dy-3,5*scale,5*scale);
        }
    }
    static void Arch(Graphics g,float x,float y,float w,float h,int seed,bool windowed) {
        var rd=new Random(seed);
        using(var arch=new GraphicsPath()) {
            arch.AddBezier(x,y+h,x,y+h*.15f,x+w*.13f,y,x+w*.5f,y);
            arch.AddBezier(x+w*.5f,y,x+w*.88f,y,x+w,y+h*.17f,x+w,y+h);
            arch.CloseFigure();
            using(var brush=new LinearGradientBrush(new RectangleF(x,y,w,h),C(windowed?"2a5258":"23313a"),
                    C(windowed?"bac18c":"0c1b26"),90f)) g.FillPath(brush,arch);
            if(windowed) {
                var save=g.Save();
                g.SetClip(arch);
                P(g,C("314f53"),x-4,y+h*.76f,x+w*.24f,y+h*.48f,x+w*.48f,y+h*.69f,x+w*.69f,y+h*.49f,x+w+4,y+h*.76f,x+w+4,y+h,x-4,y+h);
                P(g,C("48665c"),x-4,y+h*.88f,x+w*.30f,y+h*.58f,x+w*.61f,y+h*.94f,x+w*.83f,y+h*.62f,x+w+4,y+h*.74f,x+w+4,y+h,x-4,y+h);
                for(int i=0;i<14;i++) {
                    float xx=x+rd.Next((int)w), yy=y+h*.6f+rd.Next((int)(h*.31f));
                    R(g,A("dfce92",131),xx,yy,rd.Next(2,6),rd.Next(3,9));
                }
                g.Restore(save);
            }
            using(var pen=new Pen(C("2a393d"),14)) g.DrawPath(pen,arch);
            using(var pen=new Pen(A("968969",205),6)) g.DrawPath(pen,arch);
        }
        L(g,A("b6a985",160),3,x-8,y+h,x+w+8,y+h);
        for(int i=0;i<5;i++){
            float r=y+h-i*13;
            L(g,A("bea87a",91),2,x-13,r,x+3,r);
            L(g,A("bea87a",91),2,x+w-3,r,x+w+13,r);
        }
    }
    static void Lamp(Graphics g,float x,float y) {
        Glow(g,A("efaa57",158),x-110,y-62,220,188);
        P(g,C("2d3335"),x-10,y+7,x-7,y-14,x+7,y-16,x+11,y+5);
        P(g,C("f0c576"),x-6,y+4,x-4,y-10,x+5,y-11,x+7,y+3);
        L(g,A("fff0bc",235),2,x-7,y-10,x+6,y-12);
        L(g,C("252f30"),3,x,y-15,x,y-29,x+13,y-32);
    }
    static void Room(Graphics g,int stage) {
        const int w=1512,h=854;
        var rd=new Random(28539+stage*151);
        string lower=stage==0?"5a5c55":stage==1?"777663":"586d68";
        string upper=stage==0?"34464e":stage==1?"4a6560":"34545d";
        Grad(g,"14252d","263b3b",w,h);
        for(int row=0;row<21;row++) {
            int yy=8+row*42;
            for(int x=-94+(row%2)*54;x<w+12;x+=109) {
                Color color=Mix(Mix(C(upper),C(lower),(float)row/20),C(stage==1?"ae9a70":"9b8668"),(float)rd.NextDouble()*.38f);
                Tile(g,x,yy,107,39,color,rd);
            }
        }
        if(stage==0) {
            R(g,C("303d41"),0,55,w,226);
            for(int k=0;k<6;k++) {
                int x=36+k*256;
                Arch(g,x,100+(k%2)*12,182,145,k+124,k==3||k==4);
                if(k%2==0) Lamp(g,x+189,215);
                if(k==1||k==5) Foliage(g,x+62,270,.83f,k+501);
            }
            P(g,A("c79766",35),160,233,360,222,538,481,277,501);
            Glow(g,A("e6b57d",91),10,173,565,372);
            L(g,A("b19a75",145),4,52,450,385,450,448,477,816,477,884,451,1478,451);
            L(g,A("a98d65",93),3,42,425,404,425,462,449,810,449,867,424,1492,424);
            P(g,C("536665"),26,284,43,169,100,108,172,107,213,173,218,282,189,289,177,180,147,147,111,149,78,184,68,286);
            Glow(g,A("b3f1cf",161),42,96,214,272);
        } else if(stage==1) {
            R(g,C("304644"),0,67,w,186);
            for(int k=0;k<5;k++) {
                int x=48+k*292;
                Arch(g,x,78,229,167,883+k,true);
                P(g,A("ffdb92",37),x+35,229,x+194,229,x+333,548,x+141,597);
                Foliage(g,x+191,254,.91f,k+321);
            }
            for(int k=0;k<4;k++) {
                float px=140+403*k;
                Foliage(g,px,576+rd.Next(0,135),1.32f,k+1400);
            }
            P(g,A("a2a67a",127),487,347,628,350,759,446,694,510,529,509,420,420);
            for(int i=0;i<4;i++){
                float yy=402+i*19;
                L(g,A("f0cb9a",91),3,494,yy,678,yy+5);
            }
            Glow(g,A("f0d28f",101),337,236,726,407);
        } else {
            R(g,C("34494a"),0,58,w,178);
            for(int k=0;k<5;k++) Arch(g,60+k*310,82,201,142,414+k,k==2);
            P(g,C("303d3f"),0,578,134,567,315,587,535,560,763,576,973,535,1131,560,1424,547,1512,561,1512,854,0,854);
            P(g,C("23424e"),0,598,134,585,315,606,535,577,763,598,973,554,1131,576,1424,563,1512,575,1512,854,0,854);
            L(g,A("adc39a",139),5,0,598,134,585,315,606,535,577,763,598,973,554,1131,576,1424,563,1512,575);
            for(int i=0;i<250;i++) {
                float x=rd.Next(w),y=rd.Next(610,848),l=rd.Next(5,125);
                L(g,A(i%4==0?"e2bc83":"7bb6ad",18+rd.Next(64)),rd.Next(1,3),x,y,x+l,y+rd.Next(-2,2));
            }
            for(int i=0;i<8;i++) Foliage(g,i*208+30,638+rd.Next(4,65),.76f,339+i);
            for(int k=0;k<3;k++) Lamp(g,394+k*327,535-k*15);
            P(g,C("8e775e"),252,600,288,578,303,594,295,621,272,633);
            L(g,A("d3b283",210),3,251,599,287,577,303,595);
        }
        for(int i=0;i<22000;i++){
            float x=rd.Next(w),y=rd.Next(h);
            E(g,A(i%3==0?"e1cd9b":"112735",9+rd.Next(20)),x,y,rd.Next(1,5),rd.Next(1,3));
        }
        Glow(g,A("091d23",150),-460,-173,690,720);
        Glow(g,A("101d24",147),w-220,-119,685,784);
    }
    static void Foreground(Graphics g,int stage) {
        if(stage==0) {
            P(g,C("18282e"),0,114,185,128,245,158,458,163,559,200,939,201,1045,164,1261,152,1362,112,1512,121,1512,222,0,222);
            L(g,A("87937a",170),4,0,114,185,128,245,158,458,163,559,200,939,201,1045,164,1261,152,1362,112,1512,121);
            Foliage(g,185,190,1.13f,351);
        } else {
            P(g,C("182b2d"),0,184,397,175,528,208,1031,202,1288,164,1512,189,1512,222,0,222);
            for(int i=0;i<5;i++) Foliage(g,120+i*292,222,.81f+(i%2)*.29f,323+i+stage*41);
        }
    }
    static void Out(string d,string name,int w,int h,Action<Graphics> draw) {
        using(var image=new Bitmap(w,h,PixelFormat.Format32bppArgb))
        using(var g=Graphics.FromImage(image)){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            draw(g);
            image.Save(Path.Combine(d,name+".png"),ImageFormat.Png);
        }
    }
    public static void Generate(string dest) {
        Directory.CreateDirectory(dest);
        string[] rooms={"passage","gallery","water"};
        for(int i=0;i<rooms.Length;i++){
            int stage=i;
            Out(dest,rooms[i],1512,854,g=>Room(g,stage));
            Out(dest,rooms[i]+"-foreground",1512,222,g=>Foreground(g,stage));
        }
        Out(dest,"spirit",128,128,g=>{
            Glow(g,A("ff9c4c",200),6,6,116,116);
            P(g,A("da7a43",195),22,65,37,53,39,27,60,39,76,26,77,52,104,60,88,80,77,83,64,108,53,84,38,81);
            P(g,C("ffd582"),29,64,46,56,44,36,61,48,72,36,72,55,96,63,82,78,71,76,63,93,56,77,43,76);
            P(g,C("fff0bd"),42,61,56,53,68,54,81,62,72,66,64,78,56,66);
            E(g,C("724b4d"),53,59,5,8); E(g,C("724b4d"),71,59,5,8);
            L(g,A("fff5c9",244),2,42,57,48,44,59,49);
        });
        Out(dest,"threshold",145,192,g=>{
            Glow(g,A("a3ecd5",124),4,18,139,148);
            P(g,A("78af9b",188),31,169,27,65,54,29,92,29,119,67,115,169,102,164,103,73,85,48,61,48,44,73,46,166);
            L(g,A("d5cf8a",216),3,29,172,116,172);
            L(g,A("a1c1a0",161),2,35,180,109,180);
        });
        Out(dest,"keeper",128,128,g=>{
            E(g,A("142727",180),20,96,88,19);
            P(g,C("272d2d"),31,108,26,82,34,55,41,26,73,20,93,36,100,59,92,94,108,105,76,116);
            P(g,C("4f6256"),37,99,36,72,50,55,78,54,93,79,91,102,69,111);
            P(g,C("728274"),42,43,49,25,68,22,88,36,92,58,63,56,43,58);
            P(g,C("d3a87a"),56,51,65,43,82,46,90,59,79,73,62,70,54,62);
            P(g,C("9c7458"),44,75,57,70,77,76,90,66,84,80,70,89,52,85);
            E(g,C("252a2d"),67,56,4,5);E(g,C("252a2d"),81,56,4,5);
            Lamp(g,100,79);
        });
        Out(dest,"needle",128,128,g=>{
            Glow(g,A("ffbd74",171),0,0,128,128);
            P(g,C("b57b44"),20,109,28,81,89,19,106,18,108,33,42,100);
            P(g,C("ffe3a4"),25,103,35,82,92,22,104,22,96,34,48,84);
            E(g,C("724d37"),92,25,7,10);
            L(g,C("fff2bf"),2.5f,27,99,52,70,94,26);
        });
        Out(dest,"ripples",880,138,g=>{
            var rd=new Random(612);
            for(int i=0;i<60;i++){
                float x=rd.Next(880),y=rd.Next(138),k=rd.Next(6,130);
                L(g,A(i%4==0?"e7c684":"8bd3ca",rd.Next(27,137)),1.9f,x,y,x+k*.47f,y-1,x+k,y);
            }
        });
    }
}
