# Pulido de los ciclos de andar, trotar y esprintar (fase 4 del plan de animaciones, 2026-12-14). Después de
# clips_unity.py y poses.py, en sus globales:
#   pulir_todos(bpy.data.objects["Esqueleto"])              # deja las acciones
#   pulir_todos(bpy.data.objects["Esqueleto"], guardar=True)  # y los JSON de Assets/animations/blender
#
# Parte siempre de `originales/<clip>.json` (el clip de Mixamo ya horneado): se puede repetir sin pulir lo ya pulido.
# Qué hace, en este orden:
#   1. costura: suaviza los fotogramas de alrededor del salto del bucle;
#   2. pies: detecta los apoyos, aplana el pie que pisa (los clips venían con él de puntillas: 15° andando y hasta 55°
#      corriendo, y de ahí las rodillas a 50°), quita lo que resbala el punto que pisa (talón o punta) y sube el pie si la suela se mete
#      en el suelo (el pie es rígido: sin dedos, de puntas la zapatilla se hundía 10-15 cm);
#      La punta es la bola del pie: de ahí en adelante, los dedos los dobla el juego (BodyHelpers);
#   3. peso: la pelvis se va sobre la pierna que apoya, cae del lado de la que vuela y bota lo que se pida;
#   4. retraso: hombro, codo, mano y cabeza llegan un poco tarde, cada uno más que el anterior;
#      En las carreras el braceo se hace de cero (`BRACEO`);
#   5. piernas rehechas con IK y la rodilla como bisagra (a "Sprint Forward" le giraba la espinilla 90° sobre su eje).

import math
import os

import bpy
from mathutils import Quaternion, Vector

ORIGINALES = r"E:/gtachiraq/blender/animaciones/originales"
SOLE_HEEL, SOLE_TOE = Vector((0, -ANKLE_H, -0.08)), Vector((0, -ANKLE_H, 0.12))
VUELO = 0.018  # m de más a mitad del vuelo
I = {b: i for i, b in enumerate(BONES)}

# plano: cabeceo (grados) del pie a mitad del apoyo; alto: cuánto sube la pelvis (m).
# balanceo (m) y caída (grados) de la pelvis, bote (x el del clip), fotogramas de retraso y tope de puntas (grados).
PULIDO = {
    "Walking":        dict(balanceo=0.020, caida=2.0, bote=0.72, hombro=0.5, codo=1.2, mano=2.0, cabeza=1.5, puntas=34, plano=1, alto=0.012),
    "Swagger Walk":   dict(balanceo=0.026, caida=2.5, bote=1.10, hombro=0.6, codo=1.4, mano=2.4, cabeza=2.0, puntas=32, plano=1, alto=0.004),
    "Jogging (1)":    dict(balanceo=0.012, caida=1.5, bote=0.90, hombro=0.4, codo=0.9, mano=1.4, cabeza=1.0, puntas=42, plano=6, alto=0),
    "Running":        dict(balanceo=0.012, caida=1.5, bote=1.10, hombro=0.3, codo=0.7, mano=1.1, cabeza=0.8, puntas=45, plano=12, alto=0.01),
    "Sprint Forward": dict(balanceo=0.008, caida=1.0, bote=1.15, hombro=0.2, codo=0.5, mano=0.9, cabeza=0.6, puntas=48, plano=16, alto=0.015),
}

# Braceo de las carreras: el brazo respecto al tronco. atras/adelante: grados del hombro en cada extremo; codo: flexión
# atrás y adelante; abierto: separación del cuerpo; dentro: cuánto mete el antebrazo hacia el centro al ir adelante.
BRACEO = {
    "Jogging (1)":    dict(atras=38, adelante=14, codo=(82, 96), abierto=9, dentro=10),
    "Running":        dict(atras=48, adelante=24, codo=(84, 102), abierto=9, dentro=12),
    "Sprint Forward": dict(atras=58, adelante=42, codo=(78, 108), abierto=8, dentro=12),
}


# ---------- Señales cíclicas ----------

def _gauss(sigma):
    r = max(1, int(math.ceil(sigma * 3)))
    w = [math.exp(-0.5 * (i / sigma) ** 2) for i in range(-r, r + 1)]
    t = sum(w)
    return r, [x / t for x in w]


