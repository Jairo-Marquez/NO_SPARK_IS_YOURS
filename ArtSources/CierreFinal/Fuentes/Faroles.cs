// Dos torres. Ilustración por capas para la secuencia de Historia.
// Origen superior izquierdo. Cada pieza móvil declara pivote en R04Presentation.Paso.cs.
// Compilar con System.Drawing. Semilla fija, sin ficheros de entrada.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
public static class Faroles {
    static Bitmap b; static Graphics g; static string folder;
    static Random rng;
    static int R(int min,int max){return rng.Next(min,max);}
    static Color C(string x){return Color.FromArgb(x.Length==8?Convert.ToInt32(x,16):unchecked((int)0xff000000)|Convert.ToInt32(x,16));}
    static void Begin(int w,int h,int seed){
        rng=new Random(seed); b=new Bitmap(w,h,PixelFormat.Format32bppArgb);g=Graphics.FromImage(b);
        g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
    }
    static void End(string key){
        g.Dispose();b.Save(Path.Combine(folder,"Cierre"+key+".png"),ImageFormat.Png);b.Dispose();
    }
    static void Box(string c,float x,float y,float w,float h){using(var brush=new SolidBrush(C(c)))g.FillRectangle(brush,x,y,w,h);}
    static void G(string a,string z,int x,int y,int w,int h,float angle){
        var rect=new Rectangle(x,y,w,h);using(var brush=new LinearGradientBrush(rect,C(a),C(z),angle))g.FillRectangle(brush,rect);}
    static void Dot(string c,float x,float y,float rx,float ry){using(var brush=new SolidBrush(C(c)))g.FillEllipse(brush,x-rx,y-ry,rx*2,ry*2);}
    static void Halo(string color,float x,float y,float r){
        using(var path=new GraphicsPath()){
            path.AddEllipse(x-r,y-r,2*r,2*r);
            using(var brush=new PathGradientBrush(path)){
                brush.CenterColor=C(color);brush.SurroundColors=new[]{Color.FromArgb(0,C(color))};
                brush.FocusScales=new PointF(.05f,.05f);
                g.FillPath(brush,path);
            }
        }
    }
    static PointF[] Points(float[] p){var arr=new PointF[p.Length/2];for(int i=0;i<arr.Length;i++)arr[i]=new PointF(p[i*2],p[i*2+1]);return arr;}
    static void P(string color,params float[] coords){using(var brush=new SolidBrush(C(color)))g.FillPolygon(brush,Points(coords));}
    static void L(string color,float weight,params float[] coords){using(var pen=new Pen(C(color),weight))g.DrawLines(pen,Points(coords));}
    static void Ring(string c,float x,float y,float r,float w){using(var p=new Pen(C(c),w))g.DrawEllipse(p,x-r,y-r,2*r,2*r);}
    static GraphicsState At(float x,float y,float angle,float s){
        var state=g.Save();g.TranslateTransform(x,y);g.RotateTransform(angle);g.ScaleTransform(s,s);return state;}
    static void Rivet(float x,float y,float r){
        Dot("170f1b",x,y+2,r+2,r+2);Dot("b77b45",x,y,r,r);
        Dot("ffdf95",x,y-r*.33f,r*.76f,r*.47f);Dot("704337",x,y+r*.25f,.58f*r,r*.6f);
        L("513341",r*.2f,x-.65f*r,y-.3f*r,x+.65f*r,y+.3f*r);
    }
    static void Grain(int n){
        for(int i=0;i<n;i++){int x=R(0,b.Width),y=R(0,b.Height);
            Box(R(0,2)==1?"12ffdf9a":"1209061e",x,y,R(1,6),R(1,3));
        }
    }
    static void Roof(int x,int y,int w,int h,string c,string rim,bool lit){
        int t=y-h;
        Box(c,x,t,w,h+2);
        P(c,x-4,t+2,x+w*.52f,t-w*.43f,x+w+5,t+2);
        if(R(0,3)==1)Box(c,x+w*.75f,t-w*.48f,w*.12f,w*.5f);
        L(rim,1.7f,x-4,t+2,x+w*.52f,t-w*.43f,x+w+5,t+2);
        Box("42140c23",x,t+1,w,4);
        for(int j=t+10;j<y;j+=17)for(int i=x+6;i<x+w-4;i+=11)
            if(R(0,5)<2)Box(lit&&R(0,2)==1?"ffe399":rim,i,j,3,6);
    }
    static void Sky(){
        Begin(1440,620,720);
        G("0c102e","56618a",0,0,1440,338,90);
        G("56618a","fca26d",0,338,1440,282,90);
        Halo("8fed9182",742,428,570);Halo("865c95ae",280,263,520);
        for(int i=0;i<420;i++){
            int x=R(0,1440), y=R(0,345);float size=R(1,15)*.09f;
            Dot("a7ffebc2",x,y,size,size);
            if(i%22==0){Halo("79ffe1bc",x,y,11);L("fff5c8",.8f,x-3,y,x+3,y);L("fff5c8",1,x,y-4,x,y+4);}
        }
        for(int i=0;i<52;i++){
            int x=R(-340,1290),y=R(154,440),a=R(40,290);
            P(i%5==1?"30f19a78":"1d18172e",x,y,x+a*.6f,y-11,x+a*.8f,y-9,x+a,y-11,x+a*1.24f,y,x+a*.6f,y+5);
        }
        for(int layer=0;layer<4;layer++){
            int yy=426+layer*44;
            for(int x=-15;x<1450;){
                int w=R(24,51)+layer*9;int h=R(37,114)+Math.Abs(720-x)/9;
                Roof(x,yy+68,w,h,new[]{"5c4861","393452","26213b","16152a"}[layer],
                     new[]{"aa706f","8b5455","874c4c","b06543"}[layer],layer<3);
                x+=w-R(2,10);
            }
        }
        for(int i=0;i<47;i++){
            int x=R(0,1440),y=R(418,612);
            Halo("44ff9647",x,y,24);Box("ffda77",x-2,y-3,4,6);
        }
        Grain(45000);
        End("Ciudad");
    }
    static void Tower(){
        Begin(312,586,503);
        // Silueta del farol, molduras a contraluz, techo de pizarra.
        P("110f24",54,586,77,307,98,267,99,162,52,146,119,101,156,25,188,101,258,146,216,162,216,267,237,309,262,586);
        P("38273a",104,286,152,313,160,586,61,586,80,313);
        P("1a192f",162,310,206,285,231,317,252,585,159,585);
        for(int i=0;i<13;i++){
            int y=310+i*23;
            L("22192b",3,84-i*1.35f,y,158,y+11,232+i*1.4f,y);
            L("5a3540",1,84-i*1.35f,y+3,158,y+14);Box("1e172c",117+(i%2)*23,y+7,3,22);
        }
        for(int j=0;j<3;j++){
            int x=100+j*46;
            Box("151328",x,358,19,88);P("171429",x,362,x+9,338,x+19,362);
            Box("8a503e",x+6,367,5,58);
        }
        for(int j=0;j<2;j++){
            int y=298+j*161;
            L("120f22",24,52-j*12,y,156,y+25,260+j*12,y);
            L("704040",8,52-j*12,y-5,156,y+20,260+j*12,y-5);
            L("e69d65",2,52-j*12,y-11,156,y+14,260+j*12,y-11);
        }
        Box("4a2733",96,149,120,115);
        for(int i=0;i<4;i++)Box("98604b",103+i*28,162,22,92);
        for(int i=0;i<5;i++){
            int x=87+32*i;
            Box("180e23",x,150,10,121);Box("c37c49",x+1,150,2,121);
            Box("6b3a36",x-3,242,16,26);Rivet(x+5,249,4);
        }
        for(int i=0;i<3;i++){
            int y=259+i*10;L("23182b",15,59,y,156,y+9,253,y);
            L("c4784a",2,59,y-6,156,y+3,253,y-6);
        }
        for(int i=0;i<3;i++){
            int y=151-i*27,d=119-28*i;
            P("120e24",156-d,y,156-d/2,y-31,156,y-78,156+d/2,y-31,156+d,y,156,y+11);
            P("563345",157-d,y-4,156-d/2,y-31,156,y-78,156,y);
            for(int q=-3;q<=3;q++)L(q==0?"ffcf72":"936248",2,156+q*5,y-51,156+q*d/4,y+4);
            L("d78a49",3,156-d,y-2,156,y+7,156+d,y-2);
        }
        Box("251729",153,5,6,57);
        Dot("ffe4b2",156,13,4,5);Rivet(156,43,9);
        for(int i=0;i<5;i++){
            int x=81+i*37;
            L("6b3332",4,x,271,x,288);P("b36a39",x-5,285,x,279,x+5,285,x,294);
        }
        End("Torre");
        Begin(312,586,903);
        for(int i=0;i<4;i++){
            int x=101+i*32;
            G("ffe997","ff9e37",x,165,18,87,90);Box("fffdde",x+4,166,9,68);
        }
        Halo("a8f67920",156,204,153);
        for(int j=0;j<3;j++)Box("ffc458",106+j*46,367,5,58);
        End("Fanal");
        Begin(256,256,490);Halo("afff8522",128,128,128);Halo("92ffe18c",128,128,64);End("Ascuas");
    }
    static void Shutter(){
        Begin(448,348,11);
        for(int i=0;i<16;i++){
            int x=i*28;
            G("73443f","1b142a",x,0,27,348,0);
            L("cc7748",2,x+3,0,x+3,325);
            for(int k=0;k<9;k++)Box("583340",x+R(3,22),R(0,270),1,25);
        }
        for(int i=0;i<3;i++){
            int y=33+138*i;
            G("cb7e46","352130",0,y,448,24,90);
            Box("ffc86a",0,y,448,2);Box("130e20",0,y+18,448,6);
            for(int x=18;x<448;x+=40)Rivet(x,y+9,4);
        }
        L("180f21",17,1,71,224,299,447,71);
        L("cf7846",4,1,68,224,296,447,68);
        Dot("211728",224,173,69,69);Ring("bf7544",224,173,62,5);
        for(int i=0;i<8;i++){
            var state=At(224,173,45*i,1);
            P("f1ae57",0,-53,-8,-20,0,-14,8,-20);
            g.Restore(state);
        }
        Rivet(224,173,13);
        End("Hoja");
    }
    static void Gear(){
        Begin(400,400,730);
        Dot("130f20",200,202,169,169);
        for(int i=0;i<24;i++){
            var state=At(200,200,15*i,1);
            P("271624",-20,-158,-14,-197,10,-197,17,-159);
            P("b77542",-13,-158,-11,-193,8,-193,10,-159);
            Box("feda8d",-11,-193,18,5);
            Box("6b372a",5,-188,6,29);
            g.Restore(state);
        }
        Dot("67352d",200,200,171,171);
        Dot("ba7540",200,194,167,166);Dot("241623",200,200,139,139);
        Ring("ffd788",200,196,163,3);Ring("3d1f25",200,200,153,5);
        Ring("ad5f38",200,200,130,4);
        for(int i=0;i<8;i++){
            var state=At(200,200,45*i,1);
            P("ba6b3c",-26,-141,-17,-33,13,-33,22,-141);
            P("f9b059",-23,-141,-17,-33,-7,-34,-5,-141);
            P("572832",1,-141,4,-33,15,-33,20,-141);
            Rivet(0,-147,6);
            g.Restore(state);
        }
        Ring("f3a55c",200,200,55,9);Ring("814433",200,200,45,12);Rivet(200,200,35);
        End("Rueda");
        Begin(320,320,122);
        Dot("8f2e7a81",160,160,133,133);
        Ring("2c1726",160,160,142,26);Ring("bb7541",160,159,142,17);Ring("ffcb7a",160,158,149,3);
        for(int i=0;i<12;i++){
            var state=At(160,160,30*i,1);
            Rivet(0,-141,5);L("8df7e597",1,0,-128,0,-106);
            g.Restore(state);
        }
        P("7fc1fafe",65,94,118,52,148,52,78,142,58,140);
        P("8fe6fafd",70,160,150,58,165,59,88,162);
        L("fff9b6",4,160,121,200,160,160,199,120,160,160,121);
        Dot("ffe892",160,160,7,7);
        End("Lente");
    }
    static void Table(){
        Begin(1400,610,240);
        G("21142b","76372d",0,0,1400,610,145);
        for(int y=0;y<610;y+=90){
            G("641f1426","00a66743",0,y,1400,89,90);
            Box("1e1322",0,y,1400,7);Box("8c4d36",0,y+7,1400,3);
            for(int i=0;i<140;i++){
                int x=R(-110,1380),h=y+R(9,87);
                L(i%3==0?"25f8b06c":"4d190e20",R(1,3),x,h,x+75,h+R(-6,4),x+R(80,161),h);
            }
        }
        Halo("abdf702f",611,222,540);
        for(int x=95;x<1400;x+=282){
            G("150f1e","613934",x,0,47,610,0);
            Box("2c1724",x+47,0,19,610);Box("9e5434",x+39,0,5,610);
            for(int y=42;y<610;y+=90)Rivet(x+23,y,7);
        }
        for(int y=87;y<540;y+=436){
            G("462333","241321",0,y-28,1400,74,90);Box("ee9d4c",0,y-28,1400,3);
            for(int x=0;x<1400;x+=71){
                Rivet(x,y+5,6);P("794234",x+17,y-6,x+54,y-6,x+46,y+14,x+23,y+14);
            }
        }
        for(int side=0;side<2;side++){
            G("eb0e0b20","000e0b20",side==0?0:975,0,425,610,side==0?0:180);
        }
        Grain(58000);End("Taller");
    }
    static void Loom(){
        Begin(846,580,240);
        Box("99140e1e",36,34,789,535);
        for(int i=0;i<49;i++){
            int x=75+i*14;
            L(i%2==0?"ffd586":"b46246",i%2==0?3:5,x,80,x+(i%3-1)*6,326,x,514);
            if(i%4==0)L("ffffe1",1,x+3,86,x+4,324,x,486);
        }
        for(int i=0;i<21;i++){
            int y=350+i*7;
            L(i%5==0?"e69d5a":"41868a",6,65,y,774,y);
            for(int j=0;j<24;j++){
                int x=74+j*28+(i%2)*14;Box((i+j)%6==1?"a7ede6":"185261",x,y-3,13,6);
            }
        }
        for(int j=0;j<2;j++){
            int x=24+j*724;G("9e4935","3c1d28",x,11,71,552,0);
            Box("f1a257",x+5,12,7,548);
            for(int y=52;y<579;y+=443){
                G("efb45c","602d28",0,y,846,60,90);Box("281326",0,y+53,846,9);
                Box("ffe098",0,y+1,846,5);Box("793333",0,y+13,846,3);
                for(int q=38;q<846;q+=96)Rivet(q,y+30,10);
            }
        }
        End("Telar");
        Begin(538,115,10);
        for(int j=0;j<2;j++){
            int y=30+j*54;
            P("190e1f",15,y,73,y-21,518,y-11,536,y,519,y+13,74,y+23);
            P("e5ba74",16,y,74,y-14,513,y-9,533,y,516,y+5,74,y+17);
            P("fff6cc",17,y,80,y-11,507,y-7,516,y-2,68,y+2);
            P("a74b34",38,y,112,y+6,490,y+5,113,y+11);
            Dot("1f1120",480,y,29,6);Dot("5dd1bf",480,y,14,3);
        }
        End("Gemela");
        Begin(668,246,55);
        G("ad6135","5a3027",8,22,652,202,90);
        G("ffe4a1","d5914a",12,32,644,171,90);
        for(int x=55;x<629;x+=64){
            for(int j=1;j<=4;j++)Box(R(0,4)==0?"c67538":"3a1c27",x,30+32*j,34,21);
        }
        for(int x=24;x<646;x+=31){
            Box("462331",x,35,11,13);Box("5c2d2f",x,183,11,13);
        }
        End("Ficha");
        Begin(172,566,151);
        G("d28843","48232c",54,83,66,418,0);
        Box("f9df9a",57,92,9,399);Box("502331",74,103,7,379);
        for(int y=77;y<453;y+=66)Rivet(98,y,8);
        for(int i=0;i<2;i++){
            int y=78+i*405;
            Dot("231420",86,y,76,76);Dot(i==0?"e0a158":"c67d47",86,y,62,62);
            Dot("69342a",86,y,49,49);Dot(i==0?"9e3233":"442230",86,y,39,39);
            Rivet(86,y,i==0?16:31);
        }
        End("Manivela");
    }
    static void Marks(){
        Begin(256,256,814);
        Dot("bd160d21",128,128,126,126);Ring("ffffed",128,128,122,7);
        for(int i=0;i<8;i++){
            var s=At(128,128,i*45,1);
            P("fffbe0",0,-117,14,-88,0,-100,-14,-88);
            g.Restore(s);
        }
        End("Huella");
        Begin(256,256,814);
        Dot("ae471725",128,128,126,126);Ring("fff7db",128,128,121,10);
        for(int x=33;x<221;x+=24){
            var s=At(128,128,33,1);
            float h=(float)Math.Sqrt(108*108-(128-x)*(128-x));
            L("c5fff4dd",7,x,128-h,x,128+h);g.Restore(s);
        }
        End("Golpe");
        Begin(256,256,102);
        Dot("ff1a1531",128,128,126,126);Ring("ffc859",128,128,116,13);
        Ring("fffcdf",128,128,101,8);
        for(int i=0;i<4;i++){
            var s=At(128,128,i*90,1);
            P("ffc86a",-15,-103,15,-103,0,-74);g.Restore(s);
        }
        L("85fff0",12,128,73,183,128,128,183,73,128,128,73);Dot("ffffb4",128,128,18,18);
        End("Blanco");
        Begin(256,256,103);Ring("ffffff",128,128,121,9);End("Aro");
        Begin(96,96,104);
        L("331520",23,21,11,60,48,21,85);L("ffffff",12,21,11,60,48,21,85);
        End("Direccion");
    }
    public static void Render(string target){
        folder=target;Directory.CreateDirectory(target);
        Sky();Tower();Shutter();Table();Gear();Loom();Marks();
    }
}
public static class CrearCapas{public static void Main(string[] args){Faroles.Render(args[0]);}}