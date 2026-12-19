# -*- coding: utf-8 -*-
# Генерация моделей ножей в стиле CS2 (Blender 4.2): геометрия, UV, материалы на PBR-текстурах,
# рендер превью и экспорт FBX.
import bpy, bmesh, math, os, sys
from mathutils import Vector, Matrix, Euler

ROOT = r"C:\Users\Пользователь\Documents\MultiTool\HomeChats\Chat\game\santehnik-v2"
TEXDIR = os.path.join(ROOT, "Assets", "Resources", "Textures", "Knives")
OUTDIR = os.path.join(ROOT, "Assets", "Resources", "Models", "Knives")
SHOTS = os.path.join(ROOT, "Screens")
os.makedirs(OUTDIR, exist_ok=True)
os.makedirs(SHOTS, exist_ok=True)

ONLY = None
for i, a in enumerate(sys.argv):
    if a == "--" and i + 2 < len(sys.argv) and sys.argv[i + 1] == "--only":
        ONLY = sys.argv[i + 2]

MATS = {}
PARTS = []


def reset_scene():
    global MATS, PARTS
    bpy.ops.wm.read_factory_settings(use_empty=True)
    MATS = {}
    PARTS = []


# ---------------------------------------------------------------------------
# Материалы
# ---------------------------------------------------------------------------
def make_tex_mat(name):
    m = bpy.data.materials.new("M_" + name)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes.get("Principled BSDF")

    def img(suffix, noncolor):
        p = os.path.join(TEXDIR, name + "_" + suffix + ".png")
        if not os.path.exists(p):
            return None
        im = bpy.data.images.load(p)
        if noncolor:
            im.colorspace_settings.name = "Non-Color"
        return im

    t = img("base", False)
    if t:
        n = nt.nodes.new("ShaderNodeTexImage"); n.image = t
        nt.links.new(n.outputs["Color"], bsdf.inputs["Base Color"])
    t = img("metal", True)
    if t:
        n = nt.nodes.new("ShaderNodeTexImage"); n.image = t
        nt.links.new(n.outputs["Color"], bsdf.inputs["Metallic"])
    t = img("rough", True)
    if t:
        n = nt.nodes.new("ShaderNodeTexImage"); n.image = t
        nt.links.new(n.outputs["Color"], bsdf.inputs["Roughness"])
    t = img("normal", True)
    if t:
        n = nt.nodes.new("ShaderNodeTexImage"); n.image = t
        nm = nt.nodes.new("ShaderNodeNormalMap"); nm.inputs["Strength"].default_value = 1.0
        nt.links.new(n.outputs["Color"], nm.inputs["Color"])
        nt.links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])
    return m


def make_plain_mat(name, col, metallic, rough):
    m = bpy.data.materials.new("M_" + name)
    m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (col[0], col[1], col[2], 1.0)
    b.inputs["Metallic"].default_value = metallic
    b.inputs["Roughness"].default_value = rough
    return m


def get_mat(key):
    if key in MATS:
        return MATS[key]
    if key.startswith("tex:"):
        m = make_tex_mat(key[4:])
    elif key == "steel":
        m = make_plain_mat("Steel", (0.62, 0.65, 0.69), 1.0, 0.28)
    elif key == "darksteel":
        m = make_plain_mat("DarkSteel", (0.16, 0.17, 0.19), 1.0, 0.38)
    elif key == "brass":
        m = make_plain_mat("Brass", (0.80, 0.60, 0.28), 1.0, 0.30)
    else:
        m = make_plain_mat(key, (0.5, 0.5, 0.5), 0.0, 0.5)
    MATS[key] = m
    return m


# ---------------------------------------------------------------------------
# Базовые построители мешей
# ---------------------------------------------------------------------------
def new_obj(name, verts, faces, uvs=None, mat=None, smooth=False):
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    me.update()
    ob = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(ob)
    if uvs is not None:
        uv = me.uv_layers.new(name="UVMap")
        for poly in me.polygons:
            for li in poly.loop_indices:
                uv.data[li].uv = uvs[li]
    if mat is not None:
        me.materials.append(get_mat(mat))
    if smooth:
        for p in me.polygons:
            p.use_smooth = True
    PARTS.append(ob)
    return ob


def recalc(ob):
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(ob.data)
    bm.free()
    ob.data.update()


def shade_smooth(ob):
    for p in ob.data.polygons:
        p.use_smooth = True


def bevel_mod(ob, width, segs=2, angle=40.0):
    bpy.context.view_layer.objects.active = ob
    mod = ob.modifiers.new("Bevel", "BEVEL")
    mod.width = width
    mod.segments = segs
    mod.limit_method = "ANGLE"
    mod.angle_limit = math.radians(angle)
    try:
        with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob], selected_editable_objects=[ob]):
            bpy.ops.object.modifier_apply(modifier=mod.name)
    except Exception as e:
        print("BEVEL FAIL", ob.name, e)