def suave(v, sigma):
    """Media gaussiana cíclica de una lista de números o vectores."""
    r, w = _gauss(sigma)
    n = len(v)
    out = []
    for k in range(n):
        acc = v[0] * 0.0
        for j, wj in enumerate(w):
            acc = acc + v[(k + j - r) % n] * wj
        out.append(acc)
    return out


def suave_q(q, sigma):
    r, w = _gauss(sigma)
    n = len(q)
    out = []
    for k in range(n):
        ref = q[k]
        acc = Vector((0, 0, 0, 0))
        for j, wj in enumerate(w):
            x = q[(k + j - r) % n]
            v = Vector((x.w, x.x, x.y, x.z))
            if x.dot(ref) < 0:
                v = -v
            acc += v * wj
        out.append(Quaternion(acc).normalized())
    return out


def en(q, t):
    """Cuaternión de la lista cíclica en el fotograma t (con decimales)."""
    n = len(q)
    a = math.floor(t)
    p, s = q[a % n].copy(), q[(a + 1) % n].copy()
    if p.dot(s) < 0:
        s.negate()
    return p.slerp(s, t - a)


def coser(q, ancho=4):
    """Suaviza solo alrededor de la costura (entre el último fotograma y el primero)."""
    n = len(q)
    s = suave_q(q, 1.3)
    out = []
    for k in range(n):
        d = min(k + 0.5, n - k - 0.5)  # distancia a la costura
        w = max(0.0, 1.0 - d / ancho)
        a, b = q[k].copy(), s[k]
        if a.dot(b) < 0:
            a.negate()
        out.append(a.slerp(b, w))
    return out


def tramos(on):
    """Tramos cíclicos de apoyo: [(inicio, longitud)]."""
    n = len(on)
    if all(on) or not any(on):
        return []
    out = []
    for k in range(n):
        if on[k] and not on[k - 1]:
            m = 0
            while on[(k + m) % n]:
                m += 1
            out.append((k, m))
    return out


def rellenar(valor, runs, n):
    """En el vuelo, de lo que había al despegar a lo que hará falta al pisar, con aceleración suave."""
    for i, (a, m) in enumerate(runs):
        end, nxt = a + m - 1, runs[(i + 1) % len(runs)][0]
        gap = (nxt - end) % n or n
        for j in range(1, gap):
            t = j / gap
            t = t * t * (3 - 2 * t)
            valor[(end + j) % n] = valor[end % n] * (1 - t) + valor[nxt % n] * t


# ---------- Pies ----------

def angulos(f):
    """Guiñada, cabeceo (puntas abajo, positivo) y alabeo del pie, en grados."""
    z = f @ Z
    yaw, pitch = math.atan2(z.x, z.z), math.asin(max(-1, min(1, -z.y)))
    rest = (Quaternion(Y, yaw) @ Quaternion(X, pitch)).inverted() @ f
    roll = 2 * math.atan2(rest.z, rest.w)
    roll = (roll + math.pi) % (2 * math.pi) - math.pi
    return math.degrees(yaw), math.degrees(pitch), math.degrees(roll)


def desde_angulos(yaw, pitch, roll):
    return Quaternion(Y, math.radians(yaw)) @ Quaternion(X, math.radians(pitch)) @ Quaternion(Z, math.radians(roll))


def tope_suave(v, tope):
    """Por encima del tope solo pasa la quinta parte."""
    return tope + (v - tope) * 0.2 if v > tope else v


