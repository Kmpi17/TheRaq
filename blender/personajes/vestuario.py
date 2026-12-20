# Vestuario del personaje base: una malla por estilo de prenda del catálogo del juego (ClothingStyle en Clothing.cs).
# Lo ejecuta personaje_base.py (exec en sus globales: usa surface, lerp_table, cloth_folds, skin, transfer_weights…).
# Nombres: Ropa_<Estilo> y, si tiene partes, Ropa_<Estilo>_<Parte>. El juego enseña las del estilo puesto y tiñe los
# materiales cuya textura está en TINTED de exportar_unity.py (los demás van tal cual: suelas, cristales, la camiseta
# de debajo del chaleco…). Todas visten el mismo esqueleto y se mueven con lo que tienen debajo: el bajo de las de
# arriba toma los pesos del pantalón, y la parte alta de las mangas, los de la prenda.
# Ropa de la época (2011-2014, investigación en docs/npcs/ropa_epoca.md): sudaderas y plumíferos, chalecos de plumas,
# camisetas XL, polos, camisetas de baloncesto sobre camiseta, chaquetas universitarias, vaqueros anchos o pitillo
# amontonados, chándal ajustado, zapatillas bajas y altas, botas de trabajo color trigo, gorras planas, gorros de
# lana, de pescador, pañuelos, gafas de sol y cadenas gruesas.

# ---------------------------------------------------------------- prendas de arriba
def top_point(z, th, spec):
    """Como tee_point, con holgura (grow), caída (folds) y acolchado (quilt) de cada prenda."""
    g = spec.get("grow", 0.0)
    w = lerp_table(z, TEE_TZ, TEE_TW) + g
    f = lerp_table(z, TEE_TZ, TEE_TF) + g
    b = lerp_table(z, TEE_TZ, TEE_TB) + g
    s, c = math.sin(th), math.cos(th)
    e = 2.0 / 2.7
    x = w * math.copysign(abs(s) ** e, s)
    y = -f * math.copysign(abs(c) ** e, c) if c >= 0 else b * abs(c) ** e
    ft, fb = spec.get("folds", (0.006, 0.060))
    k = 1.0 + cloth_folds(th, z, 1.30, spec["hem"], ft, fb, spec.get("seed", 3)) * (1 - 0.6 * abs(s) ** 4)
    q = spec.get("quilt")
    if q:                                              # franjas del acolchado
        amp, step = q
        k += amp * (abs(math.sin(math.pi * (z - spec["hem"]) / step)) - 0.6)
    band = spec.get("band")
    if band:                                           # puño elástico en el bajo (sudadera, chaqueta)
        k -= band * clamp01(1 - (z - spec["hem"]) / 0.05)
    zz = z
    if spec.get("wavy_hem") and z <= spec["hem"] + 1e-4:
        zz += 0.010 * math.sin(3 * th + 1.0) + 0.006 * math.sin(5 * th + 2.0)
    return (x * k, y * k + 0.004, zz)

def build_top_body(name, spec):
    ths = front_angles(spec.get("cols", 40), 1.15)
    hem = spec["hem"]
    rows_z = [hem] + [z for z in TEE_ROWS if z > hem + 0.02]
    rows = [[top_point(z, th, spec) for th in ths[:-1]] for z in rows_z]
    us = [(th + math.pi) / (2 * math.pi) for th in ths]
    vs = [(z - rows_z[0]) / (rows_z[-1] - rows_z[0]) for z in rows_z]
    return surface(name, rows, us, vs)

# Mangas largas: de la muñeca al hombro (el brazo cuelga en ARM_X), algo más anchas en el codo.
LONG_SLEEVE = [(0.855, 0.262, 0.050), (0.875, 0.263, 0.057), (0.920, 0.264, 0.060), (0.980, 0.264, 0.064), (1.040, 0.265, 0.067),
               (1.065, 0.265, 0.067), (1.092, 0.265, 0.066), (1.120, 0.265, 0.066), (1.148, 0.265, 0.067), (1.180, 0.264, 0.070),
               (1.225, 0.262, 0.076), (1.275, 0.260, 0.083), (1.320, 0.254, 0.086),
               (1.360, 0.243, 0.082), (1.395, 0.226, 0.068), (1.425, 0.200, 0.048)]

def build_sleeve_spec(name, side, table, grow=0.0, folds=(0.004, 0.040), quilt=None, seed=8):
    ths = front_angles(14, 1.0)
    rows = []
    n = len(table)
    for i, (z, off, r) in enumerate(table):
        row = []
        for th in ths[:-1]:
            s, c = math.sin(th), math.cos(th)
            fold = cloth_folds(th, z, 1.36, table[0][0], folds[0], folds[1], seed + side)
            rr = (r + grow) * (1 + fold) * elbow_shape(z, c)
            if quilt:
                rr *= 1 + quilt[0] * (abs(math.sin(math.pi * (z - table[0][0]) / quilt[1])) - 0.6)
            zz = z
            if i == 0 and table[0][0] > 1.0:           # boca de manga corta: más larga por fuera
                zz += 0.008 * math.sin(2 * th + 0.5) - 0.010 * max(s * side, 0)
            drop = (0, 0, 0.4, 0.8, 0.2)[i - (n - 5)] if i >= n - 5 else 0.0
            zz -= 0.030 * max(s * side, 0) * drop       # hombro caído
            row.append((side * off + rr * s, -rr * c, zz))
        rows.append(row)
    us = [(th + math.pi) / (2 * math.pi) for th in ths]
    vs = [i / (n - 1) * 0.95 for i in range(n)]
    return surface(name, rows, us, vs)

def ring_band(name, rings, cols=20):
    """Anillos (z, cy, rx, ry) sueltos: cuellos, capuchas, puños."""
    ths = front_angles(cols, 1.0)
    rows = [[(rx * math.sin(th), cy - ry * math.cos(th), z) for th in ths[:-1]] for z, cy, rx, ry in rings]
    us = [(th + math.pi) / (2 * math.pi) for th in ths]
    vs = [i / (len(rings) - 1) for i in range(len(rings))]
    return surface(name, rows, us, vs)

def build_collar(name):
    """Cuello de solapas (polo, camisa): sube del escote y se dobla hacia fuera."""
    return ring_band(name, [(1.500, 0.004, 0.086, 0.080), (1.535, 0.006, 0.080, 0.074),
                            (1.552, 0.006, 0.084, 0.078), (1.528, 0.004, 0.100, 0.094)])

def build_hood(name):
    """Capucha bajada: se amontona alrededor del cuello, gruesa detrás."""
    return ring_band(name, [(1.455, 0.030, 0.140, 0.120), (1.500, 0.040, 0.125, 0.115),
                            (1.545, 0.052, 0.105, 0.105), (1.560, 0.060, 0.080, 0.082),
                            (1.520, 0.036, 0.075, 0.072)], cols=22)

def cut_armholes(ob, rx=0.08, rz=0.14, cx=0.25, cz=1.32):
    """Sisas (chaleco, camiseta de baloncesto): quita un óvalo alrededor de cada axila; el hombro queda."""
    cut_hidden(ob, lambda co: ((abs(co.x) - cx) / rx) ** 2 + ((co.z - cz) / rz) ** 2 > 1)

def finish_top(arm, body, sleeves, pants, extra=()):
    """Pesos de una prenda de arriba: tronco, faldón con los del pantalón, hombro a medias con el brazo, mangas."""
    skin_torso(body, arm)
    transfer_weights(body, pants, lambda co: 0.95 * clamp01((0.93 - co.z) / 0.17))
    for o in extra:
        skin(o, arm, ["Pecho", "Cuello", "Craneo"], {"Craneo": 0.3})
    if sleeves:
        skin_arm(sleeves, arm, 0.35)
        transfer_weights(sleeves, body, lambda co: clamp01((co.z - 1.29) / 0.10), k=4)

def make_top(arm, pants, name, mat, spec, sleeves=None, sleeve_mat=None, extra=()):
    body = build_top_body(name, spec)
    give(body, mat)
    sl = None
    if sleeves:
        table = SLEEVE if sleeves == "short" else LONG_SLEEVE
        parts = [build_sleeve_spec("Manga", x, table, spec.get("sleeve_grow", 0.0), spec.get("sleeve_folds", (0.004, 0.040)),
                                   spec.get("quilt"), spec.get("seed", 8)) for x in (1, -1)]
        for o in parts:
            give(o, sleeve_mat or mat)
        sl = join(name + "_Mangas", parts)
    for o in extra:
        if not o.data.materials:
            give(o, mat)
    finish_top(arm, body, sl, pants, extra)
    return [body] + ([sl] if sl else []) + list(extra)

def undershirt(arm, pants, prefix, mat):
    """Camiseta blanca de debajo (chaleco, camiseta de baloncesto): la XL, sin teñir."""
    obs = make_top(arm, pants, prefix + "_Camiseta", mat, {"hem": 0.68, "wavy_hem": True}, sleeves="short")
    v_neck(obs[0])
    return obs

# ---------------------------------------------------------------- pantalones
# Forma de la pierna (2026-12-14): cuánto se va hacia atrás el centro de la pernera por altura (muslo adelante, gemelo
# atrás), para que no sea un tubo.
LEG_Z = [0.02, 0.12, 0.30, 0.38, 0.46, 0.56, 0.66, 0.78]
LEG_Y = [0.000, 0.006, 0.014, 0.010, -0.002, -0.008, -0.008, 0.000]

# El bajo y el calzado (2026-12-20). Todo pantalón tiene que valer con todo calzado, así que la pernera se apoya en el
# contorno de los cuatro: termina donde descansa sobre el empeine y nunca se mete en ellos.
SHOE_SPECS = {
    "Sneakers": {},
    "HighTops": dict(collar=0.185, toe=0.112, sole=0.045, width=1.02, pad=0.010),
    "Boots": dict(collar=0.205, toe=0.118, sole=0.050, width=1.06, pad=0.006),
    "BootsOpen": dict(collar=0.200, toe=0.118, sole=0.050, width=1.06, pad=0.012),
}
HEM_TOP = 0.30        # por encima, la pernera no nota el calzado
HEM_STACK = (0.7, -0.6, 1.0, -0.5, 0.3)   # cuánto sale o se mete cada anillo de abajo
HEM_GAP = 0.008       # holgura de la tela sobre el calzado
_shoe_trees = {}

