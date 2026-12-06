# Armas del juego en Blender (2026-11-29, petición del usuario: «mejoraria los modelos de las armas»). Low-poly con aire
# de PS2: siluetas recortadas (perfiles de lado extruidos), chaflanes, piezas cilíndricas de 8-12 lados y texturas
# pintadas por código de 64-128 px (polímero granulado, acero pavonado gastado en los cantos, acero inoxidable, madera,
# cinta, vidrio). Genéricas: sin marcas, sin modelos reales reconocibles por el nombre.
#
# Ejecutar en Blender: exec(open(r"E:/gtachiraq/blender/armas/armas.py", encoding="utf-8").read())
# Construye una colección por arma (nombre = id de ItemCatalog) y, con EXPORT = True, escribe
# Assets/_Project/Models/Armas/armas.json y las texturas Tex_Arma_*.png. Lo lee PrototypeSceneBuilder.Weapons.cs.
#
# Espacio del arma (el de WeaponModels.cs en Unity): x a la derecha, y arriba, z hacia delante (el cañón); se empuña por
# (0, -0.07, -0.04). Aquí se escribe todo en ese espacio con U(x, y, z) y se pasa a Blender (x, y, z) → (−x, −z, y).
# El exportador lo devuelve (Unity = (−bx, bz, −by)) y da la vuelta a los triángulos (el cambio de ejes es un espejo).

import bpy, bmesh, math, json, os
import numpy as np
from mathutils import Vector

OUT = r"E:/gtachiraq/Assets/_Project/Models/Armas"
EXPORT = True
TEX = 128

# ---------------------------------------------------------------- utilidades
def U(x, y, z):
    return Vector((-x, -z, y))

def clear():
    for ob in list(bpy.data.objects):
        if ob.get("arma") or ob.name.startswith("Arma_"):
            bpy.data.objects.remove(ob, do_unlink=True)
    for c in list(bpy.data.collections):
        if c.name.startswith("Arma_"):
            bpy.data.collections.remove(c)
    for coll in (bpy.data.meshes, bpy.data.materials):
        for item in list(coll):
            if item.users == 0:
                coll.remove(item)
    for img in list(bpy.data.images):
        if img.name.startswith("Tex_Arma_"):
            bpy.data.images.remove(img)

def new_object(name, bm):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    ob["arma"] = True
    return ob

