# Personaje base estilo PS2 (referencia: img/gang.png).
# Se ejecuta dentro de Blender (Blender MCP o Scripting > Run):
#   exec(open(r"E:/gtachiraq/blender/personajes/personaje_base.py", encoding="utf-8").read())
# Construye desde cero: esqueleto de 15 huesos (más 11 auxiliares) con los nombres y medidas de BuildPlayerBody,
# cuerpo por piezas (para ocultar lo que tapa la ropa), trenzas y el conjunto de img/gang.png (camiseta XL blanca de
# pico con ribete oscuro, vaqueros claros lavados, zapatillas blancas; gorra aparte) y texturas pintadas por código.
# Ejes de Blender: Z arriba, el personaje mira a -Y; su izquierda es +X.
import json
import math
import bpy
import bmesh
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

RNG = np.random.default_rng(7)
TEX = 256

# ---------------------------------------------------------------- escena
def clear_scene():
    for ob in list(bpy.data.objects):
        bpy.data.objects.remove(ob, do_unlink=True)
    for coll in (bpy.data.meshes, bpy.data.armatures, bpy.data.materials, bpy.data.images):
        for item in list(coll):
            if item.users == 0:
                coll.remove(item)
    for img in list(bpy.data.images):                   # también las caras sueltas (llevan usuario falso)
        if img.name.startswith("Tex_"):
            bpy.data.images.remove(img)

# ---------------------------------------------------------------- mallas
def loft(name, rings, seg=12, cap_bottom=False, cap_top=False, smooth=True):
    """Malla por anillos horizontales. Cada anillo: (z, cx, cy, rx, ry, p) con p el exponente
    de la superelipse (2 = elipse, más = más cuadrado). UV: u alrededor (frente en u=0.5),
    v de abajo (0) a arriba (1)."""
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    z0, z1 = rings[0][0], rings[-1][0]
    span = (z1 - z0) or 1.0
    rows = []
    for (z, cx, cy, rx, ry, p) in rings:
        row = []
        for j in range(seg):
            t = -math.pi + 2 * math.pi * j / seg
            s, c = math.sin(t), math.cos(t)
            e = 2.0 / p
            x = cx + rx * math.copysign(abs(s) ** e, s)
            y = cy - ry * math.copysign(abs(c) ** e, c)
            row.append(bm.verts.new((x, y, z)))
        rows.append(row)
    for i in range(len(rows) - 1):
        va, vb = (rings[i][0] - z0) / span, (rings[i + 1][0] - z0) / span
        for j in range(seg):
            k = (j + 1) % seg
            f = bm.faces.new((rows[i][j], rows[i][k], rows[i + 1][k], rows[i + 1][j]))
            us = (j / seg, (j + 1) / seg)
            for loop, uvv in zip(f.loops, ((us[0], va), (us[1], va), (us[1], vb), (us[0], vb))):
                loop[uv].uv = uvv
    def cap(row, v, flip):
        f = bm.faces.new(list(reversed(row)) if flip else row)
        for loop in f.loops:
            loop[uv].uv = (0.5, v)
    if cap_bottom:
        cap(rows[0], 0.0, True)
    if cap_top:
        cap(rows[-1], 1.0, False)
    bm.normal_update()
    return finish(name, bm, smooth)

def surface(name, rows, us, vs, closed=True, cap_start=None, cap_end=None, smooth=True):
    """Malla de cuadriláteros a partir de filas de puntos (todas del mismo largo). closed: cada fila se cierra en
    anillo (u da la vuelta, con costura). us: u de cada columna (n + 1 si se cierra); vs: v de cada fila. cap_start /
    cap_end: punto donde se cierra la primera / la última fila en abanico de triángulos (sin n-gonos)."""
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    vrows = [[bm.verts.new(p) for p in row] for row in rows]
    n = len(rows[0])
    cols = n if closed else n - 1
    for i in range(len(rows) - 1):
        for j in range(cols):
            k = (j + 1) % n
            f = bm.faces.new((vrows[i][j], vrows[i][k], vrows[i + 1][k], vrows[i + 1][j]))
            for loop, uvv in zip(f.loops, ((us[j], vs[i]), (us[j + 1], vs[i]), (us[j + 1], vs[i + 1]), (us[j], vs[i + 1]))):
                loop[uv].uv = uvv
    for center, row, v in ((cap_start, vrows[0], vs[0]), (cap_end, vrows[-1], vs[-1])):
        if center is None:
            continue
        c = bm.verts.new(center)
        for j in range(cols):
            k = (j + 1) % n
            f = bm.faces.new((row[j], row[k], c))
            for loop, uvv in zip(f.loops, ((us[j], v), (us[j + 1], v), ((us[j] + us[j + 1]) / 2, v))):
                loop[uv].uv = uvv
    bm.normal_update()
    return finish(name, bm, smooth)

def lerp_table(z, zs, vals):
    return float(np.interp(z, zs, vals))

def g1(a, c, s):
    return math.exp(-((a - c) / s) ** 2)

def front_angles(n, bias=1.35):
    """n ángulos alrededor (−π detrás … 0 delante … π), más juntos por delante, donde hay detalle."""
    out = []
    for j in range(n + 1):
        t = -1 + 2 * j / n
        out.append(math.copysign(abs(t) ** bias, t) * math.pi)
    return out

# Cabeza (fase 1 de la revisión): perfil de una cabeza real a escala de 0.24 m. Por altura: medio ancho W, hasta dónde
# llega por delante F y por detrás B (desde el eje del cuello) y el exponente de la superelipse por delante (más =
# mandíbula más cuadrada).
HEAD_Z = [1.575, 1.590, 1.610, 1.630, 1.650, 1.670, 1.690, 1.710, 1.730, 1.750, 1.770, 1.788, 1.802, 1.812]
HEAD_W = [0.034, 0.062, 0.077, 0.083, 0.085, 0.087, 0.091, 0.092, 0.093, 0.091, 0.086, 0.076, 0.058, 0.030]
HEAD_F = [0.092, 0.102, 0.104, 0.106, 0.109, 0.106, 0.104, 0.100, 0.104, 0.101, 0.094, 0.082, 0.060, 0.030]
HEAD_B = [-0.040, -0.012, 0.030, 0.062, 0.082, 0.092, 0.098, 0.101, 0.103, 0.103, 0.099, 0.089, 0.068, 0.040]
HEAD_P = [2.4, 3.0, 3.1, 2.9, 2.6, 2.4, 2.3, 2.2, 2.2, 2.1, 2.0, 2.0, 2.0, 2.0]
HEAD_ROWS = [1.575, 1.585, 1.597, 1.610, 1.622, 1.634, 1.642, 1.650, 1.657, 1.664, 1.672, 1.681, 1.690, 1.700,
             1.709, 1.718, 1.728, 1.740, 1.753, 1.767, 1.780, 1.791, 1.800, 1.807, 1.812]

def face_relief(x, z):
    """Lo que sale hacia delante (o se hunde) de la cara en (x, z): nariz, cuencas, ceja, labios y barbilla."""
    ax = abs(x)
    nose_d = lerp_table(z, [1.650, 1.657, 1.664, 1.672, 1.686, 1.700, 1.715, 1.728, 1.740],
                        [0.0, 0.011, 0.025, 0.029, 0.024, 0.017, 0.011, 0.005, 0.0])
    nose_w = lerp_table(z, [1.650, 1.660, 1.672, 1.690, 1.740], [0.021, 0.023, 0.019, 0.014, 0.012])
    d = nose_d * math.exp(-(x / nose_w) ** 2)
    d -= 0.009 * g1(ax, 0.034, 0.017) * g1(z, 1.709, 0.010)          # cuencas
    d += 0.006 * g1(ax, 0.040, 0.030) * g1(z, 1.729, 0.007)          # ceja
    d += 0.007 * g1(x, 0.0, 0.026) * g1(z, 1.648, 0.006)             # labio de arriba
    d += 0.005 * g1(x, 0.0, 0.024) * g1(z, 1.635, 0.006)             # labio de abajo
    d -= 0.0015 * g1(x, 0.0, 0.030) * g1(z, 1.642, 0.004)            # comisura
    d += 0.007 * g1(x, 0.0, 0.022) * g1(z, 1.597, 0.010)             # barbilla
    d -= 0.004 * g1(ax, 0.055, 0.015) * g1(z, 1.660, 0.020)          # bajo el pómulo
    return d

