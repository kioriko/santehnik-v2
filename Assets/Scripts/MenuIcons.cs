using System;
using UnityEngine;

// Процедурные иконки для меню (белые силуэты, тонируются через Image.color)
// и мягкая тень под 3D-персонажем.
public static class MenuIcons
{
    static Sprite _home, _disk, _gear, _power, _user, _plus, _shadow, _gearBig, _flashlight, _lock;

    public static Sprite Home => _home != null ? _home : (_home = Build("ic_home", HomeFn));
    public static Sprite Disk => _disk != null ? _disk : (_disk = Build("ic_disk", DiskFn));
    public static Sprite Gear => _gear != null ? _gear : (_gear = Build("ic_gear", GearFn));
    public static Sprite Power => _power != null ? _power : (_power = Build("ic_power", PowerFn));
    public static Sprite User => _user != null ? _user : (_user = Build("ic_user", UserFn));
    public static Sprite Plus => _plus != null ? _plus : (_plus = Build("ic_plus", PlusFn));
    public static Sprite Shadow => _shadow != null ? _shadow : (_shadow = BuildShadow());
    public static Sprite GearBig => _gearBig != null ? _gearBig : (_gearBig = Build("ic_gear_big", GearBigFn));
    public static Sprite Flashlight => _flashlight != null ? _flashlight : (_flashlight = Build("ic_flashlight", FlashlightFn));
    public static Sprite Lock => _lock != null ? _lock : (_lock = Build("ic_lock", LockFn));

    // ---- фигуры (координаты 0..1, Y вверх) ----

    static float Box(float x, float y, float x0, float y0, float x1, float y1)
    {
        return (x >= x0 && x <= x1 && y >= y0 && y <= y1) ? 1f : 0f;
    }

    static float Circle(float x, float y, float cx, float cy, float r)
    {
        float dx = x - cx, dy = y - cy;
        return (dx * dx + dy * dy <= r * r) ? 1f : 0f;
    }

    static float Tri(float px, float py, float ax, float ay, float bx, float by, float cx, float cy)
    {
        float d1 = (px - bx) * (ay - by) - (ax - bx) * (py - by);
        float d2 = (px - cx) * (by - cy) - (bx - cx) * (py - cy);
        float d3 = (px - ax) * (cy - ay) - (cx - ax) * (py - ay);
        bool neg = d1 < 0f || d2 < 0f || d3 < 0f;
        bool pos = d1 > 0f || d2 > 0f || d3 > 0f;
        return !(neg && pos) ? 1f : 0f;
    }

    // ---- иконки ----

    static float HomeFn(float x, float y)
    {
        float roof = Tri(x, y, 0.5f, 0.94f, 0.06f, 0.5f, 0.94f, 0.5f);
        float body = Box(x, y, 0.2f, 0.1f, 0.8f, 0.54f);
        float door = Box(x, y, 0.42f, 0.1f, 0.58f, 0.34f);
        if (door > 0f) return 0f;
        return Mathf.Max(roof, body);
    }

    static float DiskFn(float x, float y)
    {
        float body = Box(x, y, 0.12f, 0.12f, 0.88f, 0.88f);
        float corner = Tri(x, y, 0.66f, 0.88f, 0.88f, 0.88f, 0.88f, 0.66f);
        float top = Box(x, y, 0.3f, 0.62f, 0.7f, 0.86f);
        float bottom = Box(x, y, 0.26f, 0.2f, 0.74f, 0.5f);
        float s = body;
        if (corner > 0f || top > 0f || bottom > 0f) s = 0f;
        return s;
    }

    static float GearFn(float x, float y)
    {
        float dx = x - 0.5f, dy = y - 0.5f;
        float r = Mathf.Sqrt(dx * dx + dy * dy);
        float ang = Mathf.Atan2(dy, dx);
        float teethR = (Mathf.Cos(ang * 8f) > 0.2f) ? 0.37f : 0.29f;
        return (r <= teethR && r >= 0.14f) ? 1f : 0f;
    }

    static float PowerFn(float x, float y)
    {
        float dx = x - 0.5f, dy = y - 0.4f;
        float r = Mathf.Sqrt(dx * dx + dy * dy);
        float ang = Mathf.Atan2(dy, dx);
        bool gap = ang > 0.95f && ang < 2.19f;
        float ring = (r <= 0.36f && r >= 0.25f && !gap) ? 1f : 0f;
        float bar = Box(x, y, 0.45f, 0.48f, 0.55f, 0.96f);
        return Mathf.Max(ring, bar);
    }

