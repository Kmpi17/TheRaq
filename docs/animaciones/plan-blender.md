# Plan: mejorar las animaciones con Blender MCP y Keyframe Coach (2026-12-13)

Petición del usuario: trabajar las animaciones con Keyframe Coach y Blender MCP de verdad (no solo con código C#), primero con un diagnóstico. **Estilo elegido: realista.** Destino: Unity. Se hace una fase cada vez y se espera el OK del usuario entre fases (regla de `CLAUDE.md`).

## Diagnóstico (2026-12-13)
- **No hay Animator ni `.controller`**: los clips de Mixamo (`Assets/animations/`, 31 FBX de 65 huesos a 30 fps) se hornean a `JointClip` de 15 huesos (`AnimationBaker`) y los mezcla el código (`ClipLocomotion`, `PlayerAnimator`, `NpcAnimator`).
- El esqueleto del juego **no tiene cuello, columna partida ni dedos de los pies**: la curva de la columna y el seguimiento del tronco de Mixamo se pierden al hornear.
- Auditoría de Keyframe Coach sobre los FBX:
  - Los ciclos no son *In Place*: avanzan, y el horneador quita la deriva. Las costuras de la pelvis y los pies que se mueven en los ciclos son por eso, no fallos.
  - **Bucle roto**: *Pistol Run* (pierna derecha), *Rifle Run* (cabeza, brazos y pie izquierdo) y *Rifle Idle* (brazo izquierdo y pie).
  - **Pies que resbalan**: *Left Turn 90*, *Turn 90 Right* (0,3–0,6 m), *Running Turn 180* (0,7 m) y *Run To Stop* (0,5 m).
  - **Sin usar**: *Entering Car*, *Exiting Car*, *Pistol Aim*, *Rifle Idle* y *Rifle Run*.
  - **Faltan**: cojera, hablar, fumar, apoyarse, sentarse, tirar de la puerta del coche, recarga y andar agachado.
- *Walking* ya horneado, puesto en el `Esqueleto` y auditado (para las fases 2 y 4):
  - el pie derecho se mueve 0,47 m mientras apoya;
  - la malla baja unos 10 cm del suelo en el paso.

  Hay que confirmarlo mirándolo antes de tocarlo: la auditoría da pistas, no veredictos.

## Fases
1. **Blender → juego** (hecha, 2026-12-13): `blender/animaciones/clips_unity.py` (importar y exportar sobre el `Esqueleto`) y `BlenderClipImport` en Unity. Ver [`blender/animaciones/README.md`](../../blender/animaciones/README.md).
2. **Arreglar lo roto**: cerrar los bucles de *Pistol Run*, *Rifle Run* y *Rifle Idle* y fijar los pies en los giros y en *Run To Stop*, con claves en Blender. Se audita y se graban hojas de antes y después en `ingame/animaciones/`.
3. **Clips nuevos a mano** (bloqueo → intermedios → curvas → pulido): cojera, tirar de la puerta, fumar, apoyarse y hablar (los que el código ya busca por nombre).
4. **Pulir andar, trotar y esprintar** (realista): peso, bote de la pelvis, y brazos y cabeza que llegan un poco tarde.