def bool_groove(ob, center, size, bevel=0.0, web=0.0010):
    """Двусторонняя выемка (дол) без сквозного отверстия: тонкая перемычка посередине."""
    cx, cy, cz = center
    sx, sy, sz = size
    c1 = make_box("_cut", (cx, web * 0.5 + sy * 0.5, cz), (sx, sy, sz), "darksteel", bevel=bevel, segs=3, smooth=True)
    bool_diff(ob, c1)
    c2 = make_box("_cut", (cx, -web * 0.5 - sy * 0.5, cz), (sx, sy, sz), "darksteel", bevel=bevel, segs=3, smooth=True)
    bool_diff(ob, c2)

def bool_diff(ob, cutter):
    mod = ob.modifiers.new("Bool", "BOOLEAN")
    mod.operation = "DIFFERENCE"
    mod.object = cutter
    try:
        with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob], selected_editable_objects=[ob]):
            bpy.ops.object.modifier_apply(modifier=mod.name)
    except Exception as e:
        print("BOOL FAIL", ob.name, e)
    PARTS.remove(cutter)
    bpy.data.objects.remove(cutter, do_unlink=True)


# ---------------------------------------------------------------------------
# Кривые
# ---------------------------------------------------------------------------
def bez2(p0, p1, p2, p3, n):
    # принимает 2D-точки (x, z) или 3D-Vector (x, y, z)
    def xz(p):
        return (p[0], p[2]) if len(p) >= 3 else (p[0], p[1])
    q0, q1, q2, q3 = xz(p0), xz(p1), xz(p2), xz(p3)
    out = []
    for i in range(n):
        t = i / (n - 1)
        a = 1.0 - t
        x = a*a*a*q0[0] + 3*a*a*t*q1[0] + 3*a*t*t*q2[0] + t*t*t*q3[0]
        z = a*a*a*q0[1] + 3*a*a*t*q1[1] + 3*a*t*t*q2[1] + t*t*t*q3[1]
        out.append(Vector((x, 0.0, z)))
    return out


def finterp(keys, t):
    if t <= keys[0][0]:
        return keys[0][1]
    for i in range(1, len(keys)):
        if t <= keys[i][0]:
            a, b = keys[i - 1], keys[i]
            k = (t - a[0]) / (b[0] - a[0] + 1e-9)
            return a[1] + (b[1] - a[1]) * k
    return keys[-1][1]


def grooves(t, centers, sigma, depth):
    return sum(depth * math.exp(-((t - c) ** 2) / (2.0 * sigma * sigma)) for c in centers)


def rrect(cx, cz, w, h, r, seg=5):
    """Скруглённый прямоугольник в плоскости XZ (точки CCW)."""
    hw = w * 0.5 - r
    hh = h * 0.5 - r
    pts = []
    for (sx, sz, a0) in ((1, 1, 0.0), (-1, 1, 90.0), (-1, -1, 180.0), (1, -1, 270.0)):
        for k in range(seg + 1):
            a = math.radians(a0 + 90.0 * k / seg)
            pts.append((cx + sx * hw + math.cos(a) * r, cz + sz * hh + math.sin(a) * r))
    return pts


# ---------------------------------------------------------------------------
# Клинок: две кривые (обух/лезвие) + толщина, UV: U вдоль, V поперёк
# ---------------------------------------------------------------------------
def make_blade(name, spine, edge, ts, te, mat, smooth=False):
    n = len(spine)
    verts = []
    for i in range(n):
        sx, _, sz = spine[i]
        ex, _, ez = edge[i]
        verts += [(sx, ts[i], sz), (sx, -ts[i], sz), (ex, te[i], ez), (ex, -te[i], ez)]
    faces = []
    uv = []

    def uu(i):
        return 0.01 + 0.98 * i / (n - 1)

    for i in range(n - 1):
        a0 = 4 * i; b0 = a0 + 1; c0 = a0 + 2; d0 = a0 + 3
        a1 = a0 + 4; b1 = a1 + 1; c1 = a1 + 2; d1 = a1 + 3
        faces.append((a0, c0, c1, a1)); uv += [(uu(i), 1), (uu(i), 0), (uu(i + 1), 0), (uu(i + 1), 1)]
        faces.append((b0, b1, d1, d0)); uv += [(uu(i), 1), (uu(i + 1), 1), (uu(i + 1), 0), (uu(i), 0)]
        faces.append((a0, a1, b1, b0)); uv += [(uu(i), 0.985), (uu(i + 1), 0.985), (uu(i + 1), 0.985), (uu(i), 0.985)]
        faces.append((c0, d0, d1, c1)); uv += [(uu(i), 0.015), (uu(i), 0.015), (uu(i + 1), 0.015), (uu(i + 1), 0.015)]
    faces.append((0, 1, 3, 2)); uv += [(0.01, 1), (0.01, 1), (0.01, 0), (0.01, 0)]
    k = 4 * (n - 1)
    faces.append((k, k + 2, k + 3, k + 1)); uv += [(0.99, 1), (0.99, 0), (0.99, 0), (0.99, 1)]
    ob = new_obj(name, verts, faces, uv, mat, smooth)
    recalc(ob)
    return ob


