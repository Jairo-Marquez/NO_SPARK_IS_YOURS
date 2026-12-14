using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

public static class TallerTrama
{
    // Coordinates within the 615 × 384 paint patch, sampled from the aligned sky master.
    static readonly float[][][] Plumes =
    {
        new[] { new[] { 180f, 183f, 25f }, new[] { 207f, 150f, 48f }, new[] { 252f, 115f, 77f },
                new[] { 327f, 107f, 52f }, new[] { 352f, 52f, 67f }, new[] { 419f, 26f, 75f },
                new[] { 451f, -16f, 85f } },
        new[] { new[] { 68f, 215f, 15f }, new[] { 96f, 194f, 23f }, new[] { 134f, 169f, 30f },
                new[] { 160f, 151f, 21f } },
        new[] { new[] { 279f, 308f, 12f }, new[] { 307f, 287f, 19f }, new[] { 345f, 259f, 23f } }
    };

    public static void Exportar(string baseDir, string sourceDir, string output)
    {
        using (var scene = new Bitmap(Path.Combine(baseDir, "TramaAtardecer.png")))
        using (var skyMaster = new Bitmap(Path.Combine(sourceDir, "CieloMaestro.png")))
        using (var sky = Resize(skyMaster, new Rectangle(0, 0, skyMaster.Width, skyMaster.Height), 615, 384))
        using (var final = new Bitmap(1920, 1080, PixelFormat.Format24bppRgb))
        {
            using (var g = Graphics.FromImage(final)) g.DrawImageUnscaled(scene, 0, 0);
            for (int y = 0; y < sky.Height; y++)
                for (int x = 0; x < sky.Width; x++)
                {
                    float mask = SkyMask(x, y);
                    if (mask > .001f)
                        final.SetPixel(x + 670, y, Blend(scene.GetPixel(x + 670, y), sky.GetPixel(x, y), mask));
                }
            Save(final, output, "TramaAcabado");
            Plate(final, new Rectangle(590, 0, 820, 277), 56, output, "CieloAcabado");
            Plate(final, new Rectangle(655, 130, 695, 409), 47, output, "DistritoAcabado");
            Mechanism(final, output);
            Reflections(final, output);
        }

        using (var wheel = new Bitmap(Path.Combine(baseDir, "RuedaAtardecer.png")))
        using (var face = new Bitmap(256, 256, PixelFormat.Format32bppArgb))
        using (var edge = new Bitmap(256, 256, PixelFormat.Format32bppArgb))
        using (var rotor = new Bitmap(512, 256, PixelFormat.Format32bppArgb))
        {
            for (int y = 0; y < 256; y++)
                for (int x = 0; x < 256; x++)
                {
                    Color p = wheel.GetPixel(x, y);
                    if (p.A == 0) continue;
                    float dx = (x - 127.5f) / 125, dy = (y - 127.5f) / 125;
                    double radius = Math.Sqrt(dx * dx + dy * dy);
                    float patina = Smooth(.54f, .95f, (float)radius);
                    face.SetPixel(x, y, Color.FromArgb(p.A, Byte(p.R * (.84f - .07f * patina) + 12),
                        Byte(p.G * (.76f - .05f * patina) + 9), Byte(p.B * (.71f + .08f * patina) + 14)));
                    float tread = Math.Max(Smooth(.77f, .89f, (float)radius), 1 - Smooth(.19f, .29f, (float)radius));
                    if (tread > .001f)
                        edge.SetPixel(x, y, Color.FromArgb(Byte(p.A * tread), Byte(p.R * .42f + 13),
                            Byte(p.G * .37f + 8), Byte(p.B * .47f + 13)));
                }
            using (var g = Graphics.FromImage(rotor))
            {
                g.DrawImageUnscaled(face, 0, 0);
                g.DrawImageUnscaled(edge, 256, 0);
            }
            Save(rotor, output, "RotorAcabado");
        }

        using (var logo = new Bitmap(Path.Combine(sourceDir, "SelloMaestro.png")))
        using (var title = Resize(logo, new Rectangle(64, 0, 1704, 851), 880, 439))
            Save(title, output, "SelloAcabado");
    }

