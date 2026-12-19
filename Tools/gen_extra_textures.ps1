# Доп. текстуры: обои квартиры, VHS-скан-линии, виньетка.
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -Language CSharp -TypeDefinition @"
using System;
using System.Drawing;
using System.Drawing.Imaging;

public static class ExtraTex
{
    static uint Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393) + (uint)(y * 668265263) + (uint)(s * 1274126177); h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; return h; } }
    static double H(int x, int y, int s) { return (Hash(x, y, s) & 0xFFFFFF) / (double)0x1000000; }
    static double N(double x, double y, int s) { int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y); double fx = x - xi, fy = y - yi; double u = fx * fx * (3 - 2 * fx), v = fy * fy * (3 - 2 * fy); double a = H(xi, yi, s), b = H(xi + 1, yi, s), c = H(xi, yi + 1, s), d = H(xi + 1, yi + 1, s); return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v; }
    static double Fbm(double x, double y, int s) { double sum = 0, amp = 0.5, f = 1; for (int i = 0; i < 4; i++) { sum += N(x * f, y * f, s + i * 31) * amp; amp *= 0.5; f *= 2; } return sum; }
    static int Cl(double v) { return (int)Math.Max(0, Math.Min(255, Math.Round(v))); }

    public static void MakeWallpaper(string path)
    {
        int size = 512;
        using (var bmp = new Bitmap(size, size, PixelFormat.Format24bppRgb))
        {
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                // полосы обоев: широкая светло-бежевая + узкая зелёная
                int m = x % 64;
                double r = 176, g = 164, b = 138;
                if (m >= 44 && m < 54) { r = 118; g = 130; b = 96; }
                else if (m >= 54 && m < 58) { r = 150; g = 140; b = 112; }
                double v = 1.0 + (Fbm(x * 0.02, y * 0.02, 3) - 0.5) * 0.30;
                v *= 0.86 + 0.20 * (1.0 - y / (double)size); // потемнение к низу
                v += (H(x, y, 5) - 0.5) * 0.05;
                // пятна
                double stain = H(x / 9, y / 9, 13);
                if (stain > 0.992) v *= 0.72;
                bmp.SetPixel(x, y, Color.FromArgb(Cl(r * v), Cl(g * v), Cl(b * v)));
            }
            bmp.Save(path, ImageFormat.Png);
        }
    }

    public static void MakeVhsScan(string path)
    {
        // 4x4 RGBA: чёрные скан-линии с прозрачностью (строки 0 и 2 — тёмные, 1 и 3 — прозрачные)
        using (var bmp = new Bitmap(4, 4, PixelFormat.Format32bppArgb))
        {
            for (int y = 0; y < 4; y++)
            for (int x = 0; x < 4; x++)
            {
                int a = (y % 2 == 0) ? 105 : 0;
                int n = (int)(H(x, y, 3) * 20);
                bmp.SetPixel(x, y, Color.FromArgb(a + n, 0, 0, 0));
            }
            bmp.Save(path, ImageFormat.Png);
        }
    }

    public static void MakeVhsVignette(string path)
    {
        int size = 256;
        using (var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb))
        {
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                double u = (x + 0.5) / size * 2.0 - 1.0;
                double v = (y + 0.5) / size * 2.0 - 1.0;
                double d = Math.Sqrt(u * u * 0.9 + v * v * 0.75);
                double a = Math.Max(0.0, d - 0.55) * 1.1;
                a = Math.Min(1.0, a);
                bmp.SetPixel(x, y, Color.FromArgb((int)(a * 230), 0, 0, 0));
            }
            bmp.Save(path, ImageFormat.Png);
        }
    }
}
"@
$out = Join-Path $PSScriptRoot "..\Assets\Resources\Textures"
[ExtraTex]::MakeWallpaper((Join-Path $out "apt_wall.png"))
[ExtraTex]::MakeVhsScan((Join-Path $out "vhs_scan.png"))
[ExtraTex]::MakeVhsVignette((Join-Path $out "vhs_vignette.png"))
Write-Host "EXTRA_TEXTURES_DONE"