# ---------------------------------------------------------------------------
# Свип (рукояти/гварды): эллипс/суперэллипс вдоль пути в плоскости XZ
# ---------------------------------------------------------------------------
def make_sweep(name, path, rn, ry, mat, sides=22, power=2.6, u_range=(0.01, 0.99), smooth=True, caps=True):
    n = len(path)
    verts = []
    for i in range(n):
        p = Vector(path[i])
        if i == 0:
            t = Vector(path[1]) - p
        elif i == n - 1:
            t = p - Vector(path[n - 2])
        else:
            t = Vector(path[i + 1]) - Vector(path[i - 1])
        if t.length < 1e-9:
            t = Vector((1, 0, 0))
        t.normalize()
        nv = Vector((-t.z, 0.0, t.x)); nv.normalize()
        bv = Vector((0.0, 1.0, 0.0))
        for k in range(sides):
            ang = 2 * math.pi * k / sides
            c = math.cos(ang); s = math.sin(ang)
            fc = math.copysign(abs(c) ** (2.0 / power), c)
            fs = math.copysign(abs(s) ** (2.0 / power), s)
            pos = p + nv * (rn[i] * fc) + bv * (ry[i] * fs)
            verts.append(tuple(pos))
    faces = []; uv = []
    for i in range(n - 1):
        u0 = u_range[0] + (u_range[1] - u_range[0]) * i / (n - 1)
        u1 = u_range[0] + (u_range[1] - u_range[0]) * (i + 1) / (n - 1)
        for k in range(sides):
            k2 = (k + 1) % sides
            a = i * sides + k; b = i * sides + k2; c = (i + 1) * sides + k2; d = (i + 1) * sides + k
            faces.append((a, b, c, d))
            v0 = k / sides; v1 = (k + 1) / sides
            uv += [(u0, v0), (u0, v1), (u1, v1), (u1, v0)]
    if caps:
        c0 = len(verts); verts.append(tuple(path[0]))
        c1 = len(verts); verts.append(tuple(path[-1]))
        base = (n - 1) * sides
        for k in range(sides):
            k2 = (k + 1) % sides
            faces.append((c0, k2, k)); uv += [(0.01, 0.5), (0.01, 0.0), (0.01, 1.0)]
            faces.append((c1, base + k, base + k2)); uv += [(0.99, 0.5), (0.99, 0.0), (0.99, 1.0)]
    ob = new_obj(name, verts, faces, uv, mat, smooth)
    recalc(ob)
    return ob


def sub_path(path, rn, ry, t0, t1):
    n = len(path)
    i0 = int(t0 * (n - 1)); i1 = int(t1 * (n - 1))
    return path[i0:i1 + 1], rn[i0:i1 + 1], ry[i0:i1 + 1]


# ---------------------------------------------------------------------------
# Тор, цилиндр, параллелепипед, призма
# ---------------------------------------------------------------------------
def make_torus(name, center, R, r, mat, axis="Y", major=56, minor=16, smooth=True):
    verts = []
    for i in range(major):
        th = 2 * math.pi * i / major
        for j in range(minor):
            ph = 2 * math.pi * j / minor
            rr = R + r * math.cos(ph)
            verts.append((math.cos(th) * rr, math.sin(th) * rr, r * math.sin(ph)))
    faces = []; uv = []
    for i in range(major):
        i2 = (i + 1) % major
        for j in range(minor):
            j2 = (j + 1) % minor
            a = i * minor + j; b = i2 * minor + j; c = i2 * minor + j2; d = i * minor + j2
            faces.append((a, b, c, d))
            uv += [(i / major, j / minor), ((i + 1) / major, j / minor), ((i + 1) / major, (j + 1) / minor), (i / major, (j + 1) / minor)]
    if axis == "Y":
        M = Matrix.Rotation(math.radians(90.0), 3, "X")
    elif axis == "X":
        M = Matrix.Rotation(math.radians(90.0), 3, "Y")
    else:
        M = Matrix.Identity(3)
    ctr = Vector(center)
    verts = [tuple(ctr + M @ Vector(v)) for v in verts]
    ob = new_obj(name, verts, faces, uv, mat, smooth)
    recalc(ob)
    return ob


