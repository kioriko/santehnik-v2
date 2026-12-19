import bpy, math, os, bmesh
from mathutils import Vector, Matrix, Euler

OUT = r"C:\Users\Пользователь\Documents\MultiTool\HomeChats\Chat\game\santehnik-v2\Assets\Resources\Models\Player\Player.fbx"
os.makedirs(os.path.dirname(OUT), exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)

MATS = {}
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

parts = {}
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
    top = segs; bot = 2 * segs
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
# TORSO (pivot 0,0,0)
# ======================================================================
sphere("Torso", (0, 0.91, 0), (0.175, 0.11, 0.125), "PM_Pants")
sphere("Torso", (0, 0.97, 0), (0.19, 0.13, 0.135), "PM_Pants")
# ремень: полоса, пряжка, шлёвки
cyl_y("Torso", (0, 1.05, 0), 0.035, 0.205, 0.142, "PM_Belt")
box("Torso", (0, 1.05, 0.146), (0.078, 0.058, 0.02), "PM_Metal")
box("Torso", (0, 1.05, 0.158), (0.05, 0.036, 0.012), "PM_Accent")
for lx in (-0.135, -0.045, 0.045, 0.135):
    box("Torso", (lx, 1.05, 0.142), (0.025, 0.085, 0.012), "PM_Pants")
# корпус куртки
sphere("Torso", (0, 1.22, 0), (0.205, 0.25, 0.15), "PM_Jacket")
sphere("Torso", (0, 1.40, 0), (0.225, 0.19, 0.16), "PM_Jacket")
sphere("Torso", (0, 1.47, 0), (0.25, 0.10, 0.155), "PM_Jacket")
# жилет
sphere("Torso", (0, 1.275, 0.012), (0.215, 0.285, 0.165), "PM_Vest")
box("Torso", (0, 1.28, 0.172), (0.025, 0.36, 0.02), "PM_Metal")   # молния
box("Torso", (0, 1.445, 0.176), (0.03, 0.04, 0.02), "PM_Accent")  # бегунок молнии
box("Torso", (0, 1.455, 0.16), (0.30, 0.03, 0.015), "PM_Accent")
box("Torso", (0, 1.455, -0.16), (0.30, 0.03, 0.015), "PM_Accent")
box("Torso", (0, 1.12, 0.155), (0.30, 0.022, 0.015), "PM_Accent")
# нагрудные карманы с клапанами и пуговицами
for px in (-0.115, 0.115):
    box("Torso", (px, 1.20, 0.152), (0.115, 0.10, 0.025), "PM_JacketTrim")
    box("Torso", (px, 1.248, 0.162), (0.12, 0.028, 0.018), "PM_JacketTrim")
    sphere("Torso", (px, 1.235, 0.170), (0.011, 0.011, 0.008), "PM_Metal", 12, 8)
# нижние карманы
for px in (-0.125, 0.125):
    box("Torso", (px, 1.145, 0.132), (0.13, 0.115, 0.035), "PM_Jacket")
    box("Torso", (px, 1.20, 0.142), (0.135, 0.02, 0.03), "PM_JacketTrim")
