# Manos con dedos y posturas (2026-11-30, petición del usuario: «no defines como tal la mano, lo suyo es que tuviese un
# movimiento natural con los dedos»). Lo ejecuta personaje_base.py en sus globales (usa ARM_X, surface…).
#
# Estilo PS2: palma, índice suelto (el del gatillo), los otros tres dedos juntos y el pulgar. La mano entera va con el
# hueso Mano (no hay huesos de dedo: el esqueleto sigue siendo el de 15 del juego); los dedos se doblan con shape keys,
# que el exportador pasa a blend shapes de Unity:
#   Indice_<lado>@25/@50/@75/@100, Dedos_<lado>@..., Pulgar_<lado>@...: cuánto se cierra cada grupo. 0 = reposo (algo
#   doblada, en cascada), 50 = agarre de un mango de HAND_HANDLE_R (calculado para que las falanges lo rodeen), 100 =
#   puño. Los fotogramas intermedios hacen que el dedo gire en arco al mezclar (y no se acorte, como pasaría con uno).
#   En el índice, 25 es el dedo en el gatillo.
#   Abrir_<lado>@100: la mano abierta (dedos estirados y el pulgar separado).
# El agarre normal es Dedos y Pulgar a 50; HAND_SOCKETS dice dónde queda el centro del mango en
# el espacio del hueso Mano (lo usa el IK del juego para poner la palma, no la muñeca, en el arma).
#
# Espacio de la mano (colgando, en reposo): D hacia la punta de los dedos (−Z), F hacia el pulgar (delante, −Y) y P hacia
# la palma (hacia el cuerpo: −X en la izquierda, +X en la derecha). La muñeca, en (ARM_X·lado, 0, HAND_WRIST_Z).

HAND_WRIST_Z = 0.845
HAND_LEVELS = (25, 50, 75, 100)
HAND_GRIP = 0.5                                   # nivel de Dedos/Pulgar del agarre de un mango
HAND_HANDLE_R = 0.018                             # radio del mango del agarre (3.6 cm)
HAND_SOCKETS = {}                                 # lado → datos del agarre (los rellena build_hand_v2)

# Palma: d (desde la muñeca), medio ancho (hacia F) y medio grueso (hacia P). Empieza dentro del antebrazo (que acaba
# en la muñeca con 0.037 × 0.027) para que al doblar la muñeca no se abra hueco.
PALM_ROWS = [(-0.022, 0.033, 0.022), (0.000, 0.036, 0.024), (0.018, 0.039, 0.022), (0.040, 0.041, 0.020),
             (0.062, 0.043, 0.018), (0.080, 0.043, 0.016), (0.092, 0.041, 0.012)]

# Dedos: centro en F, medio ancho, medio grueso, largo de las falanges, ángulos (grados, hacia la palma) en reposo y
# en el puño. Los tres juntos se doblan un poco más en reposo (en cascada: el meñique más que el índice).
HAND_FINGERS = {
    "Indice": dict(fc=0.0300, hw=0.0115, ht=0.0112, segs=(0.040, 0.025, 0.021), rest=(14, 24, 14), fist=(86, 100, 70)),
    "Dedos": dict(fc=-0.0115, hw=0.0300, ht=0.0115, segs=(0.039, 0.025, 0.020), rest=(24, 34, 20), fist=(94, 102, 72)),
}
HAND_FINGER_BASE_D = 0.082

# Pulgar: sale de la palma por delante, abajo de la muñeca; dirección de cada falange en (d, f, p) por postura.
THUMB_BASE = (0.016, 0.026, 0.010)
THUMB_SEGS = (0.040, 0.030, 0.024)
THUMB_RADII = (0.0150, 0.0135, 0.0120, 0.0100)
THUMB_DIRS = {
    "rest": [(0.75, 0.45, 0.48), (0.85, 0.22, 0.48), (0.90, 0.06, 0.42)],
    "grip": [(0.85, 0.05, 0.50), (0.60, -0.30, 0.75), (0.30, -0.60, 0.75)],   # cierra por encima del mango
    "fist": [(0.55, 0.38, 0.75), (0.30, -0.35, 0.88), (0.12, -0.85, 0.50)],
    "open": [(0.55, 0.83, 0.05), (0.68, 0.73, 0.00), (0.78, 0.62, 0.00)],
}


