import bpy, math, os, bmesh
from mathutils import Vector, Matrix, Euler

ROOT = r"C:\Users\Пользователь\Documents\MultiTool\HomeChats\Chat\game\santehnik-v2"
OUT_DIR = os.path.join(ROOT, "Assets", "Resources", "Models", "Player")
os.makedirs(OUT_DIR, exist_ok=True)

MATS = {}
parts = {}

def mat(name, color, metallic=0.0, rough=0.75):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    if b:
        b.inputs["Base Color"].default_value = (*color, 1.0)
        b.inputs["Metallic"].default_value = metallic
        b.inputs["Roughness"].default_value = rough
    m.diffuse_color = (*color, 1.0)
    MATS[name] = m

def make_mats():
    MATS.clear()
    mat("PM_Jacket", (0.13, 0.19, 0.27))
    mat("PM_JacketTrim", (0.075, 0.10, 0.14))
    mat("PM_Vest", (0.105, 0.115, 0.13))
    mat("PM_Pants", (0.13, 0.14, 0.165))
    mat("PM_Skin", (0.74, 0.57, 0.45))
    mat("PM_Boots", (0.05, 0.045, 0.04))
    mat("PM_Sole", (0.022, 0.022, 0.025))
    mat("PM_Hat", (0.13, 0.15, 0.19))
    mat("PM_Belt", (0.055, 0.05, 0.045))
    mat("PM_Glove", (0.07, 0.075, 0.085))
    mat("PM_Accent", (0.93, 0.64, 0.10))
    mat("PM_Metal", (0.62, 0.65, 0.68), 0.85, 0.35)
    mat("PM_Hair", (0.11, 0.085, 0.065))
    mat("PM_EyeWhite", (0.85, 0.84, 0.81))
    mat("PM_EyeDark", (0.025, 0.02, 0.018))

def add(part, verts, faces, matname, smooth=True, M=None):
    vs = [Vector(v) for v in verts]
    if M is not None:
        vs = [M @ v for v in vs]
    parts.setdefault(part, []).append((vs, faces, matname, smooth))

def trs(c, rot=None, M=None):
    L = Matrix.Translation(Vector(c))
    if rot is not None:
        L = L @ Euler([math.radians(a) for a in rot], 'XYZ').to_matrix().to_4x4()
    if M is not None:
        L = M @ L
    return L

def sphere(part, c, r, matname, segs=24, rings=14, rot=None, M=None):
    rx, ry, rz = r
    verts = []; faces = []
    for i in range(rings + 1):
        th = math.pi * i / rings
        st = math.sin(th); ct = math.cos(th)
        for j in range(segs):
            ph = 2 * math.pi * j / segs
            verts.append((rx * st * math.cos(ph), ry * ct, rz * st * math.sin(ph)))
    for i in range(rings):
        for j in range(segs):
            a = i * segs + j; b = i * segs + (j + 1) % segs
            c2 = (i + 1) * segs + j; d = (i + 1) * segs + (j + 1) % segs
            if i == 0: faces.append((a, d, c2))
            elif i == rings - 1: faces.append((a, b, c2))
            else: faces.append((a, b, d, c2))
    add(part, verts, faces, matname, True, trs(c, rot, M))

def cyl_y(part, c, hh, rx, rz, matname, segs=24, rot=None, M=None):
    verts = []; faces = []
    for k, y in enumerate((-hh, hh)):
        for j in range(segs):
            ph = 2 * math.pi * j / segs
            verts.append((rx * math.cos(ph), y, rz * math.sin(ph)))
    for j in range(segs):
        j2 = (j + 1) % segs
        faces.append((j, j2, segs + j2, segs + j))
    for j in range(1, segs - 1):
        faces.append((0, j + 1, j))
        faces.append((segs, segs + j, segs + j + 1))
    add(part, verts, faces, matname, True, trs(c, rot, M))

def box(part, c, size, matname, rot=None, M=None):
    sx, sy, sz = size[0] * 0.5, size[1] * 0.5, size[2] * 0.5
    verts = [(-sx, -sy, -sz), (sx, -sy, -sz), (sx, sy, -sz), (-sx, sy, -sz),
             (-sx, -sy, sz), (sx, -sy, sz), (sx, sy, sz), (-sx, sy, sz)]
    faces = [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (2, 3, 7, 6), (1, 2, 6, 5), (0, 3, 7, 4)]
    add(part, verts, faces, matname, False, trs(c, rot, M))

# ======================================================================
# Геометрия вариантов костюмов
# ======================================================================

