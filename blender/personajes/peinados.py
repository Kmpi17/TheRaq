# Peinados y caras del personaje base. Lo ejecuta personaje_base.py (exec en sus globales).
# Peinados (Pelo_<Id>): cada uno es la parte que cae (Pelo_<Id>) y la que va pegada al cráneo (Pelo_<Id>_Cuero); con
# gorra, gorro, pañuelo o gorro de pescador el juego oculta la del cráneo y deja la que cae. Calvo = sin malla.
# Caras: Tex_Cara (la 0, la que lleva la cabeza) y Tex_Cara1..3; el juego cambia la textura de Cuerpo_Cabeza.
# Todo inventado y genérico de la época (2011-2014): trenzas pegadas, rastas con las puntas teñidas, degradado con el
# pelo corto arriba, twists/afro corto y la cabeza rapada; perilla, cara afeitada, barba corta, bigote con barba fina.

HAIR_IDS = ["Trenzas", "Rastas", "Degradado", "Twists"]

def hairline(th):
    """Altura de la línea del pelo alrededor de la cabeza (más alta en la frente, baja en la nuca)."""
    side = abs(th) / math.pi
    return 1.768 - 0.115 * side ** 1.4

# ---------------------------------------------------------------- texturas
def tex_scalp(name, base, rows=0, coil=0.0, fade=0.0):
    """Pelo pegado al cráneo. rows: rayas de trenzas pegadas (de delante atrás); coil: rizos; fade: la parte de abajo
    (v pequeño) se aclara hacia la piel, como un degradado."""
    u, v = grid()
    shade = 0.85 + noise(0.10) + blur_noise(16, 0.05)
    if rows:
        lane = np.abs(((u * rows) % 1.0) - 0.5) * 2
        shade = 0.9 + 0.6 * (1 - lane) * (0.75 + 0.25 * np.abs(np.sin(v * 2 * np.pi * 18 + (u * rows % 1.0) * 3)))
    if coil:
        shade += coil * (np.sin(u * 2 * np.pi * 60) * np.sin(v * 2 * np.pi * 24) > 0.3)
    rgb = paint(HAIR * 1.3, shade)
    if fade:
        t = np.clip((v - 0.0) / fade, 0, 1)[..., None]
        rgb = rgb * t + (SKIN * 0.55)[None, None, :] * (1 - t)
    if rows:
        rgb[lane > 0.85] = SKIN * 0.5
    return to_image(name, rgb)

def tex_dreads(name):
    """Rasta: cordón grueso retorcido, con las puntas (v alto) teñidas de castaño claro."""
    u, v = grid()
    twist = np.abs(np.sin(2 * np.pi * (v * 14 + u * 2)))
    shade = 0.75 + 0.5 * twist ** 2 + noise(0.06)
    rgb = paint(HAIR * 1.6, shade)
    tip = np.clip((v - 0.72) / 0.18, 0, 1)[..., None]
    return to_image(name, rgb * (1 - tip) + paint((0.42, 0.28, 0.14), shade) * tip)

FACE_TEX = 512   # 2026-12-15 (guía visual): la cara, a 512 px; a 256 la boca y los ojos ocupaban pocos píxeles

def tex_face_variant(name, variant):
    global TEX
    old, TEX = TEX, FACE_TEX
    try:
        return _tex_face_variant(name, variant)
    finally:
        TEX = old

