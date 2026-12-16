# Animaciones del juego <-> Blender, sobre el esqueleto de 19 huesos del personaje (`Esqueleto` de
# blender/personajes/personaje_base.blend, los mismos huesos y medidas que BuildPlayerBody y AnimationBaker).
#
# - exportar(arm, accion, ...) escribe una acción como JSON en Assets/animations/blender/<nombre>.json. Al hornear
#   (GTAChiraq > Hornear animaciones, o al construir la escena) BlenderClipImport la pasa a un JointClip de
#   Resources/Animaciones con ese nombre; si ya hay uno de un FBX de Mixamo con el mismo nombre, gana el de Blender.
# - importar(arm, ruta_asset) lee un JointClip del juego (.asset de Resources/Animaciones) y lo pone como acción del
#   esqueleto, para verlo o retocarlo aquí.
#
# Uso en Blender (con el personaje cargado):
#   exec(open(r"E:/gtachiraq/blender/animaciones/clips_unity.py", encoding="utf-8").read())
#   importar(bpy.data.objects["Esqueleto"], r"E:/gtachiraq/Assets/_Project/Resources/Animaciones/Walking.asset")
#   exportar(bpy.data.objects["Esqueleto"], bpy.data.actions["Walking"], loop=True)
#
# Convenios:
# - Ejes: Blender (Z arriba, mira a -Y, izquierda +X) -> Unity (Y arriba, mira a +Z, izquierda -X): v -> C v, con
#   (x, y, z) -> (-x, z, -y), igual que exportar_unity.py.
# - En el juego cada articulación está en reposo con rotación identidad; un JointClip guarda su rotación local respecto
#   a la del padre. Aquí: D = (rotación en pose) * (rotación en reposo)^-1 de cada hueso en el espacio del esqueleto, y
#   la local del juego es C (D_padre^-1 D) C^T. Así da igual el giro (roll) de los huesos de Blender.
# - Se anima el esqueleto, no el objeto: lo que se mueva el objeto no se exporta. El avance del cuerpo va en la
#   posición del hueso Cuerpo.
# - Ciclos (loop=True): el último fotograma del rango es el primero repetido (como pide Unity) y no se guarda.
# - 30 fps: se muestrea cada fotograma de la escena entre el inicio y el final de la acción.

import json
import os
import re

import bpy
from mathutils import Matrix, Quaternion, Vector

BONES = [  # el orden de JointClip.BoneNames (pecho, cuello y clavículas desde el 2026-12-16)
    "Cuerpo", "Columna", "Pecho", "Cuello", "Craneo",
    "ClaviculaIzq", "ClaviculaDer",
    "HombroIzq", "HombroDer", "CodoIzq", "CodoDer", "ManoIzq", "ManoDer",
    "CaderaIzq", "CaderaDer", "RodillaIzq", "RodillaDer", "TobilloIzq", "TobilloDer",
]
FPS = 30
OUT_DIR = r"E:/gtachiraq/Assets/animations/blender"

C = Matrix(((-1.0, 0.0, 0.0), (0.0, 0.0, 1.0), (0.0, -1.0, 0.0)))
CT = C.transposed()


def _rest_rot(pb):
    return pb.bone.matrix_local.to_3x3().normalized()


def _check_skeleton(arm):
    missing = [b for b in BONES if b not in arm.pose.bones]
    if missing:
        raise ValueError(f"{arm.name}: faltan huesos {missing}")


# ---------- Exportar ----------

def pose_to_unity(arm):
    """Rotaciones locales del juego (un Quaternion por hueso de BONES de Unity como (x, y, z, w)) y pelvis (x, y, z) de la pose actual."""
    deltas = {}
    for name in BONES:
        pb = arm.pose.bones[name]
        deltas[name] = pb.matrix.to_3x3().normalized() @ _rest_rot(pb).inverted()
    rots = []
    for name in BONES:
        pb = arm.pose.bones[name]
        d = deltas[name]
        if pb.parent is not None:
            d = deltas[pb.parent.name].inverted() @ d
        q = (C @ d @ CT).to_quaternion().normalized()
        rots.append((q.x, q.y, q.z, q.w))
    head = arm.pose.bones["Cuerpo"].head
    pelvis = C @ Vector(head)
    return rots, (pelvis.x, pelvis.y, pelvis.z)


