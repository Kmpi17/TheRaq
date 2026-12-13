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
2. **Arreglar lo roto** (hecha, 2026-12-13; [`ingame/animaciones/v18_giros_pies_blender/`](../../ingame/animaciones/v18_giros_pies_blender/LEEME.md)). Medido sobre nuestro esqueleto, que es lo que llega al juego:
   - **Bucles:** el salto de *Pistol Run* y *Rifle Idle* desaparece al hornear a 15 huesos. *Rifle Run* salta 14° en la cadera izquierda, pero no se usa. No se tocan.
   - ***Run To Stop*:** 4–6 cm, ruido de la medida. No se toca.
   - **Giros:** *Left Turn 90* y *Turn 90 Right* se arreglan en Blender (`arreglos.py`, `fijar_pies`). Dentro del clip el resbalón pasa de 15–27 cm a 0–2 cm, pero en el juego solo baja el de girar a la izquierda (25 → 16–18 cm). *Running Turn 180* arreglado empeoraba en el juego y se descartó.
   - **Lo que de verdad hace resbalar en el juego está en el animador, no en los clips:**
     - Apuntando quieto, el cuerpo entero (pies incluidos) gira con la cápsula hasta llevar 35°, y solo entonces empieza el paso (`PlayerAnimator.UpdateStep`).
     - La media vuelta fija la pelvis mientras la cápsula hace su propio recorrido.
     - Con teclado, soltar W y pulsar S deja un fotograma sin dirección: salta *Run To Stop* y no se llega a dar la media vuelta (el grabador gira la cámara para evitarlo).
   **2b. Pies plantados en el animador** (hecha, 2026-12-13; el usuario eligió arreglarlo en el código): las piernas se quedan plantadas al girar quieto, los clips de giro las llevan con la pelvis 1:1 y `FootLock` bloquea los pies que pisan, que dan un paso si la pose se les va lejos. Girando a 120°/s, el resbalón baja de 14–29 cm a 0,3–5 cm, y en la media vuelta de 23 a 11 cm. Detalle en `Scripts/Player/Docs/pies-y-pasos.md`; grabado en [`ingame/animaciones/v19_pies_plantados/`](../../ingame/animaciones/v19_pies_plantados/LEEME.md). Queda pendiente la media vuelta con teclado (salta *Run To Stop*).

**Siguiente (decidido el 2026-12-13, para el 2026-12-14): primero la fase 4 y luego la 3.** El usuario pregunta por andar, trotar y esprintar: son lo que más se ve. Pendiente de su «OK» para empezar.
- Importar a Blender *Walking*, *Swagger Walk*, *Jogging (1)*, *Running* y *Sprint Forward*.
- Auditarlas y mirarlas: en *Walking*, comprobar si el pie derecho se desliza al apoyar y si la malla baja 10 cm del suelo.
- Pulirlas a mano en estilo realista: peso y bote de la pelvis, brazos y cabeza que llegan un poco tarde, bucles sin saltos.
- Exportarlas con el mismo nombre y medir en el juego antes y después (el animador pone encima la inclinación y el bote).

Pendiente aparte: la media vuelta con teclado (soltar W y pulsar S salta *Run To Stop*).

3. **Clips nuevos a mano** (bloqueo → intermedios → curvas → pulido): cojera, tirar de la puerta, fumar, apoyarse y hablar (los que el código ya busca por nombre).
4. **Pulir andar, trotar y esprintar** (realista): peso, bote de la pelvis, y brazos y cabeza que llegan un poco tarde.
