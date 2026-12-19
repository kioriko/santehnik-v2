# Второй вариант обоев квартиры (сине-зелёные с ромбами и потёками).
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -Language CSharp -TypeDefinition @"
using System;
using System.Drawing;
using System.Drawing.Imaging;

public static class Apt2Tex
{
    static uint Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393) + (uint)(y * 668265263) + (uint)(s * 1274126177); h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; return h; } }
    static double H(int x, int y, int s) { return (Hash(x, y, s) & 0xFFFFFF) / (double)0x1000000; }
    static double N(double x, double y, int s) { int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y); double fx = x - xi, fy = y - yi; double u = fx * fx * (3 - 2 * fx), v = fy * fy * (3 - 2 * fy); double a = H(xi, yi, s), b = H(xi + 1, yi, s), c = H(xi, yi + 1, s), d = H(xi + 1, yi + 1, s); return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v; }
    static double Fbm(double x, double y, int s) { double sum = 0, amp = 0.5, f = 1; for (int i = 0; i < 4; i++) { sum += N(x * f, y * f, s + i * 31) * amp; amp *= 0.5; f *= 2; } return sum; }
    static int Cl(double v) { return (int)Math.Max(0, Math.Min(255, Math.Round(v))); }

    public static void MakeWallpaper2(string path)
    {
        int size = 512;
        using (var bmp = new Bitmap(size, size, PixelFormat.Format24bppRgb))
        {
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                // основа: холодный сине-зелёный фон
                double r = 128, g = 152, b = 154;
                // вертикальные полосы каждые 64 px
                int m = x % 64;
                if (m < 5) { r = 78; g = 100; b = 112; }
                else if (m >= 30 && m < 33) { r = 98; g = 118; b = 124; }
                // ромбы в шахматном порядке (y каждые 64 px, сдвиг по x на 32)
                int cellX = x % 64, cellY = y % 64;
                int ox = ((y / 64) % 2 == 0) ? 32 : 0;
                int dx = Math.Abs(((x + ox) % 64) - 32);
                int dy = Math.Abs(cellY - 32);
                int d = dx + dy;
                if (d < 9) { r = 92; g = 116; b = 120; }
                else if (d >= 12 && d < 15) { r = 160; g = 180; b = 172; }
                double v = 1.0 + (Fbm(x * 0.02, y * 0.02, 7) - 0.5) * 0.32;
                v *= 0.84 + 0.22 * (1.0 - y / (double)size);
                v += (H(x, y, 17) - 0.5) * 0.06;
                // потёки и пятна
                double stain = H(x / 11, y / 14, 23);
                if (stain > 0.985) { v *= 0.68; g *= 0.94; }
                double drip = H(x / 3, y / 40, 29);
                if (drip > 0.988) v *= 0.86;
                bmp.SetPixel(x, y, Color.FromArgb(Cl(r * v), Cl(g * v), Cl(b * v)));
            }
            bmp.Save(path, ImageFormat.Png);
        }
    }
}
"@
$out = Join-Path $PSScriptRoot "..\Assets\Resources\Textures"
[Apt2Tex]::MakeWallpaper2((Join-Path $out "apt_wall2.png"))
Write-Host "APT2_TEXTURE_DONE"