def make_cyl(name, p0, p1, radius, mat, sides=18, r1=None, smooth=True, uv_tile=True):
    p0 = Vector(p0); p1 = Vector(p1)
    axis = p1 - p0
    L = axis.length
    az = axis.normalized()
    up = Vector((0, 0, 1)) if abs(az.z) < 0.9 else Vector((1, 0, 0))
    bx = az.cross(up).normalized()
    by = az.cross(bx).normalized()
    r1 = radius if r1 is None else r1
    verts = []
    for k, (c, rr) in enumerate(((p0, radius), (p1, r1))):
        for j in range(sides):
            a = 2 * math.pi * j / sides
            verts.append(tuple(c + bx * (math.cos(a) * rr) + by * (math.sin(a) * rr)))
    faces = []; uv = []
    for j in range(sides):
        j2 = (j + 1) % sides
        faces.append((j, j2, sides + j2, sides + j))
        uv += [(j / sides, 0), ((j + 1) / sides, 0), ((j + 1) / sides, 1), (j / sides, 1)]
    c0 = len(verts); verts.append(tuple(p0))
    c1 = len(verts); verts.append(tuple(p1))
    for j in range(sides):
        j2 = (j + 1) % sides
        faces.append((c0, j2, j)); uv += [(0.5, 0.5), (0.5, 0.0), (0.5, 1.0)]
        faces.append((c1, sides + j, sides + j2)); uv += [(0.5, 0.5), (0.5, 0.0), (0.5, 1.0)]
    ob = new_obj(name, verts, faces, uv, mat, smooth)
    recalc(ob)
    return ob


def make_box(name, center, size, mat, rot=(0, 0, 0), bevel=0.0, segs=2, smooth=False):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= size[0]; v.co.y *= size[1]; v.co.z *= size[2]
    if bevel > 0:
        try:
            bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel, segments=segs, affect="EDGES", profile=0.5)
        except Exception as e:
            print("BEVEL FAIL box", name, e)
    M = Matrix.Translation(Vector(center)) @ Euler(rot, "XYZ").to_matrix().to_4x4()
    bmesh.ops.transform(bm, matrix=M, verts=bm.verts)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(ob)
    me.materials.append(get_mat(mat))
    if smooth:
        for p in me.polygons:
            p.use_smooth = True
    PARTS.append(ob)
    return ob


def make_prism(name, pts, y_half, mat, bevel=0.0, smooth=False):
    n = len(pts)
    verts = []
    for y in (y_half, -y_half):
        for (x, z) in pts:
            verts.append((x, y, z))
    faces = []
    uv = []
    faces.append(tuple(range(n)))  # +Y side
    uv += [((pts[i][0] + 0.2) * 4.0, (pts[i][1] + 0.2) * 4.0) for i in range(n)]
    faces.append(tuple(range(2 * n - 1, n - 1, -1)))  # -Y side
    uv += [((pts[n - 1 - i][0] + 0.2) * 4.0, (pts[n - 1 - i][1] + 0.2) * 4.0) for i in range(n)]
    for i in range(n):
        i2 = (i + 1) % n
        faces.append((i, n + i, n + i2, i2))
        uv += [(i / n, 0), (i / n, 1), ((i + 1) / n, 1), ((i + 1) / n, 0)]
    ob = new_obj(name, verts, faces, uv, mat, smooth)
    recalc(ob)
    if bevel > 0:
        bevel_mod(ob, bevel, 2, 40.0)
    return ob


def add_screw(center, normal_y, length, r_head, r_inset, mat_head, mat_inset, both_sides=True):
    cx, cy, cz = center
    for s in (1.0, -1.0):
        if not both_sides and s < 0:
            continue
        y0 = cy + s * length
        y1 = cy + s * (length + 0.0009)
        make_cyl("ScrewHead", (cx, y0, cz), (cx, y1, cz), r_head, mat_head, 20)
        make_cyl("ScrewInset", (cx, y1, cz), (cx, y1 + s * 0.0005, cz), r_inset, mat_inset, 8)

# ===========================================================================
# Вспомогательное: точки пути рукояти, винты
# ===========================================================================
def path_frame(path, i):
    n = len(path)
    p = Vector(path[i])
    if i == 0:
        t = Vector(path[1]) - p
    elif i == n - 1:
        t = p - Vector(path[n - 2])
    else:
        t = Vector(path[i + 1]) - Vector(path[i - 1])
    t.normalize()
    nv = Vector((-t.z, 0.0, t.x)); nv.normalize()
    return p, t, nv


def add_screw_both(px, pz, y_half, r=0.0026, mat="tex:knife_ring", inset="darksteel"):
    for s in (1.0, -1.0):
        make_cyl("Screw", (px, s * (y_half - 0.0004), pz), (px, s * (y_half + 0.0008), pz), r, mat, 18)
        make_cyl("ScrewIn", (px, s * (y_half + 0.0008), pz), (px, s * (y_half + 0.0012), pz), r * 0.42, inset, 6)


def add_pin_both(px, pz, y_half, r=0.0022, mat="brass"):
    for s in (1.0, -1.0):
        make_cyl("Pin", (px, s * (y_half - 0.0004), pz), (px, s * (y_half + 0.0005), pz), r, mat, 16)


def make_collars(name, path, rn, ry, mat, t0, t1, sides=24, power=2.7, grow=0.0005):
    p2, r2, y2 = sub_path(path, rn, ry, t0, t1)
    r2 = [v + grow for v in r2]
    y2 = [v + grow for v in y2]
    make_sweep(name, p2, r2, y2, mat, sides=sides, power=power, u_range=(0.02, 0.98))