def head_point(z, th):
    w = lerp_table(z, HEAD_Z, HEAD_W)
    f = lerp_table(z, HEAD_Z, HEAD_F)
    b = lerp_table(z, HEAD_Z, HEAD_B)
    p = lerp_table(z, HEAD_Z, HEAD_P)
    s, c = math.sin(th), math.cos(th)
    w *= 1.0 + 0.035 * g1(z, 1.695, 0.015) * g1(abs(th), 1.0, 0.35)  # pómulos
    if c >= 0:
        e = 2.0 / p
        x = w * math.copysign(abs(s) ** e, s)
        y = -f * c ** e
        y -= face_relief(x, z) * c ** 0.5
    else:
        x = w * s
        y = b * -c
    return (x, y, z)

def build_head(name):
    ths = front_angles(30)
    rows = [[head_point(z, th) for th in ths[:-1]] for z in HEAD_ROWS]
    us = [(th + math.pi) / (2 * math.pi) for th in ths]
    vs = [(z - HEAD_ROWS[0]) / (HEAD_ROWS[-1] - HEAD_ROWS[0]) for z in HEAD_ROWS]
    bottom = (0.0, -0.045, 1.574)
    top = (0.0, 0.004, 1.814)
    return surface(name, rows, us, vs, cap_start=bottom, cap_end=top)

def build_ear(name, side):
    """Oreja: lámina con el contorno de una oreja (más alta que ancha, inclinada atrás) que sale de la cabeza."""
    n = 10
    outline = []
    for j in range(n):
        a = 2 * math.pi * j / n
        yy, zz = 0.019 * math.cos(a), 0.031 * math.sin(a)
        tilt = math.radians(-14)
        outline.append((yy * math.cos(tilt) - zz * math.sin(tilt), yy * math.sin(tilt) + zz * math.cos(tilt)))
    rows = []
    for off, sc, dy in ((0.080, 0.80, 0.0), (0.094, 1.0, 0.004), (0.104, 0.92, 0.010), (0.108, 0.70, 0.012)):
        rows.append([(side * off, 0.012 + dy + yy * sc, 1.696 + zz * sc) for yy, zz in outline])
    us = [j / n for j in range(n + 1)]
    vs = [0.0, 0.4, 0.8, 1.0]
    return surface(name, rows, us, vs, cap_end=(side * 0.104, 0.020, 1.697))

def tube(name, pts, radii, n=5, cap_end=True):
    """Tubo de n lados a lo largo de una curva (anillos perpendiculares a la curva, sin giros: transporte paralelo).
    UV: u alrededor, v a lo largo."""
    pts = [Vector(p) for p in pts]
    tans = []
    for i in range(len(pts)):
        a, b = pts[max(i - 1, 0)], pts[min(i + 1, len(pts) - 1)]
        tans.append((b - a).normalized())
    ref = Vector((0, 0, 1)) if abs(tans[0].z) < 0.9 else Vector((1, 0, 0))
    nrm = tans[0].cross(ref).normalized()
    rows = []
    for i, (p, t) in enumerate(zip(pts, tans)):
        if i > 0:
            nrm = (nrm - t * nrm.dot(t)).normalized()
        bin_ = t.cross(nrm)
        rows.append([tuple(p + (nrm * math.cos(2 * math.pi * j / n) + bin_ * math.sin(2 * math.pi * j / n)) * radii[i])
                     for j in range(n)])
    us = [j / n for j in range(n + 1)]
    total = sum((pts[i + 1] - pts[i]).length for i in range(len(pts) - 1)) or 1.0
    vs, acc = [0.0], 0.0
    for i in range(len(pts) - 1):
        acc += (pts[i + 1] - pts[i]).length
        vs.append(acc / total)
    return surface(name, rows, us, vs, cap_end=tuple(pts[-1] + tans[-1] * radii[-1] * 0.6) if cap_end else None)

def build_braids(name, head):
    """Trenzas pegadas (cornrows) de verdad: hileras paralelas que nacen en la frente, pasan por encima del cráneo
    pegadas a él (sin calva en la coronilla) y en la nuca caen sueltas hasta los hombros. Cada hilera se apoya en la
    cabeza con un rayo desde el centro del cráneo."""
    from mathutils.bvhtree import BVHTree
    bm = bmesh.new()
    bm.from_mesh(head.data)
    bm.transform(head.matrix_world)
    tree = BVHTree.FromBMesh(bm)
    center = Vector((0.0, 0.0, 1.695))
    rng = np.random.default_rng(11)
    rows = 13
    strands = []
    for k in range(rows):
        a = -1 + 2 * k / (rows - 1)
        lat = a * 1.05
        phi0 = math.radians(34 + 12 * abs(a) ** 2)       # la línea del pelo baja algo en las sienes
        phi1 = math.radians(205 - 60 * abs(a) ** 3)      # las del centro acaban en la nuca; las de los lados, tras la oreja
        pts = []
        n = 11
        for i in range(n):
            phi = phi0 + (phi1 - phi0) * i / (n - 1)
            d = Vector((lat * (0.75 + 0.35 * i / (n - 1)), -math.cos(phi), math.sin(phi))).normalized()
            hit = tree.ray_cast(center, d)[0]
            if hit is None:
                continue
            pts.append(hit + (hit - center).normalized() * 0.006)
        last = pts[-1]
        out = Vector((last.x, max(last.y, 0.0), 0.0))
        out = out.normalized() if out.length > 1e-4 else Vector((0, 1, 0))
        end_z = 1.50 + 0.04 * abs(a) + rng.uniform(-0.02, 0.02)
        for i in range(1, 5):
            t = i / 4
            pts.append(Vector((last.x, last.y, last.z + (end_z - last.z) * t)) + out * ((0.012 + 0.02 * abs(a)) * min(1, t * 2) + 0.006 * math.sin(t * 3)))
        radii = [0.0065] + [0.0085] * (len(pts) - 5) + [0.0085 - 0.0025 * i / 4 for i in range(1, 5)]
        strands.append(tube("Trenza", [tuple(p) for p in pts], radii, n=4))
    bm.free()
    return join(name, strands)

ARM_Z = [0.845, 0.880, 0.940, 1.000, 1.060, 1.100, 1.130, 1.160, 1.220, 1.280, 1.330, 1.370, 1.395]
ARM_R = [0.037, 0.041, 0.049, 0.054, 0.055, 0.051, 0.049, 0.052, 0.058, 0.062, 0.064, 0.058, 0.044]

def arm_point(z, th, side):
    """Brazo colgando (fase 2): sección por altura con bíceps delante, tríceps detrás, deltoides fuera, codo marcado
    detrás y el antebrazo que se aplana hacia la muñeca. th = 0 delante (−Y); fuera es +X en el brazo izquierdo."""
    r = lerp_table(z, ARM_Z, ARM_R)
    s, c = math.sin(th), math.cos(th)
    out = s * side                                     # 1 hacia fuera, −1 hacia el cuerpo
    r += 0.009 * g1(z, 1.235, 0.050) * max(c, 0) ** 2      # bíceps
    r += 0.008 * g1(z, 1.250, 0.060) * max(-c, 0) ** 2     # tríceps
    r += 0.010 * g1(z, 1.345, 0.035) * max(out, 0) ** 1.5  # deltoides
    r += 0.007 * g1(z, 1.125, 0.018) * max(-c, 0) ** 4     # punta del codo
    r += 0.006 * g1(z, 1.040, 0.050) * max(c * 0.7 + out * 0.7, 0) ** 2   # músculo del antebrazo
    flat = lerp_table(z, [0.845, 0.95, 1.05], [0.72, 0.85, 1.0])            # muñeca más estrecha de lado
    cx = ARM_X * side - side * (0.035 * min(1.0, max(0.0, (z - 1.25) / 0.15)) + 0.012 * g1(z, 1.40, 0.02))   # el hombro entra bajo la manga
    return (cx + side * 0.0 + r * flat * s, -r * c, z)

def build_arm(name, side):
    ths = front_angles(14, 1.0)
    zs = [0.845, 0.865, 0.900, 0.950, 1.000, 1.050, 1.090, 1.115, 1.135, 1.165, 1.210, 1.260, 1.310, 1.350, 1.380, 1.395]
    rows = [[arm_point(z, th, side) for th in ths[:-1]] for z in zs]
    us = [(th + math.pi) / (2 * math.pi) for th in ths]
    vs = [(z - zs[0]) / (zs[-1] - zs[0]) for z in zs]
    return surface(name, rows, us, vs, cap_end=(ARM_X * side - side * 0.045, 0.0, 1.40))