def _tex_face_variant(name, variant):
    """Cara pintada como las de la referencia (luz delante, cuencas, ojos pequeños, labios gruesos) en cuatro
    versiones; el cráneo, rapado (sombra de pelo), para que vaya bien con cualquier peinado o con la cabeza rapada."""
    rng = np.random.default_rng(100 + variant)
    u, v = grid()
    shade = 1.0 + blur_noise(16, 0.03) + noise(0.008)
    side = np.minimum(abs(u - 0.5), 1 - abs(u - 0.5)) / 0.5
    # 2026-12-15 (guía visual): más clara y con más contraste, como las caras de la referencia: luz pintada en la
    # frente, la nariz y los pómulos; los lados y la nuca no se oscurecen tanto y bajo la mandíbula casi nada, para que
    # el cuello (Tex_Piel) tenga el mismo tono que la cara.
    shade += 0.04
    shade -= 0.10 * np.clip(side - 0.25, 0, 1)
    shade += 0.17 * gauss(u, v, 0.5, hv(1.765), 0.07, 0.03)
    for s in (-1, 1):
        shade += 0.15 * gauss(u, v, 0.5 + s * 0.075, hv(1.682), 0.03, 0.02)
    shade -= 0.07 * np.clip((hv(1.615) - v) / 0.12, 0, 1)
    rgb = paint(SKIN, shade)

    def put(mask, color, a=1.0):
        m = np.clip(mask, 0, 1)[..., None] * a
        rgb[:] = rgb * (1 - m) + np.asarray(color)[None, None, :] * m

    eye_w = (0.023, 0.025, 0.022, 0.021)[variant]       # algo mayores: el blanco se lee a 10 m
    eye_h = (0.0090, 0.0100, 0.0085, 0.0080)[variant]
    eye_u = (0.060, 0.058, 0.062, 0.060)[variant]
    brow = (0.013, 0.010, 0.014, 0.012)[variant]        # cejas gruesas
    for s in (-1, 1):
        cu, cv = 0.5 + s * eye_u, hv(1.709)
        put(gauss(u, v, cu, cv, 0.032, 0.018), SKIN * 0.62, 0.6)
        put(((u - cu) / eye_w) ** 2 + ((v - cv) / eye_h) ** 2 < 1, (0.88, 0.84, 0.78))
        put(((u - cu) / 0.0095) ** 2 + ((v - cv) / 0.0095) ** 2 < 1, (0.10, 0.06, 0.04))
        put((abs(u - cu) < eye_w + 0.002) & (v > cv + 0.004) & (v < cv + 0.012), (0.08, 0.05, 0.04))
        tilt = (u - cu) * s
        bmask = (abs(u - cu) < 0.032) & (abs(v - (cv + 0.088 - 0.25 * tilt)) < brow)
        if variant == 3 and s == 1:                    # corte en la ceja (moda de la época)
            bmask &= ~(abs(u - (cu + 0.010)) < 0.004)
        put(bmask, HAIR, 0.95)
        t = np.clip((v - hv(1.628)) / (hv(1.668) - hv(1.628)), 0, 1)
        put((abs(u - (0.5 + s * (0.052 - 0.025 * t))) < 0.006) & (v > hv(1.628)) & (v < hv(1.668)), SKIN * 0.72, 0.2)
    put(gauss(u, v, 0.5, hv(1.72), 0.012, 0.05), SKIN * 1.32, 0.7)     # caballete de la nariz con luz
    put(gauss(u, v, 0.5, hv(1.668), 0.010, 0.008), SKIN * 1.30, 0.6)   # punta de la nariz
    put(gauss(u, v, 0.5, hv(1.656), 0.03, 0.010), SKIN * 0.55, 0.7)
    lip = (0.030, 0.028, 0.031, 0.029)[variant]
    # labios gruesos: el de arriba oscuro, el de abajo más claro con un brillo mate, y la raya de la boca
    put(gauss(u, v, 0.5, hv(1.648), lip, 0.016) ** 0.7, (0.27, 0.15, 0.12), 0.85)
    put(gauss(u, v, 0.5, hv(1.634), lip - 0.002, 0.016) ** 0.7, (0.42, 0.25, 0.19), 0.8)
    put(gauss(u, v, 0.5, hv(1.631), lip * 0.5, 0.005), SKIN * 1.25, 0.35)
    put((abs(u - 0.5) < lip + 0.002) & (abs(v - hv(1.642)) < 0.004), (0.11, 0.05, 0.04), 0.95)
    stubble = np.clip(0.3 + blur_noise(32, 0.1), 0, 1)
    # zona de la barba con bordes suaves (sin rectángulos): mejillas bajas, mandíbula y barbilla
    beard_zone = np.clip((0.17 - np.abs(u - 0.5)) / 0.08, 0, 1) * np.clip((hv(1.668) - v) / 0.06, 0, 1)
    mouth = np.clip(1 - ((u - 0.5) / 0.036) ** 2 - ((v - hv(1.641)) / 0.012) ** 2, 0, 1)
    if variant == 0:                                   # bigote fino y perilla
        put(gauss(u, v, 0.5, hv(1.654), 0.035, 0.005), HAIR, 0.45)
        put(gauss(u, v, 0.5, hv(1.600), 0.028, 0.018), HAIR, 0.85)
        put(beard_zone * stubble * (1 - mouth), HAIR, 0.22)   # sombra de barba suave (no un bloque)
    elif variant == 1:                                 # afeitado
        put(beard_zone * stubble * (1 - mouth), HAIR, 0.15)
    elif variant == 2:                                 # barba corta cerrada
        put(beard_zone * (1 - mouth) * np.clip(0.6 + blur_noise(32, 0.15), 0, 1), HAIR, 0.85)
        put(gauss(u, v, 0.5, hv(1.654), 0.04, 0.006), HAIR, 0.8)
    else:                                              # bigote y barba fina por la mandíbula
        put(gauss(u, v, 0.5, hv(1.654), 0.038, 0.006), HAIR, 0.8)
        line = (abs(u - 0.5) < 0.16) & (np.abs(v - (hv(1.600) + 0.5 * np.abs(u - 0.5) ** 1.3)) < 0.010)
        put(line, HAIR, 0.85)
    # cráneo rapado: sombra de pelo por encima de la línea del pelo
    hair_z = 1.768 - 0.115 * side ** 1.4
    put((v > hv(hair_z)) * np.clip(0.8 + blur_noise(32, 0.1), 0, 1), HAIR * 1.5, 0.55)
    return to_image(name, rgb)

