# Animar a mano (pose a pose) sobre el Esqueleto de 15 huesos: canales con claves Bezier, IK de pies y manos y horneado.
# Se ejecuta después de clips_unity.py, en sus globales (usa BONES, _basis_from_unity...).
#
# Un clip es un diccionario de canales {nombre: [(fotograma, valor), ...]} o un número fijo. Las claves se ponen de verdad
# en Blender, en las propiedades del empty "CTRL <clip>" (se ven y se retocan en el Graph Editor; luego `hornear`).
#
# Ejes y signos: los del juego (Unity): x derecha, y arriba, z delante; grados; Euler(x, y, z) como Quaternion.Euler.
#   tronco/cabeza: rx + = adelante, ry + = a la derecha, rz + = hacia la izquierda.
#   pelvis (pel_), tronco (esp_) y cabeza (cab_) van en el espacio del cuerpo, no del padre: la cabeza se queda nivelada
#   aunque se incline el tronco.
#   pies (pieI_, pieD_): x, z de la planta en el suelo del mundo, y = altura sobre el suelo, rx + = de puntas (gira sobre
#   la punta), rx - = de talón (gira sobre el talón), ry = hacia dónde mira. El cuerpo avanza por debajo (avance, cuerpo_*).
#   brazos (brI_, brD_): FK con h_rx/h_ry/h_rz (hombro), c_rx (codo, negativo = doblado), c_ry (giro del antebrazo),
#   m_rx/m_ry/m_rz (mano). Con `ik` (0-1), la muñeca va a x/y/z en el espacio `brI_espacio` ("cuerpo", "cabeza",
#   "muslo"), el codo hacia px/py/pz y, con `ori` (0-1), los dedos apuntan a dx/dy/dz y la palma mira a nx/ny/nz.
#
# Lo que va tarde (cabeza, brazos) se retrasa con `retraso`: {prefijo de canal: fotogramas}.

import math

import bpy
from mathutils import Matrix, Quaternion, Vector

REST = {
    "pelvis": Vector((0, 0.92, 0)), "columna": Vector((0, 0.05, 0)), "cabeza": Vector((0, 0.61, 0)),
    "hombro": 0.235, "hombro_y": 0.45, "cadera": 0.1, "cadera_y": -0.02,
}
UPPER_ARM, FOREARM, THIGH, SHIN, ANKLE_H = 0.30, 0.30, 0.44, 0.40, 0.06
TOE, HEEL = Vector((0, -ANKLE_H, 0.15)), Vector((0, -ANKLE_H, -0.05))
X, Y, Z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))


def euler(x, y, z):
    """Quaternion.Euler de Unity (gira Z, luego X, luego Y)."""
    r = math.radians
    return Quaternion(Y, r(y)) @ Quaternion(X, r(x)) @ Quaternion(Z, r(z))


def look(forward, up):
    """Quaternion.LookRotation."""
    f = forward.normalized()
    r = up.cross(f).normalized()
    u = f.cross(r)
    return Matrix((r, u, f)).transposed().to_quaternion()


def _perp(v, axis):
    return v - axis * v.dot(axis)


def solve_leg(hip, ankle, forward):
    """(rotación del muslo en el espacio del cuerpo, flexión de rodilla en grados, cuánto falta para llegar)."""
    d = ankle - hip
    reach = THIGH + SHIN
    dist = min(d.length, reach * 0.9995)
    short = max(0.0, d.length - reach * 0.9995)
    u = -d.normalized()
    frame = look(_perp(forward, u), u)
    a = math.acos(max(-1, min(1, (THIGH ** 2 + dist ** 2 - SHIN ** 2) / (2 * THIGH * dist))))
    b = math.pi - math.acos(max(-1, min(1, (THIGH ** 2 + SHIN ** 2 - dist ** 2) / (2 * THIGH * SHIN))))
    return frame @ Quaternion(X, -a), math.degrees(b), short


def solve_arm(shoulder, wrist, pole, side, hand):
    """Como ArmRig.Solve del juego, en el espacio del tronco. `hand`: rotación de la mano o None."""
    d = wrist - shoulder
    dist = max(0.06, min(d.length, (UPPER_ARM + FOREARM) * 0.999))
    dn = d.normalized()
    p = _perp(pole, dn).normalized()
    ca = (UPPER_ARM ** 2 + dist ** 2 - FOREARM ** 2) / (2 * UPPER_ARM * dist)
    a = math.acos(max(-1, min(1, ca)))
    up = (dn * math.cos(a) + p * math.sin(a)).normalized()
    low = (dn * dist - up * UPPER_ARM).normalized()
    bend = _perp(low, up)
    if bend.length < 1e-3:
        bend = -_perp(pole, up)
    sh = look(up, bend.normalized()) @ look(-Y, Z).inverted()
    low_l = sh.inverted() @ low
    rest_palm = Vector((-side, 0, 0))
    palm = sh.inverted() @ (hand @ rest_palm) if hand is not None else rest_palm
    palm = _perp(palm, low_l)
    if palm.length < 1e-3:
        palm = _perp(rest_palm, low_l)
    el = look(low_l, palm.normalized()) @ look(-Y, rest_palm).inverted()
    ha = (sh @ el).inverted() @ hand if hand is not None else Quaternion()
    return sh, el, ha


