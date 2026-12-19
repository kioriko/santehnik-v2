# Доп. текстуры для новых 3D-моделей «Сантехник» (Blender-модели: сантехника, мебель, двор).
# Бесшовные (tileable) процедурные PNG: дерево, сталь, латунь, чугун, керамика, ткань,
# пластик, ковёр, лёд, автокраска, резина, циферблат счётчика.
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -Language CSharp -TypeDefinition @"
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

public static class ModelTex
{
    static uint HashU(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393) + (uint)(y * 668265263) + (uint)(s * 1274126177); h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; return h; } }
    static double H(int x, int y, int s) { return (HashU(x, y, s) & 0xFFFFFF) / (double)0x1000000; }
    static double TW(int x, int y, int px, int py, int s) { x = ((x % px) + px) % px; y = ((y % py) + py) % py; return H(x, y, s); }
    static double TN(double x, double y, int px, int py, int s)
    {
        int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
        double fx = x - xi, fy = y - yi;
        double u = fx * fx * (3 - 2 * fx), v = fy * fy * (3 - 2 * fy);
        double a = TW(xi, yi, px, py, s), b = TW(xi + 1, yi, px, py, s), c = TW(xi, yi + 1, px, py, s), d = TW(xi + 1, yi + 1, px, py, s);
        return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
    }
    static double TF(double x, double y, int px, int py, int oct, int s)
    {
        double sum = 0, amp = 0.5, f = 1; int fpx = 1, fpy = 1;
        for (int i = 0; i < oct; i++) { sum += TN(x * f, y * f, px * fpx, py * fpy, s + i * 31) * amp; amp *= 0.5; f *= 2; fpx *= 2; fpy *= 2; }
        return sum;
    }
    static int Cl(double v) { return (int)Math.Max(0, Math.Min(255, Math.Round(v))); }
    static Color C(double r, double g, double b) { return Color.FromArgb(Cl(r), Cl(g), Cl(b)); }

    static Bitmap Make(int w, int h, Func<int, int, Color> f)
    {
        var bmp = new Bitmap(w, h, PixelFormat.Format24bppRgb);
        var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
        int stride = data.Stride;
        byte[] buf = new byte[stride * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color c = f(x, y);
                int i = y * stride + x * 3;
                buf[i] = c.B; buf[i + 1] = c.G; buf[i + 2] = c.R;
            }
        Marshal.Copy(buf, 0, data.Scan0, buf.Length);
        bmp.UnlockBits(data);
        return bmp;
    }

    static void Save(Bitmap b, string dir, string name)
    {
        Directory.CreateDirectory(dir);
        b.Save(Path.Combine(dir, name), ImageFormat.Png);
        b.Dispose();
        Console.WriteLine("modeltex: " + name);
    }

    static void Wood(string dir, string name, double r0, double g0, double b0, double r1, double g1, double b1, int seed)
    {
        int S = 512;
        var b = Make(S, S, (x, y) =>
        {
            double warp = TF(x / (double)S * 4, y / (double)S * 4, 4, 4, 4, seed);
            double phase = y / (double)S * Math.PI * 2 * 22;
            double line = Math.Sin(phase + warp * 7.0);
            double fine = TF(x / (double)S * 8, y / (double)S * 64, 8, 64, 3, seed + 12);
            double k = 0.5 + 0.5 * line;
            double sh = 0.80 + 0.42 * fine;
            return C((r0 + (r1 - r0) * k) * sh, (g0 + (g1 - g0) * k) * sh, (b0 + (b1 - b0) * k) * sh);
        });
        Save(b, dir, name);
    }

    static void Brushed(string dir, string name, double cr, double cg, double cb, int seed)
    {
        int S = 512;
        var bmp = Make(S, S, (x, y) =>
        {
            double br = TF(x / (double)S * 2, y / (double)S * 128, 2, 128, 3, seed);
            double fine = TF(x / (double)S * 4, y / (double)S * 4, 4, 4, 3, seed + 7);
            double v = 0.72 + 0.28 * br + 0.10 * (fine - 0.5);
            if (H(x / 3, y / 96, seed + 19) > 0.988) v -= 0.14;
            v = Math.Max(0.35, Math.Min(1.15, v));
            return C(cr * v, cg * v, cb * v);
        });
        Save(bmp, dir, name);
    }

    public static void GenerateAll(string dir)
    {
        // дерево
        Wood(dir, "wood_oak.png", 112, 74, 44, 172, 124, 76, 11);
        Wood(dir, "wood_dark.png", 58, 36, 20, 104, 70, 42, 47);

        // металлы
        Brushed(dir, "metal_steel.png", 178, 184, 190, 5);
        Brushed(dir, "brass.png", 198, 160, 80, 23);

        // чугун: тёмный, пористый, местами ржавчина
        {
            int S = 512;
            var b = Make(S, S, (x, y) =>
            {
                double n = TF(x / (double)S * 16, y / (double)S * 16, 16, 16, 4, 3);
                double n2 = TF(x / (double)S * 4, y / (double)S * 4, 4, 4, 3, 29);
                double v = 0.55 + 0.45 * n;
                if (H(x, y, 9) > 0.93) v -= 0.18; // поры
                double rr = 62 * v + 46 * Math.Max(0, n2 - 0.58);
                double gg = 64 * v + 22 * Math.Max(0, n2 - 0.58);
                double bb = 68 * v + 12 * Math.Max(0, n2 - 0.58);
                return C(rr, gg, bb);
            });
            Save(b, dir, "cast_iron.png");
        }

        // керамика (белая глазурь с лёгким переливом)
        {
            int S = 512;
            var b = Make(S, S, (x, y) =>
            {
                double n = TF(x / (double)S * 3, y / (double)S * 3, 3, 3, 4, 21);
                double v = 0.93 + 0.09 * (n - 0.5);
                if (H(x, y, 77) > 0.996) v -= 0.07;
                return C(245 * v, 245 * v, 240 * v);
            });
            Save(b, dir, "ceramic_gloss.png");
        }

        // ткань (переплетение нитей, светлая — тонируется цветом материала)
        {
            int S = 512, t = 8;
            var b = Make(S, S, (x, y) =>
            {
                int cx = x / t, cy = y / t;
                bool over = ((cx + cy) & 1) == 0;
                double fx = (x % t) / (double)t, fy = (y % t) / (double)t;
                double bump = over ? Math.Sin(fy * Math.PI) : Math.Sin(fx * Math.PI);
                double v = 0.70 + 0.24 * bump;
                v += (TF(x / (double)S * 8, y / (double)S * 8, 8, 8, 3, 41) - 0.5) * 0.14;
                return C(230 * v, 228 * v, 222 * v);
            });
            Save(b, dir, "fabric_weave.png");
        }

        // пластик (светлый, слабые царапины — тонируется)
        {
            int S = 512;
            var b = Make(S, S, (x, y) =>
            {
                double v = 0.84 + 0.10 * TF(x / (double)S * 4, y / (double)S * 4, 4, 4, 4, 57) + 0.05 * (H(x, y, 3) - 0.5);
                if (H(x / 44, y / 2, 71) > 0.986) v -= 0.09;
                return C(228 * v, 228 * v, 226 * v);
            });
            Save(b, dir, "plastic.png");
        }

        // ковёр: тёмно-красное поле, золотой ромбовый узор
        {
            int S = 512;
            var b = Make(S, S, (x, y) =>
            {
                double n = TF(x / (double)S * 16, y / (double)S * 16, 16, 16, 2, 31);
                double dx = Math.Abs(x / (double)S * 2 - 1), dy = Math.Abs(y / (double)S * 2 - 1);
                double r = dx + dy;
                double ring = Math.Sin(r * Math.PI * 6.0);
                double diag = Math.Sin((dx - dy) * Math.PI * 10.0) * 0.4;
                bool gold = ring + diag > 0.55;
                double v = 0.90 + 0.22 * (H(x / 2, y / 2, 5) - 0.5) + 0.14 * (n - 0.5);
                Color c = gold ? C(172 * v, 140 * v, 72 * v) : C(104 * v, 30 * v, 30 * v);
                return c;
            });
            Save(b, dir, "carpet.png");
        }

        // лёд / морозное стекло
        {
            int S = 512;
            var b = Make(S, S, (x, y) =>
            {
                double n = TF(x / (double)S * 6, y / (double)S * 6, 6, 6, 5, 9);
                double crack = Math.Abs(TF(x / (double)S * 12, y / (double)S * 12, 12, 12, 4, 17) - 0.5);
                double v = 0.80 + 0.30 * (n - 0.5) + (crack < 0.03 ? 0.16 : 0);
                return C(200 * v, 224 * v, 244 * v);
            });
            Save(b, dir, "ice.png");
        }

        // автокраска (металлик с блёстками)
        {
            int S = 512;
            var b = Make(S, S, (x, y) =>
            {
                double n = TF(x / (double)S * 8, y / (double)S * 8, 8, 8, 4, 13);
                double flake = H(x, y, 77) > 0.972 ? 34 : 0;
                return C(26 + 16 * n + flake, 42 + 18 * n + flake, 68 + 26 * n + flake);
            });
            Save(b, dir, "car_paint.png");
        }

        // резина
        {
            int S = 256;
            var b = Make(S, S, (x, y) =>
            {
                double v = 0.5 + 0.5 * TF(x / (double)S * 32, y / (double)S * 32, 32, 32, 2, 5);
                double g = 34 + 26 * v;
                return C(g, g, g + 2);
            });
            Save(b, dir, "rubber.png");
        }

        // циферблат счётчика воды
        {
            int S = 256;
            double cx = S / 2.0 - 0.5, cy = S / 2.0 - 0.5, R = 126;
            var b = Make(S, S, (x, y) =>
            {
                double dx = x - cx, dy = y - cy;
                double r = Math.Sqrt(dx * dx + dy * dy);
                if (r > R) return C(44, 44, 48);
                if (r > R - 10) return C(26, 26, 30);
                if (r > R - 34 && r < R - 14)
                {
                    double a = Math.Atan2(dy, dx);
                    double step = Math.PI * 2 / 12;
                    double da = Math.Abs((((a + step / 2) % step) + step) % step - step / 2);
                    if (da < 0.035) return C(24, 24, 28);
                }
                double nx = Math.Cos(-1.05), ny = Math.Sin(-1.05);
                double along = dx * nx + dy * ny;
                double perp = Math.Abs(-dx * ny + dy * nx);
                if (along > -8 && along < R - 42 && perp < 3.2) return C(180, 32, 26);
                if (r < 7) return C(30, 30, 34);
                double c = 232 - r * 0.16;
                return C(c, c, c * 0.96);
            });
            Save(b, dir, "gauge_dial.png");
        }
    }
}
"@
$out = Join-Path $PSScriptRoot "..\Assets\Resources\Textures"
[ModelTex]::GenerateAll((Resolve-Path (Join-Path $PSScriptRoot "..\Assets\Resources\Textures")).Path)
Write-Host "MODEL_TEXTURES_DONE"
