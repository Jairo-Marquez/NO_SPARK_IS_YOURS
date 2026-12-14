using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

public static class PulidoAmbiental
{
    const int Frames = 16;
    const double Tau = 2 * Math.PI;
    static readonly int[,] Banks = {
        {717,1086,1161},{747,974,1185},{776,875,1362},{799,757,1543},{827,647,1598},
        {859,548,1749},{895,512,1920},{980,604,1920},{1080,566,1920}
    };

    public static void Exportar(string panorama, string directory)
    {
        using (var source = new Bitmap(panorama))
        {
            if (source.Width != 1920 || source.Height != 1080) throw new ArgumentException("Panorama");
            var pixels = new Color[source.Width * source.Height];
            for (int y = 0; y < source.Height; y++)
                for (int x = 0; x < source.Width; x++)
                    pixels[y * source.Width + x] = source.GetPixel(x, y);
            ExportAtlas(directory, "CaucePulido", 512, 128, (frame,u,v) => River(pixels, frame, u, v));
            ExportAtlas(directory, "CascadaPulido", 128, 128, Cascade);
            ExportAtlas(directory, "FloraPulido", 128, 128, (frame,u,v) => Flora(pixels, frame, u, v));
        }
    }

    static void ExportAtlas(string directory, string name, int w, int h, Func<int,double,double,Color> sample)
    {
        using (var png = new Bitmap(w * 4, h * 4, PixelFormat.Format32bppArgb))
        {
            for (int frame = 0; frame < Frames; frame++)
                for (int y = 2; y < h - 2; y++)
                    for (int x = 2; x < w - 2; x++)
                        png.SetPixel(frame % 4 * w + x, frame / 4 * h + y,
                            sample(frame, (x - 2.0) / (w - 5), (y - 2.0) / (h - 5)));
            png.Save(Path.Combine(directory, name + ".png"), ImageFormat.Png);
        }
    }

    static Color River(Color[] source, int frame, double u, double v)
    {
        double x = 305 + u * 1615, y = 717 + v * 363;
        int row = 1;
        while (row < Banks.GetLength(0) - 1 && y > Banks[row,0]) row++;
        double t = Clamp((y - Banks[row-1,0]) / (Banks[row,0] - Banks[row-1,0]));
        double left = Mix(Banks[row-1,1], Banks[row,1], t);
        double right = Mix(Banks[row-1,2], Banks[row,2], t);
        double bank = Smooth(left, left + 45, x);
        if (right < 1920) bank *= 1 - Smooth(right - 28, right, x);
        double mask = bank * Smooth(717, 756, y);
        // The railing and the flowers break the left edge of the near water.
        mask *= 1 - Smooth(938, 964, y) * (1 - Smooth(797, 873, x));
        if (mask <= 0) return Color.Transparent;

        double phase = Tau * frame / Frames;
        // Equal advances in phase move crests from the distant arch toward the foreground.
        double depth = Math.Log(1 + 5 * v);
        double broad = Math.Sin(depth * 12.9 + u * 9.4 - phase);
        double cross = Math.Sin(depth * 23.9 - u * 13.0 - 2 * phase);
        double chop = Math.Sin(depth * 40.3 + u * 36.0 - 3 * phase);
        double xShift = bank * (2.7 + 9.4 * v) * (broad * .71 + cross * .29 + chop * .10);
        double yShift = bank * (.72 + 6.4 * v) * (cross * .64 + broad * .28 + chop * .13);
        Color pixel = Sample(source, x + xShift, y + yShift);
        double luminous = Smooth(98, 236, pixel.R);
        double glint = 1 + luminous * (.043 * broad + .041 * chop);
        return Color.FromArgb(Byte(255 * mask * (.38 + luminous * .23)),
            Byte(pixel.R * glint), Byte(pixel.G * glint), Byte(pixel.B * glint));
    }

