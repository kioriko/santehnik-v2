# PBR-текстуры ножей (CS2-стиль): клинок, рукояти, кольца
import os, math, random
import numpy as np
from PIL import Image, ImageFilter

OUT = r"C:\Users\Пользователь\Documents\MultiTool\HomeChats\Chat\game\santehnik-v2\Assets\Resources\Textures\Knives"
os.makedirs(OUT, exist_ok=True)
S = 1024
rng = np.random.default_rng(1337)


def tile_noise(size, octaves=5, seed=0, base=4.0):
    """Периодический fBm-шум в [0,1]."""
    r = np.random.default_rng(seed)
    acc = np.zeros((size, size), np.float32)
    amp = 1.0
    tot = 0.0
    for o in range(octaves):
        n = int(base * (2 ** o))
        g = r.random((n, n)).astype(np.float32)
        # билинейное растягивание с зацикливанием
        ys = np.arange(size) * n / size
        xs = np.arange(size) * n / size
        y0 = np.floor(ys).astype(int); x0 = np.floor(xs).astype(int)
        fy = (ys - y0)[:, None]; fx = (xs - x0)[None, :]
        y1 = (y0 + 1) % n; x1 = (x0 + 1) % n
        v00 = g[y0][:, x0]; v01 = g[y0][:, x1]; v10 = g[y1][:, x0]; v11 = g[y1][:, x1]
        fy = fy * fy * (3 - 2 * fy); fx = fx * fx * (3 - 2 * fx)
        top = v00 * (1 - fx) + v01 * fx
        bot = v10 * (1 - fx) + v11 * fx
        acc += (top * (1 - fy) + bot * fy) * amp
        tot += amp
        amp *= 0.55
    acc /= tot
    acc = (acc - acc.min()) / (acc.max() - acc.min() + 1e-6)
    return acc


def to_img(arr):
    a = np.clip(arr, 0.0, 1.0)
    if a.ndim == 2:
        a = np.stack([a, a, a], -1)
    return Image.fromarray((a * 255).astype(np.uint8), "RGB")


def blur_noise(n, seed):
    return tile_noise(S, 5, seed, n)


def scratches(size, count, seed, length=(0.05, 0.4), width=1, angle_var=0.6, fade=True):
    """Случайные царапины: возвращает маску [0,1]."""
    r = np.random.default_rng(seed)
    img = Image.new("L", (size, size), 0)
    px = img.load()
    for _ in range(count):
        x = r.uniform(0, size); y = r.uniform(0, size)
        ang = r.uniform(-math.pi, math.pi) * angle_var
        ln = r.uniform(*length) * size
        dx = math.cos(ang); dy = math.sin(ang)
        steps = int(ln)
        for s in range(max(2, steps)):
            t = s / max(1, steps - 1)
            a = int(255 * (1 - t if fade else 1) * r.uniform(0.5, 1.0))
            for w in range(width):
                xx = int(x + dx * s) % size; yy = int(y + dy * s) % size
                if px[xx, yy] < a: px[xx, yy] = a
                if w:
                    px[(xx + 1) % size, yy] = max(px[(xx + 1) % size, yy], int(a * 0.6))
    return np.asarray(img.filter(ImageFilter.GaussianBlur(0.6)), np.float32) / 255.0


def normal_from_height(h, strength=2.0):
    """Карта нормалей из высоты (периодическая)."""
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 0.5 * strength
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 0.5 * strength
    nx = -dx; ny = -dy; nz = np.ones_like(h)
    ln = np.sqrt(nx * nx + ny * ny + nz * nz)
    nx /= ln; ny /= ln; nz /= ln
    # Unity нормальные карты: RGB 0.5 + 0.5*n, Y вверх (OpenGL-стиль)
    n = np.stack([nx * 0.5 + 0.5, -ny * 0.5 + 0.5, nz * 0.5 + 0.5], -1)
    return n


def save_set(name, base, metallic, rough, height, normal_strength=2.0):
    to_img(base).save(os.path.join(OUT, name + "_base.png"))
    to_img(metallic).save(os.path.join(OUT, name + "_metal.png"))
    to_img(rough).save(os.path.join(OUT, name + "_rough.png"))
    to_img(normal_from_height(height, normal_strength)).save(os.path.join(OUT, name + "_normal.png"))
    print("TEX", name)