def leg_axis(z, th, side):
    """Centro de la pernera a esa altura y dirección en la que crece su radio."""
    return (Vector((side * 0.108, lerp_table(z, LEG_Z, LEG_Y), z)), Vector((math.sin(th), -0.97 * math.cos(th), 0.0)))

def shoe_reach(z, th, side):
    """Radio de pernera hasta donde llega, a esa altura y ángulo, el calzado que más abulta (0 si no hay)."""
    if side not in _shoe_trees:
        trees = []
        for spec in SHOE_SPECS.values():
            for ob in build_shoe_spec(side, **spec):
                trees.append(BVHTree.FromPolygons([v.co.copy() for v in ob.data.vertices], [tuple(p.vertices) for p in ob.data.polygons]))
                bpy.data.objects.remove(ob, do_unlink=True)
        _shoe_trees[side] = trees
    o, d = leg_axis(z, th, side)
    far, reach = 0.35, 0.0
    for tree in _shoe_trees[side]:
        hit = tree.ray_cast(o + d * far, -d, far * d.length)
        if hit[0] is not None:
            reach = max(reach, far - hit[3] / d.length)
    return reach

def hem_line(side, radius, spec, n=48):
    """Altura del bajo por ángulo: cae hasta la de reposo (hem: delante, lados, detrás) o hasta donde toca el calzado."""
    front, flank, back = spec.get("hem", (0.10, 0.055, 0.032))
    room = radius * spec.get("flare", 1.12)
    zs = []
    for j in range(n):
        c = math.cos(2 * math.pi * j / n)
        z = flank + (front - flank) * max(c, 0) ** 1.5 + (back - flank) * max(-c, 0)
        while z < 0.20 and shoe_reach(z, 2 * math.pi * j / n, side) + HEM_GAP > room:
            z += 0.003
        zs.append(z)
    for _ in range(3):                                 # suave, pero sin bajar de donde toca
        zs = [max(zs[j], (zs[j - 1] + 2 * zs[j] + zs[(j + 1) % n]) / 4) for j in range(n)]
    return lambda th: float(np.interp((th / (2 * math.pi) * n) % n, range(n + 1), zs + zs[:1]))

def pants_point(i, th, side, table, spec, hem):
    z, off, r = table[i]
    if z < HEM_TOP:                                    # los anillos de abajo se reparten entre la espinilla y el bajo
        low = hem(th)
        z = low + (z - table[0][0]) / (HEM_TOP - table[0][0]) * (HEM_TOP - low)
    s, c = math.sin(th), math.cos(th)
    front, back = max(c, 0), max(-c, 0)
    k = 1.0 + cloth_folds(th, z, 0.75, 0.15, spec.get("ft", 0.010), spec.get("fb", 0.045), spec.get("seed", 20) + side) \
        * clamp01((0.70 - z) / 0.06)
    st = spec.get("stack", 0.035)
    if i < len(HEM_STACK):                             # amontonado: un anillo sale y el siguiente se mete
        k += st * HEM_STACK[i] * (1 + 0.35 * math.sin(2 * th + i))
    if i < len(spec.get("cuff", ())):                  # puño elástico y tela embolsada encima
        k += spec["cuff"][i]
    k += 0.070 * g1(z, 0.465, 0.035) * front ** 2                                                  # rótula
    k -= 0.090 * g1(z, 0.455, 0.030) * back ** 1.5                                                 # corva
    k += 0.030 * (g1(z, 0.505, 0.014) + g1(z, 0.405, 0.014)) * back                                # pliegues de la corva
    k += 0.050 * g1(z, 0.320, 0.070) * back                                                        # gemelo
    pocket = spec.get("pocket")
    if pocket:                                         # bolsillo de pierna (caqui)
        k += pocket * g1(z, 0.56, 0.06) * max(s * side, 0) ** 3
    rr = r * k
    inner = max(-s * side, 0.0)
    rr *= 1.0 - spec.get("inner", 0.24) * inner ** 1.5 * clamp01((0.72 - z) / 0.25)
    if z < HEM_TOP:
        rr = max(rr, shoe_reach(z, th, side) + HEM_GAP)
    return (side * (off + 0.006) + rr * s, -rr * c * 0.97 + lerp_table(z, LEG_Z, LEG_Y), z)

def pants_table(bottom, knee, thigh):
    """Pernera por alturas: radio abajo, en la rodilla y en el muslo (arriba, bajo la prenda de arriba, se estrecha). Más
    anillos en la rodilla, que es donde dobla."""
    zs = [0.020, 0.060, 0.120, 0.200, 0.280, 0.350, 0.395, 0.428, 0.460, 0.492, 0.525, 0.570, 0.630]
    calf = knee + 0.35 * max(0.0, bottom - knee) + 0.003
    rs = np.interp(zs, [0.02, 0.12, 0.30, 0.46, 0.57, 0.63], [bottom, bottom * 0.97, calf, knee, 0.35 * knee + 0.65 * thigh, thigh])
    top = [(0.700, 0.098, min(0.104, thigh)), (0.780, 0.094, 0.098), (0.860, 0.090, 0.094), (0.930, 0.084, 0.090), (0.975, 0.080, 0.086)]
    return [(z, 0.102, float(r)) for z, r in zip(zs, rs)] + top

def make_pants(arm, name, mat, table, spec):
    legs = []
    for x in (1, -1):
        ths = front_angles(18, 1.0)
        hem = hem_line(x, table[0][2], spec)
        rows = [[pants_point(i, th, x, table, spec, hem) for th in ths[:-1]] for i in range(len(table))]
        us = [(th + math.pi) / (2 * math.pi) for th in ths]
        vs = [(z - table[0][0]) / (table[-1][0] - table[0][0]) for z, _, _ in table]
        o = surface("Pernera" + ("Izq" if x > 0 else "Der"), rows, us, vs)
        give(o, mat)
        skin_leg(o, arm, hem_follow=spec.get("follow", 0.75))
        legs.append(o)
    return join(name, legs)

# ---------------------------------------------------------------- calzado
def build_shoe_spec(side, collar=0.132, toe=0.112, sole=0.043, width=1.0, pad=0.0):
    """Zapatilla o bota desde la huella: collar = altura de la boca, toe = de la puntera, sole = grosor de la suela."""
    ths = front_angles(24, 1.2)
    us = [(th + math.pi) / (2 * math.pi) for th in ths]
    sole_rows = []
    for z, g in ((0.000, 0.965), (0.006, 1.000), (sole * 0.5, 1.020), (sole * 0.84, 1.025), (sole, 1.005)):
        sole_rows.append([(*shoe_outline(th, side, g * width), z + 0.006 * max(math.cos(th), 0) ** 3 * (z > sole * 0.7))
                          for th in ths[:-1]])
    so = surface("Suela", sole_rows, us, [0.0, 0.15, 0.5, 0.85, 1.0], cap_start=(side * 0.1, SHOE_YC, 0.0), smooth=False)
    rows = []
    ts = [0.0, 0.08, 0.2, 0.35, 0.5, 0.65, 0.8, 0.92, 1.0]
    ankle = min(collar, 0.135)                         # hasta aquí, el empeine; por encima, la caña sube recta
    for t in ts:
        row = []
        for th in ths[:-1]:
            s, c = math.sin(th), math.cos(th)
            x0, y0 = shoe_outline(th, side, 0.995 * width)
            z0 = sole - 0.003 + 0.006 * max(c, 0) ** 3
            rad = 0.046 + pad
            cx = side * 0.1 + rad * s
            cy = 0.000 - (0.060 + pad) * max(c, 0) + (0.050 + pad) * min(c, 0)
            cz = ankle + 0.010 * max(-c, 0) - 0.012 * max(c, 0)
            front = max(c, 0) ** 2
            px = x0 * 0.92 + cx * 0.08
            py = y0 * (0.92 - 0.27 * front) + cy * (0.08 + 0.27 * front)
            pz = ankle * (1 - front) + toe * front
            a, b, d = (1 - t) ** 2, 2 * t * (1 - t), t ** 2
            row.append((a * x0 + b * px + d * cx, a * y0 + b * py + d * cy, a * z0 + b * pz + d * cz))
        rows.append(row)
    vs = ts
    if collar > ankle:                                 # caña de la bota o de la zapatilla alta
        vs = [t * 0.74 for t in ts] + [0.88, 1.0]
        for f in (0.5, 1.0):
            rows.append([(x, y, z + (collar - ankle) * f) for x, y, z in rows[len(ts) - 1]])
    up = surface("Zapatilla", rows, us, vs)
    return so, up

def make_shoes(arm, name, upper_mat, sole_mat, **kw):
    parts = []
    for x in (1, -1):
        so, up = build_shoe_spec(x, **kw)
        give(up, upper_mat); give(so, sole_mat)
        parts += [up, so]
    shoes = join(name, parts)
    skin_foot(shoes, arm)
    if kw.get("collar", 0.132) > 0.15:                 # la caña alta va a medias con la espinilla
        blend_weights(shoes, lambda co: {("RodillaIzq" if co.x > 0 else "RodillaDer"): 0.5 * clamp01((co.z - 0.10) / 0.10)})
    return shoes

# ---------------------------------------------------------------- cabeza
def head_shell(name, z0, off, top_extra=0.0, cols=24, z0_fn=None, slouch=0.0):
    """Casquete sobre el cráneo desde z0 (o z0_fn(th)) hasta arriba, separado off (y más arriba top_extra)."""
    ths = front_angles(cols, 1.1)
    n = 8
    rows = []
    for i in range(n + 1):
        t = i / n
        row = []
        for th in ths[:-1]:
            zb = z0_fn(th) if z0_fn else z0
            z = zb + (HEAD_Z[-1] - 0.004 - zb) * t
            x, y, _ = head_point(z, th)
            r = math.hypot(x, y) or 1e-4
            o = off + top_extra * t ** 2
            k = (r + o) / r * (1 - 0.35 * t ** 3)      # cierra hacia la coronilla
            row.append((x * k, y * k + slouch * t ** 2, z + o * t ** 1.5 + top_extra * t ** 2))
        rows.append(row)
    us = [(th + math.pi) / (2 * math.pi) for th in ths]
    vs = [i / n for i in range(n + 1)]
    top = rows[-1]
    cz = max(p[2] for p in top) + 0.004
    cy = sum(p[1] for p in top) / len(top)
    return surface(name, rows, us, vs, cap_end=(0.0, cy, cz))

