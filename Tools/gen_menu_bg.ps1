# Генератор фона главного меню «Сантехник» (1920x1080): ночной двор, пятиэтажки, башня.
Add-Type -AssemblyName System.Drawing

Add-Type -ReferencedAssemblies System.Drawing -Language CSharp -TypeDefinition @"
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

public static class MenuBgGen
{
    static Random rng = new Random(77);

    public static void Generate(string path)
    {
        int W = 1920, H = 1080;
        using (var bmp = new Bitmap(W, H, PixelFormat.Format24bppRgb))
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.None;

            // небо
            using (var br = new LinearGradientBrush(new Point(0, 0), new Point(0, 760), Color.FromArgb(8, 12, 18), Color.FromArgb(52, 66, 84)))
                g.FillRectangle(br, 0, 0, W, 800);

            // зарево/луна
            for (int i = 12; i >= 1; i--)
            {
                using (var b = new SolidBrush(Color.FromArgb(6, 160, 185, 210)))
                    g.FillEllipse(b, 1480 - i * 36, 150 - i * 36, i * 72, i * 72);
            }
            using (var b = new SolidBrush(Color.FromArgb(200, 225, 235, 245)))
                g.FillEllipse(b, 1460, 130, 40, 40);

            // снежная земля
            using (var br = new LinearGradientBrush(new Point(0, 760), new Point(0, H), Color.FromArgb(150, 160, 175), Color.FromArgb(108, 118, 132)))
                g.FillRectangle(br, 0, 760, W, H - 760);

            // башня в небо
            using (var b = new SolidBrush(Color.FromArgb(16, 20, 28)))
                g.FillRectangle(b, 905, 40, 110, 760);
            for (int f = 1; f < 30; f++)
                for (int c = 0; c < 4; c++)
                {
                    bool lit = rng.NextDouble() < 0.22;
                    using (var b = new SolidBrush(lit ? Color.FromArgb(235, 198, 120) : Color.FromArgb(30, 36, 48)))
                        g.FillRectangle(b, 917 + c * 24, 60 + f * 24, 13, 14);
                }

            // дальний дом (центр)
            using (var b = new SolidBrush(Color.FromArgb(22, 27, 37)))
                g.FillRectangle(b, 610, 500, 700, 300);
            using (var b = new SolidBrush(Color.FromArgb(15, 19, 27)))
                g.FillRectangle(b, 610, 492, 700, 14);
            for (int f = 0; f < 5; f++)
                for (int c = 0; c < 12; c++)
                {
                    bool lit = rng.NextDouble() < 0.35;
                    using (var b = new SolidBrush(lit ? Color.FromArgb(240, 205, 130) : Color.FromArgb(38, 46, 60)))
                        g.FillRectangle(b, 640 + c * 54, 530 + f * 50, 30, 30);
                }

            // левый дом (перспектива)
            Point[] left = { new Point(0, 210), new Point(470, 470), new Point(470, 800), new Point(0, 900) };
            using (var b = new SolidBrush(Color.FromArgb(18, 22, 31)))
                g.FillPolygon(b, left);
            for (int f = 0; f < 5; f++)
                for (int c = 0; c < 5; c++)
                {
                    bool lit = rng.NextDouble() < 0.30;
                    int x = 40 + c * 76, y = 400 + f * 66;
                    int w = 44, h = 36;
                    using (var b = new SolidBrush(lit ? Color.FromArgb(235, 198, 120) : Color.FromArgb(32, 40, 54)))
                        g.FillRectangle(b, x, y, w, h);
                }

            // правый дом (перспектива, зеркально)
            Point[] right = { new Point(W, 210), new Point(W - 470, 470), new Point(W - 470, 800), new Point(W, 900) };
            using (var b = new SolidBrush(Color.FromArgb(18, 22, 31)))
                g.FillPolygon(b, right);
            for (int f = 0; f < 5; f++)
                for (int c = 0; c < 5; c++)
                {
                    bool lit = rng.NextDouble() < 0.30;
                    int x = W - 40 - 44 - c * 76, y = 400 + f * 66;
                    using (var b = new SolidBrush(lit ? Color.FromArgb(235, 198, 120) : Color.FromArgb(32, 40, 54)))
                        g.FillRectangle(b, x, y, 44, 36);
                }

            // ёлки-силуэты
            for (int i = 0; i < 7; i++)
            {
                int cx = 260 + i * 235 + (i % 2) * 40;
                int baseY = 810;
                int h = 130 + (i % 3) * 40;
                using (var b = new SolidBrush(Color.FromArgb(14, 22, 20)))
                {
                    g.FillPolygon(b, new[] { new Point(cx, baseY - h), new Point(cx - h / 3, baseY), new Point(cx + h / 3, baseY) });
                    g.FillPolygon(b, new[] { new Point(cx, baseY - h - 20), new Point(cx - h / 4, baseY - h / 2), new Point(cx + h / 4, baseY - h / 2) });
                }
            }

            // снегопад
            for (int i = 0; i < 900; i++)
            {
                int x = rng.Next(W), y = rng.Next(H);
                int r = rng.Next(1, 4);
                using (var b = new SolidBrush(Color.FromArgb(40 + rng.Next(120), 235, 240, 250)))
                    g.FillEllipse(b, x, y, r, r);
            }

            // виньетка
            using (var br = new LinearGradientBrush(new Point(0, 0), new Point(0, 260), Color.FromArgb(150, 0, 0, 0), Color.FromArgb(0, 0, 0, 0)))
                g.FillRectangle(br, 0, 0, W, 260);
            using (var br = new LinearGradientBrush(new Point(0, H - 220), new Point(0, H), Color.FromArgb(0, 0, 0, 0), Color.FromArgb(120, 0, 0, 0)))
                g.FillRectangle(br, 0, H - 220, W, 220);

            bmp.Save(path, ImageFormat.Png);
        }
    }
}
"@

$proj = Split-Path $PSScriptRoot -Parent
$out = Join-Path $proj "Assets\Resources\Textures\menu_bg.png"
[MenuBgGen]::Generate($out)
"menu_bg.png готов"