# ============================================================
# 1. Блейд — полированная сталь с градиентом закалки и царапинами
# ============================================================
def blade_steel(name, tint=(0.62, 0.66, 0.72), seed=11, brushed=True, oxidize=0.0):
    h = blur_noise(2.0, seed)
    # шлифовка (горизонтальные полосы) — периодический шум
    r = np.random.default_rng(seed + 100)
    rows = r.random((S, 1)).astype(np.float32)
    brushed_h = np.repeat(rows, S, 1)
    brushed_h = np.asarray(Image.fromarray((brushed_h * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.8)), np.float32) / 255.0
    height = h if not brushed else h * 0.75 + brushed_h * 0.25
    # цвет: базовый тон + лёгкие вариации от шума
    col = np.zeros((S, S, 3), np.float32)
    for i in range(3):
        col[..., i] = tint[i] * (0.86 + 0.28 * h) * (1.0 + (brushed_h - 0.5) * 0.25)
    if oxidize > 0:
        ox = np.clip((h - 0.55) * 4.0, 0, 1) * oxidize
        for i in range(3):
            col[..., i] = col[..., i] * (1 - ox) + np.array([0.33, 0.38, 0.46])[i] * ox
    # царапины — светлее и чуть темнее рядом
    sc = scratches(S, 70, seed + 7, (0.03, 0.22), 1, 0.35)
    sc2 = scratches(S, 14, seed + 8, (0.2, 0.62), 2, 0.12)
    sm = np.clip(sc * 0.55 + sc2 * 0.9, 0, 1)
    col += sm[..., None] * 0.22
    # тёмные лицевые пятна (раковинки)
    pit = np.clip((blur_noise(3.0, seed + 20) - 0.62) * 6, 0, 1) * 0.35
    col -= pit[..., None] * 0.5
    height = np.clip(height - pit * 0.3 - sm * 0.08, 0, 1)
    metallic = np.ones((S, S), np.float32) * 0.92 - pit * 0.25
    rough = np.clip(0.34 + 0.12 * h - sm * 0.07 + pit * 0.3 + (brushed_h - 0.5) * 0.08, 0.08, 0.9)
    save_set(name, col, metallic, rough, height, 2.2)


# ============================================================
# 2. Damma / дамаск (волнистый узор) — для Охотничьего
# ============================================================
def damascus(name, seed=31, tint=(0.70, 0.72, 0.75)):
    Y, X = np.mgrid[0:S, 0:S].astype(np.float32) / S
    # волнистые полосы: сумма синусов с фазой от шума
    warp = blur_noise(1.6, seed)
    waves = 0.5 + 0.5 * np.sin((Y * 44.0 + warp * 5.0 + X * 8.0) * 2 * math.pi)
    waves2 = 0.5 + 0.5 * np.sin((Y * 17.0 - X * 5.0 + blur_noise(2.2, seed + 5) * 7.0) * 2 * math.pi)
    pat = waves * 0.65 + waves2 * 0.35
    g = (pat - pat.min()) / (pat.max() - pat.min() + 1e-6)
    # тёмные прожилки
    vein = np.clip(1.0 - np.abs(g - 0.5) * 4.0, 0, 1) ** 2
    h = blur_noise(2.4, seed + 9) * 0.6 + vein * 0.4
    sc = scratches(S, 40, seed + 3, (0.03, 0.18), 1, 0.4)
    col = np.zeros((S, S, 3), np.float32)
    for i in range(3):
        col[..., i] = tint[i] * (0.66 + 0.46 * g) * (1.0 - vein * 0.28)
    col += sc[..., None] * 0.2
    metallic = np.ones((S, S), np.float32) * (0.86 + 0.1 * g)
    rough = np.clip(0.3 + 0.14 * (1 - g) + 0.1 * vein - sc * 0.06, 0.1, 0.8)
    save_set(name, col, metallic, rough, h + (sc * 0.1), 2.0)