# воротник и отложные уголки
cyl_y("Torso", (0, 1.525, 0), 0.035, 0.115, 0.11, "PM_JacketTrim")
box("Torso", (-0.055, 1.50, 0.10), (0.07, 0.055, 0.02), "PM_JacketTrim", rot=(25, 0, -12))
box("Torso", (0.055, 1.50, 0.10), (0.07, 0.055, 0.02), "PM_JacketTrim", rot=(25, 0, 12))
# капюшон на спине
sphere("Torso", (0, 1.50, -0.13), (0.125, 0.085, 0.075), "PM_Jacket")
box("Torso", (0, 1.44, -0.155), (0.20, 0.05, 0.02), "PM_JacketTrim")
# лямки на плечах
box("Torso", (-0.15, 1.487, 0), (0.07, 0.03, 0.24), "PM_JacketTrim")
box("Torso", (0.15, 1.487, 0), (0.07, 0.03, 0.24), "PM_JacketTrim")
box("Torso", (-0.15, 1.475, 0.16), (0.07, 0.045, 0.015), "PM_Metal")
box("Torso", (0.15, 1.475, 0.16), (0.07, 0.045, 0.015), "PM_Metal")
# плечи
sphere("Torso", (-0.275, 1.455, 0), (0.10, 0.10, 0.12), "PM_Jacket")
sphere("Torso", (0.275, 1.455, 0), (0.10, 0.10, 0.12), "PM_Jacket")
# бирка на груди
box("Torso", (-0.115, 1.36, 0.168), (0.085, 0.028, 0.008), "PM_Metal")
# рация на груди
box("Torso", (0.135, 1.36, 0.172), (0.055, 0.095, 0.035), "PM_JacketTrim")
box("Torso", (0.135, 1.365, 0.191), (0.035, 0.045, 0.008), "PM_Metal")
box("Torso", (0.135, 1.415, 0.172), (0.02, 0.03, 0.02), "PM_JacketTrim")
box("Torso", (0.16, 1.45, 0.168), (0.012, 0.07, 0.012), "PM_Boots")
sphere("Torso", (0.135, 1.34, 0.193), (0.008, 0.008, 0.006), "PM_EyeDark", 12, 8)
# подсумок на поясе (справа) и карман (слева)
box("Torso", (0.205, 0.93, 0.02), (0.09, 0.15, 0.12), "PM_JacketTrim")
box("Torso", (0.205, 0.985, 0.02), (0.095, 0.04, 0.125), "PM_Belt")
box("Torso", (0.205, 0.965, 0.085), (0.03, 0.03, 0.012), "PM_Metal")
box("Torso", (-0.205, 0.95, 0), (0.07, 0.13, 0.11), "PM_Jacket")
box("Torso", (-0.205, 0.995, 0), (0.075, 0.035, 0.115), "PM_Belt")
# инструменты в подсумке / за поясом
box("Torso", (0.225, 0.80, 0.055), (0.025, 0.20, 0.02), "PM_Metal")
box("Torso", (0.225, 0.69, 0.055), (0.06, 0.045, 0.025), "PM_Metal")
box("Torso", (0.225, 0.73, 0.055), (0.035, 0.03, 0.028), "PM_Metal")
box("Torso", (0.225, 0.88, 0.055), (0.045, 0.06, 0.03), "PM_Accent")
box("Torso", (-0.235, 0.85, 0.045), (0.022, 0.18, 0.022), "PM_Metal")
box("Torso", (-0.235, 0.76, 0.045), (0.035, 0.05, 0.035), "PM_Accent")
# связка ключей на поясе
sphere("Torso", (0.10, 1.03, 0.15), (0.018, 0.018, 0.012), "PM_Metal", 14, 10)
box("Torso", (0.10, 0.975, 0.152), (0.012, 0.075, 0.008), "PM_Metal")
box("Torso", (0.122, 0.975, 0.152), (0.012, 0.065, 0.008), "PM_Metal")
box("Torso", (0.10, 0.935, 0.152), (0.028, 0.03, 0.01), "PM_Metal", rot=(0, 20, 0))