def _sgnpow(x, e):
    return math.copysign(abs(x) ** e, x)


def _nlerp(a, b, t):
    v = Vector(a) * (1 - t) + Vector(b) * t
    return v.normalized()


class _HandMesh:
    """Acumula vértices, caras y UV en un orden fijo (la misma topología para todas las posturas)."""

    def __init__(self):
        self.pos, self.faces, self.uvs = [], [], []

    def ring_tube(self, rings, tip=None, base_cap=None, u0=0.0, v_span=(0.0, 1.0)):
        n = len(rings[0])
        start = len(self.pos)
        for r in rings:
            self.pos += [tuple(p) for p in r]
        vs = [v_span[0] + (v_span[1] - v_span[0]) * i / (len(rings) - 1) for i in range(len(rings))]
        for i in range(len(rings) - 1):
            for j in range(n):
                k = (j + 1) % n
                a, b = start + i * n + j, start + i * n + k
                c, d = start + (i + 1) * n + k, start + (i + 1) * n + j
                self.faces.append((a, b, c, d))
                self.uvs.append(((u0 + j / n * 0.25, vs[i]), (u0 + (j + 1) / n * 0.25, vs[i]),
                                 (u0 + (j + 1) / n * 0.25, vs[i + 1]), (u0 + j / n * 0.25, vs[i + 1])))
        for center, ring_i, v in ((base_cap, 0, vs[0]), (tip, len(rings) - 1, vs[-1])):
            if center is None:
                continue
            ci = len(self.pos)
            self.pos.append(tuple(center))
            for j in range(n):
                k = (j + 1) % n
                self.faces.append((start + ring_i * n + j, start + ring_i * n + k, ci))
                self.uvs.append(((u0 + j / n * 0.25, v), (u0 + (j + 1) / n * 0.25, v), (u0 + (j + 0.5) / n * 0.25, v)))


def grip_angles(spec):
    """Ángulos de las tres articulaciones para que la línea media del dedo rodee un mango de HAND_HANDLE_R: el dedo
    sale tangente al círculo en el nudillo y cada falange es una cuerda (giro = media de los arcos que une)."""
    rc = HAND_HANDLE_R + spec["ht"]
    arcs = [2 * math.degrees(math.asin(min(0.99, L / (2 * rc)))) for L in spec["segs"]]
    return (arcs[0] / 2, (arcs[0] + arcs[1]) / 2, (arcs[1] + arcs[2]) / 2)


def finger_angles(spec, t):
    rest, grip, fist = spec["rest"], grip_angles(spec), spec["fist"]
    if t <= HAND_GRIP:
        k = t / HAND_GRIP
        return [r + k * (g - r) for r, g in zip(rest, grip)]
    k = (t - HAND_GRIP) / (1 - HAND_GRIP)
    return [g + k * (f - g) for g, f in zip(grip, fist)]