    static float SkyMask(int x, int y)
    {
        float alpha = 0;
        for (int p = 0; p < Plumes.Length; p++)
        {
            var chain = Plumes[p];
            for (int i = 1; i < chain.Length; i++)
            {
                var a = chain[i - 1];
                var b = chain[i];
                float vx = b[0] - a[0], vy = b[1] - a[1];
                float t = Clamp(((x - a[0]) * vx + (y - a[1]) * vy) / (vx * vx + vy * vy));
                float dx = x - Mix(a[0], b[0], t), dy = y - Mix(a[1], b[1], t);
                var distance = (float)Math.Sqrt(dx * dx + dy * dy);
                float radius = Mix(a[2], b[2], t);
                float cap = p == 0 ? (x >= 165 && x <= 196 ? 189 : 202) :
                    p == 1 ? (x >= 60 && x <= 77 ? 223 : 214) : 315;
                alpha = Math.Max(alpha, (1 - Smooth(radius * .72f, radius, distance)) * (1 - Smooth(cap - 6, cap, y)));
            }
        }
        return alpha;
    }

    static void Plate(Bitmap scene, Rectangle region, float feather, string output, string name)
    {
        using (var tile = new Bitmap(region.Width, region.Height, PixelFormat.Format32bppArgb))
        {
            for (int y = 0; y < tile.Height; y++)
                for (int x = 0; x < tile.Width; x++)
                {
                    float edge = Math.Min(Math.Min(x, tile.Width - 1 - x), Math.Min(y, tile.Height - 1 - y));
                    if (edge <= 0) continue;
                    tile.SetPixel(x, y, Color.FromArgb(Byte(255 * Smooth(0, feather, edge)), scene.GetPixel(region.X + x, region.Y + y)));
                }
            Save(tile, output, name);
        }
    }

