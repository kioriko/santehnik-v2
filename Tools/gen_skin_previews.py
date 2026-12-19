# -*- coding: utf-8 -*-
# Превью 20 скинов ножей: базовые берутся из готовых рендеров, остальные получают цветовую
# градацию (градиентная карта по яркости) или радужный перелив.
import os, colorsys
from PIL import Image

ROOT = r"C:\Users\Пользователь\Documents\MultiTool\HomeChats\Chat\game\santehnik-v2"
SRC = os.path.join(ROOT, "Screens")
DST = os.path.join(ROOT, "Assets", "Resources", "Textures", "Knives")
os.makedirs(DST, exist_ok=True)
W, H = 800, 500


def load_knife(name):
    im = Image.open(os.path.join(SRC, "knife_" + name + ".png")).convert("RGBA")
    return im


def grad_map(im, stops):
    # stops: [(pos, (r,g,b)), ...] по возрастанию pos (0..1); по яркости исходника
    def col_at(t):
        if t <= stops[0][0]:
            return stops[0][1]
        for i in range(1, len(stops)):
            a, b = stops[i - 1], stops[i]
            if t <= b[0]:
                k = (t - a[0]) / max(1e-6, (b[0] - a[0]))
                return tuple(int(a[1][j] + (b[1][j] - a[1][j]) * k) for j in range(3))
        return stops[-1][1]
    luts = [[], [], []]
    for v in range(256):
        c = col_at(v / 255.0)
        for j in range(3):
            luts[j].append(c[j])
    g = im.convert("L")
    out = Image.merge("RGB", (g.point(luts[0]), g.point(luts[1]), g.point(luts[2]))).convert("RGBA")
    out.putalpha(im.getchannel("A"))
    return out


def boost(im, bright=1.0, contrast=1.0, color=1.0):
    rgb = im.convert("RGB")
    if contrast != 1.0:
        from PIL import ImageEnhance
        rgb = ImageEnhance.Contrast(rgb).enhance(contrast)
    if bright != 1.0:
        from PIL import ImageEnhance
        rgb = ImageEnhance.Brightness(rgb).enhance(bright)
    if color != 1.0:
        from PIL import ImageEnhance
        rgb = ImageEnhance.Color(rgb).enhance(color)
    out = rgb.convert("RGBA")
    out.putalpha(im.getchannel("A"))
    return out


def rainbow(im):
    src = im.convert("RGBA")
    w, h = src.size
    g = src.convert("L").load()
    a = src.getchannel("A").load()
    out = Image.new("RGBA", (w, h))
    px = out.load()
    for y in range(h):
        for x in range(w):
            al = a[x, y]
            if al == 0:
                px[x, y] = (0, 0, 0, 0)
                continue
            l = g[x, y] / 255.0
            hue = ((x / float(w)) * 1.25 + (y / float(h)) * 0.75) % 1.0
            r, gg, b = colorsys.hsv_to_rgb(hue, 0.88, 0.32 + 0.68 * l)
            px[x, y] = (int(r * 255), int(gg * 255), int(b * 255), al)
    return out


# градиенты: тень -> середина -> свет
G = {
    "blue":    [(0.0, (8, 14, 40)), (0.35, (26, 60, 150)), (0.7, (90, 150, 245)), (1.0, (225, 240, 255))],
    "crimson": [(0.0, (26, 4, 10)), (0.35, (120, 14, 36)), (0.7, (225, 48, 72)), (1.0, (255, 210, 200))],
    "green":   [(0.0, (6, 22, 10)), (0.35, (26, 108, 40)), (0.7, (92, 224, 96)), (1.0, (225, 255, 190))],
    "acid":    [(0.0, (18, 22, 4)), (0.35, (84, 112, 16)), (0.7, (176, 224, 40)), (1.0, (248, 255, 200))],
    "violet":  [(0.0, (16, 8, 34)), (0.35, (74, 32, 130)), (0.7, (156, 86, 236)), (1.0, (238, 220, 255))],
    "ocean":   [(0.0, (4, 16, 30)), (0.35, (14, 74, 132)), (0.7, (40, 160, 240)), (1.0, (212, 246, 255))],
    "fire":    [(0.0, (28, 8, 4)), (0.35, (140, 34, 10)), (0.7, (244, 106, 28)), (1.0, (255, 238, 180))],
    "gold":    [(0.0, (30, 16, 4)), (0.35, (128, 72, 10)), (0.7, (236, 168, 40)), (1.0, (255, 246, 200))],
    "ghost":   [(0.0, (30, 40, 60)), (0.35, (120, 140, 170)), (0.7, (214, 226, 240)), (1.0, (255, 255, 255))],
    "ice":     [(0.0, (8, 26, 44)), (0.35, (30, 96, 150)), (0.7, (96, 196, 244)), (1.0, (225, 248, 255))],
    "emerald": [(0.0, (2, 20, 14)), (0.35, (8, 82, 52)), (0.7, (26, 178, 96)), (1.0, (200, 255, 226))],
}

JOBS = {
    "karambit": {
        "ultraviolet": None,
        "nightstorm": ("blue", 1.03, 1.05),
        "crimson": ("crimson", 1.02, 1.05),
        "toxic": ("green", 1.02, 1.05),
        "rainbow": "rainbow",
    },
    "butterfly": {
        "carbon": None,
        "ocean": ("ocean", 1.03, 1.05),
        "poison": ("acid", 1.02, 1.05),
        "violet": ("violet", 1.03, 1.05),
        "rainbow": "rainbow",
    },
    "m9": {
        "bluesteel": None,
        "fire": ("fire", 1.03, 1.05),
        "ghost": ("ghost", 1.02, 1.02),
        "emerald": ("emerald", 1.03, 1.05),
        "rainbow": "rainbow",
    },
    "hunter": {
        "damascus": None,
        "crimsonweb": ("crimson", 1.02, 1.08),
        "autumn": ("gold", 1.03, 1.05),
        "blizzard": ("ice", 1.03, 1.05),
        "rainbow": "rainbow",
    },
}

count = 0
for knife, skins in JOBS.items():
    src = load_knife(knife)
    for idx, job in skins.items():
        outname = "skin_%s_%s.png" % (knife, idx)
        if job is None:
            im = src.copy()
        elif job == "rainbow":
            im = rainbow(src)
        else:
            key, bright, contrast = job
            im = grad_map(src, G[key])
            im = boost(im, bright, contrast, 1.05)
        im = im.resize((W, H), Image.LANCZOS)
        im.save(os.path.join(DST, outname))
        count += 1
        print("PREVIEW", outname)
print("SKIN_PREVIEWS_DONE", count)