def flat_brim(name, z, y0, half_w, length, tilt, droop=0.0):
    """Visera plana (gorra): media luna delante de la frente, algo inclinada."""
    ths = [-1.15 + 2.3 * j / 12 for j in range(13)]
    rows = []
    for k in (0.0, 1.0):
        row = []
        for th in ths:
            ex = half_w * math.sin(th) * (1 + 0.1 * k)
            ey = y0 - (0.02 + length * k) * math.cos(th) ** 0.6
            row.append((ex, ey, z + tilt * k * math.cos(th) - droop * k * abs(math.sin(th))))
        rows.append(row)
    us = [j / 12 for j in range(13)]
    return surface(name, rows, us, [0.0, 1.0], closed=False, smooth=True)

def ring_brim(name, z, off_in, off_out, drop):
    """Ala alrededor (gorro de pescador): del borde de la copa hacia fuera y abajo."""
    ths = front_angles(24, 1.0)
    rows = []
    for k, d in ((off_in, 0.0), (off_out, drop)):
        row = []
        for th in ths[:-1]:
            x, y, _ = head_point(z, th)
            r = math.hypot(x, y)
            row.append((x * (r + k) / r, y * (r + k) / r, z - d))
        rows.append(row)
    us = [(th + math.pi) / (2 * math.pi) for th in ths]
    return surface(name, rows, us, [0.0, 1.0])

def head_ring(name, zs, off):
    """Banda alrededor de la cabeza (vuelta del gorro de lana) a esas alturas, separada off."""
    ths = front_angles(24, 1.0)
    rows = []
    for z in zs:
        row = []
        for th in ths[:-1]:
            x, y, _ = head_point(z, th)
            r = math.hypot(x, y)
            row.append((x * (r + off) / r, y * (r + off) / r, z))
        rows.append(row)
    us = [(th + math.pi) / (2 * math.pi) for th in ths]
    return surface(name, rows, us, [i / (len(zs) - 1) * 0.24 for i in range(len(zs))])

def make_head_item(arm, name, obs):
    ob = join(name, obs) if len(obs) > 1 else obs[0]
    ob.name = name
    skin(ob, arm, ["Craneo"], top=1)
    return ob

# ---------------------------------------------------------------- cara y cuello
def build_glasses(frame_mat, lens_mat):
    parts = []
    for sd in (-1, 1):
        cx, cz = sd * 0.037, 1.710
        y = -0.122
        ths = [2 * math.pi * j / 12 for j in range(12)]
        rim = [(cx + 0.028 * math.cos(a), y - 0.004 * math.cos(a) * sd, cz + 0.016 * math.sin(a) - 0.004 * (math.sin(a) < 0) * abs(math.cos(a)))
               for a in ths]
        lens = surface("Cristal", [rim, [(cx, y - 0.002, cz)] * 12], [j / 12 for j in range(13)], [0.0, 1.0])
        give(lens, lens_mat)
        frame = tube("Montura", rim + [rim[0]], [0.0028] * 13, n=4, cap_end=False)
        give(frame, frame_mat)
        temple = tube("Patilla", [(sd * 0.064, y + 0.004, cz + 0.008), (sd * 0.092, -0.06, 1.712), (sd * 0.098, 0.005, 1.700)],
                      [0.0025] * 3, n=4)
        give(temple, frame_mat)
        parts += [lens, frame, temple]
    bridge = tube("Puente", [(-0.012, -0.124, 1.714), (0.0, -0.127, 1.716), (0.012, -0.124, 1.714)], [0.0025] * 3, n=4)
    give(bridge, frame_mat)
    return parts + [bridge]

def chain_path(depth=0.196, low=1.300):
    """Cadena: rodea el cuello por detrás y cae por delante sobre el pecho."""
    pts = []
    for j in range(21):
        a = -math.pi + 2 * math.pi * j / 20          # −π detrás … 0 delante … π
        front = max(math.cos(a), 0.0)
        r = 0.080 + (depth - 0.080) * front ** 1.5
        z = 1.470 - (1.470 - low) * front ** 2.2
        pts.append((r * 1.05 * math.sin(a), -r * math.cos(a) + 0.01, z))
    return pts

def build_chain(name, mat, pendant_mat=None):
    pts = chain_path()
    obs = [tube("Cadena", pts, [0.0055] * len(pts), n=5, cap_end=False)]
    give(obs[0], mat)
    if pendant_mat:
        ths = [2 * math.pi * j / 10 for j in range(10)]
        y, z = -0.204, 1.262
        ring = [(0.024 * math.cos(a), y, z + 0.024 * math.sin(a)) for a in ths]
        back = [(p[0] * 0.9, y + 0.006, p[2]) for p in ring]
        disc = surface("Colgante", [[(0.0, y - 0.003, z)] * 10, ring, back, [(0.0, y + 0.006, z)] * 10],
                       [j / 10 for j in range(11)], [0.0, 0.3, 0.7, 1.0])
        give(disc, pendant_mat)
        obs.append(disc)
    ob = join(name, obs) if len(obs) > 1 else obs[0]
    ob.name = name
    return ob

# ---------------------------------------------------------------- texturas de las prendas
def shade_base(n=0.02, cells=8, amp=0.03):
    return 1.0 + noise(n) + blur_noise(cells, amp)

def tex_fleece(name, base):
    """Felpa (sudadera, chándal): sombra en costados, arrugas suaves y canalé en el bajo (v pequeño)."""
    u, v = grid()
    shade = shade_base(0.015, 16, 0.04)
    shade -= 0.10 * (gauss(u, v, 0.25, 0.5, 0.07, 0.6) + gauss(u, v, 0.75, 0.5, 0.07, 0.6))
    shade -= 0.06 * np.clip(np.sin(u * 2 * np.pi * 9 + v * 6), 0, 1) * (1 - v) * 0.6
    rib = (v < 0.07) * (0.5 + 0.5 * np.sin(u * 2 * np.pi * 70))
    shade -= 0.10 * rib
    return to_image(name, paint(base, shade))

def tex_puffer(name, base):
    """Plumífero: franjas acolchadas con costura oscura y brillo arriba de cada franja."""
    u, v = grid()
    shade = shade_base(0.01, 8, 0.02)
    band = (v * 9) % 1.0
    shade += 0.10 * np.sin(np.pi * band) - 0.05
    shade -= 0.25 * (band < 0.05)
    shade -= 0.08 * (gauss(u, v, 0.25, 0.5, 0.07, 0.6) + gauss(u, v, 0.75, 0.5, 0.07, 0.6))
    shade -= 0.30 * (np.abs(u - 0.5) < 0.004)          # cremallera
    return to_image(name, paint(base, shade))

def tex_twill(name, base, panels=0):
    """Sarga (caqui, gorra, pescador, camisa): hebra en diagonal, costuras de panel."""
    u, v = grid()
    shade = shade_base(0.02, 16, 0.04)
    shade += 0.03 * np.sin((u * 120 + v * 120) * np.pi)
    if panels:
        seam = np.abs(((u * panels) % 1.0) - 0.5) > 0.485
        shade -= 0.15 * seam
    shade -= 0.08 * (gauss(u, v, 0.25, 0.5, 0.05, 0.8) + gauss(u, v, 0.75, 0.5, 0.05, 0.8))
    return to_image(name, paint(base, shade))

def tex_knit(name, base):
    """Punto (gorro de lana): canalé vertical y vuelta del borde abajo."""
    u, v = grid()
    shade = shade_base(0.02, 16, 0.03)
    shade += 0.10 * np.sin(u * 2 * np.pi * 40)
    shade -= 0.12 * ((v > 0.22) & (v < 0.25))
    return to_image(name, paint(base, shade))

def tex_satin(name, base):
    u, v = grid()
    shade = shade_base(0.01, 8, 0.02) + 0.18 * np.sin(u * 2 * np.pi * 3 + v * 4) ** 2 - 0.08
    return to_image(name, paint(base, shade))

def tex_shirt(name, base):
    """Camisa: botonera delante (u = 0.5) con botones, bolsillos de pecho."""
    u, v = grid()
    shade = shade_base(0.02, 16, 0.04)
    shade -= 0.06 * (gauss(u, v, 0.25, 0.5, 0.06, 0.7) + gauss(u, v, 0.75, 0.5, 0.06, 0.7))
    shade -= 0.18 * (np.abs(np.abs(u - 0.5) - 0.012) < 0.002)
    btn = (np.abs(u - 0.5) < 0.006) & (((v * 8) % 1.0) < 0.05)
    shade -= 0.35 * btn
    for s in (-1, 1):
        pk = (np.abs(u - (0.5 + s * 0.07)) < 0.035) & (np.abs(v - 0.78) < 0.05)
        shade -= 0.08 * pk
        shade -= 0.15 * (np.abs(v - 0.83) < 0.003) * (np.abs(u - (0.5 + s * 0.07)) < 0.035)
    return to_image(name, paint(base, shade))

def tex_polo(name):
    """Polo de rayas anchas de colores (los colores van en la textura)."""
    u, v = grid()
    cols = np.array([(0.85, 0.80, 0.30), (0.20, 0.30, 0.55), (0.80, 0.80, 0.78), (0.55, 0.12, 0.12), (0.18, 0.40, 0.25)])
    idx = ((v * 9).astype(int)) % len(cols)
    rgb = cols[idx] * (shade_base(0.015, 16, 0.04))[..., None]
    rgb *= (1 - 0.08 * (gauss(u, v, 0.25, 0.5, 0.06, 0.7) + gauss(u, v, 0.75, 0.5, 0.06, 0.7)))[..., None]
    return to_image(name, rgb)

def tex_jersey(name, base):
    """Camiseta de baloncesto: malla con ribete en cuello y sisas y un número inventado delante y detrás."""
    u, v = grid()
    shade = shade_base(0.01, 8, 0.02) + 0.04 * ((np.sin(u * 2 * np.pi * 90) * np.sin(v * 2 * np.pi * 90)) > 0.5)
    shade -= 0.40 * (v > 0.95)
    shade -= 0.40 * ((np.abs(u - 0.25) < 0.012) | (np.abs(u - 0.75) < 0.012)) * (v > 0.75)
    # número "23"-like evitado: dos barras gruesas y un 0 (número 10 genérico)
    for cu in (0.5, 0.0, 1.0):
        one = (np.abs(u - (cu - 0.035)) < 0.010) & (np.abs(v - 0.62) < 0.10)
        ring = np.abs(np.sqrt(((u - (cu + 0.030)) / 0.030) ** 2 + ((v - 0.62) / 0.10) ** 2) - 0.75) < 0.22
        shade -= 0.45 * (one | ring)
    return to_image(name, paint(base, shade))