def prism(name, pts, x0, x1, mat):
    """Silueta de lado: pts = [(z, y), ...] en el espacio del arma, extruida de x0 a x1."""
    bm = bmesh.new()
    a = [bm.verts.new(U(x0, y, z)) for z, y in pts]
    b = [bm.verts.new(U(x1, y, z)) for z, y in pts]
    n = len(pts)
    bm.faces.new(a)
    bm.faces.new(list(reversed(b)))
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((a[i], a[j], b[j], b[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    ob = new_object(name, bm)
    ob["mat"] = mat
    return ob

def box(name, x, y, z, mat, chamfer=0.0):
    """Caja de (x0, x1) × (y0, y1) × (z0, z1); chamfer corta las aristas de arriba a lo largo."""
    (x0, x1), (y0, y1), (z0, z1) = x, y, z
    c = min(chamfer, (y1 - y0) * 0.45)
    if c <= 0:
        pts = [(z0, y0), (z1, y0), (z1, y1), (z0, y1)]
        return prism(name, pts, x0, x1, mat)
    # perfil de frente (x, y) con los cantos de arriba achaflanados, extruido a lo largo de z
    bm = bmesh.new()
    prof = [(x0, y0), (x1, y0), (x1, y1 - c), (x1 - c, y1), (x0 + c, y1), (x0, y1 - c)]
    a = [bm.verts.new(U(px, py, z0)) for px, py in prof]
    b = [bm.verts.new(U(px, py, z1)) for px, py in prof]
    bm.faces.new(a)
    bm.faces.new(list(reversed(b)))
    for i in range(len(prof)):
        j = (i + 1) % len(prof)
        bm.faces.new((a[i], a[j], b[j], b[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    ob = new_object(name, bm)
    ob["mat"] = mat
    return ob

def lathe(name, rings, mat, sides=10, x=0.0, y=0.0, jag=None):
    """Pieza de revolución a lo largo de z: rings = [(z, radio), ...]. jag(ángulo) sube el último anillo (botella rota)."""
    bm = bmesh.new()
    loops = []
    for k, (z, r) in enumerate(rings):
        loop = []
        for i in range(sides):
            a = 2 * math.pi * i / sides
            zz = z + (jag(a) if jag and k == len(rings) - 1 else 0.0)
            loop.append(bm.verts.new(U(x + r * math.cos(a), y + r * math.sin(a), zz)))
        loops.append(loop)
    for k in range(len(loops) - 1):
        for i in range(sides):
            j = (i + 1) % sides
            bm.faces.new((loops[k][i], loops[k][j], loops[k + 1][j], loops[k + 1][i]))
    if rings[0][1] > 1e-4:
        bm.faces.new(list(reversed(loops[0])))
    if rings[-1][1] > 1e-4 and not jag:
        bm.faces.new(loops[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    ob = new_object(name, bm)
    ob["mat"] = mat
    ob["round"] = True
    return ob

def cyl(name, x, y, z0, z1, r, mat, sides=8):
    return lathe(name, [(z0, r), (z1, r)], mat, sides, x, y)

def tube(name, x, y, z0, z1, r_out, r_in, mat, sides=10):
    """Tubo abierto (boca del cañón con el ánima negra dentro)."""
    o = lathe(name, [(z0, r_out), (z1, r_out)], mat, sides, x, y)
    hole = lathe(name + "Anima", [(z1 - 0.012, 0.0001), (z1 - 0.012, r_in), (z1 + 0.0005, r_in)], "Anima", sides, x, y)
    return [o, hole]

# ---------------------------------------------------------------- texturas
rng = np.random.default_rng(7)

def grid(n=TEX):
    v, u = np.mgrid[0:n, 0:n] / n
    return u, v

def noise(amp, n=TEX):
    return (rng.random((n, n)) - 0.5) * 2 * amp

def blur_noise(cells, amp, n=TEX):
    small = rng.random((cells, cells))
    big = np.kron(small, np.ones((n // cells, n // cells)))
    k = n // cells
    for _ in range(2):
        big = (big + np.roll(big, k // 2, 0) + np.roll(big, k // 2, 1) + np.roll(big, -k // 2, 0)) / 4
    return (big - 0.5) * 2 * amp

def to_image(name, rgb):
    n = rgb.shape[0]
    img = bpy.data.images.new(name, n, n, alpha=False)
    rgba = np.ones((n, n, 4), dtype=np.float32)
    rgba[..., :3] = np.clip(rgb, 0, 1)   # en sRGB, como las del personaje
    img.pixels.foreach_set(rgba.ravel())
    img.pack()
    return img

def paint(base, shade):
    return np.asarray(base)[None, None, :] * shade[..., None]

def tex_polymer():
    """Polímero negro mate con granulado (las cachas) y algún roce claro."""
    u, v = grid()
    shade = 1.0 + noise(0.12) + blur_noise(8, 0.05)
    shade += 0.25 * ((np.sin(u * 2 * np.pi * 32) * np.sin(v * 2 * np.pi * 32)) > 0.6)
    return to_image("Tex_Arma_Polimero", paint((0.085, 0.085, 0.09), shade))

def tex_blued():
    """Acero pavonado: casi negro azulado, pulido en vetas y gastado (gris claro) en manchas, como los cantos."""
    u, v = grid()
    shade = 1.0 + 0.10 * np.sin(v * 2 * np.pi * 50 + noise(0.8) ) + blur_noise(16, 0.08)
    wear = np.clip(blur_noise(16, 1.0) - 0.55, 0, 1) * 2.5
    rgb = paint((0.075, 0.08, 0.095), shade)
    rgb = rgb * (1 - wear[..., None]) + np.array([0.42, 0.42, 0.44])[None, None, :] * wear[..., None]
    return to_image("Tex_Arma_Pavonado", rgb)

def tex_parkerized():
    """Fosfatado gris oscuro (subfusiles, AK): mate y con motas."""
    u, v = grid()
    shade = 1.0 + noise(0.15) + blur_noise(8, 0.08)
    return to_image("Tex_Arma_Fosfatado", paint((0.16, 0.16, 0.15), shade))

def tex_stainless():
    """Acero inoxidable del revólver: cepillado con brillo."""
    u, v = grid()
    shade = 1.0 + 0.08 * np.sin(v * 2 * np.pi * 70) + noise(0.04) + 0.18 * np.sin(u * 2 * np.pi * 2) ** 2
    return to_image("Tex_Arma_Inox", paint((0.62, 0.63, 0.65), shade))

def tex_wood(name, base, rings=9, knots=True):
    """Madera: vetas onduladas a lo largo y nudos (el bate, sin nudos: se repetirían a lo largo como lunares)."""
    u, v = grid()
    grain = np.sin((u * rings + 0.35 * np.sin(v * 2 * np.pi * 2 + u * 6)) * 2 * np.pi)
    shade = 1.0 + 0.12 * grain + noise(0.04) + blur_noise(8, 0.06)
    knot = np.exp(-(((u - 0.3) / 0.05) ** 2 + ((v - 0.6) / 0.08) ** 2))
    if knots:
        shade -= 0.3 * knot
    return to_image(name, paint(base, shade))

def tex_tape():
    """Cinta negra enrollada (puño del bate)."""
    u, v = grid()
    shade = 1.0 + 0.25 * (((u + v * 0.5) * 12 % 1.0) < 0.12) + noise(0.08)
    return to_image("Tex_Arma_Cinta", paint((0.06, 0.06, 0.065), shade))

def tex_glass():
    u, v = grid()
    shade = 1.0 + 0.6 * np.exp(-((u - 0.3) / 0.05) ** 2) + noise(0.03)
    return to_image("Tex_Arma_Vidrio", paint((0.12, 0.30, 0.12), shade))

def tex_blade():
    u, v = grid()
    shade = 1.0 + 0.15 * np.sin(u * 2 * np.pi * 40) + noise(0.05)
    return to_image("Tex_Arma_Hoja", paint((0.74, 0.75, 0.78), shade))

def tex_flat(name, color, amp=0.03):
    return to_image(name, paint(color, 1.0 + noise(amp)))

def tex_perforated():
    """Chapa perforada (camisa del subfusil barato): agujeros redondos en fila."""
    u, v = grid()
    shade = 1.0 + noise(0.1)
    holes = (((u * 6) % 1.0 - 0.5) ** 2 + ((v * 3) % 1.0 - 0.5) ** 2) < 0.06
    rgb = paint((0.15, 0.15, 0.15), shade)
    rgb[holes] = (0.01, 0.01, 0.01)
    return to_image("Tex_Arma_Perforada", rgb)

MATERIALS = {}

def material(key, img):
    m = bpy.data.materials.new("Arma_" + key)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    tx = nt.nodes.new("ShaderNodeTexImage")
    tx.image = img
    tx.interpolation = "Closest"
    nt.links.new(tx.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.6
    MATERIALS[key] = m
    return m

def make_materials():
    material("Polimero", tex_polymer())
    material("Pavonado", tex_blued())
    material("Fosfatado", tex_parkerized())
    material("Inox", tex_stainless())
    material("Madera", tex_wood("Tex_Arma_Madera", (0.36, 0.19, 0.08)))
    material("MaderaClara", tex_wood("Tex_Arma_MaderaClara", (0.72, 0.58, 0.40), rings=5, knots=False))
    material("Cinta", tex_tape())
    material("Vidrio", tex_glass())
    material("Hoja", tex_blade())
    material("Perforada", tex_perforated())
    material("Anima", tex_flat("Tex_Arma_Anima", (0.01, 0.01, 0.01), 0.0))
    material("Rojo", tex_flat("Tex_Arma_Rojo", (0.85, 0.05, 0.04), 0.0))   # el punto del láser

# ---------------------------------------------------------------- piezas comunes
def pistol_grip(name, mat, front_top=(-0.006, 0.012), back_top=(-0.078, 0.026), bottom_front=(-0.032, -0.116),
                bottom_back=(-0.092, -0.116), half=0.015, beaver=True):
    """Empuñadura de pistola inclinada (la mano la coge por (−0.04, −0.07))."""
    pts = [front_top, bottom_front, bottom_back]
    if beaver:
        pts += [(back_top[0] - 0.006, back_top[1] - 0.012), (back_top[0] - 0.014, back_top[1] - 0.004)]
    pts += [back_top]
    pts = [(z, y) for z, y in pts]
    return prism(name, list(reversed(pts)), -half, half, mat)

def trigger_guard(name, z_front, z_back, y_top, y_bottom, mat, half=0.006):
    """Guardamonte: barra de abajo y de delante (el gatillo dentro)."""
    bottom = box(name + "Abajo", (-half, half), (y_bottom, y_bottom + 0.006), (z_back, z_front), mat)
    front = prism(name + "Delante", [(z_front - 0.006, y_bottom), (z_front, y_bottom), (z_front + 0.004, y_top), (z_front - 0.003, y_top)],
                  -half, half, mat)
    trig = prism(name + "Gatillo", [(z_back + 0.014, y_top), (z_back + 0.022, y_top), (z_back + 0.02, y_bottom + 0.012),
                                     (z_back + 0.012, y_bottom + 0.016)], -0.003, 0.003, mat)
    return [bottom, front, trig]

def mag(name, z_front, z_back, y_top, y_bottom, mat, half=0.013, rake=0.0, plate=True):
    """Cargador recto (rake: cuánto va hacia atrás abajo) con la base algo más ancha."""
    obs = [prism(name, [(z_back, y_top), (z_front, y_top), (z_front - rake, y_bottom), (z_back - rake, y_bottom)], -half, half, mat)]
    if plate:
        obs.append(box(name + "Base", (-half - 0.002, half + 0.002), (y_bottom - 0.008, y_bottom), (z_back - rake - 0.004, z_front - rake + 0.004), mat))
    return obs

def curved_mag(name, mat, z0, y0, length, curve, half=0.014, width=0.05, segments=5):
    """Cargador curvo (AK): se va hacia delante cuanto más baja."""
    front, back = [], []
    for i in range(segments + 1):
        t = i / segments
        y = y0 - length * t
        dz = curve * t * t
        back.append((z0 + dz, y))
        front.append((z0 + width + dz + 0.004 * t, y))
    pts = back[::-1] + front
    pts = [(z, y) for z, y in pts]
    # orden: arriba atrás → abajo atrás → abajo delante → arriba delante
    pts = back + front[::-1]
    return prism(name, pts, -half, half, mat)

def sights(prefix, z_front, z_back, y, mat, half=0.004):
    return [box(prefix + "PuntoMira", (-half * 0.6, half * 0.6), (y, y + 0.008), (z_front - 0.008, z_front), mat),
            box(prefix + "Alza", (-half * 2, half * 2), (y, y + 0.007), (z_back, z_back + 0.01), mat)]

# ---------------------------------------------------------------- armas
def build_pistol(extra=None):
    """Pistola de polímero 9 mm genérica: corredera con estrías, armazón con riel, empuñadura granulada."""
    obs = []
    slide = [(-0.076, 0.026), (0.176, 0.026), (0.176, 0.066), (0.168, 0.074), (-0.068, 0.074), (-0.076, 0.066)]
    obs.append(prism("Corredera", slide, -0.0135, 0.0135, "Pavonado"))
    # estrías de la corredera (atrás), como surcos: tablillas un poco salidas
    for i in range(5):
        z = -0.068 + i * 0.008
        obs.append(box("Estria%d" % i, (-0.0142, 0.0142), (0.034, 0.068), (z, z + 0.003), "Pavonado"))
    obs.append(box("Expulsion", (0.0136, 0.0145), (0.05, 0.066), (0.02, 0.06), "Anima"))      # ventana de expulsión (derecha)
    obs += tube("Canon", 0.0, 0.051, 0.168, 0.178, 0.0075, 0.0045, "Pavonado", 8)
    obs += sights("", 0.17, -0.066, 0.074, "Pavonado")
    frame = [(-0.07, 0.026), (0.165, 0.026), (0.165, 0.012), (0.06, 0.008), (0.045, 0.004), (-0.004, 0.006), (-0.03, 0.014), (-0.07, 0.016)]
    obs.append(prism("Armazon", frame, -0.0125, 0.0125, "Polimero"))
    for i in range(3):                                                                          # riel bajo el cañón
        z = 0.09 + i * 0.022
        obs.append(box("Riel%d" % i, (-0.011, 0.011), (0.004, 0.009), (z, z + 0.012), "Polimero"))
    obs += trigger_guard("Guardamonte", 0.05, -0.006, 0.01, -0.02, "Polimero")
    obs.append(pistol_grip("Empunadura", "Polimero"))
    if extra == "auto":
        obs += mag("CargadorLargo", -0.026, -0.064, -0.11, -0.27, "Fosfatado", rake=0.03)
        obs.append(box("Selector", (0.0125, 0.017), (0.045, 0.06), (-0.06, -0.044), "Pavonado"))
    elif extra == "largo":
        obs += mag("CargadorLargo", -0.028, -0.066, -0.11, -0.33, "Fosfatado", rake=0.04)
    else:
        obs.append(box("BaseCargador", (-0.016, 0.016), (-0.124, -0.115), (-0.094, -0.03), "Polimero"))
    return obs

def build_revolver():
    """Revólver .38 de acero inoxidable con cañón de 4 pulgadas y cachas de madera."""
    obs = []
    obs.append(cyl("Canon", 0.0, 0.062, 0.04, 0.2, 0.0095, "Inox", 10))
    obs += tube("Boca", 0.0, 0.062, 0.196, 0.201, 0.0095, 0.0045, "Inox", 10)
    obs.append(prism("Funda", [(0.042, 0.04), (0.19, 0.042), (0.192, 0.054), (0.042, 0.056)], -0.009, 0.009, "Inox"))   # funda del extractor
    obs.append(box("Banda", (-0.005, 0.005), (0.068, 0.076), (0.04, 0.2), "Inox"))                                          # banda de arriba
    obs.append(box("PuntoMira", (-0.002, 0.002), (0.076, 0.086), (0.18, 0.196), "Inox"))
    obs.append(lathe("Tambor", [(-0.01, 0.0), (-0.01, 0.019), (-0.006, 0.023), (0.03, 0.023), (0.034, 0.019), (0.034, 0.0)], "Inox", 12, 0.0, 0.048))
    obs.append(prism("Armazon", [(-0.06, 0.082), (-0.016, 0.082), (-0.012, 0.072), (0.04, 0.072), (0.04, 0.08), (0.048, 0.08),
                                 (0.048, 0.024), (-0.012, 0.022), (-0.018, 0.012), (-0.03, 0.008), (-0.06, 0.03)], -0.011, 0.011, "Inox"))
    obs.append(prism("Martillo", [(-0.072, 0.09), (-0.058, 0.094), (-0.05, 0.08), (-0.06, 0.074)], -0.004, 0.004, "Inox"))
    obs += trigger_guard("Guardamonte", 0.03, -0.022, 0.014, -0.02, "Inox")
    obs.append(prism("Cachas", [(-0.062, 0.03), (-0.03, 0.01), (-0.034, -0.03), (-0.044, -0.096), (-0.07, -0.108),
                                (-0.092, -0.096), (-0.094, -0.05), (-0.08, 0.0), (-0.07, 0.028)], -0.017, 0.017, "Madera"))
    return obs

def build_smg():
    """Subfusil compacto con culata retráctil extendida (al hombro), empuñadura delantera vertical."""
    obs = []
    obs.append(box("Cajon", (-0.024, 0.024), (0.02, 0.082), (-0.1, 0.19), "Fosfatado", chamfer=0.008))
    obs.append(box("Tapa", (-0.02, 0.02), (0.082, 0.09), (-0.08, 0.14), "Fosfatado"))
    obs += tube("Canon", 0.0, 0.05, 0.19, 0.29, 0.011, 0.006, "Pavonado", 10)
    obs.append(box("PuntoMira", (-0.012, 0.012), (0.082, 0.1), (0.165, 0.18), "Fosfatado"))
    obs.append(box("Alza", (-0.012, 0.012), (0.09, 0.104), (-0.08, -0.06), "Fosfatado"))
    obs.append(pistol_grip("Empunadura", "Polimero", front_top=(-0.008, 0.022), back_top=(-0.074, 0.022), beaver=False))
    obs += trigger_guard("Guardamonte", 0.045, -0.005, 0.02, -0.018, "Fosfatado")
    obs += mag("Cargador", 0.1, 0.07, 0.02, -0.15, "Fosfatado", rake=-0.01)
    obs.append(prism("EmpDelantera", [(0.155, 0.022), (0.185, 0.022), (0.188, -0.06), (0.16, -0.062)], -0.013, 0.013, "Polimero"))
    for x in (-0.018, 0.018):                                                                     # culata de varillas
        obs.append(cyl("Varilla", x, 0.05, -0.27, -0.1, 0.004, "Pavonado", 6))
    obs.append(prism("Cantonera", [(-0.285, -0.0), (-0.268, -0.0), (-0.268, 0.085), (-0.285, 0.085)], -0.024, 0.024, "Polimero"))
    return obs

def build_cheap_smg():
    """Subfusil barato de chapa: cajón largo y fino, camisa perforada, cargador delante de la empuñadura, sin culata."""
    obs = []
    obs.append(box("Cajon", (-0.022, 0.022), (0.026, 0.074), (-0.09, 0.14), "Fosfatado", chamfer=0.006))
    obs.append(cyl("Camisa", 0.0, 0.05, 0.14, 0.3, 0.02, "Perforada", 10))
    obs += tube("Canon", 0.0, 0.05, 0.3, 0.312, 0.009, 0.005, "Pavonado", 8)
    obs.append(box("Cerrojo", (0.022, 0.03), (0.05, 0.06), (0.0, 0.03), "Pavonado"))
    obs.append(pistol_grip("Empunadura", "Polimero", front_top=(-0.008, 0.026), back_top=(-0.07, 0.026), beaver=False))
    obs += trigger_guard("Guardamonte", 0.035, -0.008, 0.024, -0.016, "Fosfatado")
    obs += mag("Cargador", 0.09, 0.055, 0.026, -0.18, "Fosfatado", half=0.012)
    obs.append(box("Tapa", (-0.025, 0.025), (0.02, 0.08), (-0.098, -0.09), "Fosfatado"))
    return obs

def build_machine_pistol():
    """Subfusil de bolsillo: caja cuadrada con el cargador en la empuñadura, que asoma por abajo."""
    obs = []
    obs.append(box("Cajon", (-0.025, 0.025), (0.018, 0.086), (-0.075, 0.13), "Fosfatado", chamfer=0.006))
    obs += tube("Canon", 0.0, 0.052, 0.13, 0.152, 0.01, 0.0055, "Pavonado", 8)
    obs.append(box("Cerrojo", (-0.006, 0.006), (0.086, 0.096), (-0.04, -0.02), "Pavonado"))
    obs.append(prism("Empunadura", [(-0.062, 0.02), (-0.016, 0.02), (-0.02, -0.12), (-0.064, -0.12)], -0.017, 0.017, "Polimero"))
    obs += mag("Cargador", -0.024, -0.058, -0.12, -0.2, "Fosfatado", half=0.013)
    obs += trigger_guard("Guardamonte", 0.04, -0.012, 0.018, -0.02, "Fosfatado")
    obs.append(box("Correa", (-0.006, 0.006), (0.0, 0.018), (0.08, 0.12), "Fosfatado"))
    return obs

def build_shotgun():
    """Escopeta recortada de dos cañones: cañones cortos, guardamanos de madera, empuñadura de pistola serrada."""
    obs = []
    for x in (-0.0135, 0.0135):
        obs += tube("Canon", x, 0.052, 0.02, 0.4, 0.0135, 0.0105, "Pavonado", 10)
    obs.append(box("Banda", (-0.005, 0.005), (0.064, 0.07), (0.03, 0.4), "Pavonado"))
    obs.append(prism("Guardamanos", [(0.1, 0.038), (0.27, 0.038), (0.265, 0.02), (0.25, 0.014), (0.11, 0.014)], -0.022, 0.022, "Madera"))
    obs.append(box("Cajon", (-0.026, 0.026), (0.02, 0.07), (-0.05, 0.03), "Pavonado", chamfer=0.006))
    obs.append(prism("Martillos", [(-0.06, 0.08), (-0.045, 0.084), (-0.04, 0.07), (-0.052, 0.066)], -0.02, 0.02, "Pavonado"))
    obs += trigger_guard("Guardamonte", 0.02, -0.03, 0.02, -0.016, "Pavonado")
    obs.append(prism("Empunadura", [(-0.05, 0.068), (-0.03, 0.02), (-0.036, -0.03), (-0.058, -0.104), (-0.1, -0.1),
                                    (-0.098, -0.04), (-0.09, 0.04), (-0.075, 0.07)], -0.019, 0.019, "Madera"))
    return obs

def build_ak():
    """AK corta (pistola): cajón con tapa, guardamanos de madera, cargador curvo, sin culata, freno de boca."""
    obs = []
    obs.append(prism("Cajon", [(-0.11, 0.018), (0.13, 0.018), (0.13, 0.07), (-0.09, 0.07), (-0.11, 0.06)], -0.024, 0.024, "Fosfatado"))
    obs.append(lathe("Tapa", [(-0.09, 0.0), (-0.09, 0.022), (0.12, 0.022), (0.12, 0.0)], "Fosfatado", 8, 0.0, 0.07))
    obs.append(box("Tope", (-0.018, 0.018), (0.02, 0.06), (-0.125, -0.11), "Pavonado"))
    obs.append(prism("Guardamanos", [(0.13, 0.054), (0.28, 0.054), (0.28, 0.03), (0.27, 0.016), (0.14, 0.012), (0.13, 0.02)],
                     -0.026, 0.026, "Madera"))
    obs.append(lathe("TuboGases", [(0.13, 0.0), (0.13, 0.017), (0.27, 0.017), (0.27, 0.0)], "Madera", 8, 0.0, 0.074))
    obs.append(box("BloqueGases", (-0.014, 0.014), (0.044, 0.094), (0.27, 0.3), "Pavonado"))
    obs.append(cyl("Canon", 0.0, 0.05, 0.28, 0.37, 0.01, "Pavonado", 8))
    obs += tube("Freno", 0.0, 0.05, 0.37, 0.41, 0.014, 0.006, "Pavonado", 8)
    obs.append(box("PuntoMira", (-0.012, 0.012), (0.05, 0.1), (0.33, 0.345), "Pavonado"))
    obs.append(box("Alza", (-0.014, 0.014), (0.07, 0.086), (0.1, 0.125), "Pavonado"))
    obs.append(curved_mag("Cargador", "Fosfatado", 0.065, 0.02, 0.19, 0.06, half=0.014, width=0.048))
    obs.append(pistol_grip("Empunadura", "Madera", front_top=(-0.012, 0.02), back_top=(-0.07, 0.02), half=0.016, beaver=False))
    obs += trigger_guard("Guardamonte", 0.03, -0.02, 0.018, -0.016, "Pavonado")
    obs.append(box("Selector", (0.024, 0.028), (0.03, 0.06), (-0.06, 0.06), "Pavonado"))
    return obs

def build_bat():
    rings = [(-0.12, 0.0), (-0.12, 0.026), (-0.108, 0.028), (-0.1, 0.017), (0.15, 0.019), (0.35, 0.026), (0.48, 0.032),
             (0.7, 0.034), (0.715, 0.03), (0.72, 0.0)]
    handle = lathe("Mango", [(-0.1, 0.0175), (0.13, 0.0195)], "Cinta", 10, 0.0, -0.07)
    return [lathe("Bate", rings, "MaderaClara", 10, 0.0, -0.07), handle]

def build_knife():
    obs = [prism("Mango", [(-0.06, -0.06), (0.04, -0.062), (0.045, -0.078), (-0.06, -0.082), (-0.066, -0.074)], -0.008, 0.008, "Madera"),
           box("Virola", (-0.009, 0.009), (-0.081, -0.059), (0.04, 0.05), "Hoja")]
    obs.append(prism("Hoja", [(0.05, -0.063), (0.155, -0.066), (0.16, -0.07), (0.05, -0.08)], -0.0018, 0.0018, "Hoja"))
    return obs

def build_bottle(broken=False):
    rings = [(-0.045, 0.0), (-0.045, 0.0135), (-0.035, 0.012), (0.04, 0.013), (0.075, 0.028), (0.09, 0.036), (0.25, 0.036),
             (0.256, 0.03), (0.258, 0.0)]
    if broken:
        rings = rings[:6]
        return [lathe("Botella", rings, "Vidrio", 10, 0.0, -0.07, jag=lambda a: 0.03 * abs(math.sin(a * 2.5)) + 0.012 * math.sin(a * 7))]
    return [lathe("Botella", rings, "Vidrio", 10, 0.0, -0.07)]

WEAPONS = {
    "pistola": lambda: build_pistol(),
    "pistola_auto": lambda: build_pistol("auto"),
    "revolver": build_revolver,
    "subfusil": build_smg,
    "subfusil_barato": build_cheap_smg,
    "subfusil_bolsillo": build_machine_pistol,
    "escopeta": build_shotgun,
    "ak_corta": build_ak,
    "bate": build_bat,
    "navaja": build_knife,
    "botella": lambda: build_bottle(False),
    "botella_rota": lambda: build_bottle(True),
}

# ---------------------------------------------------------------- piezas (2026-12-06)
# Las piezas que se montan en las armas (épica «personalizar las armas de fuego»), sencillas como en el prototipo: 2-4
# cajas o cilindros con las texturas del arma. Cada una se hace en su origen y Unity la coloca en el hueco de cada arma
# (WeaponModels.PartPlacement): el silenciador sale de la boca hacia delante (+z), el láser y la mira se apoyan en su
# base (y = 0), la culata sale hacia atrás (−z) y el cargador largo cuelga hacia abajo (−y) desde el pozo.
def build_suppressor():
    return tube("Silenciador", 0.0, 0.0, 0.0, 0.15, 0.017, 0.006, "Pavonado", 10) +         [cyl("Rosca", 0.0, 0.0, -0.01, 0.002, 0.009, "Pavonado", 8)]

def build_laser():
    return [box("Caja", (-0.011, 0.011), (-0.024, 0.0), (-0.025, 0.03), "Polimero", chamfer=0.003),
            cyl("Lente", 0.0, -0.012, 0.03, 0.034, 0.0055, "Anima", 8),
            box("Punto", (-0.003, 0.003), (-0.015, -0.009), (0.034, 0.036), "Rojo")]

def build_red_dot():
    return [box("Base", (-0.012, 0.012), (0.0, 0.008), (-0.03, 0.03), "Pavonado"),
            tube("Tubo", 0.0, 0.026, -0.022, 0.024, 0.016, 0.012, "Polimero", 10)[0],
            box("Pie", (-0.006, 0.006), (0.006, 0.012), (-0.01, 0.01), "Polimero")]

def build_stock():
    obs = []
    for x in (-0.016, 0.016):                                                         # dos varillas y una placa
        obs.append(cyl("Varilla", x, 0.0, -0.24, 0.0, 0.004, "Pavonado", 6))
    obs.append(prism("Cantonera", [(-0.255, -0.035), (-0.238, -0.035), (-0.238, 0.035), (-0.255, 0.035)], -0.022, 0.022, "Polimero"))
    return obs

def build_long_mag():
    return mag("CargadorLargo", 0.019, -0.019, 0.0, -0.22, "Fosfatado", half=0.0135)

def build_tape():
    # Cinta en la empuñadura: una funda fina; Unity la tiñe (negra, blanca o roja) y la pone en el agarre de cada arma.
    return [box("Cinta", (-0.019, 0.019), (-0.03, 0.03), (-0.026, 0.026), "Cinta", chamfer=0.004)]

PARTS = {
    "pieza_silenciador": build_suppressor,
    "pieza_laser": build_laser,
    "pieza_punto_rojo": build_red_dot,
    "pieza_culata": build_stock,
    "pieza_cargador_largo": build_long_mag,
    "cinta": build_tape,
}

# ---------------------------------------------------------------- montar
def box_uv(ob, scale=7.0):
    """UV por proyección de caja: cada cara toma el plano de su normal dominante (tamaño de la textura ~14 cm)."""
    me = ob.data
    bm = bmesh.new()
    bm.from_mesh(me)
    uv = bm.loops.layers.uv.verify()
    for f in bm.faces:
        n = f.normal
        ax = max(range(3), key=lambda i: abs(n[i]))
        for loop in f.loops:
            co = loop.vert.co
            if ax == 0:
                loop[uv].uv = (co.y * scale, co.z * scale)
            elif ax == 1:
                loop[uv].uv = (co.x * scale, co.z * scale)
            else:
                loop[uv].uv = (co.x * scale, co.y * scale)
    # lo redondo: alrededor y a lo largo (las vetas de la madera siguen el bate)
    if ob.get("round"):
        for f in bm.faces:
            for loop in f.loops:
                co = loop.vert.co
                a = math.atan2(co.z, co.x) / (2 * math.pi)
                loop[uv].uv = (a * 2, -co.y * scale)
    bm.to_mesh(me)
    bm.free()

def sharpen(ob, angle=35.0):
    """Todo liso salvo las aristas de más de 35° (sombreado facetado de PS2 en los cantos, suave en lo redondo)."""
    me = ob.data
    bm = bmesh.new()
    bm.from_mesh(me)
    lim = math.radians(angle)
    for f in bm.faces:
        f.smooth = True
    for e in bm.edges:
        if len(e.link_faces) == 2 and e.calc_face_angle(0) > lim:
            e.smooth = False
        elif len(e.link_faces) != 2:
            e.smooth = False
    bm.to_mesh(me)
    bm.free()

def assemble(wid, parts):
    coll = bpy.data.collections.new("Arma_" + wid)
    bpy.context.scene.collection.children.link(coll)
    for p in parts:
        coll.objects.link(p)
        box_uv(p)
        sharpen(p)
        p.data.materials.append(MATERIALS[p["mat"]])
    # una malla por arma (submallas por material)
    ctx = {"active_object": parts[0], "selected_editable_objects": parts, "selected_objects": parts}
    with bpy.context.temp_override(**ctx):
        bpy.ops.object.join()
    ob = parts[0]
    ob.name = "Arma_" + wid
    ob["arma"] = True
    return ob

def export(objs, parts):
    os.makedirs(OUT, exist_ok=True)
    data = {"weapons": [], "parts": []}
    images = {}
    for wid, ob in list(objs.items()) + list(parts.items()):
        me = ob.data
        me.calc_loop_triangles()
        normals = me.corner_normals
        uvl = me.uv_layers.active.data
        verts, norms, uvs = [], [], []
        index = {}
        subs = [[] for _ in me.materials]
        for tri in me.loop_triangles:
            corner = []
            for loop in tri.loops:
                vi = me.loops[loop].vertex_index
                n = normals[loop].vector
                u = uvl[loop].uv
                key = (vi, round(u.x, 4), round(u.y, 4), round(n.x, 3), round(n.y, 3), round(n.z, 3))
                if key not in index:
                    index[key] = len(verts) // 3
                    co = me.vertices[vi].co
                    verts += [-co.x, co.z, -co.y]
                    norms += [-n.x, n.z, -n.y]
                    uvs += [u.x, u.y]
                corner.append(index[key])
            subs[tri.material_index] += [corner[0], corner[2], corner[1]]
        textures, tris, starts = [], [], []
        for m, sub in zip(me.materials, subs):
            img = next(n for n in m.node_tree.nodes if n.type == "TEX_IMAGE").image
            textures.append(img.name)
            images[img.name] = img
            starts.append(len(tris))
            tris += sub
        data["parts" if wid in parts else "weapons"].append({"id": wid, "textures": textures, "vertices": verts, "normals": norms,
                                "uv": uvs, "triangles": tris, "submeshStarts": starts})
        print(f"{wid}: {len(verts) // 3} vértices, {len(tris) // 3} triángulos")
    with open(os.path.join(OUT, "armas.json"), "w", encoding="utf-8") as f:
        json.dump(data, f)
    for name, img in images.items():
        img.filepath_raw = os.path.join(OUT, name + ".png")
        img.file_format = "PNG"
        img.save()
    print("exportado a", OUT)

def build():
    clear()
    make_materials()
    objs = {}
    for i, (wid, fn) in enumerate(WEAPONS.items()):
        ob = assemble(wid, fn())
        ob.location = (1.0 + (i % 5) * 0.6, (i // 5) * 0.5, 1.0)   # en fila, lejos del personaje
        objs[wid] = ob
    parts = {}
    for i, (pid, fn) in enumerate(PARTS.items()):
        ob = assemble(pid, fn())
        ob.location = (1.0 + i * 0.4, -0.6, 1.0)
        parts[pid] = ob
    bpy.context.view_layer.update()
    if EXPORT:
        for ob in list(objs.values()) + list(parts.values()):
            ob.location = (0, 0, 0)
        export(objs, parts)
        for i, ob in enumerate(objs.values()):
            ob.location = (1.0 + (i % 5) * 0.6, (i // 5) * 0.5, 1.0)
        for i, ob in enumerate(parts.values()):
            ob.location = (1.0 + i * 0.4, -0.6, 1.0)
    return objs

build()