# ---------------------------------------------------------------- mallas
def scalp_shell(name, off, top_extra=0.0):
    return head_shell(name, 0.0, off, top_extra, cols=28, z0_fn=hairline)

def build_cornrows(head):
    """Trenzas pegadas: las hileras sobre el cráneo (Cuero) y lo que cae (suelto), por separado."""
    from mathutils.bvhtree import BVHTree
    bm = bmesh.new()
    bm.from_mesh(head.data)
    bm.transform(head.matrix_world)
    tree = BVHTree.FromBMesh(bm)
    center = Vector((0.0, 0.0, 1.695))
    rng = np.random.default_rng(11)
    scalp, hang = [], []
    rows = 13
    for k in range(rows):
        a = -1 + 2 * k / (rows - 1)
        lat = a * 1.05
        phi0 = math.radians(34 + 12 * abs(a) ** 2)
        phi1 = math.radians(205 - 60 * abs(a) ** 3)
        pts = []
        n = 11
        for i in range(n):
            phi = phi0 + (phi1 - phi0) * i / (n - 1)
            d = Vector((lat * (0.75 + 0.35 * i / (n - 1)), -math.cos(phi), math.sin(phi))).normalized()
            hit = tree.ray_cast(center, d)[0]
            if hit is not None:
                pts.append(hit + (hit - center).normalized() * 0.006)
        last = pts[-1]
        out = Vector((last.x, max(last.y, 0.0), 0.0))
        out = out.normalized() if out.length > 1e-4 else Vector((0, 1, 0))
        end_z = 1.50 + 0.04 * abs(a) + rng.uniform(-0.02, 0.02)
        scalp.append(tube("Trenza", [tuple(p) for p in pts], [0.0065] + [0.0085] * (len(pts) - 1), n=4, cap_end=False))
        hp = [pts[-2], last]
        for i in range(1, 5):
            t = i / 4
            hp.append(Vector((last.x, last.y, last.z + (end_z - last.z) * t)) + out * ((0.012 + 0.02 * abs(a)) * min(1, t * 2) + 0.006 * math.sin(t * 3)))
        hang.append(tube("Trenza", [tuple(p) for p in hp], [0.0085] * 2 + [0.0085 - 0.0025 * i / 4 for i in range(1, 5)], n=4))
    bm.free()
    return scalp, hang