def tex_varsity(name, base):
    """Chaqueta universitaria: paño con puño, cuello y bajo de canalé a rayas y una letra inventada en el pecho."""
    u, v = grid()
    shade = shade_base(0.02, 16, 0.03)
    rib = v < 0.08
    shade -= 0.12 * rib * (0.5 + 0.5 * np.sin(u * 2 * np.pi * 70))
    shade += 0.35 * rib * ((v > 0.03) & (v < 0.045))
    letter = (np.abs(u - 0.43) < 0.03) & (np.abs(v - 0.80) < 0.06) & ~((np.abs(u - 0.43) < 0.012) & (v < 0.80))
    shade += 0.45 * letter
    shade -= 0.30 * (np.abs(u - 0.5) < 0.003)          # botones de presión
    return to_image(name, paint(base, shade))

def tex_leather(name, base):
    u, v = grid()
    shade = shade_base(0.03, 32, 0.05) + 0.06 * np.sin(u * 2 * np.pi * 5 + v * 3) ** 2
    return to_image(name, paint(base, shade))

def tex_boot(name, base):
    """Bota de trabajo de nobuk: rozaduras, pespuntes, cordones y cuello acolchado oscuro arriba."""
    u, v = grid()
    shade = shade_base(0.03, 16, 0.06)
    shade -= 0.12 * (np.sin(v * 2 * np.pi * 12) > 0.94)
    lace = (np.abs(u - 0.5) < 0.03) & (v > 0.45) & (((v * 14) % 1.0) < 0.3)
    shade -= 0.35 * lace
    shade -= 0.30 * (v > 0.9)
    return to_image(name, paint(base, shade))

def tex_hightop(name, base):
    u, v = grid()
    shade = 1.0 + noise(0.015)
    shade -= 0.10 * ((np.sin(u * 2 * np.pi * 14) > 0.92) | (np.sin(v * 2 * np.pi * 10) > 0.95))
    shade -= 0.14 * np.clip(0.2 - v, 0, 1) / 0.2
    strap = np.abs(v - 0.80) < 0.04                   # tira del tobillo
    shade -= 0.10 * strap
    lace = (np.abs(u - 0.5) < 0.025) & (v > 0.35) & (((v * 16) % 1.0) < 0.35)
    shade -= 0.25 * lace
    return to_image(name, paint(base, shade))

def tex_metal(name, base, links=True):
    u, v = grid()
    shade = 1.0 + 0.35 * np.sin(u * 2 * np.pi * 6) ** 2 - 0.15
    if links:
        shade -= 0.25 * (((v * 60) % 1.0) < 0.2)
    return to_image(name, paint(base, shade))

# ---------------------------------------------------------------- piezas de calidad (catálogo del 2026-12-16)
# docs/npcs/catalogo_ropa.md: cada prenda es otra malla u otra construcción pintada, con los colores de verdad en la
# textura (no se tiñen: no están en CLOTH_BASE). Todo inventado: sin marcas, logotipos ni números reales.
def stamp_rect(mask_u, mask_v, cu, cv, hu, hv):
    return (np.minimum(abs(mask_u - cu), 1 - abs(mask_u - cu)) < hu) & (abs(mask_v - cv) < hv)

def tex_leather_jacket(name):
    """Chaqueta de cuero marrón de los 2010: cuero con arrugas y brillo gastado, cremallera dorada delante, costuras
    de panel y parches bordados inventados (escudo, estrella, círculo con letra, número genérico) en pecho y espalda."""
    u, v = grid()
    base = np.array((0.30, 0.18, 0.11))
    shade = shade_base(0.03, 32, 0.06)
    crease = np.sin(u * 2 * np.pi * 7 + 2.5 * np.sin(v * 9)) * np.sin(v * 2 * np.pi * 5 + u * 4)
    shade += 0.10 * np.clip(crease, 0, 1) ** 3 - 0.06 * np.clip(-crease, 0, 1) ** 2      # arrugas: cresta clara, surco
    shade += 0.12 * gauss(u, v, 0.40, 0.70, 0.08, 0.20) + 0.12 * gauss(u, v, 0.60, 0.70, 0.08, 0.20)   # brillo del pecho
    shade -= 0.12 * (gauss(u, v, 0.25, 0.5, 0.06, 0.7) + gauss(u, v, 0.75, 0.5, 0.06, 0.7))           # costados
    seam = (np.abs(np.abs(u - 0.5) - 0.11) < 0.003) | (np.abs(v - 0.62) < 0.003) * (np.abs(u - 0.5) > 0.2)
    shade -= 0.22 * seam
    rgb = paint(base, shade)
    zip_ = np.abs(u - 0.5) < 0.006
    rgb[zip_] = np.array((0.78, 0.62, 0.28)) * (0.8 + 0.3 * ((v[zip_] * 90) % 1.0 > 0.5))[..., None]
    rib = v < 0.07                                                   # cintura de punto negro
    rgb[rib] = (np.array((0.07, 0.07, 0.08)) * (0.8 + 0.25 * np.sin(u[rib] * 2 * np.pi * 70))[..., None])
    # parches: (centro u, centro v, medio ancho, medio alto, color, forma)
    patches = [(0.40, 0.80, 0.045, 0.060, (0.62, 0.10, 0.10), "shield"), (0.61, 0.82, 0.040, 0.040, (0.85, 0.78, 0.55), "star"),
               (0.37, 0.45, 0.050, 0.050, (0.12, 0.20, 0.42), "circle"), (0.0, 0.68, 0.11, 0.10, (0.85, 0.80, 0.68), "back")]
    for cu, cv, hu, hv, col, shape in patches:
        du = np.minimum(abs(u - cu), 1 - abs(u - cu)) / hu
        dv = (v - cv) / hv
        if shape == "shield":
            m = (np.abs(du) < 1) & (dv < 1) & (dv > -1 + np.abs(du) ** 2 * 0.0) & (dv > np.abs(du) * 1.6 - 1.6)
        elif shape == "star":
            a = np.arctan2(dv, du); r = np.hypot(du, dv)
            m = r < 0.55 + 0.45 * np.cos(5 * a) ** 2
        elif shape == "circle":
            m = np.hypot(du, dv) < 1
        else:
            m = (np.hypot(du, dv * 1.2) < 1)
        edge = m & ~(np.hypot(du, dv) < 0.82) if shape != "star" else m & (np.hypot(du, dv) > 0.75)
        rgb[m] = np.array(col) * (0.92 + 0.08 * np.sin(u[m] * 2 * np.pi * 120))[..., None]   # bordado
        rgb[edge] = np.array((0.88, 0.80, 0.45))                                          # ribete
        if shape in ("circle", "back"):                                                   # letra inventada (una «K» de bloque)
            k = m & (((np.abs(du + 0.25) < 0.12) & (np.abs(dv) < 0.55)) | ((np.abs(np.abs(dv) - (du + 0.1) * 1.1) < 0.12) & (du > -0.15) & (du < 0.45)))
            rgb[k] = np.array((0.92, 0.88, 0.78))
    return to_image(name, rgb)

def tex_rib(name, color):
    u, v = grid()
    shade = shade_base(0.02, 16, 0.02) + 0.12 * np.sin(u * 2 * np.pi * 50)
    return to_image(name, paint(color, shade))

def smooth_field(cycles):
    """Ruido suave y sin costura (pasa-bajos de ruido blanco con la FFT): unas «cycles» manchas por lado. Media 0, desviación 1."""
    f = np.fft.fft2(RNG.normal(0.0, 1.0, (TEX, TEX)))
    k = np.fft.fftfreq(TEX) * TEX
    kk = np.hypot(*np.meshgrid(k, k))
    out = np.real(np.fft.ifft2(f * np.exp(-(kk / cycles) ** 2)))
    return (out - out.mean()) / (out.std() or 1.0)

def tex_camo(name):
    """Cargo de camuflaje boscoso: manchas de cuatro colores con borde irregular, sarga, costuras laterales, bolsillos de
    fuelle con solapa en el muslo y desgaste en rodilla y bajo."""
    u, v = grid()
    cols = [np.array(c) for c in ((0.46, 0.43, 0.30), (0.27, 0.33, 0.19), (0.42, 0.30, 0.18), (0.12, 0.12, 0.10))]
    rgb = np.broadcast_to(cols[0], (TEX, TEX, 3)).copy()
    for i, col in enumerate(cols[1:]):
        field = smooth_field(9) + 0.35 * smooth_field(22)          # manchas redondeadas con el borde roto
        rgb[field > 0.45 + 0.15 * i] = col
    shade = 1.0 + 0.03 * np.sin((u * 120 + v * 120) * np.pi) + noise(0.02)
    shade -= 0.18 * (np.abs(((u * 2) % 1.0) - 0.75) < 0.006)                         # costura de fuera
    for cu in (0.25, 0.75):                                                           # bolsillos de fuelle
        pocket = stamp_rect(u, v, cu, 0.60, 0.07, 0.10)
        shade -= 0.10 * pocket
        shade -= 0.25 * (stamp_rect(u, v, cu, 0.70, 0.075, 0.004) | (pocket & ~stamp_rect(u, v, cu, 0.60, 0.064, 0.092)))
        shade -= 0.12 * stamp_rect(u, v, cu, 0.69, 0.075, 0.018)                       # solapa
    shade += 0.10 * gauss(u, v, 0.5, 0.42, 0.10, 0.05) + 0.10 * gauss(u, v, 0.0, 0.42, 0.10, 0.05)   # rodilla gastada
    shade -= 0.12 * np.clip(0.06 - v, 0, 1) / 0.06
    return to_image(name, rgb * shade[..., None])

def tex_balaclava(name):
    """Pasamontañas negro de punto: canalé fino, bolitas del lavado y el borde de los ojos remallado."""
    u, v = grid()
    shade = shade_base(0.03, 16, 0.04) + 0.07 * np.sin(u * 2 * np.pi * 80) + 0.05 * (noise(1.0) > 2.2)
    shade -= 0.25 * (np.abs(v - 0.50) < 0.012) * (np.abs(u - 0.5) < 0.14)
    return to_image(name, paint((0.075, 0.075, 0.085), shade))