def _hand_geometry(side, curl):
    """Posiciones (y caras/UV, siempre iguales) de la mano en una postura. curl: Indice, Dedos, Pulgar (0..1) y Abrir."""
    W = Vector((ARM_X * side, 0.0, HAND_WRIST_Z))
    D, F, P = Vector((0, 0, -1)), Vector((0, -1, 0)), Vector((-side, 0, 0))

    def L(d, f, p):
        return W + D * d + F * f + P * p

    hm = _HandMesh()
    # palma (con el pulpejo del pulgar abultado en la palma, por delante)
    ths = [2 * math.pi * j / 12 for j in range(12)]
    rings = []
    for d, hw, ht in PALM_ROWS:
        ring = []
        for th in ths:
            c, s = math.cos(th), math.sin(th)
            f = hw * _sgnpow(c, 0.6)
            p = ht * _sgnpow(s, 0.75 if s > 0 else 0.5)          # el dorso, más plano
            p += 0.007 * math.exp(-((d - 0.03) / 0.02) ** 2) * max(s, 0) * max(c, 0) ** 1.5   # pulpejo del pulgar
            p += 0.003 * math.exp(-((d - 0.05) / 0.025) ** 2) * max(s, 0) * max(-c, 0)        # el del meñique
            ring.append(L(d, f, p))
        rings.append(ring)
    hm.ring_tube(rings, tip=L(PALM_ROWS[-1][0] + 0.004, 0, 0), base_cap=L(PALM_ROWS[0][0], 0, 0), u0=0.0)

    # dedos: anillos a cada lado de cada articulación (pliegue marcado), orientados con el ángulo acumulado
    open_ = curl.get("Abrir", 0.0)
    for name, spec in HAND_FINGERS.items():
        ang = finger_angles(spec, curl.get(name, 0.0))
        ang = [a * (1 - open_) + o * open_ for a, o in zip(ang, (-6, 0, 0))]
        hw, ht = spec["hw"], spec["ht"]

        def direction(a):
            r = math.radians(a)
            return D * math.cos(r) + P * math.sin(r), -D * math.sin(r) + P * math.cos(r)

        def ring(center, a, k=1.0):
            _, nrm = direction(a)
            pts = []
            for j in range(8):
                th = 2 * math.pi * j / 8
                pts.append(center + F * (hw * k * _sgnpow(math.cos(th), 0.55)) + nrm * (ht * k * _sgnpow(math.sin(th), 0.7)))
            return pts

        j0 = L(HAND_FINGER_BASE_D, spec["fc"], 0.0)
        a1 = ang[0]
        a2 = a1 + ang[1]
        a3 = a2 + ang[2]
        d1, _ = direction(a1)
        d2, _ = direction(a2)
        d3, _ = direction(a3)
        j1 = j0 + d1 * spec["segs"][0]
        j2 = j1 + d2 * spec["segs"][1]
        tip = j2 + d3 * spec["segs"][2]
        stations = [
            (j0 - d1 * 0.006, a1 * 0.5, 1.0), (j0 + d1 * 0.008, a1, 1.02), (j1 - d1 * 0.006, a1, 0.97),
            (j1 + d2 * 0.005, a2, 0.95), (j2 - d2 * 0.005, a2, 0.92), (j2 + d3 * 0.004, a3, 0.9),
            (tip - d3 * 0.007, a3, 0.82),
        ]
        rings = [ring(c, a, k) for c, a, k in stations]
        hm.ring_tube(rings, tip=tip + d3 * 0.002, base_cap=j0 - d1 * 0.008, u0=0.25 if name == "Indice" else 0.5)

    # pulgar
    t = curl.get("Pulgar", 0.0)
    dirs = []
    for k in range(3):
        v = (_nlerp(THUMB_DIRS["rest"][k], THUMB_DIRS["grip"][k], t / HAND_GRIP) if t <= HAND_GRIP
             else _nlerp(THUMB_DIRS["grip"][k], THUMB_DIRS["fist"][k], (t - HAND_GRIP) / (1 - HAND_GRIP)))
        if open_ > 0:
            v = _nlerp(v, THUMB_DIRS["open"][k], open_)
        dirs.append(D * v.x + F * v.y + P * v.z)
    b = L(*THUMB_BASE)
    joints = [b]
    for k in range(3):
        joints.append(joints[-1] + dirs[k] * THUMB_SEGS[k])
    stations = [(joints[0], dirs[0], THUMB_RADII[0]), (joints[1] - dirs[0] * 0.006, dirs[0], THUMB_RADII[1]),
                (joints[1] + dirs[1] * 0.005, dirs[1], THUMB_RADII[1] * 0.97), (joints[2] - dirs[1] * 0.005, dirs[1], THUMB_RADII[2]),
                (joints[2] + dirs[2] * 0.004, dirs[2], THUMB_RADII[2] * 0.96), (joints[3] - dirs[2] * 0.006, dirs[2], THUMB_RADII[3])]
    rings = []
    for c, tdir, r in stations:
        ref = D if abs(tdir.dot(D)) < 0.95 else F
        nrm = (ref - tdir * ref.dot(tdir)).normalized()
        bi = tdir.cross(nrm)
        rings.append([c + (nrm * math.cos(2 * math.pi * j / 6) + bi * math.sin(2 * math.pi * j / 6)) * r for j in range(6)])
    hm.ring_tube(rings, tip=joints[3] + dirs[2] * 0.002, base_cap=joints[0] - dirs[0] * 0.006, u0=0.75)
    return hm


