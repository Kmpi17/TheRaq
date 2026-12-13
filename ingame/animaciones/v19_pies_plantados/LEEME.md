# v19: pies plantados (2026-12-13, fase 2b del plan de animaciones con Blender)

Grabado con `AnimationCapturePlayTests.RecordTurns` (vista `pies`, cámara fija). El antes es `v18_giros_pies_blender/despues`: los clips de giro de Blender, sin cambios en el animador. Después: las piernas se quedan plantadas al girar quieto, el clip de giro las lleva con la pelvis 1:1 y `FootLock` bloquea los pies que pisan (detalle en `Assets/_Project/Scripts/Player/Docs/pies-y-pasos.md`).

| Acción | Antes (izq / der) | Después (izq / der) |
|---|---|---|
| Girar a la derecha apuntando (120°/s) | 0,144 / 0,155 m | 0,003 / 0,051 m |
| Girar a la izquierda apuntando | 0,183 / 0,158 m | 0,003 / 0,003 m |
| Media vuelta corriendo | 0,258 / 0,101 m | 0,109 / 0,086 m |

- `comparacion_*.png`: antes arriba y después abajo, en 8 fotogramas. Antes, los pies pivotaban arrastrándose con el cuerpo. Ahora se quedan quietos y al final dan un paso con el pie levantado.
- `revision_otras_acciones.png`: quieto, apuntar, frenar y parar en seco con el bloqueo puesto (de `RecordAnimations`), para comprobar que no cambia su postura. La cámara de la vista `frente` gira con el cuerpo: por eso, al girar, se ven las piernas torcidas respecto al tronco antes de dar el paso.