def tex_graphic_tee(name):
    """Camiseta negra con estampado frontal grande inventado, de serigrafía desvaída: un círculo con el perfil de unos
    bloques y las vías del tren, dos barras de letras y el borde cuarteado (no se lee ninguna palabra real)."""
    u, v = grid()
    base = np.array((0.075, 0.075, 0.08))
    shade = 1.0 + noise(0.02) + blur_noise(8, 0.04)
    shade -= 0.12 * (gauss(u, v, 0.25, 0.5, 0.06, 0.7) + gauss(u, v, 0.75, 0.5, 0.06, 0.7))
    rgb = paint(base, shade)
    du, dv = (u - 0.5) / 0.09, (v - 0.70) / 0.13
    ring = np.hypot(du, dv)
    crack = (blur_noise(32, 1.0) + 0.5 * noise(1.0)) > -0.35                     # tinta cuarteada
    skyline = (dv < -0.1 + 0.35 * (np.floor((du + 1) * 4) % 3 == 0) + 0.2 * (np.floor((du + 1) * 6) % 2)) & (dv > -0.55)
    tracks = (np.abs(dv + 0.62) < 0.05) | ((np.abs(dv + 0.62) < 0.12) & (np.abs(((du * 6) % 1.0) - 0.5) < 0.08))
    ink = ((np.abs(ring - 0.92) < 0.07) | ((ring < 0.85) & (skyline | tracks))) & crack
    bars = ((np.abs(v - 0.50) < 0.022) & (np.abs(u - 0.5) < 0.11) & ((((u - 0.39) / 0.022) % 1.0) < 0.78)) | \
           ((np.abs(v - 0.455) < 0.012) & (np.abs(u - 0.5) < 0.07) & ((((u - 0.43) / 0.014) % 1.0) < 0.7))
    rgb[ink | (bars & crack)] = np.array((0.80, 0.76, 0.66)) * (0.85 + 0.15 * blur_noise(16, 1.0))[ink | (bars & crack)][..., None]
    return to_image(name, rgb)

def tex_polo_emblem(name):
    """Polo blanco roto de piqué con un emblema bordado grande inventado en el pecho izquierdo (escudo con una corona de
    tres puntas y dos franjas), tapeta de dos botones y pliegues del faldón: el aire «preppy» de 2012-2013."""
    u, v = grid()
    base = np.array((0.90, 0.89, 0.85))
    shade = shade_base(0.015, 16, 0.03) + 0.03 * ((np.sin(u * 2 * np.pi * 110) * np.sin(v * 2 * np.pi * 110)) > 0.4)
    shade -= 0.08 * (gauss(u, v, 0.25, 0.5, 0.06, 0.7) + gauss(u, v, 0.75, 0.5, 0.06, 0.7))
    shade -= 0.14 * (np.abs(np.abs(u - 0.5) - 0.014) < 0.002) * (v > 0.84)              # tapeta
    shade -= 0.35 * (np.abs(u - 0.5) < 0.005) * ((np.abs(v - 0.88) < 0.008) | (np.abs(v - 0.93) < 0.008))
    rgb = paint(base, shade)
    du, dv = (u - 0.565) / 0.045, (v - 0.80) / 0.060                                    # pecho izquierdo
    shield = (np.abs(du) < 1) & (dv < 1) & (dv > np.abs(du) * 1.5 - 1.5)
    crown = (dv > 0.15) & (dv < 0.62) & (np.abs(du) < 0.62) & ((np.abs(np.abs(du) - 0.45) < 0.13) | (np.abs(du) < 0.12) | (dv < 0.32))
    bands = (np.abs(dv + 0.25) < 0.10) | (np.abs(dv + 0.55) < 0.08)
    navy, red, gold = np.array((0.10, 0.14, 0.30)), np.array((0.62, 0.10, 0.12)), np.array((0.82, 0.68, 0.32))
    stitch = (0.9 + 0.1 * np.sin(u * 2 * np.pi * 160 + v * 40))[..., None]
    rgb[shield] = (navy * stitch)[shield]
    rgb[shield & bands] = (red * stitch)[shield & bands]
    rgb[shield & crown] = (gold * stitch)[shield & crown]
    edge = shield & ~((np.abs(du) < 0.86) & (dv < 0.88) & (dv > np.abs(du) * 1.5 - 1.32))
    rgb[edge] = gold
    return to_image(name, rgb)

def tex_windbreaker(name):
    """Cortavientos de nailon de los 2010: bloques negro y blanco con una franja gris, nailon con brillo a vetas y
    arrugas finas, media cremallera con tirador y cordón en el bajo."""
    u, v = grid()
    blocks = np.where(v > 0.62, 0, np.where(v > 0.52, 1, 2))
    cols = np.array([(0.90, 0.90, 0.88), (0.45, 0.46, 0.48), (0.07, 0.07, 0.08)])
    rgb = cols[blocks]
    shade = 1.0 + noise(0.015) + 0.10 * np.sin(u * 2 * np.pi * 4 + v * 7) ** 8          # vetas de brillo
    crinkle = np.sin(u * 2 * np.pi * 23 + 4 * np.sin(v * 31)) * np.sin(v * 2 * np.pi * 17 + u * 9)
    shade += 0.06 * np.clip(crinkle, 0, 1) ** 3 - 0.05 * np.clip(-crinkle, 0, 1) ** 2
    shade -= 0.10 * (gauss(u, v, 0.25, 0.5, 0.06, 0.7) + gauss(u, v, 0.75, 0.5, 0.06, 0.7))
    shade -= 0.30 * ((np.abs(v - 0.62) < 0.004) | (np.abs(v - 0.52) < 0.004))            # costuras de los bloques
    rgb = rgb * shade[..., None]
    zipper = (np.abs(u - 0.5) < 0.005) & (v > 0.72)
    rgb[zipper] = np.array((0.15, 0.15, 0.16))
    rgb[(np.abs(u - 0.5) < 0.012) & (np.abs(v - 0.73) < 0.012)] = np.array((0.75, 0.75, 0.76))   # tirador
    rgb[v < 0.04] *= 0.6                                                                    # bajo con cordón
    return to_image(name, rgb)

def tex_ripped_skinny(name):
    """Pitillo gris lavado con rotos de 2014: hilos blancos cruzados en rodilla y muslo, agujeros que dejan ver la
    rodilla oscura, desgaste claro alrededor y el bajo amontonado."""
    u, v = grid()
    base = np.array((0.48, 0.49, 0.52))
    shade = 1.0 + blur_noise(32, 0.05) + noise(0.04) + 0.03 * np.sin(u * TEX * np.pi * 0.5 + v * 40)
    shade += 0.20 * gauss(u, v, 0.5, 0.66, 0.10, 0.14) + 0.18 * gauss(u, v, 0.5, 0.45, 0.08, 0.06)
    seam = np.minimum(abs(u - 0.25), abs(u - 0.75))
    shade -= 0.22 * (seam < 0.006)
    shade -= 0.12 * np.clip(0.03 - v, 0, 1) / 0.03
    rgb = paint(base, shade)
    for cu, cv, hu, hv in ((0.50, 0.455, 0.050, 0.030), (0.47, 0.66, 0.035, 0.018), (0.54, 0.72, 0.025, 0.012)):
        rip = (np.abs(u - cu) < hu) & (np.abs(v - cv) < hv)
        threads = rip & (np.sin((v - cv) * 2 * np.pi * 55 + 0.6 * np.sin(u * 90)) > 0.15)
        rgb[rip] = np.array((0.16, 0.11, 0.08))                                              # la rodilla por el roto
        rgb[threads] = np.array((0.88, 0.87, 0.84))                                          # hilos blancos
        fray = (np.abs(u - cu) < hu * 1.35) & (np.abs(v - cv) < hv * 1.5) & ~rip
        rgb[fray] = rgb[fray] * 1.25
    return to_image(name, np.clip(rgb, 0, 1))

def build_raised_hood(name):
    """Capucha puesta: holgada sobre la cabeza (3 cm, más en la coronilla y detrás), con la abertura de la cara recortada
    de la barbilla a la frente y el borde cayendo sobre el cuello y los hombros por detrás."""
    zs = [1.470, 1.520, 1.578, 1.610, 1.650, 1.690, 1.728, 1.760, 1.790, 1.810, HEAD_Z[-1] - 0.002]
    ths = front_angles(28, 1.1)
    rows = []
    for z in zs:
        row = []
        for th in ths[:-1]:
            zz = max(z, HEAD_Z[0])
            x, y, _ = head_point(zz, th)
            r = math.hypot(x, y) or 1e-4
            c = math.cos(th)
            off = 0.030 + 0.014 * max(-c, 0) + 0.010 * clamp01((z - 1.70) / 0.10)
            if z < HEAD_Z[0]:                                 # cuello: la tela cae ancha hasta los hombros (como la bajada)
                rx, ry, cy = {1.470: (0.150, 0.128, 0.032), 1.520: (0.118, 0.110, 0.030)}[z]
                row.append((rx * math.sin(th), cy - ry * c, z))
            else:
                k = (r + off) / r
                yy = y * k + 0.012 * max(-c, 0)
                if c < 0:                                     # por detrás no se mete bajo la nuca: tapa el cuello
                    yy = max(yy, 0.115 * -c)
                row.append((x * k, yy, z + (0.010 if z == zs[-1] else 0.0)))
        rows.append(row)
    us = [(th + math.pi) / (2 * math.pi) for th in ths]
    vs = [(z - zs[0]) / (zs[-1] - zs[0]) for z in zs]
    top = rows[-1]
    hood = surface(name, rows, us, vs, cap_end=(0.0, sum(p[1] for p in top) / len(top) + 0.01, max(p[2] for p in top) + 0.006))
    bm = bmesh.new(); bm.from_mesh(hood.data)
    face = [f for f in bm.faces if 1.578 < f.calc_center_median().z < 1.760 and f.calc_center_median().y < -0.03
            and abs(f.calc_center_median().x) < 0.080]
    bmesh.ops.delete(bm, geom=face, context='FACES')
    bm.to_mesh(hood.data); bm.free()
    return hood