# ===========================================================================
# 1. КЕРАМБИТ — крюк-коготь, кольцо, обмотанная рукоять
# ===========================================================================
def build_karambit():
    # --- клинок-коготь: дуга-крюк (основание входит в гарду, кончик загибается вниз-назад) ---
    P0 = Vector((0.0, 0.0, 0.012))          # основание клинка (в гарде)
    R = 0.034                                # радиус средней линии когтя
    th0 = math.radians(145.0)                # старт дуги: касательная вверх-вправо
    sweep = math.radians(-200.0)             # разворот когтя по часовой стрелке
    C = Vector((P0.x + math.cos(th0) * R + 0.819 * R, P0.z + math.sin(th0) * R - 0.574 * R, 0.0))
    # центр окружности: касательная в P0 = (sin th0, -cos th0) -> подбираем центр точно
    C = Vector((P0.x - R * math.cos(th0), 0.0, P0.z - R * math.sin(th0)))
    # но нам нужно, чтобы касательная в P0 шла вверх-вправо; при движении по часовой стрелке
    # направление касательной = (sin th, -cos th); для th0=145° это (0.574, 0.819) — вверх-вправо.
    n = 64
    spine = []; edge = []; ts = []; te = []
    for i in range(n):
        t = i / (n - 1)
        th = th0 + sweep * (t ** 0.95)
        dx = math.cos(th); dz = math.sin(th)          # наружу от центра
        w = 0.030 * ((1.0 - t ** 1.6) ** 0.62) + 0.0006
        rs = R + w * 0.42
        re = max(0.0006, R - w * 0.58)
        # насечки (jimping) на обухе у основания клинка
        if 0.04 < t < 0.20:
            rs += 0.0007 * (0.35 + 0.65 * math.sin(t * math.pi * 55.0))
        spine.append(Vector((C.x + dx * rs, 0.0, C.z + dz * rs)))
        edge.append(Vector((C.x + dx * re, 0.0, C.z + dz * re)))
        ts.append(0.0021 * (0.42 + 0.58 * (1 - t) ** 0.5))
        te.append(0.0003)
    blade = make_blade("Blade", spine, edge, ts, te, "tex:knife_purple")

    # --- рукоять: изгиб вниз к кольцу ---
    hp = bez2(Vector((-0.016, 0, 0.007)), Vector((-0.050, 0, 0.015)), Vector((-0.082, 0, 0.006)), Vector((-0.100, 0, -0.022)), 46)
    rn = []; ry = []
    m = len(hp)
    for i in range(m):
        t = i / (m - 1)
        if t < 0.32:
            k = t / 0.32
            r = 0.0082 + (0.0128 - 0.0082) * (k * k * (3 - 2 * k))
        else:
            r = 0.0128 + 0.0005 * math.sin((t - 0.32) / 0.68 * math.pi)
        r -= grooves(t, (0.30, 0.48, 0.66, 0.82), 0.038, 0.0021)
        rn.append(max(0.0048, r))
        ry.append(0.0070 * (1.0 - 0.10 * t))
    make_sweep("Handle", hp, rn, ry, "tex:knife_leather", sides=24, power=2.7, u_range=(0.02, 0.98))
    make_collars("CollarF", hp, rn, ry, "tex:knife_ring", 0.0, 0.07)
    make_collars("CollarB", hp, rn, ry, "tex:knife_ring", 0.93, 1.0)

    # --- гарда-больстер у основания клинка ---
    make_box("Guard", (-0.008, 0.0, 0.0080), (0.021, 0.0150, 0.0255), "tex:knife_ring", bevel=0.0042, segs=4, smooth=True)

    # --- винты рукояти ---
    for tt in (0.18, 0.52, 0.86):
        idx = int(tt * (m - 1))
        p, tv, nv = path_frame(hp, idx)
        k = min(0.004, 0.5)
        add_screw_both(p.x, p.z, ry[idx] + 0.0002, r=0.0024)

    # --- кольцо на конце рукояти ---
    pend = hp[-1]
    tdir = (hp[-1] - hp[-2]).normalized()
    rc = pend + tdir * 0.0205
    make_torus("Ring", (rc.x, 0.0, rc.z), 0.0188, 0.0044, "tex:knife_ring", "Y", 64, 18)


# ===========================================================================
# 2. НОЖ-БАБОЧКА — клинок-спирпоинт, две створки с прорезями, шарниры
# ===========================================================================
def make_handle_plate(name, mat):
    """Створка бабочки: скруглённая полоса с двумя прорезями и отверстием под темляк."""
    outer = rrect(-0.0635, 0.0, 0.143, 0.021, 0.0105, seg=7)
    ob = make_prism(name, outer, 0.0044, mat, bevel=0.0)
    # прорези
    for cx, w in ((-0.097, 0.050), (-0.043, 0.046)):
        pts = rrect(cx, 0.0, w, 0.0062, 0.0031, seg=5)
        cut = make_prism("_cut", pts, 0.020, "darksteel")
        bool_diff(ob, cut)
    pts = rrect(-0.1245, 0.0, 0.0062, 0.0062, 0.0031, seg=6)
    cut = make_prism("_cut", pts, 0.020, "darksteel")
    bool_diff(ob, cut)
    bevel_mod(ob, 0.0008, 2, 35.0)
    shade_smooth(ob)
    return ob


