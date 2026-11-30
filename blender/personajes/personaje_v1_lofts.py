# VERSIÓN 1 (guardada el 2026-11-29 antes de la revisión artística): mallas por anillos. Solo de consulta.
# Personaje base estilo PS2 (referencia: img/gang.png).
# Se ejecuta dentro de Blender (Blender MCP o Scripting > Run):
#   exec(open(r"E:/gtachiraq/blender/personajes/personaje_base.py", encoding="utf-8").read())
# Construye desde cero: esqueleto de 15 huesos con los nombres y medidas de BuildPlayerBody,
# cuerpo por piezas (para ocultar lo que tapa la ropa), trenzas y el conjunto de img/gang.png (camiseta XL blanca de
# pico con ribete oscuro, vaqueros claros lavados, zapatillas blancas; gorra aparte) y texturas pintadas por código.
# Ejes de Blender: Z arriba, el personaje mira a -Y; su izquierda es +X.
import math
import bpy
import bmesh
import numpy as np
from mathutils import Vector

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
HEAD_Z0, HEAD_Z1 = 1.572, 1.811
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
    shade = 1.0 + 0.05 * np.clip(crest, 0, 1) - 0.11 * np.clip(-crest, 0, 1) ** 1.6
    # arrugas horizontales donde se recoge en la cintura (v ~0.3)
    waist = np.sin(v * 70 + 3 * np.sin(u * 2 * np.pi * 4)) * gauss(u, v, 0.5, 0.33, 0.6, 0.08)
    shade -= 0.10 * np.clip(waist, 0, 1)
    # pliegues en diagonal bajo las axilas (lados: u=0.25 y 0.75)
    diag = np.sin((u * 46) + v * 34)
    sides = gauss(u, v, 0.25, 0.78, 0.06, 0.1) + gauss(u, v, 0.75, 0.78, 0.06, 0.1)
    shade -= 0.16 * sides * (diag > 0.3)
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
    shade += 0.24 * np.tanh(stack * 2)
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
        put(gauss(u, v, 0.5 + s * 0.056, hv(1.708), 0.032, 0.018), SKIN * 0.62, 0.6)    # cuencas
        cu, cv = 0.5 + s * 0.056, hv(1.708)
        put(((u - cu) / 0.020) ** 2 + ((v - cv) / 0.0075) ** 2 < 1, (0.74, 0.66, 0.58))
        put(((u - cu) / 0.0085) ** 2 + ((v - cv) / 0.0085) ** 2 < 1, (0.10, 0.06, 0.04))
        put((abs(u - cu) < 0.022) & (v > cv + 0.004) & (v < cv + 0.012), (0.08, 0.05, 0.04))
        tilt = (u - cu) * s
        put((abs(u - cu) < 0.032) & (abs(v - (cv + 0.088 - 0.25 * tilt)) < 0.011), HAIR, 0.95)  # cejas
        # surcos de la nariz a la boca
        t = np.clip((v - hv(1.628)) / (hv(1.668) - hv(1.628)), 0, 1)
        put((abs(u - (0.5 + s * (0.052 - 0.025 * t))) < 0.006) & (v > hv(1.628)) & (v < hv(1.668)), SKIN * 0.72, 0.4)
    put(gauss(u, v, 0.5, hv(1.72), 0.012, 0.05), SKIN * 1.18, 0.5)   # caballete de la nariz con luz
    put(gauss(u, v, 0.5, hv(1.662), 0.03, 0.012), SKIN * 0.55, 0.7)  # sombra bajo la nariz
    # labios gruesos
    put(gauss(u, v, 0.5, hv(1.643), 0.030, 0.010), (0.30, 0.17, 0.13), 0.75)
    put(gauss(u, v, 0.5, hv(1.632), 0.026, 0.010), (0.40, 0.24, 0.18), 0.6)
    put((abs(u - 0.5) < 0.032) & (abs(v - hv(1.638)) < 0.0025), (0.12, 0.06, 0.05), 0.9)
    # bigote fino y perilla
    put(gauss(u, v, 0.5, hv(1.655), 0.035, 0.005), HAIR, 0.45)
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
BONES = [  # nombre, cabeza, cola, padre (mismas posiciones que BuildPlayerBody/AnimationBaker)
    ("Cuerpo", (0, 0, 0.92), (0, 0, 0.97), None),
    ("Columna", (0, 0, 0.97), (0, 0, 1.58), "Cuerpo"),
    ("Craneo", (0, 0, 1.58), (0, 0, 1.80), "Columna"),
]
for s, x in (("Izq", 1), ("Der", -1)):
    BONES += [
        ("Cadera" + s, (0.1 * x, 0, 0.90), (0.1 * x, 0, 0.46), "Cuerpo"),
        ("Rodilla" + s, (0.1 * x, 0, 0.46), (0.1 * x, 0, 0.06), "Cadera" + s),
        ("Tobillo" + s, (0.1 * x, 0, 0.06), (0.1 * x, -0.12, 0.03), "Rodilla" + s),
        ("Hombro" + s, (0.235 * x, 0, 1.42), (0.235 * x, 0, 1.12), "Columna"),
        ("Codo" + s, (0.235 * x, 0, 1.12), (0.235 * x, 0, 0.82), "Hombro" + s),
        ("Mano" + s, (0.235 * x, 0, 0.82), (0.235 * x, 0, 0.66), "Codo" + s),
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

def side_names(base):
    return [base + "Izq", base + "Der"]

# ---------------------------------------------------------------- cuerpo
ARM_X = 0.262   # el brazo cuelga algo por fuera de la articulación (0.235), para no meterse en la camiseta ancha

def build_body(arm, m_skin, m_face, m_braids):
    torso = loft("Cuerpo_Torso", [
        (0.86, 0, 0.000, 0.150, 0.100, 2.4), (0.95, 0, 0, 0.155, 0.105, 2.4), (1.05, 0, 0, 0.145, 0.100, 2.4),
        (1.18, 0, -0.005, 0.160, 0.110, 2.4), (1.30, 0, -0.010, 0.180, 0.120, 2.4), (1.40, 0, 0, 0.195, 0.115, 2.6),
        (1.46, 0, 0, 0.160, 0.095, 2.4), (1.50, 0, 0, 0.075, 0.070, 2)], seg=16, cap_bottom=True, cap_top=True)
    give(torso, m_skin); skin(torso, arm, ["Cuerpo", "Columna"] + side_names("Cadera"), {"Columna": 1.3})

    neck = loft("Cuerpo_Cuello", [(1.45, 0, 0.005, 0.068, 0.066, 2), (1.53, 0, 0.005, 0.064, 0.062, 2), (1.62, 0, 0.0, 0.058, 0.058, 2)], seg=12)
    give(neck, m_skin); skin(neck, arm, ["Columna", "Craneo"])

    # Cabeza de mandíbula cuadrada y ceja marcada (la cara va pintada en Tex_Cara).
    head = loft("Cuerpo_Cabeza", [
        (1.572, 0, -0.040, 0.030, 0.028, 2.0), (1.590, 0, -0.035, 0.058, 0.055, 2.8), (1.615, 0, -0.018, 0.080, 0.082, 3.0),
        (1.645, 0, -0.006, 0.089, 0.095, 2.7), (1.675, 0, -0.002, 0.093, 0.100, 2.4), (1.705, 0, 0.000, 0.094, 0.102, 2.3),
        (1.730, 0, -0.002, 0.093, 0.103, 2.2), (1.755, 0, 0.004, 0.090, 0.098, 2.1), (1.778, 0, 0.008, 0.082, 0.090, 2.0),
        (1.797, 0, 0.010, 0.064, 0.072, 2.0), (1.811, 0, 0.010, 0.032, 0.038, 2.0)], seg=20, cap_bottom=True, cap_top=True)
    nose = poly("Nariz", [
        (0, -0.101, 1.724), (0, -0.130, 1.671), (0.027, -0.106, 1.659), (-0.027, -0.106, 1.659),
        (0, -0.114, 1.654), (0, -0.098, 1.660)],
        [(0, 2, 1), (0, 1, 3), (1, 2, 4), (1, 4, 3), (2, 5, 4), (3, 4, 5), (0, 5, 2), (0, 3, 5)])
    ears = [box("Oreja", (s * 0.095, 0.006, 1.695), (0.011, 0.024, 0.034), bevel=0.007) for s in (-1, 1)]
    for o in [nose] + ears:
        give(o, m_skin)
    give(head, m_face)
    head = join("Cuerpo_Cabeza", [head, nose] + ears)
    skin(head, arm, ["Craneo"], top=1)

    # Trenzas sueltas hasta los hombros alrededor de los lados y la nuca (no por delante de la cara).
    strands = []
    for deg in (62, 82, 102, 122, 142, 162, 180, -162, -142, -122, -102, -82, -62):
        t = math.radians(deg)
        long = abs(deg) > 110
        path = [(1.775, 0.084), (1.725, 0.100), (1.665, 0.108), (1.600, 0.112), (1.535, 0.118)]
        if long:
            path.append((1.475, 0.124))
        rings = []
        for i, (z, r) in enumerate(path):
            k = 1.0 - 0.35 * i / (len(path) - 1)
            rad = 0.012 * k
            rings.append((z, math.sin(t) * r, 0.006 - math.cos(t) * r * 1.06, rad, rad, 2))
        rings.reverse()   # de abajo arriba
        strands.append(loft("Trenza", rings, seg=5, cap_bottom=True))
    for o in strands:
        give(o, m_braids)
    braids = join("Pelo_Trenzas", strands)
    skin(braids, arm, ["Craneo"], top=1)

    arms, hands = [], []
    for x in (1, -1):
        cx = ARM_X * x
        a = loft("Brazo", [
            (0.84, cx, 0, 0.034, 0.037, 2), (0.90, cx, 0, 0.039, 0.042, 2), (1.00, cx, 0, 0.047, 0.050, 2),
            (1.10, cx, 0, 0.050, 0.053, 2), (1.13, cx, 0, 0.048, 0.051, 2), (1.25, cx, 0, 0.058, 0.060, 2),
            (1.30, cx, 0, 0.060, 0.062, 2), (1.35, cx - 0.018 * x, 0, 0.050, 0.054, 2),
            (1.38, cx - 0.050 * x, 0, 0.034, 0.040, 2)], seg=12, cap_top=True)
        arms.append(a)
        h = loft("Mano", [
            (0.645, cx, -0.005, 0.017, 0.032, 2.4), (0.68, cx, -0.008, 0.025, 0.050, 2.6), (0.74, cx, -0.005, 0.028, 0.056, 2.8),
            (0.80, cx, 0, 0.029, 0.052, 2.6), (0.845, cx, 0, 0.032, 0.040, 2)], seg=10, cap_bottom=True)
        th = loft("Pulgar", [(0.725, cx - 0.012 * x, -0.055, 0.011, 0.013, 2), (0.77, cx - 0.014 * x, -0.050, 0.013, 0.015, 2),
                             (0.80, cx - 0.010 * x, -0.034, 0.013, 0.015, 2)], seg=6, cap_bottom=True)
        hands.append(join("Mano", [h, th]))
    for o in arms + hands:
        give(o, m_skin)
    arms = join("Cuerpo_Brazos", arms)
    skin(arms, arm, side_names("Hombro") + side_names("Codo") + side_names("Mano"))
    hands = join("Cuerpo_Manos", hands)
    skin(hands, arm, side_names("Mano"), top=1)

    legs = []
    for x in (1, -1):
        cx = 0.1 * x
        legs.append(loft("Pierna" + ("Izq" if x > 0 else "Der"), [
            (0.07, cx, 0, 0.035, 0.040, 2), (0.12, cx, 0, 0.036, 0.040, 2), (0.30, cx, 0, 0.050, 0.055, 2), (0.46, cx, 0, 0.054, 0.058, 2),
            (0.50, cx, 0, 0.056, 0.060, 2), (0.70, cx, 0, 0.075, 0.078, 2), (0.85, cx, 0, 0.088, 0.090, 2), (0.95, cx * 0.8, 0, 0.090, 0.090, 2)], seg=10))
    for o in legs:
        give(o, m_skin)
        skin(o, arm, ["Cuerpo"] + side_names("Cadera") + side_names("Rodilla") + side_names("Tobillo"), {"Cuerpo": 0.6},
             side=o.name[-3:])
    legs = join("Cuerpo_Piernas", legs)

    feet = [box("Pie", (0.1 * x, -0.04, 0.04), (0.045, 0.11, 0.04), bevel=0.015, smooth=True) for x in (1, -1)]
    for o in feet:
        give(o, m_skin)
    feet = join("Cuerpo_Pies", feet)
    skin(feet, arm, side_names("Tobillo"), top=1)
    return [torso, neck, head, braids, arms, hands, legs, feet]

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
    tee = loft("Ropa_CamisetaXL", [
        (TEE_Z0, 0, 0.000, 0.222, 0.165, 2.6), (0.800, 0, 0, 0.210, 0.160, 2.6), (0.980, 0, 0, 0.205, 0.155, 2.6),
        (1.180, 0, -0.005, 0.210, 0.155, 2.6), (1.320, 0, -0.008, 0.235, 0.152, 2.8), (1.420, 0, 0, 0.255, 0.135, 2.8),
        (1.480, 0, 0, 0.180, 0.105, 2.4), (TEE_Z1, 0, 0.005, 0.090, 0.080, 2.0)], seg=44)
    v_neck(tee)
    sleeves = []
    for x in (1, -1):
        sleeves.append(loft("Manga", [
            (1.050, ARM_X * x, 0, 0.088, 0.085, 2), (1.180, ARM_X * x, 0, 0.092, 0.090, 2),
            (1.320, (ARM_X - 0.005) * x, 0, 0.092, 0.090, 2), (1.380, 0.235 * x, 0, 0.082, 0.080, 2),
            (1.425, 0.190 * x, 0, 0.050, 0.050, 2)], seg=12))
    for o in [tee] + sleeves:
        give(o, mats["tee"])
    sleeves = join("Ropa_CamisetaXL_Mangas", sleeves)
    for loop in sleeves.data.uv_layers.active.data:   # sin el ribete del cuello (arriba de la textura)
        loop.uv.y *= 0.95
    skin(tee, arm, ["Cuerpo", "Columna"], {"Columna": 1.2}, skirt=(0.92, 0.68, 0.7))
    skin(sleeves, arm, side_names("Hombro") + side_names("Codo"), {"CodoIzq": 0.6, "CodoDer": 0.6})

    legs = []
    for x in (1, -1):
        cx = 0.1 * x
        legs.append(loft("Pernera" + ("Izq" if x > 0 else "Der"), [
            (0.030, cx, -0.015, 0.114, 0.110, 2), (0.070, cx, -0.010, 0.110, 0.106, 2), (0.130, cx, -0.004, 0.106, 0.102, 2),
            (0.250, cx, 0, 0.102, 0.097, 2), (0.450, cx, 0, 0.102, 0.097, 2), (0.700, cx, 0, 0.106, 0.101, 2),
            (0.880, cx, 0, 0.110, 0.105, 2), (0.970, cx * 0.8, 0, 0.105, 0.100, 2)], seg=12))
    for o in legs:
        give(o, mats["denim"])
        skin(o, arm, ["Cuerpo"] + side_names("Cadera") + side_names("Rodilla") + side_names("Tobillo"), {"Cuerpo": 0.6},
             side=o.name[-3:])
    jeans = join("Ropa_VaqueroBaggy", legs)

    shoes = []
    for x in (1, -1):
        up = box("Zapatilla", (0.1 * x, -0.05, 0.075), (0.066, 0.140, 0.052), bevel=0.026, smooth=True)
        sole = box("Suela", (0.1 * x, -0.05, 0.021), (0.072, 0.150, 0.021), bevel=0.009)
        give(up, mats["shoe"]); give(sole, mats["sole"])
        shoes += [up, sole]
    shoes = join("Ropa_Zapatillas", shoes)
    skin(shoes, arm, side_names("Tobillo"), top=1)

    # Gorra (no va en el conjunto de inicio: se ve con la gorra puesta, encima de las trenzas).
    cap = loft("Ropa_Gorra", [
        (1.742, 0, 0.004, 0.099, 0.106, 2.1), (1.775, 0, 0.008, 0.095, 0.102, 2.0), (1.800, 0, 0.010, 0.078, 0.084, 2.0),
        (1.818, 0, 0.010, 0.047, 0.052, 2.0), (1.826, 0, 0.010, 0.010, 0.010, 2.0)], seg=16, cap_top=True)
    brim = box("Visera", (0, -0.165, 1.745), (0.084, 0.072, 0.006), bevel=0.004)
    brim.rotation_euler = (math.radians(-8), 0, 0)
    bpy.context.view_layer.objects.active = brim
    give(cap, mats["cap"]); give(brim, mats["cap"])
    cap = join("Ropa_Gorra", [cap, brim])
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    skin(cap, arm, ["Craneo"], top=1)
    cap.hide_set(True); cap.hide_render = True
    return [tee, sleeves, jeans, shoes, cap]

# ---------------------------------------------------------------- todo
def build():
    if bpy.context.object and bpy.context.object.mode != 'OBJECT':
        bpy.ops.object.mode_set(mode='OBJECT')
    clear_scene()
    m_skin = material("Piel", tex_skin("Tex_Piel"))
    m_face = material("Cara", tex_face())
    m_braids = material("Trenzas", tex_braids())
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
    # Bajo la ropa no se ven las piernas ni los pies (el torso sí: asoma por el cuello de pico).
    for ob in body:
        if ob.name in ("Cuerpo_Piernas", "Cuerpo_Pies"):
            ob.hide_set(True); ob.hide_render = True
    tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in body + outfit if not o.hide_get())
    print("triángulos visibles:", tris)

build()
