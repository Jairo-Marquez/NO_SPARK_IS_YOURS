using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

public static class LatonTrama
{
    public static void Exportar(string oldAtlas, string output)
    {
        using (var atlas = new Bitmap(512,512,PixelFormat.Format32bppArgb))
        using (var previous = new Bitmap(oldAtlas))
        using (var g = Graphics.FromImage(atlas))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.DrawImageUnscaled(previous, 0, 0);
            Inlay(g, 0, false);
            Inlay(g, 128, true);
            Corners(g);
            Icons(g);
            atlas.Save(output, ImageFormat.Png);
        }
    }

    static void Inlay(Graphics g, int y, bool focused)
    {
        var copper = Color.FromArgb(focused ? 224 : 207, focused ? 224 : 170, focused ? 137 : 102, focused ? 245 : 73);
        using (var bevel = new Pen(copper, 1.25f))
        using (var dark = new Pen(Color.FromArgb(161,40,13,37),2.1f))
        using (var filigree = new Pen(Color.FromArgb(focused ? 207 : 160, focused ? 244 : 226,
                   focused ? 181 : 165, focused ? 250 : 111), 1.15f))
        using (var sparks = new SolidBrush(Color.FromArgb(focused ? 245 : 168,252,190,focused ? 251 : 129)))
        {
            g.DrawLine(dark, 54, y+26, 458, y+26);
            g.DrawLine(bevel, 60, y+25, 452, y+25);
            g.DrawLine(dark, 54, y+104, 458, y+104);
            g.DrawLine(bevel, 60, y+103, 452, y+103);
            for (int side=0;side<2;side++)
            {
                int flip=side==0?1:-1, a=side==0?25:487;
                g.DrawBezier(filigree,a+6*flip,y+52,a+23*flip,y+43,a+31*flip,y+21,a+57*flip,y+26);
                g.DrawBezier(filigree,a+8*flip,y+75,a+19*flip,y+82,a+25*flip,y+103,a+58*flip,y+102);
                g.DrawBezier(bevel,a+17*flip,y+45,a+29*flip,y+44,a+32*flip,y+33,a+41*flip,y+39);
                g.DrawBezier(bevel,a+16*flip,y+82,a+32*flip,y+88,a+31*flip,y+96,a+42*flip,y+91);
                for(int i=0;i<3;i++)
                    g.FillEllipse(sparks,a+flip*(23+i*5)-1,y+61+Math.Abs(i-1)*4,2.1f,2.8f);
            }
            for (int x=220; x<=292; x+=72)
            {
                g.DrawLines(filigree,new[]{new Point(x,y+106),new Point(x+36,y+111),new Point(512-x,y+106)});
                g.FillEllipse(sparks,254,y+109,4,4);
            }
        }
    }

    static void Corners(Graphics g)
    {
        using (var corner = new Bitmap(48,48,PixelFormat.Format32bppArgb))
        {
            using (var source = Graphics.FromImage(corner))
            using (var stroke = new Pen(Color.FromArgb(230,215,143,88),1.55f))
            using (var shadow = new Pen(Color.FromArgb(248,47,20,39),4.2f))
            using (var lite = new Pen(Color.FromArgb(222,242,177,114),1.15f))
            using (var pin = new SolidBrush(Color.FromArgb(251,222,154,93)))
            {
                source.SmoothingMode = SmoothingMode.AntiAlias;
                var runs = new [] { new Point(2,46),new Point(2,17),new Point(17,2),new Point(46,2) };
                source.DrawLines(shadow,runs);
                source.DrawLines(stroke,runs);
                source.DrawBezier(lite,5,42,19,37,2,12,33,8);
                source.DrawBezier(lite,10,26,31,27,15,8,42,5);
                source.DrawBezier(stroke,14,35,24,29,25,38,17,41);
                source.DrawBezier(stroke,35,14,29,25,38,25,41,17);
                source.DrawPolygon(stroke,new[]{new Point(5,17),new Point(13,5),new Point(19,13),new Point(13,19)});
                source.FillEllipse(pin,9.5f,10,4.5f,4.5f);
                source.FillEllipse(pin,23,10,2.4f,2.4f);
                source.FillEllipse(pin,10,23,2.4f,2.4f);
            }
            for(int i=0;i<4;i++)
                using(var tile=(Bitmap)corner.Clone())
                {
                    tile.RotateFlip(i==0?RotateFlipType.RotateNoneFlipNone:i==1?RotateFlipType.RotateNoneFlipX:
                        i==2?RotateFlipType.RotateNoneFlipY:RotateFlipType.Rotate180FlipNone);
                    g.CompositingMode=CompositingMode.SourceCopy;
                    g.DrawImageUnscaled(tile, i*48, 256);
                    g.CompositingMode=CompositingMode.SourceOver;
                }
        }
    }

    static void Icons(Graphics g)
    {
        using (var white = new Pen(Color.White, 5.7f))
        using (var fill = new SolidBrush(Color.White))
        {
            white.StartCap=white.EndCap=LineCap.Round;
            g.DrawArc(white, 294, 278, 37, 36, -49, 277);
            g.DrawLine(white, 312, 271, 312, 290);
            g.FillPolygon(fill,new []{new Point(370,287),new Point(381,287),new Point(394,276),
                new Point(394,316),new Point(381,305),new Point(370,305)});
            g.DrawArc(white,384,285,27,22,-57,114);
            g.DrawArc(white,391,278,32,37,-56,112);
            g.FillEllipse(fill,443,273,7,7);
            g.DrawLine(white,446,282,446,305);
            g.DrawLine(white,430,287,463,287);
            g.DrawLine(white,446,303,435,316);
            g.DrawLine(white,446,303,457,316);
        }
        using (var glow = new LinearGradientBrush(new Rectangle(2,386,505,121),
                   Color.FromArgb(218,44,20,49),Color.FromArgb(240,17,9,24),90))
            g.FillRectangle(glow,2,386,505,121);
        using(var veil=new SolidBrush(Color.FromArgb(60,96,42,74)))
            for(int x=8;x<505;x+=12)
            {
                g.FillRectangle(veil,x,393,4,1);
                g.FillRectangle(veil,x+4,493,3,1);
            }
    }
}