def tex_cap_sticker(name):
    """Gorra plana negra de los 2010: sarga con costuras de panel, ojales, bordado blanco inventado delante (una corona
    de tres puntas sobre una barra) y botón arriba. La visera va aparte (tex_brim_sticker)."""
    u, v = grid()
    shade = shade_base(0.02, 16, 0.04) + 0.03 * np.sin((u * 120 + v * 120) * np.pi)
    shade -= 0.18 * (np.abs(((u * 6) % 1.0) - 0.5) > 0.488)
    shade -= 0.30 * ((np.hypot((u % (1 / 6)) * 6 - 0.5, (v - 0.70) * 6) < 0.09))          # ojales
    rgb = paint((0.07, 0.07, 0.08), shade)
    du, dv = (u - 0.5) / 0.07, (v - 0.40) / 0.16
    bar = (np.abs(du) < 1) & (np.abs(dv + 0.55) < 0.14)
    crown = (dv > -0.35) & (dv < 0.6) & (np.abs(du) < 0.9) & ((np.abs(np.abs(du) - 0.7) < 0.16) | (np.abs(du) < 0.15) | (dv < -0.05))
    rgb[bar | crown] = np.array((0.88, 0.87, 0.82)) * (0.9 + 0.1 * np.sin(u[bar | crown] * 2 * np.pi * 140))[..., None]
    return to_image(name, rgb)

def tex_brim_sticker(name):
    """Visera plana negra con la pegatina dorada redonda de la talla todavía puesta (se dejaba a propósito)."""
    u, v = grid()
    rgb = paint((0.07, 0.07, 0.08), shade_base(0.02, 16, 0.03))
    rgb[v < 0.06] *= 0.7                                                                    # costuras del borde
    d = np.hypot((u - 0.36) / 0.055, (v - 0.55) / 0.22)
    sticker = d < 1
    shine = 0.85 + 0.25 * np.cos((u - 0.36) * 60) ** 2
    rgb[sticker] = (np.array((0.86, 0.70, 0.30)) * shine[..., None])[sticker]
    rgb[sticker & (np.abs(d - 0.75) < 0.08)] = np.array((0.55, 0.42, 0.15))                 # aro de la pegatina
    return to_image(name, rgb)

def build_tongue(side):
    """Lengüeta de la bota sin atar: sale del empeine por delante del bajo del pantalón, sube y cae hacia delante."""
    pts = [(0.102, -0.120), (0.124, -0.124), (0.142, -0.132), (0.150, -0.144)]       # (z, y) del centro
    rows = []
    for i, (z, y) in enumerate(pts):
        w = 0.036 - 0.003 * i
        rows.append([(side * 0.1 + w * math.sin(a), y - 0.006 * math.cos(a), z) for a in
                     [-math.pi + 2 * math.pi * j / 8 for j in range(8)]])
    us = [j / 8 for j in range(9)]
    return surface("Lengueta", rows, us, [i / 3 for i in range(4)])

def make_open_boots(arm, upper_mat, sole_mat):
    """Botas de trabajo color trigo sin atar: la caña algo más abierta y la lengüeta fuera."""
    parts = []
    for x in (1, -1):
        so, up = build_shoe_spec(x, **SHOE_SPECS["BootsOpen"])
        tg = build_tongue(x)
        give(up, upper_mat); give(so, sole_mat); give(tg, upper_mat)
        parts += [up, so, tg]
    boots = join("Ropa_BootsOpen", parts)
    skin_foot(boots, arm)
    blend_weights(boots, lambda co: {("RodillaIzq" if co.x > 0 else "RodillaDer"): 0.5 * clamp01((co.z - 0.10) / 0.10)})
    return boots

def tex_boot_open(name):
    """Bota trigo de nobuk sin atar: rozaduras, pespuntes dobles, ojales de latón sin cordón arriba, los cordones sueltos
    colgando y el cuello acolchado oscuro."""
    u, v = grid()
    shade = shade_base(0.03, 16, 0.07) + 0.04 * blur_noise(32, 1.0)
    shade -= 0.10 * (np.abs(v - 0.30) < 0.006) + 0.10 * (np.abs(v - 0.33) < 0.006)    # pespunte doble de la puntera
    shade += 0.10 * gauss(u, v, 0.5, 0.25, 0.08, 0.10)                                  # puntera gastada
    rgb = paint((0.78, 0.58, 0.30), shade)
    for side in (-1, 1):                                                                # ojales de latón
        eye = (np.abs(u - (0.5 + side * 0.035)) < 0.008) & (v > 0.45) & ((((v - 0.45) * 14) % 1.0) < 0.35)
        rgb[eye] = np.array((0.80, 0.66, 0.30))
    lace = (np.abs(u - 0.5) < 0.03) & (v > 0.45) & (v < 0.62) & (((v * 14) % 1.0) < 0.3)  # solo abajo atada
    rgb[lace] = np.array((0.55, 0.40, 0.18))
    loose = (np.abs(u - 0.52 - 0.02 * np.sin(v * 30)) < 0.008) & (v > 0.62)              # cordón suelto
    rgb[loose] = np.array((0.60, 0.45, 0.20))
    rgb[v > 0.9] *= 0.45
    return to_image(name, rgb)

def tex_plate_carrier(name):
    """Chaleco portaplacas negro verdoso de cordura: filas de cinta MOLLE (bandas con pespuntes verticales), tres
    portacargadores delante abajo, un parche liso en el pecho (sin letras), cierres de velcro a los lados y bordes
    ribeteados. u = 0.5 es el centro de delante; 0 y 1, la espalda."""
    u, v = grid()
    shade = shade_base(0.02, 32, 0.05) + 0.03 * blur_noise(32, 1.0)
    rgb = paint((0.27, 0.29, 0.23), shade)
    rows = ((v * 14) % 1.0 < 0.42) & (v > 0.12) & (v < 0.78)
    tacks = ((u * 70) % 1.0) < 0.12
    rgb[rows] *= 0.70
    rgb[rows & tacks] *= 0.45
    front = np.abs(u - 0.5) < 0.16
    for k in (-1, 0, 1):                                                                   # portacargadores
        pouch = (np.abs(u - 0.5 - k * 0.055) < 0.024) & (v > 0.10) & (v < 0.42)
        rgb[pouch] = np.array((0.31, 0.33, 0.26)) * (0.9 + 0.2 * (v[pouch] > 0.36))[..., None]
        rgb[pouch & (np.abs(u - 0.5 - k * 0.055) > 0.021)] *= 0.55                         # costura del bolsillo
    patch = front & (np.abs(u - 0.5) < 0.07) & (np.abs(v - 0.64) < 0.06)
    rgb[patch] = np.array((0.11, 0.11, 0.10))
    side = (np.abs(u - 0.25) < 0.03) | (np.abs(u - 0.75) < 0.03)                         # velcro del costado
    rgb[side & (v < 0.5)] *= 0.7
    rgb[(v < 0.03) | (v > 0.96)] *= 0.55                                                  # ribete
    return to_image(name, rgb)

def block_letter(du, dv, letter):
    """Máscara de una letra de palo (R, I o P) en una celda de -1..1: para rótulos cortos sin fuente."""
    stem = (du > -0.9) & (du < -0.45)
    top = (dv > 0.65) & (dv < 1.0) & (du > -0.9) & (du < 0.7)
    mid = (np.abs(dv - 0.05) < 0.18) & (du > -0.9) & (du < 0.7)
    bowl = (du > 0.35) & (du < 0.8) & (dv > 0.0) & (dv < 1.0)
    inside = (np.abs(du) <= 1) & (np.abs(dv) <= 1)
    if letter == "I":
        return inside & (np.abs(du) < 0.25)
    if letter == "P":
        return inside & (stem | top | mid | bowl)
    leg = (dv < 0.0) & (np.abs(du - 0.05 + dv * 0.55) < 0.24)
    return inside & (stem | top | mid | bowl | leg)

def tex_memorial_tee(name):
    """Camiseta blanca de memorial: un retrato inventado y borroso (solo la silueta de
    una cabeza y unos hombros en gris, sin cara reconocible) dentro de un marco con nubes y dos alas, debajo «RIP» en letras de palo y una franja
    que hacen de fechas sin leerse. No es nadie real."""
    u, v = grid()
    base = np.array((0.92, 0.92, 0.90))
    shade = 1.0 + noise(0.015) + blur_noise(8, 0.03)
    shade -= 0.08 * (gauss(u, v, 0.25, 0.5, 0.06, 0.7) + gauss(u, v, 0.75, 0.5, 0.06, 0.7))
    rgb = paint(base, shade)
    ink = np.array((0.10, 0.10, 0.12))
    for i, letter in enumerate("RIP"):
        m = block_letter((u - (0.466 + 0.034 * i)) / 0.013, (v - 0.49) / 0.026, letter)
        rgb[m] = ink
    du, dv = (u - 0.5) / 0.062, (v - 0.64) / 0.11
    frame = (np.abs(du) < 1) & (np.abs(dv) < 1)
    clouds = np.clip(0.5 + 0.25 * smooth_field(5), 0.0, 1.0)
    rgb[frame] = (np.array((0.62, 0.70, 0.82)) * (0.85 + 0.25 * clouds)[..., None])[frame]
    head = np.hypot(du / 0.32, (dv - 0.28) / 0.30) < 1
    body = np.hypot(du / 0.72, (dv + 1.0) / 0.95) < 1                                 # hombros redondos
    person = frame & (head | body)
    rgb[person] = np.array((0.30, 0.30, 0.32)) * (0.9 + 0.2 * clouds[person])[..., None]
    for sgn in (-1, 1):                                                                  # alas
        wing = (np.hypot((u - 0.5 - sgn * 0.080) / 0.032, (v - 0.66) / 0.08) < 1) & (np.abs(du) >= 1)
        rgb[wing] = np.array((0.86, 0.86, 0.88)) * (0.80 + 0.20 * (np.cos((v[wing] - 0.66) * 160) > 0))[..., None]
    rgb[frame & ((np.abs(du) > 0.94) | (np.abs(dv) > 0.95))] = ink
    dates = ((np.abs(v - 0.445) < 0.009) & (np.abs(u - 0.5) < 0.06) & ((((u - 0.44) / 0.012) % 1.0) < 0.7))
    rgb[dates] = ink
    return to_image(name, rgb)