def build_dreads():
    """Rastas: nacen en un anillo alrededor de la cabeza (por debajo de donde llega una gorra) y caen hasta la barbilla
    por los lados y hasta los hombros por detrás; arriba, unas cortas hacia atrás."""
    rng = np.random.default_rng(5)
    hang, top = [], []
    count = 26
    for k in range(count):
        th = -math.pi + 2 * math.pi * (k + 0.5) / count
        if abs(th) < 0.85:                             # delante de la cara, no
            continue
        z0 = max(hairline(th) + 0.02, 1.725)
        x, y, _ = head_point(z0, th)
        r = math.hypot(x, y)
        p0 = Vector((x, y, z0)) * 1.0
        p0 = Vector((x * (r + 0.012) / r, y * (r + 0.012) / r, z0))
        outv = Vector((x, y, 0)).normalized()
        back = abs(th) / math.pi
        end_z = 1.62 - 0.10 * back ** 1.5 + rng.uniform(-0.015, 0.015)
        pts = [p0 + Vector((0, 0, 0.008)) - outv * 0.004, p0]
        for i in range(1, 5):
            t = i / 4
            pts.append(p0 + outv * (0.020 * min(1, t * 1.5)) + Vector((0, 0, (end_z - z0) * t)))
        hang.append(tube("Rasta", [tuple(p) for p in pts], [0.010] * 3 + [0.0095, 0.009, 0.008], n=4))
    for k in range(10):                                # cortas en lo alto, peinadas hacia atrás
        a = -0.8 + 1.6 * (k % 5) / 4
        z = 1.80 - 0.02 * (k // 5)
        th = a * 0.6
        x, y, _ = head_point(z, th)
        p0 = Vector((x * 0.7, y * 0.5, z + 0.01))
        pts = [p0, p0 + Vector((0, 0.03, 0.015)), p0 + Vector((0.004 * a, 0.065, 0.005))]
        top.append(tube("Rasta", [tuple(p) for p in pts], [0.010, 0.010, 0.008], n=4))
    return top, hang

def build_hairstyles(arm, head):
    """Los cuatro peinados; el de las trenzas queda a la vista (el del jugador), los demás ocultos."""
    m_braid = material("Trenzas", tex_braids())
    m_rows = material("PeloTrenzasCuero", tex_scalp("Tex_PeloTrenzas", HAIR, rows=26))
    m_dread = material("Rastas", tex_dreads("Tex_Rastas"))
    m_scalp = material("PeloCuero", tex_scalp("Tex_PeloCuero", HAIR, coil=0.15))
    m_short = material("PeloCorto", tex_scalp("Tex_PeloCorto", HAIR, fade=0.35))
    m_twist = material("PeloTwists", tex_scalp("Tex_PeloTwists", HAIR, coil=0.45))
    out = []

    def finish_hair(name, obs, mat_, hide):
        for o in obs:
            if not o.data.materials:
                give(o, mat_)
        ob = join(name, obs) if len(obs) > 1 else obs[0]
        ob.name = name
        skin(ob, arm, ["Craneo"], top=1)
        if not name.endswith("_Cuero"):                # lo que cuelga va a medias con el cuello (antes, la columna)
            blend_weights(ob, lambda co: {"Cuello": 0.6 * clamp01((1.66 - co.z) / 0.12)})
        if hide:
            ob.hide_set(True); ob.hide_render = True
        out.append(ob)

    scalp, hang = build_cornrows(head)
    shell = scalp_shell("Cuero", 0.003)
    give(shell, m_rows)
    for o in scalp:
        give(o, m_braid)
    finish_hair("Pelo_Trenzas_Cuero", [shell] + scalp, m_braid, False)
    finish_hair("Pelo_Trenzas", hang, m_braid, False)

    top, hang = build_dreads()
    shell = scalp_shell("Cuero", 0.006, 0.008)
    give(shell, m_scalp)
    for o in top:
        give(o, m_dread)
    finish_hair("Pelo_Rastas_Cuero", [shell] + top, m_dread, True)
    finish_hair("Pelo_Rastas", hang, m_dread, True)

    finish_hair("Pelo_Degradado_Cuero", [scalp_shell("Cuero", 0.003, 0.010)], m_short, True)
    finish_hair("Pelo_Twists_Cuero", [scalp_shell("Cuero", 0.007, 0.010)], m_twist, True)

    for i in range(1, 4):                              # caras de más (texturas sueltas, las exporta el exportador)
        tex_face_variant("Tex_Cara%d" % i, i).use_fake_user = True
    return out
