using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

public static class CapasTrama
{
    public static void Exportar(string source, string wheel, string output)
    {
        using (var input = new Bitmap(source))
        using (var master = new Bitmap(1920, 1080, PixelFormat.Format24bppRgb))
        {
            using (var g = Graphics.FromImage(master))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(input, new Rectangle(0, 0, 1920, 1080));
            }
            master.Save(output + "/TramaAtardecer.png", ImageFormat.Png);
            Plano(master, new Rectangle(590, 0, 820, 277), 56, output + "/Plano1.png");
            Plano(master, new Rectangle(655, 130, 695, 409), 47, output + "/Plano2.png");
            Plano(master, new Rectangle(1218, 95, 702, 714), 48, output + "/Plano3.png");
            Plano(master, new Rectangle(0, 823, 899, 257), 39, output + "/Plano4.png");
        }
        using (var image = new Bitmap(wheel))
        using (var adjusted = new Bitmap(256, 256, PixelFormat.Format32bppArgb))
        {
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    var p = image.GetPixel(x, y);
                    if (p.A == 0) continue;
                    adjusted.SetPixel(x,y,Color.FromArgb(p.A,Math.Min(255,(int)(p.R*.88+6)),
                        (int)(p.G*.82+3),Math.Min(255,(int)(p.B*.89+13))));
                }
            adjusted.Save(output + "/RuedaAtardecer.png", ImageFormat.Png);
        }
        ExportarMarcos(output + "/Marcos.png");
    }

    public static void ExportarMarcos(string path)
    {
        using (var atlas = new Bitmap(512, 512, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(atlas))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            Marco(g, 0, false);
            Marco(g, 128, true);
            MoldurasPanel(g);
            Engranaje(g);
            atlas.Save(path, ImageFormat.Png);
        }
    }

    static void MoldurasPanel(Graphics g)
    {
        using (var corner = new Bitmap(48, 48, PixelFormat.Format32bppArgb))
        {
            using (var leaf = Graphics.FromImage(corner))
            using (var dark = new Pen(Color.FromArgb(231, 36, 19, 39), 3.6f))
            using (var brass = new Pen(Color.FromArgb(230, 180, 125, 78), 1.35f))
            using (var gold = new Pen(Color.FromArgb(200, 223, 168, 108), 1.05f))
            {
                leaf.SmoothingMode = SmoothingMode.AntiAlias;
                Point[] rail = { new Point(2,44),new Point(2,16),new Point(15,2),new Point(44,2) };
                leaf.DrawLines(dark, rail);
                leaf.DrawLines(brass, rail);
                leaf.DrawBezier(gold,7,31,22,31,8,12,28,9);
                leaf.DrawBezier(gold,13,18,29,21,20,9,39,7);
                leaf.DrawPolygon(brass, new[] { new Point(8,7),new Point(13,7),new Point(13,12),new Point(8,12) });
            }

            for (int side = 0; side < 4; side++)
            {
                using (var tile = (Bitmap)corner.Clone())
                {
                    tile.RotateFlip(side == 0 ? RotateFlipType.RotateNoneFlipNone :
                        side == 1 ? RotateFlipType.RotateNoneFlipX :
                        side == 2 ? RotateFlipType.RotateNoneFlipY : RotateFlipType.Rotate180FlipNone);
                    g.DrawImageUnscaled(tile, side * 48, 256);
                }
            }
        }
    }

    static void Engranaje(Graphics g)
    {
        using (var path = new GraphicsPath(FillMode.Alternate))
        using (var solid = new SolidBrush(Color.White))
        {
            var points = new PointF[32];
            for (int i = 0; i < points.Length; i++)
            {
                double angle = (i / 32.0 - .25) * Math.PI * 2;
                int radius = i % 4 == 0 || i % 4 == 3 ? 21 : 27;
                points[i] = new PointF(240 + (float)Math.Cos(angle) * radius, 288 + (float)Math.Sin(angle) * radius);
            }
            path.AddPolygon(points);
            path.AddEllipse(230, 278, 20, 20);
            g.FillPath(solid, path);
        }
    }

    static void Plano(Bitmap master, Rectangle area, float blend, string path)
    {
        using (var bmp = new Bitmap(area.Width, area.Height, PixelFormat.Format32bppArgb))
        {
            for (int y = 0; y < area.Height; y++)
                for (int x = 0; x < area.Width; x++)
                {
                    float bx = Math.Min(x, area.Width-1-x);
                    float by = Math.Min(y, area.Height-1-y);
                    float t = Math.Max(0,Math.Min(1,Math.Min(bx,by)/blend));
                    if(t<=0)continue;
                    var c = master.GetPixel(area.X+x,area.Y+y);
                    bmp.SetPixel(x,y,Color.FromArgb((int)(t*t*(3-2*t)*255), c));
                }
            bmp.Save(path, ImageFormat.Png);
        }
    }

    static GraphicsPath Outline(int inset, int y)
    {
        var p = new GraphicsPath();
        int a = 4+inset, b = 508-inset, top = y+12+inset, bot = y+116-inset, mid = y+64;
        p.AddPolygon(new[] { new Point(a,mid),new Point(a+11,mid-13),new Point(a+14,top+13),new Point(a+31,top),
            new Point(b-31,top),new Point(b-14,top+13),new Point(b-11,mid-13),new Point(b,mid),
            new Point(b-11,mid+13),new Point(b-14,bot-13),new Point(b-31,bot),new Point(a+31,bot),new Point(a+14,bot-13),new Point(a+11,mid+13)});
        return p;
    }

    static void Marco(Graphics g, int y, bool focus)
    {
        using (var path = Outline(8, y))
        {
            var top=focus ? Color.FromArgb(238,65,23,85):Color.FromArgb(227,42,22,44);
            var bottom=focus ? Color.FromArgb(249,25,9,39):Color.FromArgb(239,16,9,24);
            using (var fill=new LinearGradientBrush(new Point(0,y+12),new Point(0,y+117),top,bottom))
                g.FillPath(fill,path);
            if(focus)
            {
                for(int i=14;i>=2;i-=3)
                {
                    using(var glow=new Pen(Color.FromArgb(16+(14-i)*3,190,72,243),i))g.DrawPath(glow,path);
                }
            }
            using (var shadow = new Pen(Color.FromArgb(198,46,23,40),5)) g.DrawPath(shadow,path);
            using (var bronze = new Pen(focus ? Color.FromArgb(250,217,135,242):Color.FromArgb(213,165,111,69),2.3f))
                g.DrawPath(bronze,path);
            using (var inside = Outline(13,y))
            using (var trim = new Pen(focus ? Color.FromArgb(176,250,195,254) : Color.FromArgb(135,201,153,102),1.25f))
                g.DrawPath(trim,inside);

            for(int side=0;side<2;side++)
            {
                for(int row=0;row<2;row++)
                {
                    int x=side==0?26:486, yy=y+(row==0?17:111);
                    int sx=side==0?1:-1, sy=row==0?1:-1;
                    using(var pen=new Pen(Color.FromArgb(220,201,154,106),1.5f))
                    {
                        g.DrawBezier(pen,x,yy,x+sx*14,yy+sy*21,x+sx*31,yy+sy*3,x+sx*58,yy+sy*5);
                        g.DrawBezier(pen,x+sx*9,yy+sy*8,x+sx*8,yy+sy*26,x+sx*19,yy+sy*27,x+sx*19,yy+sy*17);
                    }
                }
            }
            foreach(int x in new[]{focus?22:26,focus?490:486})
            {
                int yy=y+64;
                Point[] jewel={new Point(x,yy-9),new Point(x+8,yy),new Point(x,yy+9),new Point(x-8,yy)};
                using(var tint=new SolidBrush(focus?Color.FromArgb(247,247,194,255):Color.FromArgb(232,164,104,70)))
                    g.FillPolygon(tint,jewel);
                using(var edge=new Pen(Color.FromArgb(190,238,183,117),1.15f))g.DrawPolygon(edge,jewel);
            }
        }
    }
}
