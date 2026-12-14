using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

public static class CierreTramaArte
{
    public static void Exportar(string panorama, string output)
    {
        using (var background = new Bitmap(panorama))
        {
            if (background.Width != 1920 || background.Height != 1080) throw new ArgumentException("Panorama");
            ExportarJamba(background, Path.Combine(output, "JambaCierre.png"));
            ExportarFlora(background, Path.Combine(output, "FloraCierre.png"));
        }
    }

    static void ExportarJamba(Bitmap source, string output)
    {
        using (var mask = new Bitmap(164, 336, PixelFormat.Format32bppArgb))
        {
            for (int y = 0; y < mask.Height; y++)
                for (int x = 0; x < mask.Width; x++)
                {
                    int sx = 1366 + x, sy = 431 + y;
                    // Follow the silhouette of the inner ashlar, in the original painting's coordinates.
                    double q = (sy - 595) / 190.0;
                    double limit = 1556 - 139 * Math.Sqrt(Math.Max(0, 1 - q * q));
                    double edge = Smooth(0, 8, Math.Min(Math.Min(x, mask.Width - 1 - x),
                        Math.Min(y, mask.Height - 1 - y)));
                    double alpha = edge * (1 - Smooth(limit - 2, limit + 2, sx));
                    mask.SetPixel(x, y, Color.FromArgb(Byte(alpha * 255), source.GetPixel(sx, sy)));
                }
            mask.Save(output, ImageFormat.Png);
        }
    }

    static void ExportarFlora(Bitmap source, string output)
    {
        using (var atlas = new Bitmap(512, 512, PixelFormat.Format32bppArgb))
        {
            const int cell = 128;
            for (int frame = 0; frame < 16; frame++)
                for (int y = 2; y < cell - 2; y++)
                    for (int x = 2; x < cell - 2; x++)
                    {
                        double u = (x - 2.0) / (cell - 5), v = (y - 2.0) / (cell - 5);
                        atlas.SetPixel(frame % 4 * cell + x, frame / 4 * cell + y, Flora(source, frame, u, v));
                    }
            atlas.Save(output, ImageFormat.Png);
        }
    }

    static Color Flora(Bitmap source, int frame, double u, double v)
    {
        bool near = frame < 8;
        double x = near ? 596 + 230 * u : 1705 + 134 * u;
        double y = near ? 955 + 125 * v : 630 + 87 * v;
        double phase = 2 * Math.PI * (frame % 8) / 8;
        double lift = Math.Pow(1 - v, 1.27);
        double envelope = Smooth(.012, .10, u) * (1 - Smooth(.89, .992, u)) *
                          Smooth(.009, .09, v) * (1 - Smooth(.80, .99, v));
        double spread = near ? .35 : .29;
        double stems = Math.Exp(-Math.Pow((u - (near ? .40 : .56) - .10 * v) / spread, 2));
        double flex = envelope * stems * lift;

        // Leave gold highlights on stone out of the far mask below the crest of the parapet.
        Color basePixel = Sample(source, x, y);
        if (!near)
        {
            double amber = Smooth(9, 41, basePixel.G - basePixel.B) * Smooth(96, 163, basePixel.R);
            double petal = Smooth(150, 214, basePixel.R) * Smooth(39, 104, basePixel.R - basePixel.B);
            flex *= Math.Max(amber, petal) * (1 - Smooth(.74, .94, v));
        }
        double lag = 2.3 * u - .86 * v;
        double push = Math.Sin(phase + lag) * .81 + Math.Sin(phase * 2 + 1.23 + lag * 1.18) * .19;
        Color moved = Sample(source, x + flex * push * (near ? 17.5 : 11.3),
            y + flex * Math.Cos(phase + lag) * (near ? 3.8 : 2.4));
        double presence = (near ? .050 : .038) * Smooth(14, 53, moved.R - moved.B) * Smooth(75, 162, moved.R);
        double alpha = Smooth(.006, .16, flex) * (near ? .93 : .88);
        return Color.FromArgb(Byte(255 * alpha), Byte(moved.R * (1 + presence)),
            Byte(moved.G * (1 + presence * .84)), Byte(moved.B * (1 + presence * .51)));
    }

    static Color Sample(Bitmap source, double x, double y)
    {
        x = Math.Max(0, Math.Min(1919, x));
        y = Math.Max(0, Math.Min(1079, y));
        int l=(int)x,t=(int)y,r=Math.Min(l+1,1919),b=Math.Min(t+1,1079);
        return MixColor(MixColor(source.GetPixel(l,t), source.GetPixel(r,t), x-l),
            MixColor(source.GetPixel(l,b), source.GetPixel(r,b), x-l), y-t);
    }

    static Color MixColor(Color a, Color b, double t)
    {
        return Color.FromArgb(Byte(a.R + (b.R-a.R)*t), Byte(a.G + (b.G-a.G)*t), Byte(a.B + (b.B-a.B)*t));
    }

    static double Smooth(double a, double b, double x)
    {
        double t=Math.Max(0,Math.Min(1,(x-a)/(b-a)));
        return t*t*(3-2*t);
    }

    static int Byte(double x) { return (int)Math.Round(Math.Max(0, Math.Min(255, x))); }
}