def hand_rotation(fingers, palm, side):
    """Rotación de la mano con los dedos (-Y) hacia `fingers` y la palma (-X en la derecha) hacia `palm`."""
    y = -fingers.normalized()
    x = _perp(palm, y).normalized() * -side
    z = x.cross(y)
    return Matrix((x, y, z)).transposed().to_quaternion()


# ---------- Claves ----------

def _fcurves(obj):
    from bpy_extras import anim_utils
    ad = obj.animation_data
    if ad is None or ad.action is None:
        return []
    bag = anim_utils.action_get_channelbag_for_slot(ad.action, ad.action_slot)
    return bag.fcurves if bag else []


def claves(clip):
    """Pone las claves del clip en el empty "CTRL <nombre>". En los ciclos repite las claves una vuelta antes y otra
    después, para que la tangente de la costura sea la misma a los dos lados."""
    name, n, loop = clip["nombre"], clip["n"], clip["loop"]
    old = bpy.data.objects.get("CTRL " + name)
    if old:
        bpy.data.objects.remove(old, do_unlink=True)
    obj = bpy.data.objects.new("CTRL " + name, None)
    obj.empty_display_size = 0.05
    bpy.context.scene.collection.objects.link(obj)
    stride = clip.get("avance", 0.0)
    for ch, keys in clip["canales"].items():
        if not isinstance(keys, (list, tuple)):
            obj[ch] = float(keys)
            continue
        lag = next((v for pre, v in clip.get("retraso", {}).items() if ch.startswith(pre)), 0)
        step = stride if ch in ("pieI_z", "pieD_z") else 0.0
        laps = (-1, 0, 1) if loop else (0,)
        obj[ch] = 0.0
        for lap in laps:
            for f, v in keys:
                if loop and f >= n:
                    raise ValueError(f"{name}.{ch}: la clave {f} ya es la vuelta siguiente (ciclo de {n})")
                obj[ch] = float(v + step * lap)
                obj.keyframe_insert(f'["{ch}"]', frame=1 + f + lag + lap * n)
    linear = clip.get("lineal", ())
    for fc in _fcurves(obj):
        ch = fc.data_path[2:-2]
        for k in fc.keyframe_points:
            k.interpolation = "LINEAR" if ch in linear else "BEZIER"
            k.handle_left_type = k.handle_right_type = "AUTO_CLAMPED"
        fc.update()
    return obj


def _reader(obj):
    curves = {fc.data_path[2:-2]: fc for fc in _fcurves(obj)}

    def get(ch, frame, default=0.0):
        if ch in curves:
            return curves[ch].evaluate(frame)
        return float(obj.get(ch, default))

    return get


# ---------- Pose ----------