    static void Mechanism(Bitmap original, string output)
    {
        using (var atlas = new Bitmap(512, 256, PixelFormat.Format32bppArgb))
        {
            // Original stones cover the bottom-right rim and give the near bank depth.
            for (int y = 2; y < 126; y++)
                for (int x = 2; x < 254; x++)
                {
                    float sx = 1384 + (x - 2) * (361f / 250f);
                    float sy = 648 + (y - 2) * (144f / 122f);
                    float wallEdge = 1614 - Clamp((sy - 700) / 80) * 34;
                    float cap = 707 - Clamp((sx - 1600) / 93) * 17;
                    float nearStone = Smooth(wallEdge - 3, wallEdge + 3, sx) * Smooth(cap - 3, cap + 3, sy);
                    float sill = Smooth(756, 766, sy);
                    float edge = Math.Min(Math.Min(x - 2, 253 - x), Math.Min(y - 2, 125 - y));
                    float alpha = Math.Max(nearStone, sill) * Smooth(0, 7, edge);
                    if (alpha > 0)
                        atlas.SetPixel(x, y, Color.FromArgb(Byte(alpha * 255), Sample(original, sx, sy)));
                }
            using (var g = Graphics.FromImage(atlas))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle arm = new Rectangle(261, 44, 244, 39);
                using (var fill = new LinearGradientBrush(arm, Color.FromArgb(255, 86, 55, 52),
                           Color.FromArgb(255, 24, 16, 25), 90))
                    g.FillPolygon(fill, new[] { new Point(261, 45), new Point(500, 55), new Point(504, 72), new Point(261, 83) });
                using (var metal = new SolidBrush(Color.FromArgb(200, 106, 64, 51)))
                    g.FillRectangle(metal, 285, 46, 23, 38);
                using (var highlight = new Pen(Color.FromArgb(190, 150, 84, 52), 2))
                    g.DrawLine(highlight, 262, 46, 491, 55);
                using (var bronze = new LinearGradientBrush(new Rectangle(287, 148, 61, 65),
                           Color.FromArgb(255, 147, 100, 70), Color.FromArgb(255, 39, 22, 30), 106))
                    g.FillEllipse(bronze, 288, 148, 60, 64);
                using (var trim = new Pen(Color.FromArgb(255, 50, 27, 33), 3))
                    g.DrawEllipse(trim, 289, 149, 58, 62);
                using (var center = new LinearGradientBrush(new Rectangle(305, 167, 26, 28),
                           Color.FromArgb(255, 161, 109, 68), Color.FromArgb(255, 63, 36, 32), 135))
                    g.FillEllipse(center, 305, 167, 26, 28);
                using (var edge = new Pen(Color.FromArgb(180, 188, 124, 71), 2))
                    g.DrawArc(edge, 293, 153, 50, 53, 204, 83);
            }
            Save(atlas, output, "AnclajeAcabado");
        }
    }

    static readonly int[,] Banks = {
        {715,1086,1160},{747,974,1185},{776,875,1362},{799,757,1543},{827,647,1598},
        {859,548,1749},{895,512,1920},{980,590,1920},{1079,565,1920}
    };

    static void Reflections(Bitmap scene, string output)
    {
        using (var atlas = new Bitmap(1024, 256, PixelFormat.Format32bppArgb))
        {
            for (int y = 0; y < atlas.Height; y++)
                for (int x = 0; x < atlas.Width; x++)
                {
                    double phase = (x / 512 + (y / 128) * 2) * Math.PI / 2;
                    int ix = x % 512, iy = y % 128;
                    if (ix < 2 || ix > 509 || iy < 2 || iy > 125) continue;
                    float u = (ix - 2) / 507f, v = (iy - 2) / 123f;
                    float sx = 305 + 1615 * u, sy = 717 + 362 * v;
                    int row = 1;
                    while (row < Banks.GetLength(0) - 1 && sy > Banks[row, 0]) row++;
                    float t = Clamp((sy - Banks[row - 1, 0]) / (Banks[row, 0] - Banks[row - 1, 0]));
                    float left = Mix(Banks[row - 1, 1], Banks[row, 1], t);
                    float right = Mix(Banks[row - 1, 2], Banks[row, 2], t);
                    float bank = Smooth(left, left + 58, sx);
                    if (right < 1920) bank *= 1 - Smooth(right - 37, right, sx);
                    float mask = bank * Smooth(717, 754, sy);
                    if (mask <= 0) continue;
                    float distortion = (float)(Math.Sin(v * 67.0 + u * 7.1 - phase) +
                        .41 * Math.Sin(v * 108.0 + u * 13.0 + phase));
                    float lift = (float)Math.Sin(u * 19.5 + v * 81.3 - phase);
                    Color p = Sample(scene, sx + distortion * (2 + 13 * v) * bank, sy + lift * (1 + 4.8f * v) * bank);
                    float sparkle = Math.Max(0, (p.R - 130) / 125f) * (.78f + .22f * lift);
                    atlas.SetPixel(x, y, Color.FromArgb(Byte(255 * mask * (.18f + .39f * sparkle)), p));
                }
            Save(atlas, output, "CorrienteAcabado");
        }
    }

    static Bitmap Resize(Bitmap source, Rectangle crop, int w, int h)
    {
        var result = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(result))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(source, new Rectangle(0, 0, w, h), crop, GraphicsUnit.Pixel);
        }
        return result;
    }

    static Color Sample(Bitmap image, float x, float y)
    {
        x = Math.Max(0, Math.Min(image.Width - 1, x));
        y = Math.Max(0, Math.Min(image.Height - 1, y));
        int ix = (int)x, iy = (int)y, nx = Math.Min(image.Width - 1, ix + 1), ny = Math.Min(image.Height - 1, iy + 1);
        return Blend(Blend(image.GetPixel(ix, iy), image.GetPixel(nx, iy), x - ix),
            Blend(image.GetPixel(ix, ny), image.GetPixel(nx, ny), x - ix), y - iy);
    }

    static Color Blend(Color a, Color b, float k) { return Color.FromArgb(Byte(Mix(a.R, b.R, k)),
        Byte(Mix(a.G, b.G, k)), Byte(Mix(a.B, b.B, k))); }
    static int Byte(float x) { return (int)Math.Max(0, Math.Min(255, x)); }
    static float Smooth(float a, float b, float x) { float t = Clamp((x - a) / (b - a)); return t * t * (3 - 2 * t); }
    static float Clamp(float x) { return Math.Max(0, Math.Min(1, x)); }
    static float Mix(float a, float b, float k) { return a + (b - a) * k; }
    static void Save(Bitmap bmp, string dir, string name) { bmp.Save(Path.Combine(dir, name + ".png"), ImageFormat.Png); }
}