def _grip_socket(side):
    """Dónde queda el centro del mango en el agarre (Dedos a HAND_GRIP): a HAND_HANDLE_R + grueso del dedo del nudillo,
    hacia la palma (ver grip_angles). En el espacio del hueso Mano, con ejes de Unity: axis es el eje del mango (del
    meñique al índice), palm la normal de la palma y fingers hacia dónde salen los dedos con la mano abierta."""
    spec = HAND_FINGERS["Dedos"]
    cd, cp = HAND_FINGER_BASE_D, HAND_HANDLE_R + spec["ht"]
    wb = Vector((ARM_X * side, 0.0, HAND_WRIST_Z))
    cb = wb + Vector((0, 0, -1)) * cd + Vector((-side, 0, 0)) * cp - Vector((0.235 * side, 0.0, 0.82))
    unity = lambda v: [round(-v.x, 5), round(v.z, 5), round(-v.y, 5)]
    return {"center": unity(cb), "axis": unity(Vector((0, -1, 0))), "palm": unity(Vector((-side, 0, 0))),
            "fingers": unity(Vector((0, 0, -1))), "radius": HAND_HANDLE_R}


def build_hand_v2(name, side):
    """Mano con dedos y sus shape keys (ver arriba). side 1 = izquierda (+X), −1 = derecha."""
    s = "Izq" if side > 0 else "Der"
    base = _hand_geometry(side, {})
    me = bpy.data.meshes.new(name + s)
    me.from_pydata(base.pos, [], base.faces)
    uv = me.uv_layers.new(name="UVMap")
    for poly, cuv in zip(me.polygons, base.uvs):
        for k, loop in enumerate(poly.loop_indices):
            uv.data[loop].uv = cuv[k]
    ob = bpy.data.objects.new(name + s, me)
    bpy.context.scene.collection.objects.link(ob)
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = True
    ob.shape_key_add(name="Basis", from_mix=False)
    keys = [("Indice", {"Indice": 1}), ("Dedos", {"Dedos": 1}), ("Pulgar", {"Pulgar": 1})]
    for group, _ in keys:
        for lvl in HAND_LEVELS:
            g = _hand_geometry(side, {group: lvl / 100})
            sk = ob.shape_key_add(name=f"{group}_{s}@{lvl}", from_mix=False)
            for i, p in enumerate(g.pos):
                sk.data[i].co = p
    g = _hand_geometry(side, {"Abrir": 1.0})
    sk = ob.shape_key_add(name=f"Abrir_{s}@100", from_mix=False)
    for i, p in enumerate(g.pos):
        sk.data[i].co = p
    HAND_SOCKETS[s] = _grip_socket(side)
    return ob


def hand_pose(ob, side_name, indice=0.0, dedos=0.0, pulgar=0.0, abrir=0.0):
    """Pone una postura en Blender (para mirarla): activa el fotograma más cercano de cada grupo."""
    kb = ob.data.shape_keys.key_blocks
    for k in kb:
        if k.name != "Basis":
            k.value = 0.0
    for group, v in (("Indice", indice), ("Dedos", dedos), ("Pulgar", pulgar)):
        if v <= 0:
            continue
        lvl = min(HAND_LEVELS, key=lambda L: abs(L - v * 100))
        kb[f"{group}_{side_name}@{lvl}"].value = 1.0
    if abrir > 0:
        kb[f"Abrir_{side_name}@100"].value = abrir
