using System;
using System.Drawing;
using System.Drawing.Imaging;

public static class PrepararRueda
{
    const int TargetSize = 256;
    const double CenterX = 625.5;
    const double CenterY = 634.0;
    const double HalfFrame = 620.0;
    const int CoreAlpha = 96;
    const int ClearAlpha = 18;
    const int SolidAlpha = 242;
    const int EdgeRadius = 3;

    public static string Export(string source, string output)
    {
        using (var input = new Bitmap(source))
        {
            if (input.Width != 1254 || input.Height != 1254) throw new ArgumentException("Se esperaba la fuente RGBA de 1254 px.");
            int width = input.Width, height = input.Height;
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    pixels[y * width + x] = input.GetPixel(x, y);
            bool[] core = MainComponent(pixels, width, height);
            var alpha = new double[pixels.Length];
            var edgeColor = new Color[pixels.Length];
            var linear = new double[256];
            for (int v = 0; v < linear.Length; v++)
                linear[v] = v / 255.0 <= .04045 ? v / 255.0 / 12.92 : Math.Pow((v / 255.0 + .055) / 1.055, 2.4);

            int cleared = 0, keep = 0;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int index = y * width + x;
                    Color color = pixels[index];
                    if (color.A <= ClearAlpha)
                    {
                        if (color.A != 0) cleared++;
                        continue;
                    }
                    int neighbor = core[index] ? index : Nearest(core, width, height, x, y);
                    if (neighbor < 0) { cleared++; continue; }
                    alpha[index] = Math.Min(1, (double)(color.A - ClearAlpha) / (SolidAlpha - ClearAlpha));
                    edgeColor[index] = color.A < 64 ? pixels[neighbor] : color;
                    keep++;
                }
            }
            double maxRadius = 0;
            using (var texture = new Bitmap(TargetSize, TargetSize, PixelFormat.Format32bppArgb))
            {
                double step = 2 * HalfFrame / TargetSize;
                for (int y = 0; y < TargetSize; y++)
                {
                    for (int x = 0; x < TargetSize; x++)
                    {
                        double left = CenterX - HalfFrame + x * step, top = CenterY - HalfFrame + y * step;
                        double right = left + step, bottom = top + step;
                        double a = 0, r = 0, g = 0, b = 0;
                        for (int sy = Math.Max(0, (int)Math.Floor(top)); sy < height && sy < bottom; sy++)
                        {
                            double dy = Math.Min(sy + 1, bottom) - Math.Max(sy, top);
                            for (int sx = Math.Max(0, (int)Math.Floor(left)); sx < width && sx < right; sx++)
                            {
                                int si = sy * width + sx;
                                if (alpha[si] == 0) continue;
                                double dx = Math.Min(sx + 1, right) - Math.Max(sx, left);
                                double weight = alpha[si] * dx * dy;
                                Color color = edgeColor[si];
                                r += linear[color.R] * weight;
                                g += linear[color.G] * weight;
                                b += linear[color.B] * weight;
                                a += weight;
                            }
                        }
                        int covered = Math.Min(255, (int)Math.Round(a / (step * step) * 255));
                        if (covered == 0) continue;
                        texture.SetPixel(x, y, Color.FromArgb(covered, Srgb(r / a), Srgb(g / a), Srgb(b / a)));
                        double radius = Math.Sqrt(Math.Pow(x + .5 - TargetSize / 2.0, 2) + Math.Pow(y + .5 - TargetSize / 2.0, 2));
                        maxRadius = Math.Max(maxRadius, radius);
                    }
                }
                if (maxRadius >= 126) throw new InvalidOperationException("El margen de rotación es insuficiente.");
                texture.Save(output, ImageFormat.Png);
            }
            return string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "{{\"sourceCenter\":[{0},{1}],\"halfSourceFrame\":{2},\"targetSize\":{3},\"coreAlpha\":{4},\"clearAlpha\":{5},\"solidAlpha\":{6},\"edgeRadius\":{7},\"sourceNonzeroCleared\":{8},\"sourceNonzeroKept\":{9},\"targetMaxRadiusPx\":{10}}}",
                CenterX, CenterY, HalfFrame, TargetSize, CoreAlpha, ClearAlpha, SolidAlpha, EdgeRadius, cleared, keep, maxRadius.ToString("F3", System.Globalization.CultureInfo.InvariantCulture));
        }
    }

    static bool[] MainComponent(Color[] pixels, int width, int height)
    {
        int seed = (int)CenterY * width + (int)CenterX;
        if (pixels[seed].A < CoreAlpha) throw new InvalidOperationException("El eje no pertenece a la silueta opaca.");
        int[] frontier = new int[pixels.Length];
        var seen = new bool[pixels.Length];
        int next = 1;
        seen[seed] = true;
        frontier[0] = seed;
        for (int i = 0; i < next; i++)
        {
            int at = frontier[i];
            int x = at % width, y = at / width;
            if (x > 0) Visit(at - 1, pixels, seen, frontier, ref next);
            if (x + 1 < width) Visit(at + 1, pixels, seen, frontier, ref next);
            if (y > 0) Visit(at - width, pixels, seen, frontier, ref next);
            if (y + 1 < height) Visit(at + width, pixels, seen, frontier, ref next);
        }
        if (next < pixels.Length / 4) throw new InvalidOperationException("No se aisló una rueda completa.");
        return seen;
    }

    static void Visit(int at, Color[] pixels, bool[] seen, int[] frontier, ref int next)
    {
        if (seen[at] || pixels[at].A < CoreAlpha) return;
        seen[at] = true;
        frontier[next++] = at;
    }

    static int Nearest(bool[] core, int width, int height, int x, int y)
    {
        int neighbor = -1, best = EdgeRadius * EdgeRadius + 1;
        for (int dy = -EdgeRadius; dy <= EdgeRadius; dy++)
        {
            int py = y + dy;
            if (py < 0 || py >= height) continue;
            for (int dx = -EdgeRadius; dx <= EdgeRadius; dx++)
            {
                int px = x + dx, distance = dx * dx + dy * dy;
                if (px < 0 || px >= width || distance >= best || !core[py * width + px]) continue;
                best = distance;
                neighbor = py * width + px;
            }
        }
        return neighbor;
    }

    static int Srgb(double linear)
    {
        double srgb = linear <= .0031308 ? 12.92 * linear : 1.055 * Math.Pow(linear, 1.0 / 2.4) - .055;
        return (int)Math.Round(Math.Max(0, Math.Min(1, srgb)) * 255);
    }
}
