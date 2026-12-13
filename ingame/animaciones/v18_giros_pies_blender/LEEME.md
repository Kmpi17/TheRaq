# v18: pies clavados en los giros, hecho en Blender (2026-12-13, fase 2 del plan de animaciones con Blender)

Grabado con `AnimationCapturePlayTests.RecordTurns` (vista `pies`): girar en el sitio apuntando a la derecha y a la izquierda (la cámara gira a 120°/s) y media vuelta corriendo (la cámara da la vuelta con W pulsada). `antes`: clips de Mixamo. `despues`: *Left Turn 90* y *Turn 90 Right* arreglados en Blender (`blender/animaciones/arreglos.py`, `fijar_pies`: pelvis en su sitio, como la pone el juego, y pies clavados con IK mientras pisan). Comparaciones de 8 fotogramas: `comparacion_*.png`.

Resbalón medido en el juego (lo máximo que se mueve un tobillo mientras pisa, después del animador y del IK de pies):

| Acción | Antes (izq / der) | Después (izq / der) |
|---|---|---|
| Girar a la derecha | 0,145 / 0,155 m | 0,144 / 0,155 m |
| Girar a la izquierda | 0,254 / 0,249 m | 0,183 / 0,158 m |
| Media vuelta (*Running Turn 180* arreglado) | 0,231 / 0,101 m | 0,258 / 0,101 m |

En Blender (espacio del clip, como lo usa el juego) el resbalón dentro de los clips de 90° pasa de 15–27 cm a 0–2 cm, pero **en el juego casi todo el resbalón viene de antes de que empiece el clip**: apuntando quieto, todo el cuerpo gira con la cápsula (pies incluidos) hasta que lleva 35° y entonces arranca el paso. Eso es del animador (`PlayerAnimator.UpdateStep`), no del clip. El *Running Turn 180* arreglado empeoraba un poco en el juego (la pelvis del clip avanza 63 cm y la cápsula hace otro recorrido) y se descartó: queda el de Mixamo.