def exportar(arm, action, loop, name=None, out_dir=OUT_DIR):
    """Escribe la acción como JSON para el juego. Devuelve la ruta."""
    _check_skeleton(arm)
    name = name or action.name
    scene = bpy.context.scene
    if abs(scene.render.fps / scene.render.fps_base - FPS) > 1e-3:
        raise ValueError(f"La escena va a {scene.render.fps} fps; el juego hornea a {FPS}")
    if arm.animation_data is None:
        arm.animation_data_create()
    old_action = arm.animation_data.action
    old_frame = scene.frame_current
    arm.animation_data.action = action
    f0, f1 = (int(round(f)) for f in action.frame_range)
    if f1 <= f0:
        raise ValueError(f"{name}: rango de fotogramas vacío ({f0}-{f1})")
    last = f1 - 1 if loop else f1
    rotations, pelvis, prev = [], [], None
    raw_pelvis = []
    try:
        for f in range(f0, f1 + 1):
            scene.frame_set(f)
            rots, pel = pose_to_unity(arm)
            if f == f0:
                start_pelvis = pel
            if f == f1:
                end_pelvis = pel
            if f > last:
                continue
            # Signo continuo: la misma rotación con el cuaternión opuesto haría saltar la mezcla.
            if prev is not None:
                rots = [r if sum(a * b for a, b in zip(r, p)) >= 0 else tuple(-c for c in r) for r, p in zip(rots, prev)]
            prev = rots
            for r in rots:
                rotations += [round(c, 7) for c in r]
            raw_pelvis.append(pel)
    finally:
        arm.animation_data.action = old_action
        scene.frame_set(old_frame)
    motion = [end_pelvis[0] - start_pelvis[0], 0.0, end_pelvis[2] - start_pelvis[2]]
    # En los ciclos, el avance va en "motion" (la zancada) y la pelvis se guarda en el sitio: se le quita el avance
    # lineal. En los demás, la pelvis va tal cual (el juego solo usa su altura en los clips de acción).
    for k, pel in enumerate(raw_pelvis):
        t = k / (f1 - f0) if loop else 0.0
        pelvis += [round(pel[0] - motion[0] * t, 6), round(pel[1], 6), round(pel[2] - motion[2] * t, 6)]
    data = {
        "name": name,
        "fps": FPS,
        "loop": bool(loop),
        "length": (f1 - f0) / FPS,
        "frames": last - f0 + 1,
        "motion": [round(c, 6) for c in motion],
        "bones": BONES,
        "rotations": rotations,
        "pelvis": pelvis,
    }
    os.makedirs(out_dir, exist_ok=True)
    path = os.path.join(out_dir, name + ".json")
    with open(path, "w", encoding="utf-8") as fh:
        json.dump(data, fh, separators=(",", ":"))
    return path


# ---------- Importar ----------

_NUM = r"(-?[\d.]+(?:[eE][-+]?\d+)?)"
_QUAT = re.compile(r"-\s*\{x:\s*" + _NUM + r",\s*y:\s*" + _NUM + r",\s*z:\s*" + _NUM + r",\s*w:\s*" + _NUM + r"\}")
_VEC = re.compile(r"-\s*\{x:\s*" + _NUM + r",\s*y:\s*" + _NUM + r",\s*z:\s*" + _NUM + r"\}")


def leer_asset(path):
    """Lee un JointClip (.asset de Unity en texto). Devuelve dict con length, frames, loop, rotations, pelvis."""
    text = open(path, encoding="utf-8").read()

    def field(key):
        m = re.search(r"^\s*" + key + r":\s*(.+)$", text, re.M)
        return m.group(1).strip() if m else None

    rot_part = text.split("\n  rotations:", 1)[1].split("\n  pelvis:", 1)[0]
    pel_part = text.split("\n  pelvis:", 1)[1]
    rotations = [tuple(float(v) for v in m) for m in _QUAT.findall(rot_part)]
    pelvis = [tuple(float(v) for v in m) for m in _VEC.findall(pel_part)]
    frames = int(field("frames"))
    if len(rotations) < frames * len(BONES) or len(pelvis) < frames:
        raise ValueError(f"{path}: datos incompletos")
    cm = re.search(r"cycleMotion:\s*\{x:\s*" + _NUM + r",\s*y:\s*" + _NUM + r",\s*z:\s*" + _NUM + r"\}", text)
    cycles = int(field("cycles") or 1)
    motion = [float(cm.group(1)) * cycles, 0.0, float(cm.group(3)) * cycles] if cm else [0.0, 0.0, 0.0]
    return {
        "motion": motion,
        "name": field("m_Name"),
        "length": float(field("length")),
        "frames": frames,
        "loop": field("loop") == "1",
        "rotations": rotations,
        "pelvis": pelvis,
    }