def build_balaclava(mat):
    """Pasamontañas de solo ojos: casquete de punto a 7 mm de la cabeza (sigue nariz y barbilla), cuello hasta la
    clavícula y la abertura de los ojos recortada en la malla, para que se vean los ojos de verdad."""
    # Filas apretadas en la nariz y los labios (si no, la nariz asoma entre dos filas) y bulto en las orejas.
    zs = [1.578, 1.597, 1.618, 1.636, 1.650, 1.664, 1.678, 1.690, 1.728, 1.753, 1.780, 1.800, HEAD_Z[-1] - 0.004]
    ths = front_angles(32, 1.3)
    rows = []
    for z in zs:
        row = []
        for th in ths[:-1]:
            x, y, _ = head_point(z, th)
            r = math.hypot(x, y) or 1e-4
            ear = 0.024 * g1(z, 1.698, 0.030) * g1(abs(th), 1.66, 0.40)
            k = (r + 0.008 + ear) / r
            row.append((x * k, y * k, z + (0.006 if z == zs[-1] else 0.0)))
        rows.append(row)
    us = [(th + math.pi) / (2 * math.pi) for th in ths]
    vs = [0.15 + 0.85 * (z - zs[0]) / (zs[-1] - zs[0]) for z in zs]
    top = rows[-1]
    shell = surface("Pasamontanas", rows, us, vs, cap_end=(0.0, sum(p[1] for p in top) / len(top), max(p[2] for p in top) + 0.003))
    bm = bmesh.new(); bm.from_mesh(shell.data)
    eyes = [f for f in bm.faces if 1.690 < f.calc_center_median().z < 1.728 and f.calc_center_median().y < -0.04
            and abs(f.calc_center_median().x) < 0.066]
    bmesh.ops.delete(bm, geom=eyes, context='FACES')
    bm.to_mesh(shell.data); bm.free()
    neck = ring_band("Pasamontanas_Cuello", [(1.440, 0.008, 0.098, 0.094), (1.485, 0.008, 0.086, 0.082),
                                              (1.530, 0.008, 0.080, 0.077), (1.586, 0.004, 0.078, 0.092)], cols=24)
    give(shell, mat); give(neck, mat)
    return [shell, neck]

def make_balaclava(arm, mat):
    """El casquete sigue al cráneo; el cuello pasa a la columna del cuello y, abajo, al pecho (como un cuello vuelto)."""
    ob = make_head_item(arm, "Ropa_Balaclava", build_balaclava(mat))
    blend_weights(ob, lambda co: {"Cuello": 0.6 * clamp01((1.585 - co.z) / 0.06), "Pecho": 0.8 * clamp01((1.49 - co.z) / 0.04)})
    return ob

def copy_object(src_name, new_name, mat):
    src = bpy.data.objects[src_name]
    ob = src.copy(); ob.data = src.data.copy(); ob.name = new_name; ob.data.name = new_name
    for c in src.users_collection:
        c.objects.link(ob)
    give(ob, mat)
    return ob

# ---------------------------------------------------------------- todo el vestuario
# Color con el que se pinta cada tejido (exportar_unity.py lo divide para dejarlo en gris y el juego lo tiñe).
CLOTH_BASE = {
    "Tex_Sudadera": (0.70, 0.70, 0.70), "Tex_Plumifero": (0.60, 0.60, 0.62), "Tex_Polo": (1.0, 1.0, 1.0),
    "Tex_Chaleco": (0.60, 0.60, 0.62), "Tex_Camisa": (0.70, 0.70, 0.70), "Tex_Baloncesto": (0.92, 0.92, 0.92),
    "Tex_Universitaria": (0.70, 0.70, 0.70), "Tex_Chandal": (0.70, 0.70, 0.70), "Tex_Caqui": (0.70, 0.70, 0.70),
    "Tex_VaqueroPitillo": (0.42, 0.53, 0.67), "Tex_Bota": (0.70, 0.70, 0.70), "Tex_ZapatillaAlta": (0.93, 0.93, 0.92),
    "Tex_GorroLana": (0.70, 0.70, 0.70), "Tex_Pescador": (0.80, 0.80, 0.78), "Tex_Panuelo": (0.70, 0.70, 0.70),
    "Tex_Montura": (0.80, 0.80, 0.80), "Tex_Metal": (0.90, 0.90, 0.90),
}