# ============================================================
# 3. Чёрный титановый клинок (бабочка / керамбит) — PVD/rubbed
# ============================================================
def black_blade(name, seed=51, tint=(0.085, 0.09, 0.10), purple=0.0):
    h = blur_noise(2.2, seed)
    bs = scratches(S, 90, seed + 1, (0.04, 0.28), 1, 0.3)
    bs = np.asarray(Image.fromarray((bs * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.5)), np.float32) / 255.0
    col = np.zeros((S, S, 3), np.float32)
    for i in range(3):
        col[..., i] = tint[i] * (0.8 + 0.4 * h)
    if purple > 0:
        col[..., 0] += purple * 0.12 * h
        col[..., 2] += purple * 0.16 * h
    col += bs[..., None] * 0.22
    metallic = np.ones((S, S), np.float32) * np.clip(0.9 - h * 0.12, 0, 1)
    rough = np.clip(0.22 + 0.12 * h + bs * 0.18, 0.06, 0.9)
    save_set(name, col, metallic, rough, h + bs * 0.15, 2.5)


# ============================================================
# 4. Рукоять: кожа/резина с ромбовидной накаткой
# ============================================================
def grip_leather_tape(name, seed=61, tint=(0.14, 0.085, 0.065)):
    h = blur_noise(1.0, seed + 4)
    Y, X = np.mgrid[0:S, 0:S].astype(np.float32) / S
    # виток намотки ленты: наклонные полосы
    wrap = 0.5 + 0.5 * np.sin((Y * 9.0 + X * 2.0) * 2 * math.pi)
    wrap = np.clip(wrap, 0, 1)
    # накатка: горизонтальные валики каждые 1/24
    ribs = 0.5 + 0.5 * np.sin(X * 24.0 * 2 * math.pi)
    ribs = np.clip(ribs, 0, 1)
    hh = np.clip(h * 0.45 + ribs * 0.35 + wrap * 0.2, 0, 1)
    col = np.zeros((S, S, 3), np.float32)
    for i in range(3):
        col[..., i] = tint[i] * (0.75 + 0.5 * h) * (0.9 + 0.22 * wrap)
    # протёртые светлые участки
    wear = np.clip((blur_noise(3.0, seed + 8) - 0.62) * 4, 0, 1) * 0.5
    col += wear[..., None] * np.array([0.12, 0.10, 0.08], np.float32)
    metallic = np.zeros((S, S), np.float32) + wear * 0.25
    rough = np.clip(0.62 + 0.12 * (1 - wear) - ribs * 0.05, 0.25, 0.95)
    save_set(name, col, metallic, rough, hh, 3.2)


def grip_wood(name, seed=71, tint=(0.26, 0.145, 0.075)):
    """Дерево с выраженными продольными волокнами (для Охотничьего)."""
    Y, X = np.mgrid[0:S, 0:S].astype(np.float32) / S
    warp = blur_noise(1.5, seed)
    grain = 0.5 + 0.5 * np.sin((X * 26.0 + warp * 7.0) * 2 * math.pi)
    grain2 = 0.5 + 0.5 * np.sin((X * 61.0 + warp * 11.0) * 2 * math.pi)
    g = grain * 0.6 + grain2 * 0.25 + blur_noise(3.0, seed + 3) * 0.15
    g = (g - g.min()) / (g.max() - g.min() + 1e-6)
    col = np.zeros((S, S, 3), np.float32)
    for i in range(3):
        col[..., i] = tint[i] * (0.62 + 0.62 * g)
    # тёмные прожилки
    dark = np.clip((0.5 - np.abs(g - 0.42)) * 6.0, 0, 1)
    col *= (1 - dark[..., None] * 0.35)
    # лак: тёплый блик на светлых волокнах
    col += (np.clip(g - 0.72, 0, 1) * 2.0)[..., None] * np.array([0.12, 0.075, 0.035], np.float32)
    hh = np.clip(g * 0.8 + blur_noise(4.0, seed + 5) * 0.2, 0, 1)
    metallic = np.zeros((S, S), np.float32)
    rough = np.clip(0.42 + 0.16 * (1 - g), 0.2, 0.8)
    save_set(name, col, metallic, rough, hh, 2.0)