def hand_point(z, th, side):
    """Mano colgando con la palma hacia el cuerpo (fase 2): sección de rectángulo redondeado, ancha de delante atrás y
    fina de lado, con los nudillos marcados; los dedos se recogen un poco hacia la palma."""
    t = (0.845 - z) / (0.845 - 0.650)                  # 0 muñeca, 1 punta de los dedos
    half_y = 1.12 * lerp_table(t, [0, 0.15, 0.45, 0.6, 0.85, 1.0], [0.030, 0.040, 0.045, 0.044, 0.038, 0.026])
    half_x = 1.12 * lerp_table(t, [0, 0.2, 0.45, 0.55, 0.8, 1.0], [0.024, 0.020, 0.019, 0.017, 0.013, 0.009])
    half_x += 0.004 * g1(t, 0.50, 0.06)                  # nudillos
    curl = 0.016 * max(t - 0.5, 0) ** 1.5 / 0.35          # los dedos van hacia la palma (hacia el cuerpo)
    s, c = math.sin(th), math.cos(th)
    e = 2.0 / 3.0
    x = half_x * math.copysign(abs(s) ** e, s)
    y = -half_y * math.copysign(abs(c) ** e, c) - 0.004
    # surcos entre los dedos (en el dorso y la palma, de los nudillos a la punta)
    if t > 0.55:
        x *= 1.0 - 0.10 * (0.5 + 0.5 * math.cos(2 * math.pi * 4 * (y / (2 * half_y) + 0.5))) * min(1, (t - 0.55) * 4)
    return (ARM_X * side + x - side * curl, y, z)

def build_hand(name, side):
    ths = front_angles(14, 1.0)
    zs = [0.845, 0.828, 0.805, 0.780, 0.755, 0.745, 0.735, 0.718, 0.700, 0.682, 0.666, 0.655]
    rows = [[hand_point(z, th, side) for th in ths[:-1]] for z in zs]
    rows.reverse()
    zs = list(reversed(zs))
    us = [(th + math.pi) / (2 * math.pi) for th in ths]
    vs = [(z - zs[0]) / (zs[-1] - zs[0]) for z in zs]
    palm = surface(name, rows, us, vs, cap_start=(ARM_X * side - side * 0.016, -0.004, 0.650))
    # Pulgar: sale de la palma por delante y baja hacia delante, algo hacia el cuerpo.
    x0 = ARM_X * side - side * 0.010
    pts = [(x0, -0.030, 0.812), (x0 - side * 0.006, -0.048, 0.790), (x0 - side * 0.010, -0.058, 0.765),
           (x0 - side * 0.012, -0.060, 0.742), (x0 - side * 0.012, -0.057, 0.727)]
    thumb = tube("Pulgar", pts, [0.014, 0.013, 0.012, 0.010, 0.008], n=6)
    return join(name, [palm, thumb])

# Camiseta XL (fase 3): por altura, medio ancho W, delante F y detrás B. Cae recta desde el pecho y los omóplatos; y
# deja sitio a los brazos, que cuelgan a los lados.
TEE_TZ = [0.680, 0.760, 0.860, 1.100, 1.220, 1.320, 1.400, 1.460, 1.500, 1.515]
# 2026-12-15 (guía visual, docs/npcs/guia_visual.md): cae recta desde hombros naturales, sin cintura ni vuelo de
# campana; de frente, casi la misma anchura de la axila al bajo. De lado sigue con pecho y espalda (no es un barril).
TEE_TW = [0.206, 0.206, 0.207, 0.208, 0.214, 0.224, 0.230, 0.182, 0.120, 0.090]
TEE_TF = [0.150, 0.149, 0.146, 0.140, 0.150, 0.152, 0.126, 0.100, 0.085, 0.078]
TEE_TB = [0.142, 0.141, 0.138, 0.128, 0.140, 0.144, 0.124, 0.096, 0.080, 0.074]
TEE_HEM = 0.72   # bajo de la camiseta XL: a la altura de la entrepierna (antes, medio muslo: 0.68)
TEE_ROWS = [0.680, 0.720, 0.770, 0.830, 0.890, 0.950, 1.010, 1.070, 1.130, 1.190, 1.250, 1.300, 1.345, 1.385,
            1.420, 1.450, 1.478, 1.500, 1.515]

def cloth_folds(th, z, z_top, z_bottom, amp_top, amp_bottom, seed):
    """Caídas de la tela: ondas alrededor que crecen hacia abajo (y se tuercen un poco con la altura)."""
    rng = np.random.default_rng(seed)
    t = min(1.0, max(0.0, (z_top - z) / (z_top - z_bottom)))
    amp = amp_top + (amp_bottom - amp_top) * t ** 1.3
    d = 0.0
    for n, a in ((3, 0.5), (5, 0.8), (7, 1.0), (9, 0.6), (12, 0.35)):
        d += a * math.sin(n * th + rng.uniform(0, 6.28) + rng.uniform(-2, 2) * t)
    return amp * d / 2.0

def tee_point(z, th):
    w = lerp_table(z, TEE_TZ, TEE_TW)
    f = lerp_table(z, TEE_TZ, TEE_TF)
    b = lerp_table(z, TEE_TZ, TEE_TB)
    s, c = math.sin(th), math.cos(th)
    e = 2.0 / 2.7
    x = w * math.copysign(abs(s) ** e, s)
    y = -f * math.copysign(abs(c) ** e, c) if c >= 0 else b * abs(c) ** e
    k = 1.0 + cloth_folds(th, z, 1.30, TEE_HEM, 0.006, 0.060, 3) * (1 - 0.6 * abs(s) ** 4)   # menos en los costados
    zz = z + (0.010 * math.sin(3 * th + 1.0) + 0.006 * math.sin(5 * th + 2.0)) * (z <= TEE_HEM + 1e-4)   # bajo ondulado
    return (x * k, y * k + 0.004, zz)

def build_tee(name):
    ths = front_angles(40, 1.15)   # 2026-12-15: 40 columnas, para caber en 9.500 triángulos
    rows_z = [TEE_HEM] + [z for z in TEE_ROWS if z > TEE_HEM + 0.02]
    rows = [[tee_point(z, th) for th in ths[:-1]] for z in rows_z]
    us = [(th + math.pi) / (2 * math.pi) for th in ths]
    vs = [(z - rows_z[0]) / (rows_z[-1] - rows_z[0]) for z in rows_z]
    return surface(name, rows, us, vs)

# 2026-12-15 (guía visual): la manga acaba encima del codo (la articulación está en 1.12) y es menos ancha (antes
# bajaba a 1.03 con radio 0.09 y parecía una tabla). Las cinco últimas filas (hombro) no cambian.
SLEEVE = [  # z, separación del centro, radio (de la boca de la manga al hombro, que entra en el torso)
    (1.150, 0.267, 0.077), (1.172, 0.266, 0.076), (1.200, 0.264, 0.078),
    (1.240, 0.260, 0.083), (1.310, 0.254, 0.087), (1.360, 0.243, 0.082), (1.395, 0.226, 0.068), (1.425, 0.200, 0.048)]
ARM_CUT_Z = 1.20   # el brazo se quita por encima: siempre va dentro de la manga (que baja a 1.15)

def elbow_shape(z, c):
    """Codo de la manga (2026-12-14): punta detrás, pliegue delante y los dos rollos de tela que lo rodean. c = 1 delante."""
    front, back = max(c, 0), max(-c, 0)
    return 1.0 + 0.100 * g1(z, 1.122, 0.024) * back ** 2 - 0.080 * g1(z, 1.120, 0.020) * front ** 1.5 \
        + 0.035 * (g1(z, 1.155, 0.014) + g1(z, 1.085, 0.014)) * front

def build_sleeve(name, side):
    ths = front_angles(16, 1.0)
    rows = []
    for i, (z, off, r) in enumerate(SLEEVE):
        row = []
        for th in ths[:-1]:
            s, c = math.sin(th), math.cos(th)
            fold = cloth_folds(th, z, 1.36, 1.03, 0.004, 0.040, 8 + side)
            rr = r * (1 + fold) * elbow_shape(z, c)
            zz = z + (0.008 * math.sin(2 * th + 0.5) - 0.010 * max(s * side, 0)) * (i == 0)   # boca: más larga fuera
            n = len(SLEEVE)
            drop = (0, 0, 0.4, 0.8, 0.2)[i - (n - 5)] if i >= n - 5 else 0.0
            zz -= 0.030 * max(s * side, 0) * drop         # hombro caído: arriba, el lado de fuera baja
            row.append((side * off + rr * s, -rr * c, zz))
        rows.append(row)
    us = [(th + math.pi) / (2 * math.pi) for th in ths]
    vs = [i / (len(SLEEVE) - 1) * 0.95 for i in range(len(SLEEVE))]   # sin llegar al ribete de la textura
    return surface(name, rows, us, vs)