def build_geometry(variant):
    shift = (variant == "shift")
    gold = (variant == "gold")
    hazmat = (variant == "hazmat")
    polar = (variant == "polar")
    night = (variant == "night")

    # ---------------- TORSO (pivot 0,0,0) ----------------
    sphere("Torso", (0, 0.91, 0), (0.175, 0.11, 0.125), "PM_Pants")
    sphere("Torso", (0, 0.97, 0), (0.19, 0.13, 0.135), "PM_Pants")
    cyl_y("Torso", (0, 1.05, 0), 0.035, 0.205, 0.142, "PM_Belt")
    box("Torso", (0, 1.05, 0.146), (0.078, 0.058, 0.02), "PM_Accent" if gold else "PM_Metal")
    box("Torso", (0, 1.05, 0.158), (0.05, 0.036, 0.012), "PM_Accent")
    for lx in (-0.135, -0.045, 0.045, 0.135):
        box("Torso", (lx, 1.05, 0.142), (0.025, 0.085, 0.012), "PM_Pants")
    sphere("Torso", (0, 1.22, 0), (0.205, 0.25, 0.15), "PM_Jacket")
    sphere("Torso", (0, 1.40, 0), (0.225, 0.19, 0.16), "PM_Jacket")
    sphere("Torso", (0, 1.47, 0), (0.25, 0.10, 0.155), "PM_Jacket")
    sphere("Torso", (0, 1.275, 0.012), (0.215, 0.285, 0.165), "PM_Vest")
    cyl_y("Torso", (0, 1.525, 0), 0.035, 0.115, 0.11, "PM_JacketTrim")
    sphere("Torso", (-0.275, 1.455, 0), (0.10, 0.10, 0.12), "PM_Jacket")
    sphere("Torso", (0.275, 1.455, 0), (0.10, 0.10, 0.12), "PM_Jacket")

    if shift:
        # лямки спецовки
        box("Torso", (-0.085, 1.31, 0.168), (0.055, 0.40, 0.016), "PM_JacketTrim")
        box("Torso", (0.085, 1.31, 0.168), (0.055, 0.40, 0.016), "PM_JacketTrim")
        # светоотражающие полосы
        box("Torso", (0, 1.215, 0.172), (0.31, 0.024, 0.012), "PM_Accent")
        box("Torso", (0, 1.215, -0.163), (0.31, 0.024, 0.012), "PM_Accent")
        box("Torso", (-0.085, 1.36, 0.176), (0.05, 0.024, 0.012), "PM_Accent")
        box("Torso", (0.085, 1.36, 0.176), (0.05, 0.024, 0.012), "PM_Accent")
        # нагрудный карман с клапаном и бирка
        box("Torso", (-0.085, 1.30, 0.176), (0.11, 0.095, 0.018), "PM_JacketTrim")
        box("Torso", (-0.085, 1.345, 0.186), (0.11, 0.024, 0.012), "PM_JacketTrim")
        box("Torso", (0.115, 1.40, 0.170), (0.08, 0.03, 0.008), "PM_Metal")
        # рация
        box("Torso", (0.15, 1.30, 0.172), (0.055, 0.10, 0.035), "PM_JacketTrim")
        box("Torso", (0.15, 1.31, 0.191), (0.035, 0.045, 0.008), "PM_Metal")
        box("Torso", (0.175, 1.39, 0.168), (0.012, 0.075, 0.012), "PM_Boots")
        # поясной подсумок, карман, инструменты
        box("Torso", (0.205, 0.93, 0.02), (0.09, 0.15, 0.12), "PM_JacketTrim")
        box("Torso", (0.205, 0.985, 0.02), (0.095, 0.04, 0.125), "PM_Belt")
        box("Torso", (0.205, 0.965, 0.085), (0.03, 0.03, 0.012), "PM_Metal")
        box("Torso", (-0.205, 0.95, 0), (0.07, 0.13, 0.11), "PM_Jacket")
        box("Torso", (-0.205, 0.995, 0), (0.075, 0.035, 0.115), "PM_Belt")
        box("Torso", (0.225, 0.80, 0.055), (0.025, 0.20, 0.02), "PM_Metal")
        box("Torso", (0.225, 0.69, 0.055), (0.06, 0.045, 0.025), "PM_Metal")
        box("Torso", (0.225, 0.73, 0.055), (0.035, 0.03, 0.028), "PM_Metal")
        box("Torso", (0.225, 0.88, 0.055), (0.045, 0.06, 0.03), "PM_Accent")
        box("Torso", (-0.235, 0.85, 0.045), (0.022, 0.18, 0.022), "PM_Metal")
        box("Torso", (-0.235, 0.76, 0.045), (0.035, 0.05, 0.035), "PM_Accent")
        # связка ключей
        sphere("Torso", (0.10, 1.03, 0.15), (0.018, 0.018, 0.012), "PM_Metal", 14, 10)
        box("Torso", (0.10, 0.975, 0.152), (0.012, 0.075, 0.008), "PM_Metal")
        box("Torso", (0.122, 0.975, 0.152), (0.012, 0.065, 0.008), "PM_Metal")

    if gold:
        # золотые пуговицы
        for by in (1.14, 1.22, 1.30, 1.38, 1.445):
            sphere("Torso", (0, by, 0.170), (0.013, 0.013, 0.009), "PM_Accent", 12, 8)
        # лацканы с золотой окантовкой
        box("Torso", (-0.085, 1.38, 0.163), (0.09, 0.25, 0.014), "PM_JacketTrim", rot=(0, 0, -14))
        box("Torso", (0.085, 1.38, 0.163), (0.09, 0.25, 0.014), "PM_JacketTrim", rot=(0, 0, 14))
        box("Torso", (-0.12, 1.38, 0.171), (0.016, 0.25, 0.012), "PM_Accent", rot=(0, 0, -14))
        box("Torso", (0.12, 1.38, 0.171), (0.016, 0.25, 0.012), "PM_Accent", rot=(0, 0, 14))
        # бабочка
        sphere("Torso", (-0.036, 1.50, 0.132), (0.045, 0.03, 0.018), "PM_Accent")
        sphere("Torso", (0.036, 1.50, 0.132), (0.045, 0.03, 0.018), "PM_Accent")
        sphere("Torso", (0, 1.50, 0.14), (0.018, 0.018, 0.016), "PM_Accent")
        # платок в кармане
        box("Torso", (0.135, 1.42, 0.166), (0.045, 0.035, 0.012), "PM_Accent")
        # золотая цепочка на жилете
        for i in range(9):
            t = i / 8.0
            cx = -0.11 + 0.22 * t
            cy = 1.16 - 0.055 * math.sin(math.pi * t)
            sphere("Torso", (cx, cy, 0.168), (0.009, 0.009, 0.008), "PM_Accent", 10, 8)

    if hazmat:
        # ранец с кислородными баллонами
        cyl_y("Torso", (-0.075, 1.30, -0.175), 0.17, 0.058, 0.058, "PM_Metal", 22)
        cyl_y("Torso", (0.075, 1.30, -0.175), 0.17, 0.058, 0.058, "PM_Metal", 22)
        sphere("Torso", (-0.075, 1.47, -0.175), (0.058, 0.03, 0.058), "PM_Metal", 18, 10)
        sphere("Torso", (0.075, 1.47, -0.175), (0.058, 0.03, 0.058), "PM_Metal", 18, 10)
        box("Torso", (0, 1.32, -0.245), (0.21, 0.035, 0.03), "PM_Belt")
        box("Torso", (0, 1.32, -0.145), (0.21, 0.035, 0.03), "PM_Belt")
        # светоотражающие полосы
        box("Torso", (0, 1.215, 0.172), (0.31, 0.026, 0.012), "PM_Accent")
        box("Torso", (0, 1.215, -0.163), (0.31, 0.026, 0.012), "PM_Accent")
        box("Torso", (0, 1.42, 0.165), (0.30, 0.026, 0.012), "PM_Accent")
        box("Torso", (0, 1.42, -0.158), (0.30, 0.026, 0.012), "PM_Accent")
        # клапан подачи воздуха и манометр на груди
        box("Torso", (0.10, 1.33, 0.172), (0.06, 0.07, 0.025), "PM_JacketTrim")
        sphere("Torso", (0.10, 1.345, 0.19), (0.02, 0.02, 0.012), "PM_EyeWhite", 14, 10)
        # воротник-хомут
        cyl_y("Torso", (0, 1.54, 0), 0.035, 0.13, 0.12, "PM_JacketTrim", 24)

    if polar:
        # пуховик: горизонтальные секции
        sphere("Torso", (0, 1.10, 0), (0.225, 0.085, 0.165), "PM_Jacket")
        sphere("Torso", (0, 1.23, 0), (0.238, 0.088, 0.172), "PM_Jacket")
        sphere("Torso", (0, 1.36, 0), (0.245, 0.088, 0.172), "PM_Jacket")
        sphere("Torso", (0, 1.48, 0), (0.245, 0.075, 0.162), "PM_Jacket")
        box("Torso", (0, 1.29, 0.182), (0.022, 0.40, 0.016), "PM_Metal")
        box("Torso", (-0.115, 1.15, 0.172), (0.11, 0.115, 0.022), "PM_JacketTrim")
        box("Torso", (0.115, 1.15, 0.172), (0.11, 0.115, 0.022), "PM_JacketTrim")
        box("Torso", (0, 1.31, 0.178), (0.30, 0.024, 0.012), "PM_Accent")
        # капюшон и меховая опушка
        sphere("Torso", (0, 1.54, -0.125), (0.135, 0.10, 0.085), "PM_Jacket")
        for k in range(7):
            ang = math.pi * k / 6.0
            fx = 0.13 * math.cos(ang)
            fy = 1.545 + 0.035 * math.sin(ang)
            sphere("Torso", (fx, fy, 0.05), (0.034, 0.034, 0.034), "PM_EyeWhite", 14, 10)

    if night:
        # тактический ремень и подсумки
        box("Torso", (0, 1.31, 0.171), (0.24, 0.03, 0.014), "PM_Belt")
        box("Torso", (0, 1.18, 0.171), (0.24, 0.03, 0.014), "PM_Belt")
        box("Torso", (0, 1.31, 0.178), (0.06, 0.045, 0.012), "PM_Metal")
        box("Torso", (-0.10, 1.24, 0.170), (0.09, 0.10, 0.02), "PM_JacketTrim")
        box("Torso", (0.10, 1.24, 0.170), (0.09, 0.10, 0.02), "PM_JacketTrim")
        # неоновые линии
        box("Torso", (0, 1.43, 0.160), (0.30, 0.016, 0.012), "PM_Accent")
        box("Torso", (0, 1.43, -0.155), (0.30, 0.016, 0.012), "PM_Accent")
        box("Torso", (-0.16, 1.20, 0.150), (0.014, 0.42, 0.012), "PM_Accent")
        box("Torso", (0.16, 1.20, 0.150), (0.014, 0.42, 0.012), "PM_Accent")
        # накидка-плащ за спиной
        sphere("Torso", (0, 1.30, -0.155), (0.235, 0.30, 0.05), "PM_JacketTrim")
        # подсумки на поясе
        box("Torso", (0.205, 0.93, 0.02), (0.09, 0.15, 0.12), "PM_JacketTrim")
        box("Torso", (-0.205, 0.95, 0), (0.07, 0.13, 0.11), "PM_JacketTrim")

    # ---------------- HEAD (pivot 0,1.55,0) ----------------
    cyl_y("Head", (0, 1.535, 0), 0.055, 0.062, 0.062, "PM_Skin")
    sphere("Head", (0, 1.64, 0.005), (0.112, 0.125, 0.115), "PM_Skin", 28, 18)
    sphere("Head", (0, 1.585, 0.035), (0.09, 0.075, 0.085), "PM_Skin")
    sphere("Head", (0, 1.555, 0.072), (0.038, 0.028, 0.03), "PM_Skin", 18, 12)
    sphere("Head", (-0.06, 1.612, 0.072), (0.042, 0.04, 0.036), "PM_Skin", 18, 12)
    sphere("Head", (0.06, 1.612, 0.072), (0.042, 0.04, 0.036), "PM_Skin", 18, 12)
    sphere("Head", (0, 1.635, 0.105), (0.018, 0.036, 0.02), "PM_Skin", 16, 10)
    sphere("Head", (0, 1.612, 0.122), (0.026, 0.022, 0.024), "PM_Skin", 16, 10)
    sphere("Head", (-0.02, 1.606, 0.116), (0.012, 0.012, 0.012), "PM_Skin", 12, 8)
    sphere("Head", (0.02, 1.606, 0.116), (0.012, 0.012, 0.012), "PM_Skin", 12, 8)
    sphere("Head", (-0.113, 1.63, 0), (0.024, 0.04, 0.022), "PM_Skin")
    sphere("Head", (0.113, 1.63, 0), (0.024, 0.04, 0.022), "PM_Skin")
    sphere("Head", (-0.117, 1.63, 0.006), (0.011, 0.022, 0.012), "PM_Hair", 12, 8)
    sphere("Head", (0.117, 1.63, 0.006), (0.011, 0.022, 0.012), "PM_Hair", 12, 8)
    sphere("Head", (-0.045, 1.668, 0.096), (0.024, 0.017, 0.014), "PM_EyeWhite")
    sphere("Head", (0.045, 1.668, 0.096), (0.024, 0.017, 0.014), "PM_EyeWhite")
    sphere("Head", (-0.045, 1.668, 0.108), (0.010, 0.012, 0.008), "PM_EyeDark")
    sphere("Head", (0.045, 1.668, 0.108), (0.010, 0.012, 0.008), "PM_EyeDark")
    sphere("Head", (-0.045, 1.682, 0.101), (0.027, 0.008, 0.017), "PM_Skin", 16, 8)
    sphere("Head", (0.045, 1.682, 0.101), (0.027, 0.008, 0.017), "PM_Skin", 16, 8)
    box("Head", (-0.045, 1.698, 0.104), (0.06, 0.013, 0.018), "PM_Hair")
    box("Head", (0.045, 1.698, 0.104), (0.06, 0.013, 0.018), "PM_Hair")
    box("Head", (0, 1.573, 0.102), (0.055, 0.012, 0.02), "PM_Hair")
    sphere("Head", (0, 1.567, 0.104), (0.030, 0.008, 0.012), "PM_Skin", 14, 8)
    sphere("Head", (0, 1.588, 0.104), (0.045, 0.012, 0.016), "PM_Hair", 16, 8)
    sphere("Head", (0, 1.56, 0.052), (0.083, 0.07, 0.088), "PM_Hair")
    sphere("Head", (0, 1.60, -0.06), (0.095, 0.07, 0.06), "PM_Hair")
    box("Head", (0, 1.70, 0.09), (0.17, 0.03, 0.04), "PM_Hair")

    if shift:
        # кепка-шестиклинка с козырьком
        sphere("Head", (0, 1.72, 0.0), (0.124, 0.088, 0.127), "PM_Jacket", 26, 14)
        cyl_y("Head", (0, 1.668, 0), 0.018, 0.128, 0.130, "PM_JacketTrim")
        box("Head", (0, 1.664, 0.148), (0.175, 0.022, 0.115), "PM_JacketTrim", rot=(12, 0, 0))
        box("Head", (0, 1.715, 0.124), (0.062, 0.02, 0.012), "PM_Accent")
        box("Head", (0, 1.748, 0.116), (0.042, 0.042, 0.012), "PM_Metal")

    if gold:
        # цилиндр: тулья, поля, золотая лента, закруглённый верх
        cyl_y("Head", (0, 1.79, 0), 0.097, 0.112, 0.112, "PM_Hat", 28)
        cyl_y("Head", (0, 1.688, 0), 0.012, 0.195, 0.195, "PM_Hat", 28)
        cyl_y("Head", (0, 1.705, 0), 0.022, 0.117, 0.117, "PM_Accent", 28)
        sphere("Head", (0, 1.887, 0), (0.112, 0.014, 0.112), "PM_Hat", 28, 8)
        # воротник-стойка фрака
        box("Head", (-0.055, 1.50, 0.10), (0.07, 0.055, 0.02), "PM_JacketTrim", rot=(25, 0, -12))
        box("Head", (0.055, 1.50, 0.10), (0.07, 0.055, 0.02), "PM_JacketTrim", rot=(25, 0, 12))

    if hazmat:
        # каска с козырьком, гребнем и белой полосой
        sphere("Head", (0, 1.725, 0), (0.134, 0.10, 0.136), "PM_Jacket", 26, 14)
        cyl_y("Head", (0, 1.668, 0), 0.016, 0.138, 0.140, "PM_JacketTrim", 26)
        box("Head", (0, 1.662, 0.152), (0.19, 0.022, 0.125), "PM_JacketTrim", rot=(12, 0, 0))
        box("Head", (0, 1.72, 0), (0.03, 0.025, 0.27), "PM_JacketTrim")
        box("Head", (0, 1.735, 0.132), (0.06, 0.03, 0.014), "PM_Accent")
        # респиратор: маска, два фильтра, окуляры
        sphere("Head", (0, 1.60, 0.10), (0.086, 0.062, 0.05), "PM_JacketTrim", 22, 14)
        sphere("Head", (-0.07, 1.595, 0.115), (0.036, 0.036, 0.03), "PM_Metal", 18, 10)
        sphere("Head", (0.07, 1.595, 0.115), (0.036, 0.036, 0.03), "PM_Metal", 18, 10)
        sphere("Head", (-0.045, 1.67, 0.098), (0.034, 0.028, 0.022), "PM_EyeDark", 18, 12)
        sphere("Head", (0.045, 1.67, 0.098), (0.034, 0.028, 0.022), "PM_EyeDark", 18, 12)

    if polar:
        # ушанка
        sphere("Head", (0, 1.74, 0), (0.132, 0.10, 0.132), "PM_Hat", 22, 12)
        cyl_y("Head", (0, 1.672, 0), 0.02, 0.143, 0.143, "PM_Hat", 22)
        cyl_y("Head", (0, 1.695, 0), 0.008, 0.146, 0.146, "PM_JacketTrim", 22)
        box("Head", (0, 1.682, 0.135), (0.19, 0.022, 0.11), "PM_JacketTrim")
        box("Head", (-0.13, 1.625, 0), (0.035, 0.12, 0.115), "PM_Hat")
        box("Head", (0.13, 1.625, 0), (0.035, 0.12, 0.115), "PM_Hat")
        box("Head", (0, 1.712, 0.136), (0.04, 0.04, 0.01), "PM_Accent")
        # шарф
        cyl_y("Head", (0, 1.55, 0), 0.03, 0.085, 0.08, "PM_Accent", 24)
        box("Head", (-0.055, 1.45, 0.115), (0.05, 0.16, 0.02), "PM_Accent", rot=(8, 0, 6))
        # лыжные очки на лбу
        box("Head", (0, 1.705, 0.105), (0.15, 0.045, 0.02), "PM_EyeWhite", rot=(-8, 0, 0))

    if night:
        # капюшон
        sphere("Head", (0, 1.66, -0.055), (0.138, 0.155, 0.132), "PM_Jacket", 26, 16)
        sphere("Head", (0, 1.78, -0.02), (0.12, 0.06, 0.12), "PM_Jacket", 24, 12)
        # бандана-маска
        sphere("Head", (0, 1.585, 0.085), (0.088, 0.05, 0.05), "PM_JacketTrim", 22, 12)
        box("Head", (0, 1.61, 0.118), (0.10, 0.018, 0.024), "PM_JacketTrim")
        box("Head", (0, 1.61, 0.130), (0.05, 0.012, 0.01), "PM_Accent")
        # неоновая полоса по капюшону
        box("Head", (0, 1.78, 0.095), (0.07, 0.014, 0.014), "PM_Accent")

    # ---------------- ARMS (pivot shoulder) ----------------
    def hand(M, right):
        sgn = 1.0 if right else -1.0
        sphere("ArmR" if right else "ArmL", (0, 0.01, 0), (0.044, 0.052, 0.047), "PM_Glove", 18, 12, M=M)
        box("ArmR" if right else "ArmL", (0, 0.0, 0), (0.085, 0.09, 0.09), "PM_Glove", M=M)
        box("ArmR" if right else "ArmL", (-sgn * 0.052, 0.025, 0.02), (0.03, 0.07, 0.035), "PM_Glove", M=M)
        box("ArmR" if right else "ArmL", (-sgn * 0.06, 0.055, 0.03), (0.026, 0.028, 0.03), "PM_Glove", M=M)
        for i, dy in enumerate((0.038, 0.012, -0.013, -0.037)):
            box("ArmR" if right else "ArmL", (0, dy, 0.052), (0.024, 0.026, 0.06), "PM_Glove", M=M)
            box("ArmR" if right else "ArmL", (0, dy, 0.078), (0.022, 0.024, 0.04), "PM_Glove", M=M)
            box("ArmR" if right else "ArmL", (0, dy, 0.098), (0.02, 0.022, 0.016), "PM_Glove", M=M)
        box("ArmR" if right else "ArmL", (0, 0, 0.048), (0.09, 0.085, 0.018), "PM_JacketTrim", M=M)
        box("ArmR" if right else "ArmL", (0, -0.042, 0.0), (0.086, 0.02, 0.086), "PM_Accent", M=M)

    def arm(side):
        part = "ArmR" if side == "R" else "ArmL"
        sgn = 1.0 if side == "R" else -1.0
        x = 0.285 * sgn
        c = Vector((x, 1.46, 0))
        sphere(part, (c.x, c.y - 0.02, 0), (0.075, 0.085, 0.08), "PM_Jacket", 22, 14)
        cyl_y(part, (c.x, c.y - 0.26, 0), 0.245, 0.058, 0.062, "PM_Jacket", 22)
        sphere(part, (c.x, c.y - 0.47, 0), (0.062, 0.07, 0.064), "PM_Jacket", 20, 12)
        cyl_y(part, (c.x, c.y - 0.26, 0), 0.052, 0.061, 0.065, "PM_Accent", 22)
        cyl_y(part, (c.x, c.y - 0.50, 0), 0.022, 0.058, 0.06, "PM_JacketTrim", 22)
        if shift:
            box(part, (c.x + sgn * 0.055, c.y - 0.17, 0), (0.014, 0.10, 0.075), "PM_JacketTrim")
            box(part, (c.x + sgn * 0.056, c.y - 0.225, 0), (0.016, 0.022, 0.08), "PM_Accent")
            cyl_y(part, (c.x, c.y - 0.36, 0), 0.018, 0.061, 0.065, "PM_Accent", 22)
        elif gold:
            # золотые манжеты и часы на левом запястье
            cyl_y(part, (c.x, c.y - 0.505, 0), 0.018, 0.062, 0.064, "PM_Accent", 22)
            if side == "L":
                cyl_y(part, (c.x, c.y - 0.54, 0), 0.012, 0.061, 0.063, "PM_Accent", 22)
                sphere(part, (c.x - sgn * 0.062, c.y - 0.54, 0.0), (0.02, 0.02, 0.012), "PM_Accent", 14, 10)
                sphere(part, (c.x - sgn * 0.070, c.y - 0.54, 0.0), (0.014, 0.014, 0.009), "PM_EyeWhite", 12, 8)
        elif hazmat:
            cyl_y(part, (c.x, c.y - 0.20, 0), 0.018, 0.061, 0.065, "PM_Accent", 22)
            cyl_y(part, (c.x, c.y - 0.40, 0), 0.02, 0.061, 0.065, "PM_Accent", 22)
            cyl_y(part, (c.x, c.y - 0.505, 0), 0.02, 0.062, 0.064, "PM_JacketTrim", 22)
        elif polar:
            # пухлые рукава и меховые манжеты
            sphere(part, (c.x, c.y - 0.12, 0), (0.068, 0.075, 0.072), "PM_Jacket", 20, 12)
            sphere(part, (c.x, c.y - 0.30, 0), (0.066, 0.075, 0.07), "PM_Jacket", 20, 12)
            sphere(part, (c.x, c.y - 0.44, 0), (0.064, 0.06, 0.066), "PM_Jacket", 20, 12)
            cyl_y(part, (c.x, c.y - 0.505, 0), 0.024, 0.066, 0.07, "PM_EyeWhite", 22)
        elif night:
            cyl_y(part, (c.x, c.y - 0.34, 0), 0.014, 0.061, 0.065, "PM_Accent", 22)
            cyl_y(part, (c.x, c.y - 0.395, 0), 0.014, 0.061, 0.065, "PM_Accent", 22)
            box(part, (c.x + sgn * 0.055, c.y - 0.20, 0), (0.014, 0.12, 0.07), "PM_JacketTrim")
            cyl_y(part, (c.x, c.y - 0.50, 0), 0.02, 0.062, 0.065, "PM_JacketTrim", 22)
        HM = trs((c.x, c.y - 0.60, 0), rot=(0, sgn * -10, sgn * 6))
        hand(HM, side == "R")

    arm("L")
    arm("R")

    # ---------------- LEGS (pivot hip) ----------------
    def leg(side):
        part = "LegR" if side == "R" else "LegL"
        sgn = 1.0 if side == "R" else -1.0
        c = Vector((0.105 * sgn, 0.92, 0))
        cyl_y(part, (c.x, c.y - 0.36, 0), 0.35, 0.078, 0.082, "PM_Pants", 22)
        sphere(part, (c.x, c.y - 0.70, 0), (0.075, 0.085, 0.075), "PM_Pants", 20, 12)
        # сапог: голенище, носок, подошва, каблук, протектор
        box(part, (c.x, c.y - 0.72, 0.02), (0.105, 0.10, 0.13), "PM_Boots")
        box(part, (c.x, c.y - 0.80, 0.045), (0.115, 0.105, 0.27), "PM_Boots")
        box(part, (c.x, c.y - 0.845, 0.165), (0.12, 0.055, 0.16), "PM_Boots")
        sphere(part, (c.x, c.y - 0.845, 0.235), (0.056, 0.04, 0.06), "PM_Boots", 18, 12)
        box(part, (c.x, c.y - 0.865, 0.04), (0.125, 0.035, 0.29), "PM_Sole")
        box(part, (c.x, c.y - 0.888, 0.04), (0.13, 0.012, 0.30), "PM_Sole")
        box(part, (c.x, c.y - 0.90, 0.15), (0.10, 0.012, 0.05), "PM_Sole")
        box(part, (c.x, c.y - 0.90, 0.04), (0.10, 0.012, 0.05), "PM_Sole")
        box(part, (c.x, c.y - 0.90, -0.05), (0.10, 0.012, 0.05), "PM_Sole")
        box(part, (c.x, c.y - 0.86, -0.085), (0.11, 0.055, 0.06), "PM_Sole")
        cyl_y(part, (c.x, c.y - 0.745, 0), 0.022, 0.066, 0.07, "PM_JacketTrim", 22)
        for ly, lz in ((-0.77, 0.145), (-0.80, 0.165), (-0.83, 0.185)):
            box(part, (c.x, c.y + ly, lz), (0.075, 0.012, 0.012), "PM_JacketTrim")
        if shift:
            # наколенник, карго-карман, светоотражающая полоса
            box(part, (c.x, c.y - 0.66, 0.068), (0.10, 0.10, 0.035), "PM_JacketTrim")
            box(part, (c.x, c.y - 0.66, 0.086), (0.07, 0.06, 0.02), "PM_JacketTrim")
            cyl_y(part, (c.x, c.y - 0.585, 0), 0.012, 0.082, 0.086, "PM_JacketTrim", 22)
            cyl_y(part, (c.x, c.y - 0.735, 0), 0.012, 0.08, 0.084, "PM_JacketTrim", 22)
            box(part, (c.x + sgn * 0.068, c.y - 0.40, 0.01), (0.024, 0.13, 0.10), "PM_JacketTrim")
            box(part, (c.x + sgn * 0.07, c.y - 0.34, 0.01), (0.03, 0.035, 0.105), "PM_JacketTrim")
            box(part, (c.x + sgn * 0.064, c.y - 0.20, 0.0), (0.012, 0.16, 0.035), "PM_Accent")
        elif gold:
            # лампас брюк фрака
            box(part, (c.x + sgn * 0.066, c.y - 0.34, 0.0), (0.012, 0.55, 0.03), "PM_Accent")
        elif hazmat:
            cyl_y(part, (c.x, c.y - 0.30, 0), 0.018, 0.082, 0.086, "PM_Accent", 22)
            cyl_y(part, (c.x, c.y - 0.52, 0), 0.018, 0.081, 0.085, "PM_Accent", 22)
            box(part, (c.x, c.y - 0.66, 0.068), (0.10, 0.10, 0.035), "PM_JacketTrim")
        elif polar:
            # утеплённые штаны: секции и мех на голенище
            sphere(part, (c.x, c.y - 0.30, 0), (0.084, 0.09, 0.088), "PM_Pants", 20, 12)
            sphere(part, (c.x, c.y - 0.50, 0), (0.080, 0.08, 0.084), "PM_Pants", 20, 12)
            cyl_y(part, (c.x, c.y - 0.74, 0), 0.03, 0.072, 0.076, "PM_EyeWhite", 22)
        elif night:
            box(part, (c.x + sgn * 0.066, c.y - 0.30, 0.0), (0.012, 0.30, 0.02), "PM_Accent")
            box(part, (c.x, c.y - 0.66, 0.068), (0.095, 0.095, 0.03), "PM_JacketTrim")
            box(part, (c.x + sgn * 0.070, c.y - 0.44, 0.0), (0.03, 0.13, 0.09), "PM_JacketTrim")

    leg("L")
    leg("R")

