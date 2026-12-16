# v26: pecho, cuello y clavículas (2026-12-16)

Petición del usuario: «más partes dentro del cuerpo». El esqueleto pasa de 15 a 19 huesos (`Pecho`, `Cuello`, `ClaviculaIzq/Der`, cifras en `SkeletonLayout`), en el cuerpo de piezas, en el horneado de Mixamo y en el esqueleto de Blender (con la piel repesada).

- `comparacion.png`: por acción, fila A (antes, 15 huesos) y fila D (después). Quieto, andar, correr, esprintar, agachado, apuntar, cobertura baja, escalar, puñetazo, valla, AK, girar en el sitio y NPC.
- Sin roturas: las poses son las mismas; ahora el tronco dobla en dos tramos, la cabeza gira sobre el cuello y los hombros siguen a las clavículas del clip.
- Los clips hechos en Blender (`Assets/animations/blender`) aún no mueven estos huesos: quedan en reposo y el giro procedural lo reparte el juego.