def build_wardrobe(arm, pants_proxy, mats):
    """Las prendas que no son las del conjunto de inicio. Todas ocultas (el juego enseña las del estilo puesto)."""
    m = {}
    def mat(key, img):
        m[key] = material("Ropa_" + key, img)
        return m[key]
    b = CLOTH_BASE
    mat("Sudadera", tex_fleece("Tex_Sudadera", b["Tex_Sudadera"]))
    mat("Plumifero", tex_puffer("Tex_Plumifero", b["Tex_Plumifero"]))
    mat("Polo", tex_polo("Tex_Polo"))
    mat("Chaleco", tex_puffer("Tex_Chaleco", b["Tex_Chaleco"]))
    mat("Camisa", tex_shirt("Tex_Camisa", b["Tex_Camisa"]))
    mat("Baloncesto", tex_jersey("Tex_Baloncesto", b["Tex_Baloncesto"]))
    mat("Universitaria", tex_varsity("Tex_Universitaria", b["Tex_Universitaria"]))
    mat("MangaCuero", tex_leather("Tex_MangaCuero", (0.86, 0.82, 0.72)))
    mat("Debajo", tex_flat("Tex_CamisetaDebajo", (0.90, 0.90, 0.88), 0.01))
    mat("Chandal", tex_fleece("Tex_Chandal", b["Tex_Chandal"]))
    mat("Caqui", tex_twill("Tex_Caqui", b["Tex_Caqui"]))
    mat("Pitillo", tex_twill("Tex_VaqueroPitillo", b["Tex_VaqueroPitillo"]))
    mat("Bota", tex_boot("Tex_Bota", b["Tex_Bota"]))
    mat("SuelaBota", tex_flat("Tex_SuelaBota", (0.20, 0.17, 0.14), 0.04))
    mat("ZapatillaAlta", tex_hightop("Tex_ZapatillaAlta", b["Tex_ZapatillaAlta"]))
    mat("GorroLana", tex_knit("Tex_GorroLana", b["Tex_GorroLana"]))
    mat("Pescador", tex_twill("Tex_Pescador", b["Tex_Pescador"], panels=6))
    mat("Panuelo", tex_satin("Tex_Panuelo", b["Tex_Panuelo"]))
    mat("Montura", tex_flat("Tex_Montura", b["Tex_Montura"], 0.01))
    mat("Cristal", tex_flat("Tex_Cristal", (0.03, 0.03, 0.04), 0.005))
    mat("Metal", tex_metal("Tex_Metal", b["Tex_Metal"]))
    mat("MetalColgante", tex_metal("Tex_MetalColgante", b["Tex_Metal"], links=False))

    out = []
    # Arriba. Sudadera: ancha, puño en el bajo, capucha bajada, manga larga.
    out += make_top(arm, pants_proxy, "Ropa_Hoodie", m["Sudadera"],
                    {"hem": 0.72, "grow": 0.010, "band": 0.05, "folds": (0.006, 0.040), "seed": 4, "sleeve_grow": 0.006},
                    sleeves="long", extra=[build_hood("Ropa_Hoodie_Capucha")])
    # Plumífero: hinchado, a franjas, cuello alto.
    out += make_top(arm, pants_proxy, "Ropa_Puffer", m["Plumifero"],
                    {"hem": 0.74, "grow": 0.032, "quilt": (0.05, 0.11), "folds": (0.002, 0.012), "seed": 5,
                     "sleeve_grow": 0.016, "band": 0.03},
                    sleeves="long", extra=[ring_band("Ropa_Puffer_Cuello", [(1.46, 0.004, 0.115, 0.108), (1.53, 0.004, 0.100, 0.094),
                                                                             (1.58, 0.006, 0.092, 0.088), (1.575, 0.006, 0.080, 0.076)])])
    # Polo: más corto, cuello de solapas, manga corta.
    out += make_top(arm, pants_proxy, "Ropa_Polo", m["Polo"], {"hem": 0.72, "grow": -0.004, "folds": (0.005, 0.035), "seed": 6},
                    sleeves="short", extra=[build_collar("Ropa_Polo_Cuello")])
    # Chaleco de plumas sobre camiseta blanca.
    vest = make_top(arm, pants_proxy, "Ropa_Vest", m["Chaleco"],
                    {"hem": 0.74, "grow": 0.034, "quilt": (0.05, 0.11), "folds": (0.002, 0.012), "seed": 7, "band": 0.03},
                    extra=[ring_band("Ropa_Vest_Cuello", [(1.46, 0.004, 0.118, 0.110), (1.53, 0.004, 0.102, 0.096),
                                                          (1.575, 0.006, 0.094, 0.090), (1.570, 0.006, 0.082, 0.078)])])
    # sin sisas recortadas: el chaleco tapa el arranque de la manga (recortar dejaba escalones)
    under = undershirt(arm, pants_proxy, "Ropa_Vest", m["Debajo"])
    cut_hidden(under[0], lambda co: co.z < 0.80)        # lo de debajo del chaleco no se ve: solo el faldón
    out += vest + under
    # Camisa (vaquera o de uniforme): cuello, botonera, manga larga.
    out += make_top(arm, pants_proxy, "Ropa_Shirt", m["Camisa"], {"hem": 0.70, "grow": -0.002, "folds": (0.005, 0.035), "seed": 9},
                    sleeves="long", extra=[build_collar("Ropa_Shirt_Cuello")])
    # Camiseta de baloncesto sobre camiseta blanca.
    jersey = make_top(arm, pants_proxy, "Ropa_Jersey", m["Baloncesto"], {"hem": 0.66, "grow": 0.016, "folds": (0.006, 0.05), "seed": 10})
    # la de baloncesto, igual: más holgada que la camiseta de debajo para que no asome
    under = undershirt(arm, pants_proxy, "Ropa_Jersey", m["Debajo"])
    cut_hidden(under[0], lambda co: co.z > 1.24)        # bajo la de baloncesto solo asoman hombros y cuello
    out += jersey + under
    # Chaqueta universitaria: cuerpo de paño (se tiñe) y mangas de cuero claro.
    out += make_top(arm, pants_proxy, "Ropa_Varsity", m["Universitaria"],
                    {"hem": 0.76, "grow": 0.018, "band": 0.05, "folds": (0.003, 0.020), "seed": 11, "sleeve_grow": 0.010},
                    sleeves="long", sleeve_mat=m["MangaCuero"],
                    extra=[ring_band("Ropa_Varsity_Cuello", [(1.47, 0.004, 0.108, 0.102), (1.52, 0.004, 0.094, 0.088),
                                                             (1.545, 0.006, 0.088, 0.083)])])

    # Abajo.
    out.append(make_pants(arm, "Ropa_Sweatpants", m["Chandal"], pants_table(0.074, 0.098, 0.112),
                          {"stack": 0.0, "fb": 0.010, "inner": 0.08, "seed": 21, "hem": (0.122, 0.122, 0.125), "flare": 1.32,
                           "cuff": (-0.02, 0.0, 0.16, 0.10), "follow": 0.9}))
    out.append(make_pants(arm, "Ropa_Khakis", m["Caqui"], pants_table(0.112, 0.112, 0.118),
                          {"stack": 0.030, "fb": 0.030, "pocket": 0.12, "seed": 22}))
    out.append(make_pants(arm, "Ropa_SkinnyJeans", m["Pitillo"], pants_table(0.080, 0.074, 0.090),
                          {"stack": 0.085, "fb": 0.015, "inner": 0.10, "seed": 23, "hem": (0.120, 0.112, 0.112), "flare": 1.20,
                           "follow": 0.85}))

    # Pies.
    out.append(make_shoes(arm, "Ropa_Boots", m["Bota"], m["SuelaBota"], **SHOE_SPECS["Boots"]))
    out.append(make_shoes(arm, "Ropa_HighTops", m["ZapatillaAlta"], mats["sole"], **SHOE_SPECS["HighTops"]))

    # Cabeza.
    beanie = [head_shell("Gorro", 1.700, 0.018, 0.014, slouch=0.010), head_ring("Vuelta", [1.696, 1.712, 1.738], 0.025)]
    for o in beanie:
        give(o, m["GorroLana"])
    out.append(make_head_item(arm, "Ropa_Beanie", beanie))
    bucket = [head_shell("Copa", 1.722, 0.020, 0.010), ring_brim("Ala", 1.724, 0.018, 0.075, 0.030)]
    for o in bucket:
        give(o, m["Pescador"])
    out.append(make_head_item(arm, "Ropa_BucketHat", bucket))
    durag = [head_shell("Panuelo", 1.700, 0.010, 0.002, z0_fn=lambda th: 1.700 - 0.040 * max(-math.cos(th), 0)),
             tube("Cola", [(0.03, 0.090, 1.700), (0.035, 0.115, 1.640), (0.04, 0.12, 1.560)], [0.012, 0.010, 0.008], n=4),
             tube("Cola", [(-0.03, 0.090, 1.700), (-0.035, 0.115, 1.640), (-0.04, 0.12, 1.560)], [0.012, 0.010, 0.008], n=4)]
    for o in durag:
        give(o, m["Panuelo"])
    out.append(make_head_item(arm, "Ropa_Durag", durag))

    # Cara y cuello.
    out.append(make_head_item(arm, "Ropa_Sunglasses", build_glasses(m["Montura"], m["Cristal"])))
    chain = build_chain("Ropa_Chain", m["Metal"])
    skin(chain, arm, ["Pecho"], top=1)
    pendant = build_chain("Ropa_ChainPendant", m["Metal"], m["MetalColgante"])
    skin(pendant, arm, ["Pecho"], top=1)
    out += [chain, pendant]

    # Piezas de calidad del catálogo nuevo (docs/npcs/catalogo_ropa.md, 2026-12-17). Colores en la textura.
    m["Cuero"] = material("Ropa_ChaquetaCuero", tex_leather_jacket("Tex_ChaquetaCuero"))
    m["PuntoNegro"] = material("Ropa_PuntoNegro", tex_rib("Tex_PuntoNegro", (0.07, 0.07, 0.08)))
    m["Camuflaje"] = material("Ropa_Camuflaje", tex_camo("Tex_Camuflaje"))
    m["Pasamontanas"] = material("Ropa_Pasamontanas", tex_balaclava("Tex_Pasamontanas"))
    m["Estampada"] = material("Ropa_Estampada", tex_graphic_tee("Tex_Estampada"))
    # Chaqueta de cuero: corta (a la cadera), recta y algo rígida, cintura y puños de punto, cuello de punto negro.
    out += make_top(arm, pants_proxy, "Ropa_LeatherJacket", m["Cuero"],
                    {"hem": 0.80, "grow": 0.020, "band": 0.035, "folds": (0.002, 0.014), "seed": 31, "sleeve_grow": 0.010,
                     "sleeve_folds": (0.003, 0.022)},
                    sleeves="long",
                    extra=[ring_band("Ropa_LeatherJacket_Cuello", [(1.462, 0.004, 0.112, 0.104), (1.505, 0.004, 0.098, 0.092),
                                                                   (1.535, 0.006, 0.090, 0.086), (1.530, 0.006, 0.084, 0.080)])])
    give(bpy.data.objects["Ropa_LeatherJacket_Cuello"], m["PuntoNegro"])
    # Cargo de camuflaje: recto y holgado, bolsillos de fuelle que abultan en el muslo, algo amontonado.
    out.append(make_pants(arm, "Ropa_CamoCargo", m["Camuflaje"], pants_table(0.106, 0.106, 0.118),
                          {"stack": 0.045, "fb": 0.040, "pocket": 0.16, "seed": 24}))
    # Pasamontañas (incursiones y atracos).
    out.append(make_balaclava(arm, m["Pasamontanas"]))
    # Camiseta estampada: la XL de inicio con el estampado (misma malla, otra construcción pintada).
    m["NegroLiso"] = material("Ropa_NegroLiso", tex_flat("Tex_NegroLiso", (0.075, 0.075, 0.08), 0.02))
    out += [copy_object("Ropa_Tee", "Ropa_TeeGraphic", m["Estampada"]),
            copy_object("Ropa_Tee_Mangas", "Ropa_TeeGraphic_Mangas", m["NegroLiso"])]   # el estampado, solo delante

    # Segunda tanda (2026-12-17): polo con emblema, cortavientos de nailon y pitillo con rodillas rotas.
    m["PoloEmblema"] = material("Ropa_PoloEmblema", tex_polo_emblem("Tex_PoloEmblema"))
    m["Cortavientos"] = material("Ropa_Cortavientos", tex_windbreaker("Tex_Cortavientos"))
    m["PitilloRoto"] = material("Ropa_PitilloRoto", tex_ripped_skinny("Tex_PitilloRoto"))
    m["BlancoPique"] = material("Ropa_BlancoPique", tex_flat("Tex_BlancoPique", (0.90, 0.89, 0.85), 0.015))
    out += [copy_object("Ropa_Polo", "Ropa_PoloEmblem", m["PoloEmblema"]),
            copy_object("Ropa_Polo_Mangas", "Ropa_PoloEmblem_Mangas", m["BlancoPique"]),
            copy_object("Ropa_Polo_Cuello", "Ropa_PoloEmblem_Cuello", m["BlancoPique"])]
    # Cortavientos: holgado y fino (caída de nailon), bajo con cordón, manga larga, cuello alto de cremallera.
    out += make_top(arm, pants_proxy, "Ropa_Windbreaker", m["Cortavientos"],
                    {"hem": 0.74, "grow": 0.016, "band": 0.02, "folds": (0.007, 0.050), "seed": 33, "sleeve_grow": 0.008,
                     "sleeve_folds": (0.006, 0.050)},
                    sleeves="long",
                    extra=[ring_band("Ropa_Windbreaker_Cuello", [(1.462, 0.004, 0.106, 0.098), (1.510, 0.004, 0.094, 0.088),
                                                                 (1.545, 0.006, 0.088, 0.084), (1.540, 0.006, 0.082, 0.078)])])
    out.append(copy_object("Ropa_SkinnyJeans", "Ropa_SkinnyRipped", m["PitilloRoto"]))
    # Sudadera con la capucha puesta (de noche, con nieve): el cuerpo de la sudadera y la capucha sobre la cabeza.
    hood_up = make_top(arm, pants_proxy, "Ropa_HoodieUp", m["Sudadera"],
                       {"hem": 0.72, "grow": 0.010, "band": 0.05, "folds": (0.006, 0.040), "seed": 4, "sleeve_grow": 0.006},
                       sleeves="long")
    raised = build_raised_hood("Ropa_HoodieUp_Capucha")
    give(raised, m["Sudadera"])
    skin(raised, arm, ["Craneo"], top=1)
    blend_weights(raised, lambda co: {"Cuello": 0.5 * clamp01((1.60 - co.z) / 0.05), "Pecho": 0.9 * clamp01((1.53 - co.z) / 0.05)})
    out += hood_up + [raised]
    # Chaleco portaplacas de la policía sobre camiseta negra de manga larga (2026-12-17).
    m["Portaplacas"] = material("Ropa_Portaplacas", tex_plate_carrier("Tex_Portaplacas"))
    out += make_top(arm, pants_proxy, "Ropa_TacticalVest", m["Portaplacas"],
                    {"hem": 0.86, "grow": 0.030, "folds": (0.001, 0.006), "seed": 17, "band": 0.02})
    m["AzulMarino"] = material("Ropa_AzulMarino", tex_flat("Tex_AzulMarino", (0.09, 0.11, 0.19), 0.03))
    out += make_top(arm, pants_proxy, "Ropa_TacticalVest_Camiseta", m["AzulMarino"], {"hem": 0.70, "folds": (0.004, 0.03), "seed": 18},
                    sleeves="long")
    # Camiseta de memorial (RIP) con retrato inventado y borroso (2026-12-17).
    m["Memorial"] = material("Ropa_Memorial", tex_memorial_tee("Tex_Memorial"))
    m["BlancoLiso"] = material("Ropa_BlancoLiso", tex_flat("Tex_BlancoLiso", (0.92, 0.92, 0.90), 0.02))
    out += [copy_object("Ropa_Tee", "Ropa_TeeMemorial", m["Memorial"]),
            copy_object("Ropa_Tee_Mangas", "Ropa_TeeMemorial_Mangas", m["BlancoLiso"])]
    # Gorra plana con la pegatina y botas trigo sin atar (2026-12-17).
    m["GorraPlana"] = material("Ropa_GorraPlana", tex_cap_sticker("Tex_GorraPlana"))
    m["ViseraPegatina"] = material("Ropa_ViseraPegatina", tex_brim_sticker("Tex_ViseraPegatina"))
    crown = head_shell("Copa", 1.733, 0.016, 0.010)
    brim = flat_brim("Visera", 1.742, -0.088, 0.084, 0.078, 0.006)
    give(crown, m["GorraPlana"]); give(brim, m["ViseraPegatina"])
    out.append(make_head_item(arm, "Ropa_CapSticker", [crown, brim]))
    m["BotaAbierta"] = material("Ropa_BotaAbierta", tex_boot_open("Tex_BotaAbierta"))
    out.append(make_open_boots(arm, m["BotaAbierta"], m["SuelaBota"]))
    for o in out:
        o.hide_set(True); o.hide_render = True
    return out
