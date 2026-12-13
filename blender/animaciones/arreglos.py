# Arreglos de clips del juego en Blender (fase 2, 2026-12-13), sobre el Esqueleto y las acciones que pone
# clips_unity.importar(). Se ejecuta después de clips_unity.py, en sus globales:
#   exec(open(r"E:/gtachiraq/blender/animaciones/clips_unity.py", encoding="utf-8").read())
#   exec(open(r"E:/gtachiraq/blender/animaciones/arreglos.py", encoding="utf-8").read())
#
# - costura(arm, accion): cuánto salta cada hueso al pasar del último fotograma al primero, comparado con lo que se
#   mueve en un fotograma normal.
# - resbalon(arm, accion, desde, hasta, pelvis_fija): cuánto se mueve cada pie mientras pisa. Con pelvis_fija, como lo
#   pone el juego en los giros y al parar (PlayerAnimator quita a la pelvis su desplazamiento horizontal).
# - fijar_pies(arm, accion): deja la pelvis en su sitio en horizontal (como en el juego) y, con IK de dos huesos
#   en cada pierna, mantiene los pies donde estaban en el clip; mientras pisan, clavados. Hornea el resultado en claves.

import math

import bpy
from mathutils import Matrix, Quaternion, Vector

FEET = ("TobilloIzq", "TobilloDer")
CONTACT_HEIGHT = 0.03  # m por encima de lo más bajo del pie en el clip: pisando


def _frames(action):
    f0, f1 = (int(round(f)) for f in action.frame_range)
    return f0, f1


def _use(arm, action):
    if arm.animation_data is None:
        arm.animation_data_create()
    arm.animation_data.action = action


def _rest_xy(arm):
    h = arm.data.bones["Cuerpo"].head_local
    return Vector((h.x, h.y, 0.0))


# ---------- Costura del bucle ----------

def _bone_quats(arm, action):
    """{hueso: [cuaternión basis por fotograma]} de f0 a f1 (incluido)."""
    _use(arm, action)
    f0, f1 = _frames(action)
    scene = bpy.context.scene
    out = {b: [] for b in BONES}
    for f in range(f0, f1 + 1):
        scene.frame_set(f)
        for b in BONES:
            out[b].append(arm.pose.bones[b].rotation_quaternion.copy())
    return out


def _angle(a, b):
    return math.degrees(a.rotation_difference(b).angle)


