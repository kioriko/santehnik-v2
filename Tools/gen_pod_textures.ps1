# Текстуры подъезда: ровная плитка пола и светлый потолок-штукатурка.
# Выход: Assets\Resources\Textures\pod_floor.png, pod_ceiling.png (512x512)

Add-Type -AssemblyName System.Drawing

Add-Type -ReferencedAssemblies System.Drawing -Language CSharp -TypeDefinition @"
using System;
using System.Drawing;
using System.Drawing.Imaging;

public static class PodTex
{
    static uint Hash(int x, int y, int s)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393) + (uint)(y * 668265263) + (uint)(s * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return h;
        }
    }
    static double H(int x, int y, int s) { return (Hash(x, y, s) & 0xFFFFFF) / (double)0x1000000; }
    static double N(double x, double y, int s)
    {
        int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
        double fx = x - xi, fy = y - yi;
        double u = fx * fx * (3 - 2 * fx), v = fy * fy * (3 - 2 * fy);
        double a = H(xi, yi, s), b = H(xi + 1, yi, s), c = H(xi, yi + 1, s), d = H(xi + 1, yi + 1, s);
        return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
    }
    static double Fbm(double x, double y, int s)
    {
        double sum = 0, amp = 0.5, f = 1;
        for (int i = 0; i < 4; i++) { sum += N(x * f, y * f, s + i * 31) * amp; amp *= 0.5; f *= 2; }
        return sum;
    }
    static int Cl(double v) { return (int)Math.Max(0, Math.Min(255, Math.Round(v))); }

    public static void MakeFloor(string path)
    {
        int size = 512, tiles = 4, ts = size / tiles;
        using (var bmp = new Bitmap(size, size, PixelFormat.Format24bppRgb))
        {
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int tx = x / ts, ty = y / ts;
                int lx = x % ts, ly = y % ts;
                double rnd = H(tx, ty, 7);
                // базовый тон плитки (светлый тёплый серый), лёгкий разброс по плиткам
                double v = 168.0 + (rnd - 0.5) * 14.0;
                // мягкие пятна и грязь
                v += (Fbm(x * 0.012, y * 0.012, 3) - 0.5) * 22.0;
                v += (Fbm(x * 0.05, y * 0.05, 9) - 0.5) * 10.0;
                v += (H(x, y, 11) - 0.5) * 10.0;

                int edge = Math.Min(Math.Min(lx, ts - 1 - lx), Math.Min(ly, ts - 1 - ly));
                if (edge < 2)
                {
                    // шов (затирка) — тёмный, ровный
                    v = 74.0 + (H(x, y, 21) - 0.5) * 12.0;
                }
                else if (edge == 2)
                {
                    v *= 1.07; // светлая фаска у шва
                }
                else if (edge == 3)
                {
                    v *= 0.93; // лёгкая тень
                }
                // редкие сколы/пятнышки на плитке
                double spot = H(x / 3, y / 3, 33);
                if (edge >= 4 && spot > 0.9975) v *= 0.82;

                int g = Cl(v * 0.985);
                int b = Cl(v * 0.94);
                bmp.SetPixel(x, y, Color.FromArgb(Cl(v), g, b));
            }
            bmp.Save(path, ImageFormat.Png);
        }
    }

    public static void MakeCeiling(string path)
    {
        int size = 512;
        using (var bmp = new Bitmap(size, size, PixelFormat.Format24bppRgb))
        {
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                double v = 208.0;
                v += (Fbm(x * 0.008, y * 0.008, 5) - 0.5) * 18.0;   // мягкие пятна побелки
                v += (Fbm(x * 0.06, y * 0.06, 17) - 0.5) * 7.0;
                v += (H(x, y, 23) - 0.5) * 6.0;
                // стыки плит перекрытия — тонкие ровные линии каждые полтекстуры
                int sx = x % 256, sy = y % 256;
                if (sx < 2 || sy < 2) v -= 10.0;
                // имитация подтёков у стыков
                if (sx < 8 || sy < 8) v -= 3.0;
                int c = Cl(v);
                bmp.SetPixel(x, y, Color.FromArgb(c, c, Cl(v * 0.995)));
            }
            bmp.Save(path, ImageFormat.Png);
        }
    }
}
"@

$out = Join-Path $PSScriptRoot "..\Assets\Resources\Textures"
[PodTex]::MakeFloor((Join-Path $out "pod_floor.png"))
[PodTex]::MakeCeiling((Join-Path $out "pod_ceiling.png"))
Write-Host "POD_TEXTURES_DONE"