    static float UserFn(float x, float y)
    {
        float head = Circle(x, y, 0.5f, 0.68f, 0.17f);
        float body = Circle(x, y, 0.5f, 0.18f, 0.34f);
        if (y > 0.42f) body = 0f;
        return Mathf.Max(head, body);
    }

    static float PlusFn(float x, float y)
    {
        return Mathf.Max(Box(x, y, 0.44f, 0.14f, 0.56f, 0.86f), Box(x, y, 0.14f, 0.44f, 0.86f, 0.56f));
    }

    // Большая шестерня с широким отверстием — для загрузочного экрана (внутри вращаются нож и фонарик).
    static float GearBigFn(float x, float y)
    {
        float dx = x - 0.5f, dy = y - 0.5f;
        float r = Mathf.Sqrt(dx * dx + dy * dy);
        float ang = Mathf.Atan2(dy, dx);
        float teethR = (Mathf.Cos(ang * 10f) > 0.22f) ? 0.48f : 0.39f;
        return (r <= teethR && r >= 0.27f) ? 1f : 0f;
    }

    // Фонарик: корпус, кнопка, раструб головки, обод и три луча.
    static float FlashlightFn(float x, float y)
    {
        float body = Box(x, y, 0.06f, 0.43f, 0.52f, 0.57f);
        float grip = Box(x, y, 0.15f, 0.405f, 0.25f, 0.595f);
        float neck = 0f;
        if (x >= 0.52f && x <= 0.72f)
        {
            float k = (x - 0.52f) / 0.20f;
            float half = Mathf.Lerp(0.07f, 0.125f, k);
            if (y >= 0.5f - half && y <= 0.5f + half) neck = 1f;
        }
        float rim = Box(x, y, 0.72f, 0.37f, 0.78f, 0.63f);
        float btn = Box(x, y, 0.26f, 0.57f, 0.34f, 0.63f);
        float r1 = Box(x, y, 0.88f, 0.47f, 1.0f, 0.53f);
        float r2 = Box(x, y, 0.88f, 0.355f, 0.97f, 0.395f);
        float r3 = Box(x, y, 0.88f, 0.605f, 0.97f, 0.645f);
        return Mathf.Max(Mathf.Max(body, grip), Mathf.Max(Mathf.Max(neck, rim), Mathf.Max(btn, Mathf.Max(r1, Mathf.Max(r2, r3)))));
    }

    // Замок: корпус с замочной скважиной и дужка.
    static float LockFn(float x, float y)
    {
        float body = Box(x, y, 0.20f, 0.08f, 0.80f, 0.58f);
        float dx = x - 0.5f, dy = y - 0.60f;
        float r = Mathf.Sqrt(dx * dx + dy * dy);
        float shackle = (r <= 0.26f && r >= 0.15f && y >= 0.54f) ? 1f : 0f;
        float keyhole = Circle(x, y, 0.5f, 0.38f, 0.075f);
        float slot = Box(x, y, 0.465f, 0.20f, 0.535f, 0.40f);
        if (keyhole > 0f || slot > 0f) body = 0f;
        return Mathf.Max(body, shackle);
    }

    // ---- растеризация ----

    static Sprite Build(string name, Func<float, float, float> fn)
    {
        const int S = 64;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        tex.name = name;
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[S * S];
        for (int iy = 0; iy < S; iy++)
        {
            for (int ix = 0; ix < S; ix++)
            {
                float acc = 0f;
                for (int sy = 0; sy < 2; sy++)
                {
                    for (int sx = 0; sx < 2; sx++)
                    {
                        float x = (ix + (sx + 0.5f) * 0.5f) / S;
                        float y = (iy + (sy + 0.5f) * 0.5f) / S;
                        if (fn(x, y) > 0.5f) acc += 1f;
                    }
                }
                byte a = (byte)Mathf.RoundToInt(255f * acc / 4f);
                px[iy * S + ix] = new Color32(255, 255, 255, a);
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0f, 0f, S, S), new Vector2(0.5f, 0.5f), 100f);
    }

    static Sprite BuildShadow()
    {
        const int W = 256, H = 96;
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        tex.name = "lobby_shadow";
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[W * H];
        for (int iy = 0; iy < H; iy++)
        {
            for (int ix = 0; ix < W; ix++)
            {
                float dx = ((ix + 0.5f) / W) * 2f - 1f;
                float dy = ((iy + 0.5f) / H) * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = r < 1f ? Mathf.Pow(1f - r, 1.6f) : 0f;
                px[iy * W + ix] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0f, 0f, W, H), new Vector2(0.5f, 0.5f), 100f);
    }
}