def pose(clip, get, frame):
    """Locales del juego (15 cuaterniones) y pelvis para un fotograma (1 = el primero). También lo que no llega."""
    u = (frame - 1) / clip["n"]
    v3 = lambda pre, a="x", b="y", c="z": Vector((get(pre + a, frame), get(pre + b, frame), get(pre + c, frame)))
    body = Vector((get("cuerpo_x", frame), 0, get("cuerpo_z", frame) + clip.get("avance", 0.0) * u))
    body_yaw = euler(0, get("cuerpo_ry", frame), 0)
    pel_pos = REST["pelvis"] + v3("pel_")
    pel = euler(*v3("pel_", "rx", "ry", "rz"))
    spi = euler(*v3("esp_", "rx", "ry", "rz"))
    hea = euler(*v3("cab_", "rx", "ry", "rz"))
    rots = {"Cuerpo": pel, "Columna": pel.inverted() @ spi, "Craneo": spi.inverted() @ hea}
    spine_pos = pel_pos + pel @ REST["columna"]
    head_pos = spine_pos + spi @ REST["cabeza"]
    warn = {}
    thigh = {}
    for s, side in (("I", -1), ("D", 1)):
        pre, name = f"pie{s}_", "Izq" if s == "I" else "Der"
        pitch = get(pre + "rx", frame)
        foot = euler(0, get(pre + "ry", frame), 0) @ euler(pitch, 0, get(pre + "rz", frame))
        flat = euler(0, get(pre + "ry", frame), 0)
        pivot = TOE if pitch > 0 else HEEL
        sole = Vector((get(pre + "x", frame), ANKLE_H + get(pre + "y", frame), get(pre + "z", frame)))
        ankle = sole + flat @ pivot - foot @ pivot
        # Del mundo al cuerpo.
        ankle = body_yaw.inverted() @ (ankle - body)
        foot = body_yaw.inverted() @ foot
        hip = pel_pos + pel @ Vector((side * REST["cadera"], REST["cadera_y"], 0))
        knee_dir = body_yaw.inverted() @ (euler(0, get(pre + "ry", frame) + get(pre + "rodilla", frame), 0) @ Z)
        th, kb, short = solve_leg(hip, ankle, knee_dir)
        if short > 0.004:
            warn[name] = short
        thigh[s] = (hip, th)
        shin = th @ Quaternion(X, math.radians(kb))
        rots["Cadera" + name] = pel.inverted() @ th
        rots["Rodilla" + name] = Quaternion(X, math.radians(kb))
        rots["Tobillo" + name] = shin.inverted() @ foot
    for s, side in (("I", -1), ("D", 1)):
        pre, name = f"br{s}_", "Izq" if s == "I" else "Der"
        sh = euler(*v3(pre + "h_", "rx", "ry", "rz"))
        el = Quaternion(X, math.radians(get(pre + "c_rx", frame))) @ Quaternion(Y, math.radians(get(pre + "c_ry", frame)))
        ha = euler(*v3(pre + "m_", "rx", "ry", "rz"))
        ik = max(0.0, min(1.0, get(pre + "ik", frame)))
        if ik > 0.001:
            space = clip.get(pre + "espacio", "cuerpo")
            o, r = {"cuerpo": (Vector(), Quaternion()), "tronco": (spine_pos, spi), "cabeza": (head_pos, hea),
                    "muslo": thigh[s]}[space]
            wrist = o + r @ v3(pre)
            hand = None
            if get(pre + "ori", frame) > 0.5:
                hand = r @ hand_rotation(v3(pre + "d"), v3(pre + "n"), side)
            pole = v3(pre + "p") if pre + "px" in clip["canales"] else Vector((side * 0.5, -0.6, -1.0))
            inv = spi.inverted()
            s2, e2, h2 = solve_arm(Vector((side * REST["hombro"], REST["hombro_y"], 0)), inv @ (wrist - spine_pos),
                                   pole, side, inv @ hand if hand is not None else None)
            sh.make_compatible(s2), el.make_compatible(e2), ha.make_compatible(h2)
            sh, el, ha = sh.slerp(s2, ik), el.slerp(e2, ik), ha.slerp(h2, ik)
        rots["Hombro" + name], rots["Codo" + name], rots["Mano" + name] = sh, el, ha
    world_pel = body_yaw @ pel_pos + body
    return rots, world_pel, warn


def hornear(arm, clip, obj=None):
    """Claves del control -> una clave por fotograma en los 15 huesos (acción con el nombre del clip)."""
    obj = obj or bpy.data.objects["CTRL " + clip["nombre"]]
    get = _reader(obj)
    name, n = clip["nombre"], clip["n"]
    old = bpy.data.actions.get(name)
    if old is not None:
        bpy.data.actions.remove(old)
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    if arm.animation_data is None:
        arm.animation_data_create()
    arm.animation_data.action = action
    prev, worst = {}, {}
    for f in range(1, n + 2):
        rots, pelvis, warn = pose(clip, get, f)
        for k, v in warn.items():
            if v > worst.get(k, (0, 0))[0]:
                worst[k] = (round(v, 3), f - 1)
        flat = []
        for b in BONES:
            q = rots[b]
            flat.append((q.x, q.y, q.z, q.w))
        basis, loc = _basis_from_unity(arm, flat, pelvis)
        for b in BONES:
            pb = arm.pose.bones[b]
            pb.rotation_mode = "QUATERNION"
            q = basis[b]
            if b in prev:
                q.make_compatible(prev[b])
            prev[b] = q
            pb.rotation_quaternion = q
            pb.keyframe_insert("rotation_quaternion", frame=f, group=b)
        root = arm.pose.bones["Cuerpo"]
        root.location = loc
        root.keyframe_insert("location", frame=f, group="Cuerpo")
    action.use_frame_range = True
    action.frame_start, action.frame_end = 1, n + 1
    action["loop"] = clip["loop"]
    scene = bpy.context.scene
    scene.render.fps, scene.render.fps_base = FPS, 1.0
    scene.frame_start, scene.frame_end = 1, n + 1
    if worst:
        print(f"{name}: la pierna no llega (m, fotograma): {worst}")
    return action


def hacer(arm, clip, guardar=False):
    claves(clip)
    action = hornear(arm, clip)
    if guardar:
        print(exportar(arm, action, loop=clip["loop"]))
    return action