def build_butterfly():
    # --- клинок ---
    sp = bez2(Vector((0.004, 0, 0.0150)), Vector((0.050, 0, 0.0172)), Vector((0.104, 0, 0.0120)), Vector((0.132, 0, -0.003)), 52)
    ed = bez2(Vector((0.004, 0, -0.0135)), Vector((0.040, 0, -0.0215)), Vector((0.100, 0, -0.0175)), Vector((0.132, 0, -0.003)), 52)
    n = len(sp)
    ts = [0.0019 * (0.40 + 0.60 * (1 - i / (n - 1)) ** 0.5) for i in range(n)]
    te = [0.0003] * n
    blade = make_blade("Blade", sp, ed, ts, te, "tex:knife_black")

    # --- створки ---
    h1 = make_handle_plate("HandleTop", "tex:knife_g10")
    h1.data.transform(Matrix.Translation((0.0, 0.0, 0.0118)))

    h2 = make_handle_plate("HandleBot", "tex:knife_g10")
    piv = Vector((0.004, 0.0, 0.0))
    M2 = (Matrix.Translation(piv) @ Matrix.Rotation(math.radians(-27.0), 4, "Y") @
          Matrix.Translation(-piv) @ Matrix.Translation((0.0, 0.0, -0.0118)))
    h2.data.transform(M2)

    # накладные металлические больстеры на концах створок
    for s, M in ((1.0, Matrix.Translation((0.0, 0.0, 0.0118))), (-1.0, M2)):
        b1 = make_box("BolsterF", (-0.006, 0.0, 0.0), (0.024, 0.0112, 0.0180), "tex:knife_ring", bevel=0.0018, segs=3, smooth=True)
        b1.data.transform(M)
        b2 = make_box("BolsterB", (-0.130, 0.0, 0.0), (0.022, 0.0112, 0.0170), "tex:knife_ring", bevel=0.0018, segs=3, smooth=True)
        b2.data.transform(M)

    # шарниры (два винта сквозь тангал клинка и створки)
    for pz in (0.0106, -0.0106):
        make_cyl("Pivot", (0.004, -0.0064, pz), (0.004, 0.0064, pz), 0.0040, "tex:knife_ring", 24)
        for s in (1.0, -1.0):
            make_cyl("PivotHead", (0.004, s * 0.0062, pz), (0.004, s * 0.0072, pz), 0.0050, "tex:knife_ring", 24)
            make_cyl("PivotSlot", (0.004, s * 0.0072, pz), (0.004, s * 0.0075, pz), 0.0016, "darksteel", 6)

    # штифты-ограничители на пятке клинка
    for pz in (0.0068, -0.0068):
        make_cyl("StopPin", (0.018, -0.0052, pz), (0.018, 0.0052, pz), 0.0015, "darksteel", 12)

    # застёжка-защёлка у конца нижней створки
    lat = make_box("Latch", (-0.139, 0.0, 0.0), (0.020, 0.0070, 0.0092), "tex:knife_ring", bevel=0.0016, segs=3, smooth=True)
    lat.data.transform(M2)
    tab = make_box("LatchTab", (-0.151, 0.0, 0.0), (0.011, 0.0056, 0.0064), "tex:knife_ring", bevel=0.0014, segs=3, smooth=True)
    tab.data.transform(M2)