def grip_metal_rocks(name, seed=81):
    """Алюминий с ромбовидной накаткой (M9 / бабочка)."""
    Y, X = np.mgrid[0:S, 0:S].astype(np.float32) / S
    # ромбы: два набора наклонных полос
    a = np.clip(0.5 + 0.5 * np.sin((X + Y) * 30.0 * 2 * math.pi), 0, 1)
    b = np.clip(0.5 + 0.5 * np.sin((X - Y) * 30.0 * 2 * math.pi), 0, 1)
    dia = a * b
    h = dia
    col = np.zeros((S, S, 3), np.float32) + np.array([0.30, 0.32, 0.35], np.float32)[None, None, :] * (0.7 + 0.5 * dia)[..., None]
    wear = np.clip((blur_noise(2.5, seed + 6) - 0.6) * 4, 0, 1) * 0.6
    col += wear[..., None] * 0.22
    metallic = np.ones((S, S), np.float32) * 0.88
    rough = np.clip(0.38 + 0.16 * (1 - dia) + wear * 0.2, 0.15, 0.9)
    save_set(name, col, metallic, rough, h, 3.5)


def grip_g10(name, seed=91, tint=(0.055, 0.06, 0.075)):
    """G10 / микарта: мелкая сетка «шахматки» и волокна."""
    Y, X = np.mgrid[0:S, 0:S].astype(np.float32) / S
    grid = 0.5 + 0.5 * np.sin(X * 64.0 * 2 * math.pi) * np.sin(Y * 64.0 * 2 * math.pi)
    h = grid * 0.7 + blur_noise(3.0, seed + 2) * 0.3
    col = np.zeros((S, S, 3), np.float32)
    for i in range(3):
        col[..., i] = tint[i] * (0.75 + 0.5 * h)
    wear = np.clip((blur_noise(2.0, seed + 3) - 0.58) * 4, 0, 1) * 0.5
    col += wear[..., None] * np.array([0.09, 0.09, 0.085], np.float32)
    metallic = np.zeros((S, S), np.float32) + wear * 0.2
    rough = np.clip(0.58 + 0.1 * (1 - grid) - wear * 0.1, 0.3, 0.9)
    save_set(name, col, metallic, rough, h, 2.8)


def ring_metal(name, seed=101, tint=(0.72, 0.74, 0.78)):
    """Кольцо карабинера / фурнитура: полированная сталь с потёртостями."""
    h = blur_noise(2.4, seed)
    sc = scratches(S, 50, seed + 2, (0.02, 0.15), 1, 0.5)
    col = np.zeros((S, S, 3), np.float32)
    for i in range(3):
        col[..., i] = tint[i] * (0.86 + 0.24 * h)
    col += sc[..., None] * 0.2
    metallic = np.ones((S, S), np.float32) * 0.94
    rough = np.clip(0.28 + 0.12 * h + sc * 0.12, 0.1, 0.7)
    save_set(name, col, metallic, rough, h + sc * 0.1, 1.8)


# --- генерим все наборы ---
blade_steel("knife_steel", (0.62, 0.66, 0.72), 11, True, 0.0)          # M9 / охотничий — полированная сталь
blade_steel("knife_steel_dark", (0.34, 0.36, 0.40), 12, True, 0.35)    # M9 blue steel
damascus("knife_damascus", 31, (0.70, 0.72, 0.75))                      # охотничий дамаск
black_blade("knife_black", 51, (0.075, 0.08, 0.09), 0.35)                # бабочка — чёрный PVD
black_blade("knife_purple", 53, (0.085, 0.06, 0.13), 0.45)               # керамбит — фиолетовый/титановый
grip_leather_tape("knife_leather", 61, (0.16, 0.095, 0.07))             # лента на рукояти керамбита
grip_wood("knife_wood", 71, (0.26, 0.145, 0.075))                         # дерево охотничьего
grip_metal_rocks("knife_rocks", 81)                                      # накатка M9
grip_g10("knife_g10", 91, (0.055, 0.06, 0.075))                           # G10 (бабочка)
grip_g10("knife_g10_tan", 93, (0.36, 0.30, 0.22))                       # G10 песочная (охотничий)
ring_metal("knife_ring", 101, (0.50, 0.52, 0.56))                       # кольца/фурнитура
print("KNIFE_TEXTURES_DONE", len([f for f in os.listdir(OUT) if f.endswith('.png')]))