def leer_json(path):
    """Un JSON exportado, con las rotaciones en el orden de BONES (los de antes del 2026-12-16 traen 15 huesos: los
    que faltan, en reposo)."""
    data = json.load(open(path, encoding="utf-8"))
    r = data["rotations"]
    p = data["pelvis"]
    names = data.get("bones") or BONES
    quats = [tuple(r[i:i + 4]) for i in range(0, len(r), 4)]
    rest = (0.0, 0.0, 0.0, 1.0)
    data["rotations"] = [quats[f * len(names) + names.index(b)] if b in names else rest
                         for f in range(data["frames"]) for b in BONES]
    data["pelvis"] = [tuple(p[i:i + 3]) for i in range(0, len(p), 3)]
    return data


def _basis_from_unity(arm, rots, pelvis):
    """Rotación (y, en Cuerpo, posición) del pose bone para las locales del juego de un fotograma."""
    out = {}
    for i, name in enumerate(BONES):
        pb = arm.pose.bones[name]
        x, y, z, w = rots[i]
        local = CT @ Quaternion((w, x, y, z)).to_matrix() @ C  # D_padre^-1 D en ejes de Blender
        rest = _rest_rot(pb)
        out[name] = (rest.inverted() @ local @ rest).to_quaternion().normalized()
    pb = arm.pose.bones["Cuerpo"]
    head = CT @ Vector(pelvis)
    loc = _rest_rot(pb).inverted() @ (head - pb.bone.head_local)
    return out, loc


def importar(arm, path, name=None, start=1):
    """Pone un JointClip del juego (.asset) o un JSON exportado como acción del esqueleto. Devuelve la acción."""
    _check_skeleton(arm)
    clip = leer_json(path) if path.lower().endswith(".json") else leer_asset(path)
    name = name or clip["name"] or os.path.splitext(os.path.basename(path))[0]
    frames = clip["frames"]
    if arm.animation_data is None:
        arm.animation_data_create()
    old = bpy.data.actions.get(name)
    if old is not None:
        bpy.data.actions.remove(old)
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    arm.animation_data.action = action
    for pb in arm.pose.bones:
        pb.rotation_mode = "QUATERNION"
    # En los ciclos se añade al final el primer fotograma (Unity lo trata como el mismo).
    order = list(range(frames)) + ([0] if clip["loop"] else [])
    # Los ciclos avanzan de verdad (su zancada), para ver aquí si los pies patinan; exportar() lo vuelve a separar.
    motion = clip.get("motion") or [0.0, 0.0, 0.0]
    prev = {}
    for k, src in enumerate(order):
        rots = clip["rotations"][src * len(BONES):(src + 1) * len(BONES)]
        t = k / frames if clip["loop"] else 0.0
        px, py, pz = clip["pelvis"][src]
        basis, loc = _basis_from_unity(arm, rots, (px + motion[0] * t, py, pz + motion[2] * t))
        f = start + k
        for name_b in BONES:
            pb = arm.pose.bones[name_b]
            q = basis[name_b]
            if name_b in prev:
                q.make_compatible(prev[name_b])
            prev[name_b] = q
            pb.rotation_quaternion = q
            pb.keyframe_insert("rotation_quaternion", frame=f, group=name_b)
        root = arm.pose.bones["Cuerpo"]
        root.location = loc
        root.keyframe_insert("location", frame=f, group="Cuerpo")
    action.use_frame_range = True
    action.frame_start = start
    action.frame_end = start + len(order) - 1
    action["loop"] = clip["loop"]
    scene = bpy.context.scene
    scene.render.fps, scene.render.fps_base = FPS, 1.0
    scene.frame_start, scene.frame_end = int(action.frame_start), int(action.frame_end)
    return action


def comparar(path_a, path_b):
    """Diferencia máxima entre dos clips (asset o JSON): grados de rotación por hueso y metros de pelvis."""
    def load(p):
        return leer_json(p) if p.lower().endswith(".json") else leer_asset(p)

    a, b = load(path_a), load(path_b)
    if a["frames"] != b["frames"]:
        return {"frames": (a["frames"], b["frames"])}
    worst = {}
    for f in range(a["frames"]):
        for i, name in enumerate(BONES):
            qa = a["rotations"][f * len(BONES) + i]
            qb = b["rotations"][f * len(BONES) + i]
            dot = min(1.0, abs(sum(x * y for x, y in zip(qa, qb))))
            import math
            deg = math.degrees(2 * math.acos(dot))
            worst[name] = max(worst.get(name, 0.0), deg)
    pel = max((Vector(pa) - Vector(pb)).length for pa, pb in zip(a["pelvis"], b["pelvis"]))
    ma, mb = a.get("motion") or [0, 0, 0], b.get("motion") or [0, 0, 0]
    avance = (Vector(ma) - Vector(mb)).length
    return {"grados_max": max(worst.values()), "por_hueso": worst, "pelvis_max_m": pel, "avance_m": avance}
