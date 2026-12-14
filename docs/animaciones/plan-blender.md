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

3. **Clips nuevos a mano** (hecha, 2026-12-14; [`ingame/animaciones/v20_clips_a_mano/`](../../ingame/animaciones/v20_clips_a_mano/LEEME.md)): cojera (*Injured Walk* y, con prisa, *Injured Run*), tirar de la puerta del coche (*Car Door Pull*), fumar (*Smoking*), apoyarse (*Leaning Wall*) y hablar (*Talking*, *Talking (1)*). Qué hacen en el juego: `Scripts/Player/Docs/clips-blender.md`.
4. **Pulir andar, trotar y esprintar** (hecha, 2026-12-14; [`ingame/animaciones/v21_marcha_pulida/`](../../ingame/animaciones/v21_marcha_pulida/LEEME.md)). El usuario pidió hacer la 3 y seguir con la 4 sin parar entre medias.
   - **Lo que pasaba:** el pie que pisaba venía de puntillas (15° andando, hasta 55° en un pie corriendo) y la rodilla iba a 50° todo el apoyo: por eso se andaba agachado. La suela se metía 10–15 cm en el suelo y a *Sprint Forward* le giraba la espinilla izquierda sobre su eje.
   - **Resbalón en el juego** (peor pie): andar 5,7 → 3,5 cm; trotar 11,5 → 7,6 cm; esprintar 12,9 → 13,8 cm (el derecho, 8 → 1,4 cm). Eso era midiendo el tobillo, que se mueve al rodar sobre la punta; con las piernas nuevas (punto 5) y medido en la bola del pie, 5 cm como mucho en las tres.

5. **Piernas del modelo** (hecha, 2026-12-14; [`ingame/animaciones/v22_piernas_nuevas/`](../../ingame/animaciones/v22_piernas_nuevas/LEEME.md)). El usuario seguía viendo fatal las piernas: la causa principal era la malla del pantalón, no los clips. Eligió rehacer los pantalones y añadir un hueso en la punta del pie. Ver `blender/personajes/README.md` (*Piernas*).
   - **Regla:** si una animación se ve mal, mirar primero la malla encima del hueso (vista de rayos X en Blender) antes de retocar el clip.
6. **Tronco y brazos del modelo** (hecha, 2026-12-14; [`ingame/animaciones/v23_tronco_y_brazos/`](../../ingame/animaciones/v23_tronco_y_brazos/LEEME.md)). Lo mismo que en las piernas, a petición del usuario.
7. **Braceo al correr sin arma** (2026-12-14): el usuario lo veía «como si tuviese un arma larga». Brazos rehechos en *Jogging (1)*, *Running* y *Sprint Forward* (`BRACEO` en `pulido.py`), y los puños más cerrados.

**Pendiente:**
- La media vuelta con teclado (soltar W y pulsar S salta *Run To Stop*).
- Sin clip todavía: sentarse, recargar y andar agachado.
- La toma `subir_abierto` de `RecordCars` graba al jugador quieto (ya pasaba en la v17): hay que arreglar el grabador.