# ======================================================================
# HEAD (pivot 0,1.55,0)
# ======================================================================
cyl_y("Head", (0, 1.535, 0), 0.055, 0.062, 0.062, "PM_Skin")
sphere("Head", (0, 1.64, 0.005), (0.112, 0.125, 0.115), "PM_Skin", 28, 18)
sphere("Head", (0, 1.585, 0.035), (0.09, 0.075, 0.085), "PM_Skin")
sphere("Head", (0, 1.555, 0.072), (0.038, 0.028, 0.03), "PM_Skin", 18, 12)   # подбородок
sphere("Head", (-0.06, 1.612, 0.072), (0.042, 0.04, 0.036), "PM_Skin", 18, 12)
sphere("Head", (0.06, 1.612, 0.072), (0.042, 0.04, 0.036), "PM_Skin", 18, 12)
sphere("Head", (0, 1.635, 0.105), (0.018, 0.036, 0.02), "PM_Skin", 16, 10)   # переносица
sphere("Head", (0, 1.612, 0.122), (0.026, 0.022, 0.024), "PM_Skin", 16, 10)  # кончик носа
sphere("Head", (-0.02, 1.606, 0.116), (0.012, 0.012, 0.012), "PM_Skin", 12, 8)
sphere("Head", (0.02, 1.606, 0.116), (0.012, 0.012, 0.012), "PM_Skin", 12, 8)
sphere("Head", (-0.113, 1.63, 0), (0.024, 0.04, 0.022), "PM_Skin")
sphere("Head", (0.113, 1.63, 0), (0.024, 0.04, 0.022), "PM_Skin")
sphere("Head", (-0.117, 1.63, 0.006), (0.011, 0.022, 0.012), "PM_Hair", 12, 8)
sphere("Head", (0.117, 1.63, 0.006), (0.011, 0.022, 0.012), "PM_Hair", 12, 8)
# глаза: белок, зрачок, веко
sphere("Head", (-0.045, 1.668, 0.096), (0.024, 0.017, 0.014), "PM_EyeWhite")
sphere("Head", (0.045, 1.668, 0.096), (0.024, 0.017, 0.014), "PM_EyeWhite")
sphere("Head", (-0.045, 1.668, 0.108), (0.010, 0.012, 0.008), "PM_EyeDark")
sphere("Head", (0.045, 1.668, 0.108), (0.010, 0.012, 0.008), "PM_EyeDark")
sphere("Head", (-0.045, 1.682, 0.101), (0.027, 0.008, 0.017), "PM_Skin", 16, 8)
sphere("Head", (0.045, 1.682, 0.101), (0.027, 0.008, 0.017), "PM_Skin", 16, 8)
# брови
box("Head", (-0.045, 1.698, 0.104), (0.06, 0.013, 0.018), "PM_Hair")
box("Head", (0.045, 1.698, 0.104), (0.06, 0.013, 0.018), "PM_Hair")
# рот, губы, усы, борода
box("Head", (0, 1.573, 0.102), (0.055, 0.012, 0.02), "PM_Hair")
sphere("Head", (0, 1.567, 0.104), (0.030, 0.008, 0.012), "PM_Skin", 14, 8)
sphere("Head", (0, 1.588, 0.104), (0.045, 0.012, 0.016), "PM_Hair", 16, 8)
sphere("Head", (0, 1.56, 0.052), (0.083, 0.07, 0.088), "PM_Hair")
# волосы
sphere("Head", (0, 1.60, -0.06), (0.095, 0.07, 0.06), "PM_Hair")
box("Head", (0, 1.70, 0.09), (0.17, 0.03, 0.04), "PM_Hair")
# шарф
cyl_y("Head", (0, 1.545, 0), 0.028, 0.078, 0.072, "PM_JacketTrim")
box("Head", (-0.04, 1.47, 0.10), (0.045, 0.13, 0.02), "PM_Accent", rot=(8, 0, 6))
# шапка-ушанка: тулья, околыш, козырёк, уши, значок, пуговка
sphere("Head", (0, 1.74, 0), (0.132, 0.10, 0.132), "PM_Hat", 24, 14)
cyl_y("Head", (0, 1.672, 0), 0.02, 0.143, 0.143, "PM_Hat")
cyl_y("Head", (0, 1.695, 0), 0.008, 0.145, 0.145, "PM_JacketTrim")
box("Head", (0, 1.682, 0.135), (0.19, 0.022, 0.11), "PM_JacketTrim")
box("Head", (-0.13, 1.625, 0), (0.035, 0.12, 0.115), "PM_Hat")
box("Head", (0.13, 1.625, 0), (0.035, 0.12, 0.115), "PM_Hat")
box("Head", (0, 1.712, 0.136), (0.04, 0.04, 0.01), "PM_Metal")
sphere("Head", (0, 1.84, 0), (0.02, 0.012, 0.02), "PM_JacketTrim", 14, 8)

# ======================================================================
# ARMS (pivot shoulder)
# ======================================================================
def hand(part, M, right):
    sgn = 1.0 if right else -1.0
    sphere(part, (0, 0.01, 0), (0.044, 0.052, 0.047), "PM_Glove", 18, 12, M=M)
    box(part, (0, 0.0, 0), (0.085, 0.09, 0.09), "PM_Glove", M=M)
    box(part, (-sgn * 0.052, 0.025, 0.02), (0.03, 0.07, 0.035), "PM_Glove", M=M)
    box(part, (-sgn * 0.06, 0.055, 0.03), (0.026, 0.028, 0.03), "PM_Glove", M=M)
    for i, dy in enumerate((0.038, 0.012, -0.013, -0.037)):
        box(part, (0, dy, 0.052), (0.024, 0.026, 0.06), "PM_Glove", M=M)
        box(part, (0, dy, 0.078), (0.022, 0.024, 0.04), "PM_Glove", M=M)
        box(part, (0, dy, 0.098), (0.02, 0.022, 0.016), "PM_Glove", M=M)
    box(part, (0, 0, 0.048), (0.09, 0.085, 0.018), "PM_JacketTrim", M=M)
    box(part, (0, -0.042, 0.0), (0.086, 0.02, 0.086), "PM_Accent", M=M)