def arreglar_pie(ankle, foot, n, stride, tope, plano):
    """(tobillos, rotaciones del pie, apoyos) con el pie que pisa plano y quieto y la suela por encima del suelo. El avance va en z."""
    rot = list(foot)
    heel = [a + f @ SOLE_HEEL for a, f in zip(ankle, rot)]
    toe = [a + f @ SOLE_TOE for a, f in zip(ankle, rot)]
    low = [min(h.y, t.y) for h, t in zip(heel, toe)]

    def step(p, k):
        """Lo que se ha movido en horizontal un punto desde el fotograma anterior."""
        d = p[k] - p[k - 1]
        if k == 0:
            d = d + Vector((0, 0, stride))
        return Vector((d.x, 0, d.z))

    speed = stride / n
    slip = [step(heel if heel[k].y < toe[k].y else toe, k) for k in range(n)]
    on = [low[k] < 0.03 and slip[k].length < 0.55 * speed for k in range(n)]
    for k in range(n):  # huecos de un fotograma
        if not on[k] and on[k - 1] and on[(k + 1) % n]:
            on[k] = True
    runs = [(a, m) for a, m in tramos(on) if m >= 3]
    on = [False] * n
    for a, m in runs:
        for j in range(m):
            on[(a + j) % n] = True
    # El pie plano a mitad de cada apoyo; en el vuelo solo queda parte de la corrección.
    ang = [angulos(f) for f in foot]
    bias = [0.0] * n
    for a, m in runs:
        mid = sorted(ang[(a + j) % n][1] for j in range(m // 5, max(m // 5 + 1, m * 3 // 5)))
        for j in range(m):
            bias[(a + j) % n] = plano - mid[len(mid) // 2]
    if runs:
        rellenar(bias, runs, n)
    weight = suave([1.0 if o else 0.0 for o in on], 1.5)
    rot = []
    for (yaw, pitch, roll), b, w in zip(ang, bias, weight):
        pitch = tope_suave(pitch + b * (0.4 + 0.6 * w), tope)
        pitch = -tope_suave(-pitch, 20)
        rot.append(desde_angulos(yaw, pitch, roll * (0.6 - 0.45 * w)))
    rot = suave_q(rot, 0.6)
    heel = [a + f @ SOLE_HEEL for a, f in zip(ankle, rot)]
    toe = [a + f @ SOLE_TOE for a, f in zip(ankle, rot)]
    low = [min(h.y, t.y) for h, t in zip(heel, toe)]
    slip = [step(heel if heel[k].y < toe[k].y else toe, k) for k in range(n)]
    fix = [Vector((0, 0, 0)) for _ in range(n)]
    lift = [0.0] * n
    for a, m in runs:
        acc = Vector((0, 0, 0))
        vals = []
        for j in range(m):
            if j:
                acc = acc - slip[(a + j) % n]
            vals.append(acc.copy())
        mean = sum(vals, Vector((0, 0, 0))) / m
        for j in range(m):
            fix[(a + j) % n] = vals[j] - mean
            lift[(a + j) % n] = -low[(a + j) % n]
    if runs:
        rellenar(fix, runs, n)
        rellenar(lift, runs, n)
        for i, (a, m) in enumerate(runs):  # en el vuelo, la suela pasa algo más alta
            gap = (runs[(i + 1) % len(runs)][0] - (a + m - 1)) % n or n
            for j in range(1, gap):
                lift[(a + m - 1 + j) % n] += VUELO * 4 * (j / gap) * (1 - j / gap)
    need = [max(0.0, (0.0 if on[k] else 0.012) - low[k]) for k in range(n)]
    lift = [max(l, d) for l, d in zip(lift, need)]
    soft = suave(lift, 0.8)
    lift = [lift[k] if on[k] else max(soft[k], need[k]) for k in range(n)]
    out = [ankle[k] + fix[k] + Vector((0, lift[k], 0)) for k in range(n)]
    # El pie que vuela, sin tirones al despegar, al pisar ni en la costura (en el sitio: sin el avance).
    local = [p - Vector((0, 0, stride * k / n)) for k, p in enumerate(out)]
    flying = suave(local, 0.8)
    for k in range(n):
        if not on[k]:
            p = flying[k] + Vector((0, 0, stride * k / n))
            p.y = max(p.y, ankle[k].y + need[k])
            out[k] = p
    return out, rot, on


def bracear(legs, pelvis, n, p, cycles):
    """Rotaciones de hombros, codos y manos de una carrera: cada brazo va con la pierna contraria. Los clips de Mixamo
    traían los codos abiertos y los antebrazos cruzados delante, como si llevara un rifle (queja del usuario, 2026-12-14)."""
    ahead = [legs["Der"][0][k].z - legs["Izq"][0][k].z for k in range(n)]   # pie derecho delante: brazo izquierdo delante
    ahead = suave(ahead, 0.06 * n / cycles)
    top = max(abs(x) for x in ahead)
    out = {}
    for s, side in (("Izq", -1), ("Der", 1)):
        sh, el, ha = [], [], []
        for k in range(n):
            t = -side * ahead[k] / top                     # 1 delante, −1 detrás
            u = 0.5 + 0.5 * t
            pitch = -p["atras"] + (p["atras"] + p["adelante"]) * u
            bend = p["codo"][0] + (p["codo"][1] - p["codo"][0]) * u
            sh.append(Quaternion(Z, math.radians(side * p["abierto"])) @ Quaternion(X, math.radians(-pitch))
                      @ Quaternion(Y, math.radians(-side * p["dentro"] * (0.35 + 0.65 * u))))
            el.append(Quaternion(X, math.radians(-bend)))
            ha.append(Quaternion(X, math.radians(-6 + 10 * u)))
        out["Hombro" + s], out["Codo" + s], out["Mano" + s] = sh, el, ha
    return out


# ---------- El pulido ----------

def original(arm, name):
    """Guarda una vez el clip del juego sin pulir y lo devuelve."""
    path = os.path.join(ORIGINALES, name + ".json")
    if not os.path.exists(path):
        action = importar(arm, f"E:/gtachiraq/Assets/_Project/Resources/Animaciones/{name}.asset", name + " (original)")
        exportar(arm, action, loop=True, name=name, out_dir=ORIGINALES)
    return leer_json(path)


def pulir(arm, name, p):
    clip = original(arm, name)
    n, stride = clip["frames"], clip["motion"][2]
    raw = clip["rotations"]
    q = {b: [Quaternion((raw[k * 15 + i][3], *raw[k * 15 + i][:3])) for k in range(n)] for b, i in I.items()}
    pel = [Vector(clip["pelvis"][k]) + Vector((0, 0, stride * k / n)) for k in range(n)]
    # Piernas del original: caderas, rodillas, tobillos y pies en el mundo.
    legs = {}
    for s, side in (("Izq", -1), ("Der", 1)):
        ankle, foot, knee = [], [], []
        for k in range(n):
            th = q["Cuerpo"][k] @ q["Cadera" + s][k]
            sh = th @ q["Rodilla" + s][k]
            hip = pel[k] + q["Cuerpo"][k] @ Vector((side * 0.1, -0.02, 0))
            kn = hip + th @ Vector((0, -THIGH, 0))
            an = kn + sh @ Vector((0, -SHIN, 0))
            ankle.append(an), foot.append(sh @ q["Tobillo" + s][k])
            mid = (hip + an) / 2
            knee.append(_perp(kn - mid, (an - hip).normalized()))
        foot = coser(foot)
        pos, rot, on = arreglar_pie(ankle, foot, n, stride, p["puntas"], p["plano"])
        # Hacia dónde dobla la rodilla: donde estaba; casi estirada, hacia donde mira el pie.
        fwd = []
        for k in range(n):
            f = rot[k] @ Z
            f = Vector((f.x, 0, max(0.2, f.z))).normalized()
            fwd.append((knee[k] + f * 0.09).normalized())
        legs[s] = (pos, rot, on, suave(fwd, 1.5), side)
    # Peso: hacia la pierna que apoya.
    sigma = max(1.2, 0.07 * n / p.get("ciclos", 1))
    load = suave([float(r) - float(l) for l, r in zip(legs["Izq"][2], legs["Der"][2])], sigma)
    top = max(1e-3, max(abs(x) for x in load))
    load = [x / top for x in load]
    mean = sum(v.y for v in pel) / n
    body, pelvis = coser(q["Cuerpo"]), []
    for k in range(n):
        pelvis.append(Vector((pel[k].x + p["balanceo"] * load[k], mean + p["alto"] + (pel[k].y - mean) * p["bote"], pel[k].z)))
        body[k] = Quaternion(Z, math.radians(p["caida"] * load[k])) @ body[k]
    # El tronco no sigue la caída de la pelvis: se queda donde estaba, un poco contra ella.
    spine = coser([a @ b for a, b in zip(q["Cuerpo"], q["Columna"])])
    head = coser([a @ b @ c for a, b, c in zip(q["Cuerpo"], q["Columna"], q["Craneo"])])
    spine = [Quaternion(Z, math.radians(-0.5 * p["caida"] * load[k])) @ spine[k] for k in range(n)]
    arms = {b: coser(q[b]) for b in BONES if b.startswith(("Hombro", "Codo", "Mano"))}
    if name in BRACEO:
        arms = bracear(legs, pelvis, n, BRACEO[name], p.get("ciclos", 1))
    # La pelvis baja donde una pierna no llega (repartido, sin tirones).
    for _ in range(6):
        drop = [0.0] * n
        for pos, rot, on, fwd, side in legs.values():
            for k in range(n):
                hip = pelvis[k] + body[k] @ Vector((side * 0.1, -0.02, 0))
                d = hip - pos[k]
                flat = math.hypot(d.x, d.z)
                reach = (THIGH + SHIN) * 0.995
                if d.length > reach and flat < reach:
                    drop[k] = max(drop[k], d.y - math.sqrt(reach * reach - flat * flat))
        if max(drop) < 0.001:
            break
        wide = [max(drop[(k + j) % n] * (1 - abs(j) / 3) for j in (-2, -1, 0, 1, 2)) for k in range(n)]
        for k, v in enumerate(wide):
            pelvis[k].y -= v
    # A claves.
    old = bpy.data.actions.get(name)
    if old is not None:
        bpy.data.actions.remove(old)
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    if arm.animation_data is None:
        arm.animation_data_create()
    arm.animation_data.action = action
    prev, worst = {}, 0.0
    for f in range(n + 1):
        k = f % n
        lap = Vector((0, 0, stride)) if f == n else Vector((0, 0, 0))
        r = {"Cuerpo": body[k], "Columna": body[k].inverted() @ spine[k], "Craneo": spine[k].inverted() @ en(head, f - p["cabeza"])}
        for s in ("Izq", "Der"):
            for b, lag in (("Hombro", p["hombro"]), ("Codo", p["codo"]), ("Mano", p["mano"])):
                r[b + s] = en(arms[b + s], f - lag)
            pos, rot, on, fwd, side = legs[s]
            hip = pelvis[k] + body[k] @ Vector((side * 0.1, -0.02, 0))
            th, kb, short = solve_leg(hip, pos[k], fwd[k])
            worst = max(worst, short)
            bend = Quaternion(X, math.radians(kb))
            r["Cadera" + s], r["Rodilla" + s] = body[k].inverted() @ th, bend
            r["Tobillo" + s] = (th @ bend).inverted() @ rot[k]
        basis, loc = _basis_from_unity(arm, [(r[b].x, r[b].y, r[b].z, r[b].w) for b in BONES], pelvis[k] + lap)
        for b in BONES:
            pb = arm.pose.bones[b]
            pb.rotation_mode = "QUATERNION"
            if b in prev:
                basis[b].make_compatible(prev[b])
            prev[b] = basis[b]
            pb.rotation_quaternion = basis[b]
            pb.keyframe_insert("rotation_quaternion", frame=f + 1, group=b)
        root = arm.pose.bones["Cuerpo"]
        root.location = loc
        root.keyframe_insert("location", frame=f + 1, group="Cuerpo")
    action.use_frame_range = True
    action.frame_start, action.frame_end = 1, n + 1
    action["loop"] = True
    scene = bpy.context.scene
    scene.frame_start, scene.frame_end = 1, n + 1
    print(f"{name}: apoyos {[tramos(l[2]) for l in legs.values()]}, pelvis {min(v.y for v in pelvis):.3f}-{max(v.y for v in pelvis):.3f}, no llega {worst:.3f}")
    return action


CICLOS = {"Swagger Walk": 2, "Jogging (1)": 3}


def pulir_todos(arm, guardar=False):
    bpy.context.scene.render.fps, bpy.context.scene.render.fps_base = FPS, 1.0
    for name, p in PULIDO.items():
        action = pulir(arm, name, dict(p, ciclos=CICLOS.get(name, 1)))
        if guardar:
            exportar(arm, action, loop=True)