def costura(arm, action):
    """Por hueso: (salto en la costura, mediana del giro por fotograma) en grados. En un ciclo, el último fotograma
    repite el primero, así que la costura es entre el penúltimo y el primero."""
    q = _bone_quats(arm, action)
    out = {}
    for b in BONES:
        seq = q[b][:-1]  # sin el repetido
        steps = sorted(_angle(seq[i], seq[i + 1]) for i in range(len(seq) - 1))
        out[b] = (_angle(seq[-1], seq[0]), steps[len(steps) // 2])
    return out


# ---------- Pies ----------

def _feet_world(arm, action, pelvis_fija):
    """Por fotograma: {pie: posición} en el espacio del esqueleto, con la pelvis en su sitio en horizontal si se pide."""
    _use(arm, action)
    f0, f1 = _frames(action)
    scene = bpy.context.scene
    rest = _rest_xy(arm)
    out = []
    for f in range(f0, f1 + 1):
        scene.frame_set(f)
        shift = Vector((0, 0, 0))
        if pelvis_fija:
            h = arm.pose.bones["Cuerpo"].head
            shift = Vector((h.x, h.y, 0.0)) - rest
        out.append({p: arm.pose.bones[p].head.copy() - shift for p in FEET})
    return out


def _contacts(track, foot):
    zs = [fr[foot].z for fr in track]
    floor = min(zs)
    return [z < floor + CONTACT_HEIGHT for z in zs]


def resbalon(arm, action, desde=0.0, hasta=1.0, pelvis_fija=True):
    """Por pie: lo máximo (m) que se mueve en horizontal durante un apoyo, entre `desde` y `hasta` (0–1 del clip)."""
    track = _feet_world(arm, action, pelvis_fija)
    n = len(track) - 1
    lo, hi = int(desde * n), int(math.ceil(hasta * n))
    out = {}
    for foot in FEET:
        on = _contacts(track, foot)
        worst, start = 0.0, None
        for i in range(lo, hi + 1):
            if on[i]:
                if start is None:
                    start = track[i][foot]
                d = track[i][foot] - start
                worst = max(worst, Vector((d.x, d.y)).length)
            else:
                start = None
        out[foot] = worst
    return out


def fijar_pies(arm, action, pelvis_fija=True, suavizar=2):
    """Pone la pelvis en su sitio en horizontal (si se pide) y mantiene los pies donde estaban en el clip con IK; en
    cada apoyo, el pie se queda clavado donde pisó (en horizontal), con `suavizar` fotogramas de transición al
    despegar. La rotación del pie en el mundo se conserva. Hornea en claves y quita las ayudas."""
    _use(arm, action)
    f0, f1 = _frames(action)
    scene = bpy.context.scene
    rest = _rest_xy(arm)
    # 1) Lo que hay ahora: pies (posición y rotación en el mundo), rodillas y pelvis, en el espacio del esqueleto.
    frames = list(range(f0, f1 + 1))
    data = []
    for f in frames:
        scene.frame_set(f)
        row = {"pelvis": arm.pose.bones["Cuerpo"].head.copy()}
        for side in ("Izq", "Der"):
            row["foot" + side] = arm.pose.bones["Tobillo" + side].matrix.copy()
            row["knee" + side] = arm.pose.bones["Rodilla" + side].head.copy()
            row["hip" + side] = arm.pose.bones["Cadera" + side].head.copy()
        data.append(row)
    # 2) Objetivos: el pie del clip; en los apoyos, clavado (x, y) donde empezó a pisar.
    targets = {}
    for side in ("Izq", "Der"):
        key = "foot" + side
        zs = [r[key].translation.z for r in data]
        floor = min(zs)
        on = [z < floor + CONTACT_HEIGHT for z in zs]
        pos = [r[key].translation.copy() for r in data]
        out = [p.copy() for p in pos]
        i = 0
        while i < len(pos):
            if on[i]:
                j = i
                while j + 1 < len(pos) and on[j + 1]:
                    j += 1
                anchor = pos[i]
                for k in range(i, j + 1):
                    out[k].x, out[k].y = anchor.x, anchor.y
                # Transición al despegar: del clavado a la curva del clip.
                for s in range(1, suavizar + 1):
                    k = j + s
                    if k >= len(pos) or on[k]:
                        break
                    w = s / (suavizar + 1)
                    out[k].x = anchor.x * (1 - w) + pos[k].x * w
                    out[k].y = anchor.y * (1 - w) + pos[k].y * w
                i = j + 1
            else:
                i += 1
        targets[side] = out
    # 3) Pelvis en su sitio en horizontal (claves de location de Cuerpo).
    root = arm.pose.bones["Cuerpo"]
    rest_rot = root.bone.matrix_local.to_3x3().normalized()
    if pelvis_fija:
        for f, r in zip(frames, data):
            head = Vector((rest.x, rest.y, r["pelvis"].z))
            root.location = rest_rot.inverted() @ (head - root.bone.head_local)
            root.keyframe_insert("location", frame=f, group="Cuerpo")
    # 4) Ayudas: un empty por pie (posición y rotación) y otro de polo por rodilla, con IK en la rodilla y copiar
    #    rotación en el tobillo. Coordenadas en el espacio del esqueleto (el objeto está en el origen).
    helpers = []
    coll = bpy.context.scene.collection

    def empty(name):
        e = bpy.data.objects.new(name, None)
        coll.objects.link(e)
        e.parent = arm
        helpers.append(e)
        return e

    cons = []
    try:
        for side in ("Izq", "Der"):
            tgt = empty("IK_pie_" + side)
            pole = empty("IK_polo_" + side)
            tgt.rotation_mode = "QUATERNION"
            for k, f in enumerate(frames):
                r = data[k]
                m = r["foot" + side].copy()
                m.translation = targets[side][k]
                tgt.matrix_basis = m
                tgt.keyframe_insert("location", frame=f)
                tgt.keyframe_insert("rotation_quaternion", frame=f)
                # Polo: la rodilla del clip (movida con la pelvis si se fija), empujada hacia donde apunta.
                hip, knee, foot = r["hip" + side], r["knee" + side], r["foot" + side].translation
                d = knee - (hip + foot) / 2
                if d.length < 1e-3:
                    d = Vector((0, -1, 0))  # pierna recta: la rodilla, hacia delante
                shift = Vector((r["pelvis"].x, r["pelvis"].y, 0)) - rest if pelvis_fija else Vector((0, 0, 0))
                pole.location = knee - shift + d.normalized() * 0.6
                pole.keyframe_insert("location", frame=f)
            knee_pb = arm.pose.bones["Rodilla" + side]
            ik = knee_pb.constraints.new("IK")
            ik.target = tgt
            ik.pole_target = pole
            ik.chain_count = 2  # rodilla y cadera; la punta de la rodilla es el tobillo
            ik.use_tail = True
            cons.append((knee_pb, ik))
            ankle_pb = arm.pose.bones["Tobillo" + side]
            cr = ankle_pb.constraints.new("COPY_ROTATION")
            cr.target = tgt
            cons.append((ankle_pb, cr))
            _calibrar_polo(arm, ik, side, frames, data, rest if pelvis_fija else None)
        # 5) Hornear: la pose que sale (con las ayudas) pasa a claves y se quitan las ayudas.
        baked = []
        for f in frames:
            scene.frame_set(f)
            baked.append({b: arm.pose.bones[b].matrix.copy() for b in BONES})
    finally:
        for pb, c in cons:
            pb.constraints.remove(c)
        for e in helpers:
            bpy.data.objects.remove(e, do_unlink=True)
    for f, mats in zip(frames, baked):
        _key_pose(arm, f, mats, ("CaderaIzq", "RodillaIzq", "TobilloIzq", "CaderaDer", "RodillaDer", "TobilloDer"))
    scene.frame_set(f0)


def _calibrar_polo(arm, ik, side, frames, data, rest):
    """Elige el ángulo del polo (depende del giro de los huesos) con el que la rodilla queda más cerca de la del clip."""
    scene = bpy.context.scene
    sample = frames[:: max(1, len(frames) // 6)]
    best, best_err = 0.0, float("inf")
    for deg in range(-180, 180, 15):
        ik.pole_angle = math.radians(deg)
        err = 0.0
        for f in sample:
            scene.frame_set(f)
            r = data[f - frames[0]]
            want = r["knee" + side]
            if rest is not None:
                want = want - (Vector((r["pelvis"].x, r["pelvis"].y, 0)) - rest)
            err += (arm.pose.bones["Rodilla" + side].head - want).length
        if err < best_err:
            best, best_err = deg, err
    ik.pole_angle = math.radians(best)


def _key_pose(arm, frame, mats, bones):
    """Claves de rotación de `bones` para que su pose (matriz en el espacio del esqueleto) sea `mats` en `frame`."""
    for b in bones:
        pb = arm.pose.bones[b]
        rest = pb.bone.matrix_local.to_3x3().normalized()
        d = mats[b].to_3x3().normalized() @ rest.inverted()
        if pb.parent is not None:
            prest = pb.parent.bone.matrix_local.to_3x3().normalized()
            dp = mats[pb.parent.name].to_3x3().normalized() @ prest.inverted()
            d = dp.inverted() @ d
        q = (rest.inverted() @ d @ rest).to_quaternion().normalized()
        q.make_compatible(pb.rotation_quaternion)
        pb.rotation_quaternion = q
        pb.keyframe_insert("rotation_quaternion", frame=frame, group=b)
