# Генератор текстур для локации «Сантехник».
# Рисует детализированные PNG (снег, асфальт, панели, кирпич, окна, двери, кора, хвоя...)
# в Assets\Resources\Textures.

Add-Type -AssemblyName System.Drawing

Add-Type -ReferencedAssemblies System.Drawing -Language CSharp -TypeDefinition @"
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

public static class TexGen
{
    static uint HashU(int x, int y, int seed)
    {
        unchecked {
            uint h = (uint)(x * 374761393) + (uint)(y * 668265263) + (uint)(seed * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return h;
        }
    }
    static double H(int x, int y, int seed) { return (HashU(x, y, seed) & 0xFFFFFF) / (double)0x1000000; }
    static double Noise(double x, double y, int seed)
    {
        int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
        double fx = x - xi, fy = y - yi;
        double u = fx * fx * (3 - 2 * fx), v = fy * fy * (3 - 2 * fy);
        double a = H(xi, yi, seed), b = H(xi + 1, yi, seed), c = H(xi, yi + 1, seed), d = H(xi + 1, yi + 1, seed);
        return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
    }
    static double Fbm(double x, double y, int oct, int seed)
    {
        double s = 0, amp = 0.5, f = 1;
        for (int i = 0; i < oct; i++) { s += Noise(x * f, y * f, seed + i * 31) * amp; amp *= 0.5; f *= 2; }
        return s;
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
        Console.WriteLine("texture: " + name);
    }

    public static void GenerateAll(string dir)
    {
        GenSnow(dir);
        GenAsphalt(dir);
        GenPanelWall(dir);
        GenBrick(dir);
        GenConcrete(dir);
        GenMetalRust(dir);
        GenDoor(dir);
        GenRoof(dir);
        GenBark(dir);
        GenFir(dir);
        GenWindowLit(dir);
        GenWindowDark(dir);
        GenPaper(dir);
    }

    static void GenSnow(string dir)
    {
        var b = Make(1024, 1024, (x, y) => {
            double n = Fbm(x / 210.0, y / 210.0, 4, 11);
            double n2 = Fbm(x / 26.0, y / 26.0, 3, 23);
            double h = H(x, y, 7);
            double path = 0;
            double d1 = Math.Abs(y - 360 - Math.Sin(x * 0.006) * 30);
            double d2 = Math.Abs(y - 720 - Math.Sin(x * 0.004 + 1) * 40);
            if (d1 < 55) path = Math.Max(path, 1 - d1 / 55);
            if (d2 < 45) path = Math.Max(path, 1 - d2 / 45);
            double v = 214 + n * 26 + n2 * 18 - path * 28;
            double r = v - 10 + path * 3, g = v - 2, bl = v + 12 - path * 2;
            if (h > 0.9990) { r = g = bl = 255; }
            return C(r, g, bl);
        });
        Save(b, dir, "snow_ground.png");
    }

    static void GenAsphalt(string dir)
    {
        var b = Make(1024, 1024, (x, y) => {
            double n = Fbm(x / 150.0, y / 150.0, 4, 31);
            double sm = Fbm(x / 110.0, y / 110.0, 3, 41);
            double fine = H(x, y, 5);
            double asphalt = 46 + n * 22 + fine * 6;
            double snow = 205 + n * 25;
            double k = Math.Max(0, Math.Min(1, (sm - 0.56) * 6));
            double c = asphalt * (1 - k) + snow * k;
            return C(c - 6 * k + 8, c, c + 10 * k + 4);
        });
        Save(b, dir, "asphalt_snow.png");
    }

    static void GenPanelWall(string dir)
    {
        var b = Make(1024, 1024, (x, y) => {
            double n = Fbm(x / 90.0, y / 90.0, 4, 51);
            double fine = Fbm(x / 14.0, y / 14.0, 2, 53);
            double basev = 158 + n * 16 + fine * 10;
            int px = x % 256, py = y % 256;
            double seam = 0;
            if (px < 3 || px > 252 || py < 3 || py > 252) seam = 1;
            if (px < 8 || py < 8) basev -= 10;
            double streak = Fbm(x / 42.0, y / 500.0, 3, 61);
            double dirt = Math.Max(0, streak - 0.55) * 2;
            double v = basev - seam * 70 - dirt * 35;
            double cr = Fbm(x / 55.0, y / 55.0, 3, 71);
            if (Math.Abs(cr - 0.5) < 0.006) v -= 50;
            double rs = Fbm(x / 70.0, y / 70.0, 2, 77);
            double r = v + 2, g = v, bb = v - 4;
            if (rs > 0.72) { r = v * 0.9 + 20; g = v * 0.82; bb = v * 0.66; }
            return C(r, g, bb);
        });
        Save(b, dir, "panel_wall.png");
    }

    static void GenBrick(string dir)
    {
        var b = Make(512, 512, (x, y) => {
            int row = y / 32;
            int off = (row % 2) * 32;
            int bx = (x + off) % 64;
            bool mortar = (y % 32 < 3 || bx < 3);
            double n = Fbm(x / 18.0, y / 18.0, 3, 81);
            if (mortar) return C(150 + n * 20, 146 + n * 20, 138 + n * 18);
            double hv = 0.85 + H(x / 64, row, 9) * 0.35;
            double v = hv;
            return C(120 * v + n * 18, 62 * v + n * 10, 48 * v + n * 8);
        });
        Save(b, dir, "brick.png");
    }

    static void GenConcrete(string dir)
    {
        var b = Make(512, 512, (x, y) => {
            double n = Fbm(x / 70.0, y / 70.0, 4, 101);
            double fine = H(x, y, 103);
            double v = 140 + n * 22 + fine * 6;
            double cr = Fbm(x / 40.0, y / 40.0, 3, 105);
            if (Math.Abs(cr - 0.5) < 0.008) v -= 45;
            return C(v + 2, v, v - 4);
        });
        Save(b, dir, "concrete.png");
    }

    static void GenMetalRust(string dir)
    {
        var b = Make(512, 512, (x, y) => {
            double n = Fbm(x / 60.0, y / 60.0, 4, 111);
            double basev = 84 + n * 18;
            double rust = Fbm(x / 45.0, y / 45.0, 3, 115);
            double r = basev, g = basev + 2, bl = basev + 6;
            if (rust > 0.60)
            {
                double k = Math.Min(1, (rust - 0.60) * 5);
                r = r * (1 - k) + (176 + n * 20) * k;
                g = g * (1 - k) + (96 + n * 14) * k;
                bl = bl * (1 - k) + (42 + n * 8) * k;
            }
            return C(r, g, bl);
        });
        Save(b, dir, "metal_rust.png");
    }

    static void GenDoor(string dir)
    {
        var b = Make(512, 512, (x, y) => {
            double n = Fbm(x / 40.0, y / 40.0, 3, 121);
            double v = 66 + n * 16;
            // рамка двери и филёнки
            bool border = (x < 22 || x > 490 || y < 22 || y > 490);
            int mx = x % 256, my = y % 256;
            bool mid = (Math.Abs(x - 256) < 5);
            bool panel = (mx < 16 || mx > 240 || my < 16 || my > 240);
            if (border || mid || panel) v -= 18;
            if (Math.Abs(x - 420) < 12 && Math.Abs(y - 250) < 30) v += 60; // ручка
            return C(v - 2, v + 8, v + 2);
        });
        Save(b, dir, "door.png");
    }

    static void GenRoof(string dir)
    {
        var b = Make(512, 512, (x, y) => {
            double n = Fbm(x / 70.0, y / 70.0, 3, 131);
            double v = 58 + n * 14;
            if (x % 64 < 4) v -= 16;
            double rust = Fbm(x / 35.0, y / 35.0, 2, 133);
            if (rust > 0.66) { return C(v + 50, v + 20, v); }
            return C(v, v, v + 4);
        });
        Save(b, dir, "roof.png");
    }

    static void GenBark(string dir)
    {
        var b = Make(512, 512, (x, y) => {
            double n = Fbm(x / 12.0, y / 120.0, 4, 141);
            double v = 62 + n * 34;
            return C(v + 16, v, v - 16);
        });
        Save(b, dir, "bark.png");
    }

    static void GenFir(string dir)
    {
        var b = Make(512, 512, (x, y) => {
            double n = Fbm(x / 18.0, y / 18.0, 4, 151);
            double v = 26 + n * 38;
            double h = H(x, y, 153);
            if (h > 0.992) v += 36;
            return C(v * 0.55, v + 8, v * 0.5);
        });
        Save(b, dir, "fir.png");
    }

    static void GenWindowLit(string dir)
    {
        var b = Make(512, 512, (x, y) => {
            bool frame = (x < 24 || x > 488 || y < 24 || y > 488 || Math.Abs(x - 256) < 10 || Math.Abs(y - 200) < 10);
            if (frame)
            {
                double f = 188 + H(x, y, 161) * 14;
                return C(f, f - 2, f - 10);
            }
            // тёплый свет за стеклом + шторы
            double dx = Math.Abs(x - 256) / 256.0, dy = Math.Abs(y - 256) / 256.0;
            double glow = 1.0 - 0.45 * Math.Max(dx, dy);
            double curtain = 0;
            if (x < 110 || x > 402) curtain = 0.25;
            if (Math.Abs(x - 256) < 90 && Math.Abs(y - 256) < 140) glow *= 0.9;
            double r = (255 - curtain * 60) * glow;
            double g = (212 - curtain * 40) * glow;
            double bl = (128 - curtain * 20) * glow;
            return C(r, g, bl);
        });
        Save(b, dir, "window_lit.png");
    }

    static void GenWindowDark(string dir)
    {
        var b = Make(512, 512, (x, y) => {
            bool frame = (x < 24 || x > 488 || y < 24 || y > 488 || Math.Abs(x - 256) < 10 || Math.Abs(y - 200) < 10);
            if (frame)
            {
                double f = 110 + H(x, y, 171) * 14;
                return C(f, f, f + 4);
            }
            double n = Fbm(x / 90.0, y / 90.0, 3, 173);
            double diagonal = Math.Max(0, 1 - Math.Abs((x * 0.7 + y) - 480) / 90.0);
            double r = 22 + n * 18 + diagonal * 45;
            double g = 30 + n * 20 + diagonal * 55;
            double bl = 42 + n * 26 + diagonal * 65;
            return C(r, g, bl);
        });
        Save(b, dir, "window_dark.png");
    }

    static void GenPaper(string dir)
    {
        var b = Make(256, 256, (x, y) => {
            double n = Fbm(x / 40.0, y / 40.0, 3, 181);
            double v = 225 + n * 22;
            if (x > 30 && x < 226 && y > 40 && y < 216 && (y % 20 < 4) && H(x / 30, y / 20, 183) > 0.25) v -= 70;
            if (y < 12 || y > 244 || x < 12 || x > 244) v -= 25;
            return C(v, v, v - 8);
        });
        Save(b, dir, "paper.png");
    }
}
"@

$out = Join-Path $PSScriptRoot "..\Assets\Resources\Textures"
[TexGen]::GenerateAll($out)