# Los vaqueros salen de make_pants (vestuario.py), como los demás pantalones.

# Zapatillas (fase 5): bota baja de baloncesto blanca, de suela gruesa y puntera redonda. Todo sale de la huella.
SHOE_YC, SHOE_LF, SHOE_LB = -0.054, 0.162, 0.146   # 2026-12-15: algo más grandes (guía visual)

def shoe_outline(th, side, grow=1.0):
    """Huella del pie (th = 0 puntera, −Y): más ancha en la planta que en el talón y metida por dentro en el arco."""
    s, c = math.sin(th), math.cos(th)
    l = SHOE_LF if c >= 0 else SHOE_LB
    w = 0.054 + 0.012 * max(c, 0) ** 0.7 - 0.002 * max(-c, 0)
    inner = max(-s * side, 0.0)
    w *= 1.0 - 0.13 * inner * g1(c, 0.0, 0.45)       # arco por dentro
    e = 2.0 / (2.4 + 0.5 * max(c, 0))
    x = w * math.copysign(abs(s) ** e, s)
    y = -l * math.copysign(abs(c) ** e, c)
    return (side * 0.1 + x * grow, SHOE_YC + y * grow)

def build_shoe(name, side):
    ths = front_angles(24, 1.2)
    us = [(th + math.pi) / (2 * math.pi) for th in ths]
    # Suela: canto con un poco de vuelo y la parte de abajo más metida.
    sole_rows = []
    for z, g in ((0.000, 0.965), (0.006, 1.000), (0.022, 1.020), (0.036, 1.025), (0.043, 1.005)):
        sole_rows.append([(*shoe_outline(th, side, g), z + 0.006 * max(math.cos(th), 0) ** 3 * (z > 0.03)) for th in ths[:-1]])
    sole = surface("Suela", sole_rows, us, [0.0, 0.15, 0.5, 0.85, 1.0],
                   cap_start=(side * 0.1, SHOE_YC, 0.0), smooth=False)
    # Empeine: curva de Bézier de la huella al borde del tobillo; delante sube despacio (puntera baja y redonda),
    # detrás y a los lados sube recto.
    rows = []
    ts = [0.0, 0.08, 0.2, 0.35, 0.5, 0.65, 0.8, 0.92, 1.0]
    for t in ts:
        row = []
        for th in ths[:-1]:
            s, c = math.sin(th), math.cos(th)
            x0, y0 = shoe_outline(th, side, 0.995)
            z0 = 0.040 + 0.006 * max(c, 0) ** 3
            cx = side * 0.1 + 0.046 * s                               # boca alrededor del tobillo
            cy = 0.000 - 0.060 * max(c, 0) + 0.050 * min(c, 0)
            cz = 0.132 + 0.010 * max(-c, 0) - 0.012 * max(c, 0)     # más alta detrás (el talón)
            front = max(c, 0) ** 2
            px = x0 * 0.92 + cx * 0.08
            py = y0 * (0.92 - 0.27 * front) + cy * (0.08 + 0.27 * front)
            pz = cz * (1 - front) + 0.112 * front                      # altura de la puntera
            a, b, d = (1 - t) ** 2, 2 * t * (1 - t), t ** 2
            row.append((a * x0 + b * px + d * cx, a * y0 + b * py + d * cy, a * z0 + b * pz + d * cz))
        rows.append(row)
    upper = surface("Zapatilla", rows, us, ts)
    return sole, upper

def box(name, center, half, bevel=0.0, smooth=False):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co = Vector((center[0] + v.co.x * 2 * half[0], center[1] + v.co.y * 2 * half[1], center[2] + v.co.z * 2 * half[2]))
    if bevel > 0:
        bmesh.ops.bevel(bm, geom=bm.edges[:] + bm.verts[:], offset=bevel, segments=2, affect='EDGES')
    uv = bm.loops.layers.uv.new("UVMap")
    lo = Vector(center) - Vector(half)
    for f in bm.faces:
        n = f.normal
        for loop in f.loops:
            co = loop.vert.co - lo
            if abs(n.z) > 0.6:
                loop[uv].uv = (co.x / (2 * half[0]), co.y / (2 * half[1]))
            elif abs(n.x) > 0.6:
                loop[uv].uv = (co.y / (2 * half[1]), co.z / (2 * half[2]))
            else:
                loop[uv].uv = (co.x / (2 * half[0]), co.z / (2 * half[2]))
    return finish(name, bm, smooth)

def poly(name, verts, faces):
    bm = bmesh.new()
    vs = [bm.verts.new(v) for v in verts]
    uv = bm.loops.layers.uv.new("UVMap")
    for f in faces:
        face = bm.faces.new([vs[i] for i in f])
        for loop in face.loops:
            loop[uv].uv = (0.5, 0.5)
    return finish(name, bm, False)

def finish(name, bm, smooth):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = smooth
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob

def join(name, obs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    bpy.ops.object.join()
    obs[0].name = name
    obs[0].data.name = name
    return obs[0]

# ---------------------------------------------------------------- texturas (sRGB, v=0 abajo)
def grid():
    v, u = np.mgrid[0:TEX, 0:TEX] / (TEX - 1.0)
    return u, v

def noise(scale=1.0):
    return RNG.normal(0.0, scale, (TEX, TEX))

def blur_noise(cells, amp):
    small = RNG.normal(0.0, 1.0, (cells, cells))
    rep = np.kron(small, np.ones((TEX // cells, TEX // cells)))
    k = TEX // cells
    out = rep.copy()
    for _ in range(2):
        out = (np.roll(out, k // 2, 0) + np.roll(out, -k // 2, 0) + np.roll(out, k // 2, 1) + np.roll(out, -k // 2, 1) + out) / 5
    return out * amp

def gauss(u, v, cu, cv, su, sv):
    du = np.minimum(abs(u - cu), 1 - abs(u - cu))
    return np.exp(-(du / su) ** 2 - ((v - cv) / sv) ** 2)

def to_image(name, rgb):
    rgb = np.clip(rgb, 0, 1)
    img = bpy.data.images.new(name, TEX, TEX, alpha=False)
    rgba = np.concatenate([rgb, np.ones((TEX, TEX, 1))], axis=2)
    img.pixels.foreach_set(rgba.astype(np.float32).ravel())
    img.pack()
    return img

def paint(base, shade):
    return np.asarray(base)[None, None, :] * shade[..., None]

SKIN = np.array((0.48, 0.32, 0.22))
HAIR = np.array((0.045, 0.035, 0.03))
HEAD_Z0, HEAD_Z1 = 1.575, 1.812
TEE_Z0, TEE_Z1 = 0.68, 1.515

def hv(z):
    return (z - HEAD_Z0) / (HEAD_Z1 - HEAD_Z0)

def tex_tee():
    """Camiseta blanca de la referencia: caídas verticales con cresta clara y surco gris, sombra horneada bajo el pecho
    y en los costados, arrugas en la cintura, dobladillo y ribete oscuro del cuello de pico (arriba del todo)."""
    u, v = grid()
    folds = np.zeros_like(u)
    for _ in range(12):
        n = RNG.integers(6, 16)
        folds += RNG.uniform(0.3, 1.0) * np.sin(2 * np.pi * n * u + RNG.uniform(0, 6.28) + RNG.uniform(-3, 3) * v)
    folds *= (1.3 - v) * 0.35
    crest = np.tanh(folds * 2.0)
    shade = 1.0 + 0.03 * np.clip(crest, 0, 1) - 0.05 * np.clip(-crest, 0, 1) ** 1.6   # la caída ya la da la malla
    # arrugas horizontales donde se recoge en la cintura (v ~0.3)
    waist = np.sin(v * 70 + 3 * np.sin(u * 2 * np.pi * 4)) * gauss(u, v, 0.5, 0.33, 0.6, 0.08)
    shade -= 0.035 * np.clip(waist, 0, 1)
    # pliegues en diagonal bajo las axilas (lados: u=0.25 y 0.75)
    diag = np.sin((u * 46) + v * 34)
    sides = gauss(u, v, 0.25, 0.78, 0.06, 0.1) + gauss(u, v, 0.75, 0.78, 0.06, 0.1)
    shade -= 0.07 * sides * (diag > 0.3)
    # sombra horneada: costados, espalda, bajo el pecho, y luz arriba en el pecho
    shade -= 0.12 * (gauss(u, v, 0.25, 0.45, 0.07, 0.6) + gauss(u, v, 0.75, 0.45, 0.07, 0.6))
    shade -= 0.08 * gauss(u, v, 0.0, 0.5, 0.14, 0.7)
    shade -= 0.07 * gauss(u, v, 0.5, 0.62, 0.2, 0.05)
    shade += 0.05 * gauss(u, v, 0.5, 0.82, 0.12, 0.08)
    shade -= 0.10 * np.clip(0.05 - v, 0, 1) / 0.05          # dobladillo
    shade -= 0.06 * ((v > 0.055) & (v < 0.063))              # pespunte
    shade += noise(0.012)
    rgb = paint((0.90, 0.90, 0.88), shade)
    trim = v > 0.982                                          # ribete del cuello
    rgb[trim] = np.array((0.16, 0.10, 0.10))
    rgb[(v > 0.975) & (v <= 0.982)] *= 0.8
    return to_image("Tex_CamisetaXL", rgb)

def tex_denim():
    """Vaquero lavado a la piedra: azul claro con desgaste blanco en muslos y rodillas, bigotes en la ingle, costuras,
    arrugas detrás de la rodilla y el bajo amontonado."""
    u, v = grid()
    base = np.array((0.50, 0.60, 0.74))
    shade = 1.0 + blur_noise(32, 0.06) + noise(0.04)
    shade += 0.03 * np.sin(u * TEX * np.pi * 0.5 + v * 40)    # hebra en diagonal
    shade += 0.28 * gauss(u, v, 0.5, 0.66, 0.10, 0.16)        # muslo
    shade += 0.20 * gauss(u, v, 0.5, 0.42, 0.07, 0.05)        # rodilla
    shade += 0.10 * gauss(u, v, 0.0, 0.70, 0.10, 0.12)        # culo
    # bigotes: rayas claras cortas en la ingle, por dentro y por delante
    for k in range(5):
        cv = 0.90 - k * 0.022
        for cu in (0.40, 0.60):
            shade += 0.22 * gauss(u, v, cu + (k - 2) * 0.01, cv, 0.05, 0.004)
    shade -= 0.14 * gauss(u, v, 0.0, 0.44, 0.09, 0.04) * (np.sin(v * 170) > 0)   # corva
    stack = np.sin(v * 95 + 2.5 * np.sin(u * 2 * np.pi * 3)) * np.clip(0.22 - v, 0, 1) / 0.22
    shade += 0.09 * np.tanh(stack * 2)                        # el amontonado ya lo da la malla
    seam = np.minimum(abs(u - 0.25), abs(u - 0.75))
    shade -= 0.22 * (seam < 0.006)
    shade += 0.12 * ((seam > 0.008) & (seam < 0.012))
    shade -= 0.08 * (gauss(u, v, 0.25, 0.5, 0.05, 0.8) + gauss(u, v, 0.75, 0.5, 0.05, 0.8))
    shade -= 0.12 * np.clip(0.03 - v, 0, 1) / 0.03
    return to_image("Tex_VaqueroBaggy", paint(base, shade))

def tex_skin(name):
    u, v = grid()
    shade = 1.0 + blur_noise(8, 0.03) + noise(0.01)
    shade -= 0.10 * gauss(u, v, 0.0, 0.5, 0.18, 1.0)          # la parte de atrás, a la sombra
    return to_image(name, paint(SKIN, shade))

def tex_face():
    """Cara pintada como las de la referencia (foto de poca resolución): luz en la frente y los pómulos, cuencas
    oscuras, ojos pequeños, cejas gruesas, surcos de la nariz, labios gruesos, bigote fino y perilla; trenzas pegadas
    (cornrows) de delante atrás por encima de la línea del pelo."""
    u, v = grid()
    shade = 1.0 + blur_noise(16, 0.03) + noise(0.008)
    side = np.minimum(abs(u - 0.5), 1 - abs(u - 0.5)) / 0.5   # 0 frente, 1 nuca
    shade -= 0.14 * np.clip(side - 0.25, 0, 1)                 # luz de frente
    shade += 0.10 * gauss(u, v, 0.5, hv(1.765), 0.07, 0.03)    # frente
    for s in (-1, 1):
        shade += 0.08 * gauss(u, v, 0.5 + s * 0.075, hv(1.682), 0.03, 0.02)   # pómulos
    shade -= 0.18 * np.clip((hv(1.615) - v) / 0.12, 0, 1)      # bajo la mandíbula
    rgb = paint(SKIN, shade)

    def put(mask, color, a=1.0):
        m = np.clip(mask, 0, 1)[..., None] * a
        rgb[:] = rgb * (1 - m) + np.asarray(color)[None, None, :] * m

    for s in (-1, 1):
        put(gauss(u, v, 0.5 + s * 0.060, hv(1.709), 0.032, 0.018), SKIN * 0.62, 0.6)    # cuencas
        cu, cv = 0.5 + s * 0.060, hv(1.709)
        put(((u - cu) / 0.020) ** 2 + ((v - cv) / 0.0075) ** 2 < 1, (0.74, 0.66, 0.58))
        put(((u - cu) / 0.0085) ** 2 + ((v - cv) / 0.0085) ** 2 < 1, (0.10, 0.06, 0.04))
        put((abs(u - cu) < 0.022) & (v > cv + 0.004) & (v < cv + 0.012), (0.08, 0.05, 0.04))
        tilt = (u - cu) * s
        put((abs(u - cu) < 0.032) & (abs(v - (cv + 0.088 - 0.25 * tilt)) < 0.011), HAIR, 0.95)  # cejas
        # surcos de la nariz a la boca
        t = np.clip((v - hv(1.628)) / (hv(1.668) - hv(1.628)), 0, 1)
        put((abs(u - (0.5 + s * (0.052 - 0.025 * t))) < 0.006) & (v > hv(1.628)) & (v < hv(1.668)), SKIN * 0.72, 0.4)
    put(gauss(u, v, 0.5, hv(1.72), 0.012, 0.05), SKIN * 1.18, 0.5)   # caballete de la nariz con luz
    put(gauss(u, v, 0.5, hv(1.656), 0.03, 0.010), SKIN * 0.55, 0.7)  # sombra bajo la nariz
    # labios gruesos
    put(gauss(u, v, 0.5, hv(1.647), 0.030, 0.010), (0.30, 0.17, 0.13), 0.75)
    put(gauss(u, v, 0.5, hv(1.636), 0.026, 0.010), (0.40, 0.24, 0.18), 0.6)
    put((abs(u - 0.5) < 0.032) & (abs(v - hv(1.642)) < 0.0025), (0.12, 0.06, 0.05), 0.9)
    # bigote fino y perilla
    put(gauss(u, v, 0.5, hv(1.654), 0.035, 0.005), HAIR, 0.45)
    put(gauss(u, v, 0.5, hv(1.600), 0.028, 0.018), HAIR, 0.85)
    put(((abs(u - 0.5) < 0.2) & (v < hv(1.64))) * np.clip(0.3 + blur_noise(32, 0.1), 0, 1), HAIR, 0.4)
    # pelo: trenzas pegadas, de la frente a la nuca (u constante), separadas por rayas de piel
    hair_z = 1.768 - 0.115 * side ** 1.4
    hair = v > hv(hair_z)
    rows = np.abs(((u * 28) % 1.0) - 0.5) * 2                  # 0 en el centro de cada trenza, 1 en la raya
    braid = 0.75 + 0.25 * np.abs(np.sin(v * 2 * np.pi * 26 + (u * 28 % 1.0) * 3))
    hair_rgb = HAIR[None, None, :] * (0.8 + 0.9 * (1 - rows) * braid)[..., None]
    part = rows > 0.82
    hair_rgb[part] = SKIN * 0.55
    rgb[hair] = hair_rgb[hair]
    return to_image("Tex_Cara", rgb)

def tex_braids():
    """Trenza suelta: cordón oscuro con los cruces en V que se ven de cerca."""
    u, v = grid()
    chevron = np.abs(np.sin(2 * np.pi * (v * 22 + np.abs(((u * 4) % 1.0) - 0.5))))
    shade = 0.75 + 0.9 * chevron ** 3 + noise(0.05)
    return to_image("Tex_Trenzas", paint(HAIR * 1.4, shade))

def tex_flat(name, color, n=0.02):
    shade = 1.0 + noise(n) + blur_noise(8, 0.03)
    return to_image(name, paint(color, shade))

def tex_sneaker():
    u, v = grid()
    shade = 1.0 + noise(0.015)
    shade -= 0.10 * ((np.sin(u * 2 * np.pi * 14) > 0.92) | (np.sin(v * 2 * np.pi * 10) > 0.95))  # pespuntes
    shade -= 0.14 * np.clip(0.2 - v, 0, 1) / 0.2
    shade -= 0.06 * (np.sin(u * 2 * np.pi * 30) * np.sin(v * 2 * np.pi * 30) > 0.8)   # perforaciones
    return to_image("Tex_Zapatilla", paint((0.93, 0.93, 0.92), shade))

def material(name, img):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nodes = m.node_tree.nodes
    bsdf = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Roughness"].default_value = 1.0
    for key in ("Specular IOR Level", "Specular"):
        if key in bsdf.inputs:
            bsdf.inputs[key].default_value = 0.0
    t = nodes.new("ShaderNodeTexImage")
    t.image = img
    m.node_tree.links.new(t.outputs["Color"], bsdf.inputs["Base Color"])
    return m

def give(ob, mat):
    ob.data.materials.clear()
    ob.data.materials.append(mat)

# ---------------------------------------------------------------- esqueleto
TOE_Y = -0.115   # por dónde dobla el pie (la bola del pie)
BONES = [  # nombre, cabeza, cola, padre (mismas posiciones que BuildPlayerBody/AnimationBaker)
    ("Cuerpo", (0, 0, 0.92), (0, 0, 0.97), None),
    # Pecho, cuello y clavículas (2026-12-16, «más partes dentro del cuerpo»): mismas cifras que SkeletonLayout.cs.
    ("Columna", (0, 0, 0.97), (0, 0, 1.22), "Cuerpo"),
    ("Pecho", (0, 0, 1.22), (0, 0, 1.47), "Columna"),
    ("Cuello", (0, 0, 1.47), (0, 0, 1.58), "Pecho"),
    ("Craneo", (0, 0, 1.58), (0, 0, 1.80), "Cuello"),
    ("Cintura", (0, 0, 0.97), (0, -0.08, 0.97), "Cuerpo"),   # auxiliar: la mitad de lo que gira la columna
]
for s, x in (("Izq", 1), ("Der", -1)):
    BONES += [
        ("Cadera" + s, (0.1 * x, 0, 0.90), (0.1 * x, 0, 0.46), "Cuerpo"),
        ("Rodilla" + s, (0.1 * x, 0, 0.46), (0.1 * x, 0, 0.06), "Cadera" + s),
        ("Tobillo" + s, (0.1 * x, 0, 0.06), (0.1 * x, -0.12, 0.03), "Rodilla" + s),
        # Auxiliares (2026-12-14): no están en los clips, los mueve el juego (BodyHelpers). Rótula, codillo y hombrera giran
        # la mitad que su articulación y el giro del brazo, la mitad de lo que se retuerce la muñeca. Rótula: gira la mitad que la
        # rodilla, para que doble sin aplastarse. Punta: los dedos, que se quedan en el suelo al levantar el talón.
        ("Rotula" + s, (0.1 * x, 0, 0.46), (0.1 * x, -0.08, 0.46), "Cadera" + s),
        ("Punta" + s, (0.1 * x, TOE_Y, 0.02), (0.1 * x, TOE_Y - 0.08, 0.02), "Tobillo" + s),
        ("Clavicula" + s, (0.04 * x, 0, 1.40), (0.235 * x, 0, 1.42), "Pecho"),
        ("Hombrera" + s, (0.235 * x, 0, 1.42), (0.235 * x, -0.08, 1.42), "Clavicula" + s),
        ("Hombro" + s, (0.235 * x, 0, 1.42), (0.235 * x, 0, 1.12), "Clavicula" + s),
        ("Codo" + s, (0.235 * x, 0, 1.12), (0.235 * x, 0, 0.82), "Hombro" + s),
        ("Mano" + s, (0.235 * x, 0, 0.82), (0.235 * x, 0, 0.66), "Codo" + s),
        ("Codillo" + s, (0.235 * x, 0, 1.12), (0.235 * x, -0.08, 1.12), "Hombro" + s),
        ("GiroBrazo" + s, (0.235 * x, 0, 0.97), (0.235 * x, -0.08, 0.97), "Codo" + s),
    ]

def build_armature():
    arm = bpy.data.armatures.new("Esqueleto")
    ob = bpy.data.objects.new("Esqueleto", arm)
    bpy.context.scene.collection.objects.link(ob)
    ob.show_in_front = True
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.mode_set(mode='EDIT')
    for name, h, t, parent in BONES:
        b = arm.edit_bones.new(name)
        b.head, b.tail = h, t
        b.roll = 0
        if parent:
            b.parent = arm.edit_bones[parent]
            b.use_connect = False
    bpy.ops.object.mode_set(mode='OBJECT')
    return ob

def seg_dist(p, a, b):
    ab = b - a
    t = max(0.0, min(1.0, (p - a).dot(ab) / ab.length_squared))
    return (p - (a + ab * t)).length

def skin(ob, arm, allowed, bias=None, top=2, power=4, side=None, skirt=None):
    """Pesos por distancia a los huesos permitidos (los más cercanos, mezclados). side ("Izq"/"Der"): la pieza es
    de ese lado y no toma huesos del otro (si no, el interior de una pernera tira de la otra pierna). skirt=(z0, z1,
    máx): por debajo de z0 la prenda pasa a seguir al muslo de su lado (a medias en el centro), hasta máx en z1."""
    bias = bias or {}
    other = {"Izq": "Der", "Der": "Izq"}.get(side)
    allowed = [n for n in allowed if not (other and n.endswith(other))]
    segs = {n: (Vector(h), Vector(t)) for n, h, t, _ in BONES if n in allowed}
    names = set(segs) | ({"CaderaIzq", "CaderaDer"} if skirt else set())
    groups = {n: ob.vertex_groups.get(n) or ob.vertex_groups.new(name=n) for n in names}
    for v in ob.data.vertices:
        ds = sorted(((seg_dist(v.co, *segs[n]) / bias.get(n, 1.0), n) for n in segs))[:top]
        ws = {n: 1.0 / (d + 0.01) ** power for d, n in ds}
        total = sum(ws.values())
        ws = {n: w / total for n, w in ws.items()}
        if skirt:
            z0, z1, most = skirt
            f = most * min(1.0, max(0.0, (z0 - v.co.z) / (z0 - z1)))
            if f > 0:
                ws = {n: w * (1 - f) for n, w in ws.items()}
                left = min(1.0, max(0.0, 0.5 + v.co.x / 0.08))  # Izq es +X; mezcla en ±4 cm del centro
                ws["CaderaIzq"] = ws.get("CaderaIzq", 0) + f * left
                ws["CaderaDer"] = ws.get("CaderaDer", 0) + f * (1 - left)
        for n, w in ws.items():
            if w > 0:
                groups[n].add([v.index], w, 'REPLACE')
    if not ob.modifiers.get("Esqueleto"):
        mod = ob.modifiers.new("Esqueleto", 'ARMATURE')
        mod.object = arm
    ob.parent = arm

def cut_hidden(ob, keep):
    """Quita la malla que siempre tapa la ropa (como en PS2): no gasta triángulos ni puede asomar al animar."""
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not keep(v.co)], context='VERTS')
    bm.to_mesh(ob.data)
    bm.free()

def vertex_weights(ob):
    names = {g.index: g.name for g in ob.vertex_groups}
    return [{names[g.group]: g.weight for g in v.groups if g.weight > 0} for v in ob.data.vertices]

def set_weights(ob, weights, top=4):
    """Escribe los pesos (los top más grandes, normalizados: el juego lleva 4 por vértice)."""
    for g in list(ob.vertex_groups):
        ob.vertex_groups.remove(g)
    groups = {}
    for i, ws in enumerate(weights):
        ws = dict(sorted(ws.items(), key=lambda kv: -kv[1])[:top])
        total = sum(ws.values()) or 1.0
        for n, w in ws.items():
            if w / total < 0.01:
                continue
            g = groups.get(n) or groups.setdefault(n, ob.vertex_groups.new(name=n))
            g.add([i], w / total, 'REPLACE')

def mix(a, b, f):
    out = {n: w * (1 - f) for n, w in a.items()}
    for n, w in b.items():
        out[n] = out.get(n, 0.0) + w * f
    return out

def transfer_weights(dst, src, amount, k=8):
    """Integración con la animación: cada vértice de la prenda toma (en la proporción amount(co)) los pesos medios de
    los vértices más cercanos de lo que tiene debajo, así que se mueve con ello y no lo atraviesa al doblar."""
    from mathutils.kdtree import KDTree
    sw = vertex_weights(src)
    tree = KDTree(len(src.data.vertices))
    for v in src.data.vertices:
        tree.insert(src.matrix_world @ v.co, v.index)
    tree.balance()
    dw = vertex_weights(dst)
    out = []
    for v, own in zip(dst.data.vertices, dw):
        co = dst.matrix_world @ v.co
        f = amount(co)
        if f <= 0:
            out.append(own)
            continue
        near = {}
        hits = tree.find_n(co, k)
        dmin = hits[0][2]
        for _, idx, d in hits:
            w = 1.0 / (d - dmin + 0.01) ** 2
            for n, x in sw[idx].items():
                near[n] = near.get(n, 0.0) + x * w
        total = sum(near.values())
        out.append(mix(own, {n: x / total for n, x in near.items()}, f))
    set_weights(dst, out)

def blend_weights(ob, extra):
    """extra(co) → {hueso: parte}: lo suma a los pesos del vértice (quitándoselo a los que tenía)."""
    out = []
    for v, own in zip(ob.data.vertices, vertex_weights(ob)):
        add = extra(ob.matrix_world @ v.co)
        f = sum(add.values())
        out.append(mix(own, {n: w / f for n, w in add.items()}, f) if f > 0 else own)
    set_weights(ob, out)

KNEE_Z, KNEE_BAND = 0.46, 0.065

def smooth01(x):
    x = min(1.0, max(0.0, x))
    return x * x * (3 - 2 * x)

def skin_leg(ob, arm, hem_follow=0.0):
    """Pesos de una pierna o pernera (2026-12-14): arriba, pelvis y muslo por distancia; la rodilla dobla en ±6,5 cm con la
    rótula en medio, y de ahí al bajo todo es espinilla. hem_follow: cuánto sigue al pie el bajo, que
    descansa en el calzado (si fuera solo con la espinilla, el zapato lo atravesaría al doblar el tobillo)."""
    s = ob.name[-3:]
    skin(ob, arm, ["Cuerpo", "Cadera" + s], {"Cuerpo": 0.6}, side=s, power=2.5)
    out = []
    for v, own in zip(ob.data.vertices, vertex_weights(ob)):
        t = (v.co.z - KNEE_Z) / KNEE_BAND
        if t >= 1:
            out.append(own)
        elif t >= 0:
            out.append(mix({"Rotula" + s: 1.0}, own, smooth01(t)))
        else:
            ws = mix({"Rotula" + s: 1.0}, {"Rodilla" + s: 1.0}, smooth01(-t))
            f = hem_follow * smooth01((0.25 - v.co.z) / 0.12)
            out.append(mix(ws, {"Tobillo" + s: 1.0}, f) if f > 0 else ws)
    set_weights(ob, out)

ELBOW_Z, ELBOW_BAND = 1.12, 0.055

def skin_arm(ob, arm, wrist):
    """Pesos de un brazo o una manga (2026-12-14): el codo dobla en ±5,5 cm con el codillo en medio; hacia la muñeca va
    entrando el antebrazo (se retuerce con la mano) y en el borde, la mano en la proporción wrist."""
    skin(ob, arm, side_names("Hombro"), top=1)           # grupos, modificador y padre
    out = []
    for v in ob.data.vertices:
        s, z = ("Izq" if v.co.x > 0 else "Der"), v.co.z
        t = (z - ELBOW_Z) / ELBOW_BAND
        mid = {"Codillo" + s: 1.0}
        if t >= 0:
            upper = mix({"Hombro" + s: 1.0}, {"Hombrera" + s: 1.0}, 0.75 * smooth01((z - 1.24) / 0.13))   # deltoides
            out.append(mix(mid, upper, smooth01(t)))
            continue
        ws = mix(mid, {"Codo" + s: 1.0}, smooth01(-t))
        ws = mix(ws, {"GiroBrazo" + s: 1.0}, smooth01((1.04 - z) / 0.13))
        out.append(mix(ws, {"Mano" + s: 1.0}, wrist * smooth01((0.885 - z) / 0.04)))
    set_weights(ob, out)

def skin_torso(ob, arm):
    """Pesos del tronco de una prenda: de la pelvis a la columna pasando por la cintura, repartido en 26 cm para que al
    girar o doblarse no se pellizque en un punto; de la columna al pecho, en 24 cm (2026-12-16); el cuello de la prenda,
    con el cuello; lo alto de los hombros, con la clavícula, y el hombro, con la hombrera."""
    skin(ob, arm, ["Columna"], top=1)
    out = []
    for v in ob.data.vertices:
        z, x = v.co.z, v.co.x
        s = "Izq" if x > 0 else "Der"
        ws = mix({"Cuerpo": 1.0}, {"Cintura": 1.0}, smooth01((z - 0.90) / 0.11))
        ws = mix(ws, {"Columna": 1.0}, smooth01((z - 1.01) / 0.15))
        ws = mix(ws, {"Pecho": 1.0}, smooth01((z - 1.10) / 0.24))
        ws = mix(ws, {"Cuello": 1.0}, 0.7 * smooth01((z - 1.46) / 0.08) * smooth01((0.11 - abs(x)) / 0.04))
        c = 0.6 * smooth01((abs(x) - 0.06) / 0.08) * smooth01((z - 1.30) / 0.10)
        if c > 0:
            ws = mix(ws, {"Clavicula" + s: 1.0}, c)
        f = 0.85 * smooth01((abs(x) - 0.12) / 0.09) * smooth01((z - 1.20) / 0.13)
        out.append(mix(ws, {"Hombrera" + s: 1.0}, f) if f > 0 else ws)
    set_weights(ob, out)

def skin_foot(ob, arm):
    """El pie: rígido con el tobillo y, de la bola hacia delante, con la punta."""
    skin(ob, arm, side_names("Tobillo"), top=1)
    blend_weights(ob, lambda co: {("PuntaIzq" if co.x > 0 else "PuntaDer"): smooth01((TOE_Y + 0.025 - co.y) / 0.05)})

def clamp01(x):
    return min(1.0, max(0.0, x))

def side_names(base):
    return [base + "Izq", base + "Der"]

# ---------------------------------------------------------------- cuerpo
ARM_X = 0.262   # el brazo cuelga algo por fuera de la articulación (0.235), para no meterse en la camiseta ancha

def build_body(arm, m_skin, m_face, m_braids):
    torso = loft("Cuerpo_Torso", [
        (0.86, 0, 0.000, 0.150, 0.100, 2.4), (0.95, 0, 0, 0.155, 0.105, 2.4), (1.05, 0, 0, 0.145, 0.100, 2.4),
        (1.18, 0, -0.005, 0.160, 0.110, 2.4), (1.30, 0, -0.010, 0.180, 0.120, 2.4), (1.40, 0, 0, 0.195, 0.115, 2.6),
        (1.46, 0, 0, 0.160, 0.095, 2.4), (1.50, 0, 0, 0.075, 0.070, 2)], seg=16, cap_bottom=True, cap_top=True)
    cut_hidden(torso, lambda co: co.z > 1.22 and abs(co.x) < 0.13)   # solo se ve por el pico del cuello
    give(torso, m_skin); skin(torso, arm, ["Cuerpo", "Columna", "Pecho"] + side_names("Cadera"), {"Columna": 1.3})

    neck = loft("Cuerpo_Cuello", [(1.45, 0, 0.008, 0.074, 0.070, 2), (1.53, 0, 0.008, 0.069, 0.066, 2), (1.62, 0, 0.004, 0.064, 0.062, 2)], seg=12)
    give(neck, m_skin); skin(neck, arm, ["Pecho", "Cuello", "Craneo"])

    # Cabeza esculpida por funciones (fase 1 de la revisión): cráneo, mandíbula, pómulos, cuencas, ceja, nariz, labios
    # y barbilla salen de la misma malla; las orejas son una lámina con forma. La cara va pintada en Tex_Cara.
    head = build_head("Cuerpo_Cabeza")
    ears = [build_ear("Oreja", sd) for sd in (-1, 1)]
    for o in ears:
        give(o, m_skin)
    give(head, m_face)
    head = join("Cuerpo_Cabeza", [head] + ears)
    skin(head, arm, ["Craneo"], top=1)

    # Peinados (peinados.py): trenzas a la vista; rastas, degradado y twists ocultos (el juego elige).
    hair = build_hairstyles(arm, head)

    # Brazos y manos esculpidos (fase 2 de la revisión).
    arms = [build_arm("Brazo", x) for x in (1, -1)]
    hands = [build_hand_v2("Mano", x) for x in (1, -1)]   # con dedos y posturas (manos.py)
    for o in arms + hands:
        give(o, m_skin)
    arms = join("Cuerpo_Brazos", arms)
    cut_hidden(arms, lambda co: co.z < ARM_CUT_Z)     # lo de arriba va siempre dentro de la manga
    skin_arm(arms, arm, 0.7)
    # el hombro se reparte con la clavícula, como un deltoides (si no, se parte al levantar el brazo)
    blend_weights(arms, lambda co: {("ClaviculaIzq" if co.x > 0 else "ClaviculaDer"): 0.45 * clamp01((co.z - 1.33) / 0.08)})
    hands = join("Cuerpo_Manos", hands)
    skin(hands, arm, side_names("Mano"), top=1)
    hands["hand_sockets"] = json.dumps(HAND_SOCKETS)     # dónde va el mango en cada mano (lo exporta exportar_unity.py)

    legs = []
    for x in (1, -1):
        cx = 0.1 * x
        legs.append(loft("Pierna" + ("Izq" if x > 0 else "Der"), [
            (0.07, cx, 0, 0.035, 0.040, 2), (0.12, cx, 0, 0.036, 0.040, 2), (0.30, cx, 0, 0.050, 0.055, 2), (0.46, cx, 0, 0.054, 0.058, 2),
            (0.50, cx, 0, 0.056, 0.060, 2), (0.70, cx, 0, 0.075, 0.078, 2), (0.85, cx, 0, 0.088, 0.090, 2), (0.95, cx * 0.8, 0, 0.090, 0.090, 2)], seg=10))
    for o in legs:
        give(o, m_skin)
        skin_leg(o, arm)
    legs = join("Cuerpo_Piernas", legs)

    feet = [box("Pie", (0.1 * x, -0.04, 0.04), (0.045, 0.11, 0.04), bevel=0.015, smooth=True) for x in (1, -1)]
    for o in feet:
        give(o, m_skin)
    feet = join("Cuerpo_Pies", feet)
    skin_foot(feet, arm)
    return [torso, neck, head, arms, hands, legs, feet] + hair

# ---------------------------------------------------------------- ropa: el conjunto de la referencia
def v_neck(ob, depth=0.115, half_width=0.075, z0=1.34):
    """Cuello de pico: baja el borde de arriba por delante comprimiendo cada columna de anillos (sin pliegues)."""
    top = max(v.co.z for v in ob.data.vertices)
    for v in ob.data.vertices:
        if v.co.y >= 0 or v.co.z <= z0:
            continue
        d = depth * max(0.0, 1.0 - abs(v.co.x) / half_width)
        if d > 0:
            v.co.z = z0 + (v.co.z - z0) * (top - d - z0) / (top - z0)

def build_outfit(arm, mats):
    tee = build_tee("Ropa_Tee")
    v_neck(tee)
    sleeves = [build_sleeve("Manga", x) for x in (1, -1)]
    for o in [tee] + sleeves:
        give(o, mats["tee"])
    sleeves = join("Ropa_Tee_Mangas", sleeves)
    skin_torso(tee, arm)
    skin_arm(sleeves, arm, 0.0)

    jeans = make_pants(arm, "Ropa_Jeans", mats["denim"], pants_table(0.116, 0.101, 0.112), {"stack": 0.050})

    # Integración con las animaciones: la tela sigue a lo que tiene debajo. El faldón de la camiseta toma los pesos de
    # los vaqueros (sube con el muslo al correr o agacharse y no lo deja asomar); el hombro de la camiseta se reparte
    # con el brazo y la parte alta de la manga con la columna, para que la costura no se abra al mover el brazo.
    transfer_weights(tee, jeans, lambda co: 0.95 * clamp01((0.93 - co.z) / 0.17))
    transfer_weights(sleeves, tee, lambda co: clamp01((co.z - 1.29) / 0.10), k=4)

    shoes = []
    for x in (1, -1):
        sole, up = build_shoe("Zapatilla", x)
        give(up, mats["shoe"]); give(sole, mats["sole"])
        shoes += [up, sole]
    shoes = join("Ropa_Sneakers", shoes)
    skin_foot(shoes, arm)

    # Gorra plana (snapback): copa sobre el cráneo y visera recta; no va en el conjunto de inicio.
    crown = head_shell("Copa", 1.733, 0.016, 0.008)
    brim = flat_brim("Visera", 1.742, -0.088, 0.082, 0.075, 0.012)
    give(crown, mats["cap"]); give(brim, mats["cap"])
    cap = make_head_item(arm, "Ropa_Cap", [crown, brim])
    cap.hide_set(True); cap.hide_render = True
    return [tee, sleeves, jeans, shoes, cap]

# ---------------------------------------------------------------- cabeza algo mayor (estilo PS2)
HEAD_GROW = 0.08                   # 2026-12-15 (guía visual): la cabeza un 8 % mayor, como en los juegos de PS2
HEAD_PIVOT = Vector((0.0, 0.0, 1.58))   # la articulación Craneo: crece a su alrededor, sin moverla

def grow_head(obs):
    """Agranda todo lo que mueve Craneo (cabeza, orejas, peinados, gorros, gafas) según su peso en ese hueso, para que
    lo que va a medias (la nuca de las trenzas, lo alto del cuello, las capuchas) haga la transición sin escalón."""
    for ob in obs:
        g = ob.vertex_groups.get("Craneo") if ob.type == 'MESH' else None
        if g is None:
            continue
        ks = [ob.data.vertices] + ([kb.data for kb in ob.data.shape_keys.key_blocks] if ob.data.shape_keys else [])
        for v in ob.data.vertices:
            w = next((e.weight for e in v.groups if e.group == g.index), 0.0)
            if w <= 0:
                continue
            k = 1.0 + HEAD_GROW * w
            for data in ks:
                d = data[v.index]
                d.co = HEAD_PIVOT + (d.co - HEAD_PIVOT) * k

# ---------------------------------------------------------------- todo
def build():
    if bpy.context.object and bpy.context.object.mode != 'OBJECT':
        bpy.ops.object.mode_set(mode='OBJECT')
    clear_scene()
    m_skin = material("Piel", tex_skin("Tex_Piel"))
    m_face = material("Cara", tex_face_variant("Tex_Cara", 0))
    m_braids = None
    mats = {
        "tee": material("Ropa_CamisetaXL", tex_tee()),
        "denim": material("Ropa_VaqueroBaggy", tex_denim()),
        "shoe": material("Ropa_Zapatilla", tex_sneaker()),
        "sole": material("Ropa_Suela", tex_flat("Tex_Suela", (0.88, 0.87, 0.83))),
        "cap": material("Ropa_Gorra", tex_flat("Tex_Gorra", (0.08, 0.08, 0.09), 0.03)),
    }
    arm = build_armature()
    body = build_body(arm, m_skin, m_face, m_braids)
    outfit = build_outfit(arm, mats)
    jeans = bpy.data.objects["Ropa_Jeans"]
    outfit += build_wardrobe(arm, jeans, mats)
    # Bajo la ropa no se ven las piernas ni los pies (el torso sí: asoma por el cuello de pico).
    grow_head([o for o in bpy.data.objects if o.type == 'MESH'])
    for ob in body:
        if ob.name in ("Cuerpo_Piernas", "Cuerpo_Pies"):
            ob.hide_set(True); ob.hide_render = True
    tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in body + outfit if not o.hide_get())
    print("triángulos visibles:", tris)

_DIR = r"E:/gtachiraq/blender/personajes/"
exec(open(_DIR + "vestuario.py", encoding="utf-8").read())
exec(open(_DIR + "peinados.py", encoding="utf-8").read())
exec(open(_DIR + "manos.py", encoding="utf-8").read())
build()