    static Color Cascade(int frame, double u, double v)
    {
        double x = u * 2 - 1;
        double c = x + .055 + .09 * Math.Sin(v * 4.3) - v * .15;
        double core = 1 - Smooth(.30 + v * .04, .49 + v * .08, Math.Abs(c));
        double cling = v < .12 ? Smooth(0, .095, v) : 1;
        double mist = 1 - Smooth(.86, 1, v);
        double clock = 16.0 * frame / Frames;
        double fall = 12.5 * (Math.Sqrt(.17 + v) - Math.Sqrt(.17));
        double ribbon = Noise(c * 11 + 24, (fall - clock) * .5, 8, 3);
        double droplets = Noise(c * 27 + 45, fall * 2.2 - clock, 16, 19);
        double glass = .57 * ribbon + .43 * droplets;
        double highlight = Smooth(.23, .88, glass);
        double alpha = core * cling * mist * (.24 + .56 * highlight);
        return Color.FromArgb(Byte(255 * alpha), Byte(172 + 70 * highlight),
            Byte(140 + 80 * highlight), Byte(163 + 71 * highlight));
    }

    static Color Flora(Color[] source, int frame, double u, double v)
    {
        bool near = frame < 8;
        double x = near ? 596 + 230 * u : 1705 + 134 * u;
        double y = near ? 955 + 125 * v : 630 + 87 * v;
        double phase = Tau * (frame % 8) / 8;
        double lift = Math.Pow(1 - v, 1.38);
        double envelope = Smooth(.015, .13, u) * (1 - Smooth(.87, .985, u)) *
                          Smooth(.012, .12, v) * (1 - Smooth(.79, .99, v));
        double stems = near
            ? Math.Exp(-Math.Pow((u - .39 - .11 * v) / .29, 2))
            : Math.Exp(-Math.Pow((u - .56 - .09 * v) / .22, 2));
        double flex = envelope * stems * lift;
        Color painted = Sample(source, x, y);
        if (!near)
        {
            // Warm leaves and flowers on the parapet. Purple mortar stays outside the mask.
            double amber = Smooth(7, 46, painted.G - painted.B) * Smooth(91, 163, painted.R);
            double blossom = Smooth(142, 214, painted.R) * Smooth(31, 96, painted.R - painted.B);
            flex *= Math.Max(amber, blossom);
        }
        double push = Math.Sin(phase + 1.9 * u - .45 * v) * .74 + Math.Sin(phase * 2 + u * 2.5) * .26;
        Color moved = Sample(source, x + flex * push * (near ? 9.0 : 5.2),
            y + flex * Math.Cos(phase + u * 1.7) * (near ? 2.7 : 1.5));
        double alpha = Smooth(.008, .16, flex) * (near ? .83 : .73);
        return Color.FromArgb(Byte(255 * alpha), moved);
    }

    static double Noise(double x, double y, int period, uint seed)
    {
        int ix=(int)Math.Floor(x), iy=(int)Math.Floor(y);
        double tx=Smooth(0,1,x-ix), ty=Smooth(0,1,y-iy);
        int a=(iy%period+period)%period, b=(a+1)%period;
        return Mix(Mix(Hash(ix,a,seed), Hash(ix+1,a,seed), tx),
            Mix(Hash(ix,b,seed), Hash(ix+1,b,seed), tx), ty);
    }

    static double Hash(int x, int y, uint seed)
    {
        unchecked
        {
            uint n = (uint)x * 374761393u + (uint)y * 668265263u + seed * 2246822519u;
            n = (n ^ (n >> 13)) * 1274126177u;
            return (n ^ (n >> 16)) / (double)uint.MaxValue;
        }
    }

    static Color Sample(Color[] p, double x, double y)
    {
        x = Math.Max(0, Math.Min(1919, x));
        y = Math.Max(0, Math.Min(1079, y));
        int l=(int)x,t=(int)y,r=Math.Min(l+1,1919),b=Math.Min(t+1,1079);
        return MixColor(MixColor(p[t*1920+l],p[t*1920+r],x-l), MixColor(p[b*1920+l],p[b*1920+r],x-l), y-t);
    }

    static Color MixColor(Color a, Color b, double t)
    {
        return Color.FromArgb(Byte(Mix(a.R,b.R,t)), Byte(Mix(a.G,b.G,t)), Byte(Mix(a.B,b.B,t)));
    }

    static double Mix(double a, double b, double t) { return a + (b - a) * t; }
    static double Clamp(double x) { return Math.Max(0, Math.Min(1, x)); }
    static double Smooth(double a, double b, double x) { double t=Clamp((x-a)/(b-a)); return t*t*(3-2*t); }
    static int Byte(double x) { return (int)Math.Round(Math.Max(0,Math.Min(255,x))); }
}