def arm(part, side):
    sgn = 1.0 if side == "R" else -1.0
    x = 0.285 * sgn
    c = Vector((x, 1.46, 0))
    sphere(part, (c.x, c.y - 0.02, 0), (0.075, 0.085, 0.08), "PM_Jacket", 22, 14)
    cyl_y(part, (c.x, c.y - 0.26, 0), 0.245, 0.058, 0.062, "PM_Jacket", 22)
    sphere(part, (c.x, c.y - 0.47, 0), (0.062, 0.07, 0.064), "PM_Jacket", 20, 12)
    cyl_y(part, (c.x, c.y - 0.26, 0), 0.052, 0.061, 0.065, "PM_Accent", 22)
    cyl_y(part, (c.x, c.y - 0.50, 0), 0.022, 0.058, 0.06, "PM_JacketTrim", 22)
    box(part, (c.x + sgn * 0.055, c.y - 0.17, 0), (0.014, 0.10, 0.075), "PM_JacketTrim")
    box(part, (c.x + sgn * 0.056, c.y - 0.225, 0), (0.016, 0.022, 0.08), "PM_Accent")
    sphere(part, (c.x, c.y - 0.36, 0.055), (0.045, 0.055, 0.02), "PM_JacketTrim", 16, 10)
    HM = trs((c.x, c.y - 0.60, 0), rot=(0, sgn * -10, sgn * 6))
    hand(part, HM, side == "R")

arm("ArmL", "L")
arm("ArmR", "R")

# ======================================================================
# LEGS (pivot hip)
# ======================================================================
def leg(part, side):
    sgn = 1.0 if side == "R" else -1.0
    c = Vector((0.105 * sgn, 0.92, 0))
    cyl_y(part, (c.x, c.y - 0.36, 0), 0.35, 0.078, 0.082, "PM_Pants", 22)
    sphere(part, (c.x, c.y - 0.70, 0), (0.075, 0.085, 0.075), "PM_Pants", 20, 12)
    # наколенник и ремни
    box(part, (c.x, c.y - 0.66, 0.068), (0.10, 0.10, 0.035), "PM_JacketTrim")
    box(part, (c.x, c.y - 0.66, 0.086), (0.07, 0.06, 0.02), "PM_JacketTrim")
    cyl_y(part, (c.x, c.y - 0.585, 0), 0.012, 0.082, 0.086, "PM_JacketTrim", 22)
    cyl_y(part, (c.x, c.y - 0.735, 0), 0.012, 0.08, 0.084, "PM_JacketTrim", 22)
    # карго-карман сбоку
    box(part, (c.x + sgn * 0.068, c.y - 0.40, 0.01), (0.024, 0.13, 0.10), "PM_JacketTrim")
    box(part, (c.x + sgn * 0.07, c.y - 0.34, 0.01), (0.03, 0.035, 0.105), "PM_JacketTrim")
    box(part, (c.x + sgn * 0.064, c.y - 0.20, 0.0), (0.012, 0.16, 0.035), "PM_Accent")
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

leg("LegL", "L")
leg("LegR", "R")

# ======================================================================
# Сборка объектов в Blender
# ======================================================================
ORIGIN = {}
bpy.context.preferences.edit.use_global_undo = False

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

objs = {}
objs["Torso"] = build_part("Torso", (0, 0, 0))
objs["Head"] = build_part("Head", (0, 1.55, 0))
objs["ArmL"] = build_part("ArmL", (-0.285, 1.46, 0))
objs["ArmR"] = build_part("ArmR", (0.285, 1.46, 0))
objs["LegL"] = build_part("LegL", (-0.105, 0.92, 0))
objs["LegR"] = build_part("LegR", (0.105, 0.92, 0))

for n, o in objs.items():
    print("PART", n, "verts", len(o.data.vertices), "polys", len(o.data.polygons))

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
bpy.ops.export_scene.fbx(
    filepath=OUT, use_selection=True, apply_scale_options='FBX_SCALE_UNITS',
    object_types={'MESH'}, use_mesh_modifiers=True, mesh_smooth_type='FACE',
    axis_forward='-Z', axis_up='Y', bake_space_transform=False,
    global_scale=1.0, path_mode='AUTO', embed_textures=False)
print("EXPORTED", OUT)