# ======================================================================
# Сборка и экспорт
# ======================================================================

def build_part(name, origin):
    coll = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(coll)
    for verts, faces, matname, smooth in parts[name]:
        me = bpy.data.meshes.new(name + "_mesh")
        me.from_pydata([tuple(v) for v in verts], [], faces)
        me.validate()
        me.update()
        ob = bpy.data.objects.new(name, me)
        coll.objects.link(ob)
        ob.data.materials.append(MATS[matname])
        if smooth:
            for p in ob.data.polygons:
                p.use_smooth = True
        ob.location = Vector(origin)
        ov = Vector(origin)
        for v in ob.data.vertices:
            v.co = v.co - ov
        ob.data.update()
    obs = [o for o in coll.objects if o.type == 'MESH']
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    ob.name = name
    ob.data.name = name
    return ob

def build(variant):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    parts.clear()
    make_mats()
    build_geometry(variant)

    objs = {}
    objs["Torso"] = build_part("Torso", (0, 0, 0))
    objs["Head"] = build_part("Head", (0, 1.55, 0))
    objs["ArmL"] = build_part("ArmL", (-0.285, 1.46, 0))
    objs["ArmR"] = build_part("ArmR", (0.285, 1.46, 0))
    objs["LegL"] = build_part("LegL", (-0.105, 0.92, 0))
    objs["LegR"] = build_part("LegR", (0.105, 0.92, 0))

    tot = 0
    for n, o in objs.items():
        tot += len(o.data.polygons)
        print("PART", variant, n, "verts", len(o.data.vertices), "polys", len(o.data.polygons))
    print("TOTAL", variant, tot)

    Mx = Matrix.Diagonal((-1.0, 1.0, 1.0)).to_3x3()
    Rm = Matrix.Rotation(math.radians(90), 3, 'X') @ Mx
    for o in objs.values():
        lv = Rm @ o.location
        for v in o.data.vertices:
            v.co = Rm @ v.co
        o.location = lv
        o.data.update()
        bm = bmesh.new()
        bm.from_mesh(o.data)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.to_mesh(o.data)
        bm.free()

    bpy.ops.object.select_all(action='DESELECT')
    for o in objs.values():
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs["Torso"]
    out = os.path.join(OUT_DIR, "Player_suit_%s.fbx" % variant)
    bpy.ops.export_scene.fbx(
        filepath=out, use_selection=True, apply_scale_options='FBX_SCALE_UNITS',
        object_types={'MESH'}, use_mesh_modifiers=True, mesh_smooth_type='FACE',
        axis_forward='-Z', axis_up='Y', bake_space_transform=False,
        global_scale=1.0, path_mode='AUTO', embed_textures=False)
    print("EXPORTED", out)

for v in ("shift", "gold", "hazmat", "polar", "night"):
    build(v)
print("COSTUMES_DONE")