# ===========================================================================
# 3. ШТЫК-НОЖ M9 — длинный клинок с пилой на обухе, гарда с кольцом
# ===========================================================================
def build_m9():
    n = 150
    spine = []; edge = []; ts = []; te = []
    sk = [(0.0, 0.0240), (0.15, 0.0235), (0.5, 0.0245), (0.72, 0.0225), (0.86, 0.0160), (0.95, 0.0060), (1.0, -0.0060)]
    ek = [(0.0, -0.0180), (0.12, -0.0235), (0.35, -0.0260), (0.62, -0.0260), (0.85, -0.0200), (0.95, -0.0120), (1.0, -0.0060)]
    t0s, t1s, nteeth, amp = 0.085, 0.46, 13, 0.0040
    for i in range(n):
        t = i / (n - 1)
        x = 0.010 + 0.178 * t
        zs = finterp(sk, t)
        if t0s <= t <= t1s:
            frac = ((t - t0s) / (t1s - t0s) * nteeth) % 1.0
            zs += amp * (1.0 - abs(2.0 * frac - 1.0)) ** 1.25
        ze = finterp(ek, t)
        spine.append(Vector((x, 0, zs)))
        edge.append(Vector((x, 0, ze)))
        ts.append(0.0026 * (0.42 + 0.58 * (1 - t) ** 0.5))
        te.append(0.00035)
    blade = make_blade("Blade", spine, edge, ts, te, "tex:knife_steel_dark")

    # дол
    bool_groove(blade, (0.068, 0.0, 0.0015), (0.098, 0.0065, 0.0062), 0.0016, 0.0010)
    # овальное отверстие (кусачки) у кончика
    ep = []
    for k in range(36):
        a = 2 * math.pi * k / 36
        ep.append((0.150 + math.cos(a) * 0.0150, -0.0005 + math.sin(a) * 0.0052))
    cut2 = make_prism("_cut2", ep, 0.02, "darksteel")
    bool_diff(blade, cut2)

    # --- гарда ---
    make_box("Guard", (0.001, 0.0, 0.0060), (0.016, 0.0172, 0.074), "tex:knife_ring", bevel=0.0026, segs=3, smooth=True)
    # кольцо-муфта сверху гарды (ось вдоль клинка)
    make_torus("MuzzleRing", (0.001, 0.0, 0.0490), 0.0132, 0.0043, "tex:knife_ring", "X", 48, 16)
    # нижний выступ гарды
    make_box("GuardLug", (0.001, 0.0, -0.0335), (0.014, 0.0150, 0.0100), "tex:knife_ring", bevel=0.0022, segs=3, smooth=True)

    # --- рукоять: рифлёная колодка ---
    path = []; rn = []; ry = []
    m = 56
    for i in range(m):
        t = i / (m - 1)
        x = -0.007 - 0.112 * t
        path.append(Vector((x, 0.0, 0.0015 * math.sin(t * math.pi))))
        f = 1.0 + 0.055 * math.cos(t * 2.0 * math.pi * 6.0)
        if t < 0.06:
            f *= 0.93 + 0.07 * (t / 0.06)
        if t > 0.94:
            f *= 0.93 + 0.07 * ((1 - t) / 0.06)
        rn.append(0.0195 * f)
        ry.append(0.0150 * f)
    make_sweep("Handle", path, rn, ry, "tex:knife_rocks", sides=28, power=2.4, u_range=(0.02, 0.98))

    # --- навершие-пята и темлячное кольцо ---
    bp = [Vector((-0.119 - 0.015 * (i / 9), 0.0, 0.0)) for i in range(10)]
    br = [0.0160 - 0.0030 * (i / 9) for i in range(10)]
    by = [0.0128 - 0.0022 * (i / 9) for i in range(10)]
    make_sweep("Pommel", bp, br, by, "tex:knife_ring", sides=24, power=2.6)
    make_torus("Lanyard", (-0.1395, 0.0, -0.002), 0.0068, 0.0019, "tex:knife_ring", "Y", 36, 12)


# ===========================================================================
# 4. ОХОТНИЧИЙ НОЖ — дамаск, деревянная рукоять, латунная гарда
# ===========================================================================
def build_hunter():
    n = 60
    spine = []; edge = []; ts = []; te = []
    sk = [(0.0, 0.0155), (0.2, 0.0160), (0.45, 0.0155), (0.62, 0.0135), (0.78, 0.0085), (0.90, 0.0000), (1.0, -0.0070)]
    ek = [(0.0, -0.0155), (0.15, -0.0200), (0.35, -0.0215), (0.55, -0.0205), (0.75, -0.0175), (0.90, -0.0135), (1.0, -0.0070)]
    for i in range(n):
        t = i / (n - 1)
        x = 0.008 + 0.120 * t
        spine.append(Vector((x, 0, finterp(sk, t))))
        edge.append(Vector((x, 0, finterp(ek, t))))
        ts.append(0.0023 * (0.42 + 0.58 * (1 - t) ** 0.5))
        te.append(0.0003)
    blade = make_blade("Blade", spine, edge, ts, te, "tex:knife_damascus")
    bool_groove(blade, (0.048, 0.0, 0.0035), (0.072, 0.0052, 0.0048), 0.0014, 0.0010)

    # --- латунный больстер ---
    make_box("Bolster", (-0.001, 0.0, 0.0000), (0.020, 0.0158, 0.0360), "brass", bevel=0.0024, segs=3, smooth=True)
    make_box("BolsterSpine", (-0.001, 0.0, 0.0195), (0.018, 0.0148, 0.0070), "brass", bevel=0.0018, segs=3, smooth=True)

    # --- деревянная рукоять с выемками под пальцы ---
    hp = bez2(Vector((-0.011, 0, 0.000)), Vector((-0.045, 0, 0.006)), Vector((-0.085, 0, 0.000)), Vector((-0.118, 0, -0.008)), 44)
    rn = []; ry = []
    m = len(hp)
    for i in range(m):
        t = i / (m - 1)
        r = finterp([(0.0, 0.0122), (0.18, 0.0138), (0.45, 0.0132), (0.75, 0.0120), (1.0, 0.0105)], t)
        r -= grooves(t, (0.26, 0.48, 0.70), 0.040, 0.0020)
        rn.append(max(0.0055, r))
        ry.append(finterp([(0.0, 0.0068), (0.5, 0.0066), (1.0, 0.0058)], t))
    make_sweep("Handle", hp, rn, ry, "tex:knife_wood", sides=24, power=2.6, u_range=(0.02, 0.98))

    # --- латунное навершие ---
    make_box("Pommel", (-0.1225, 0.0, -0.0090), (0.016, 0.0132, 0.0225), "brass", rot=(0, math.radians(-14.0), 0), bevel=0.0024, segs=3, smooth=True)
    # --- латунные штифты ---
    for tt in (0.18, 0.48, 0.78):
        idx = int(tt * (m - 1))
        p, tv, nv = path_frame(hp, idx)
        add_pin_both(p.x, p.z, ry[idx] + 0.0002, r=0.0022, mat="brass")
    # --- темлячное кольцо ---
    pend = hp[-1]
    tdir = (hp[-1] - hp[-2]).normalized()
    rc = pend + tdir * 0.0085
    make_torus("Lanyard", (rc.x, 0.0, rc.z), 0.0058, 0.0014, "tex:knife_ring", "Y", 32, 10)


# ===========================================================================
# Сборка, рендер, экспорт
# ===========================================================================
KNIVES = [
    ("karambit", build_karambit),
    ("butterfly", build_butterfly),
    ("m9", build_m9),
    ("hunter", build_hunter),
]


def finalize(name):
    objs = [o for o in bpy.data.objects if o.type == "MESH" and o.name != "Floor" and not o.name.startswith("Plane")]
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    ob.name = "Knife_" + name
    ob.data.name = "Knife_" + name
    try:
        with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob], selected_editable_objects=[ob]):
            bpy.ops.object.shade_auto_smooth(angle=math.radians(36.0))
    except Exception as e:
        print("AUTOSMOOTH FAIL", e)
    ob.data.update()
    print("PART", name, "verts", len(ob.data.vertices), "polys", len(ob.data.polygons), "mats", [m.name for m in ob.data.materials])
    return ob


def render_preview(ob, name):
    scn = bpy.context.scene
    scn.render.engine = "CYCLES"
    scn.cycles.samples = 48
    try:
        scn.cycles.use_denoising = True
    except Exception:
        pass
    scn.render.resolution_x = 1280
    scn.render.resolution_y = 800
    scn.render.resolution_percentage = 100
    scn.render.image_settings.file_format = "PNG"
    scn.view_settings.view_transform = "Filmic"
    world = bpy.data.worlds.new("W")
    scn.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    bg.inputs[0].default_value = (0.010, 0.013, 0.019, 1.0)
    bg.inputs[1].default_value = 1.0

    scn.render.film_transparent = True

    def area(loc, rot, size, energy, color):
        bpy.ops.object.light_add(type="AREA", location=loc, rotation=rot)
        L = bpy.context.active_object
        L.data.size = size
        L.data.energy = energy
        L.data.color = color
        return L

    area((0.55, -0.55, 0.55), (math.radians(55), 0, math.radians(38)), 0.45, 24, (1.0, 0.96, 0.9))
    area((-0.50, -0.45, 0.30), (math.radians(70), 0, math.radians(-48)), 0.55, 9, (0.72, 0.83, 1.0))
    area((0.02, 0.55, 0.48), (math.radians(-58), 0, 0), 0.45, 15, (1.0, 0.85, 0.62))

    cam_data = bpy.data.cameras.new("Cam")
    cam_data.lens = 85
    cam = bpy.data.objects.new("Cam", cam_data)
    bpy.context.collection.objects.link(cam)
    scn.camera = cam

    bb = [ob.matrix_world @ Vector(c) for c in ob.bound_box]
    mn = Vector((min(v.x for v in bb), min(v.y for v in bb), min(v.z for v in bb)))
    mx = Vector((max(v.x for v in bb), max(v.y for v in bb), max(v.z for v in bb)))
    ctr = (mn + mx) * 0.5
    ext = max((mx - mn).x, (mx - mn).z, 0.12)
    dist = ext * 2.15 + 0.10
    cam.location = ctr + Vector((0.02, -dist, ext * 0.23))
    look = ctr - cam.location
    cam.rotation_euler = look.to_track_quat("-Z", "Y").to_euler()

    scn.render.image_settings.color_mode = "RGBA"
    scn.render.filepath = os.path.join(SHOTS, "knife_" + name + ".png")
    bpy.ops.render.render(write_still=True)
    print("RENDER", scn.render.filepath)


def export_fbx(ob, name):
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    out = os.path.join(OUTDIR, name + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=out, use_selection=True, apply_scale_options="FBX_SCALE_UNITS",
        object_types={"MESH"}, use_mesh_modifiers=True, mesh_smooth_type="FACE",
        axis_forward="-Z", axis_up="Y", bake_space_transform=False,
        global_scale=1.0, path_mode="AUTO", embed_textures=False)
    print("EXPORTED", out)


def main():
    for name, fn in KNIVES:
        if ONLY and name != ONLY:
            continue
        reset_scene()
        fn()
        ob = finalize(name)
        export_fbx(ob, name)
        render_preview(ob, name)


main()
print("KNIVES_DONE")
