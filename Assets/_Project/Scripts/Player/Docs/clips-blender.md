# Clips hechos a mano en Blender (2026-12-14)

Fases 3 y 4 de [`docs/animaciones/plan-blender.md`](../../../../../docs/animaciones/plan-blender.md). Cómo se hacen: [`blender/animaciones/README.md`](../../../../../blender/animaciones/README.md). Si falta un clip, sigue la animación procedural de antes.

| Clip | Dónde se usa |
|---|---|
| *Injured Walk*, *Injured Run* | `ClipLocomotion`, con la pierna herida (`WoundState.Limp`), jugador y NPC |
| *Car Door Pull* | `PlayerAnimator`, en `VehicleEntry.Stage.Open` |
| *Leaning Wall*, *Smoking*, *Talking*, *Talking (1)* | `NpcAnimator.SpotClips` |
| *Walking*, *Swagger Walk*, *Jogging (1)*, *Running*, *Sprint Forward* | los de Mixamo, pulidos; mismo nombre, sustituyen al FBX |

## Huesos auxiliares: `BodyHelpers`
En `CuerpoPS2` (jugador y NPC). Después del animador pone once huesos que no están en los clips, así que valen para cualquier animación:
- `Rotula`, `Codillo`, `Hombrera` y `Cintura`: la mitad del giro de la rodilla, el codo, el hombro y la columna.
- `GiroBrazo`: la mitad de lo que se retuerce la muñeca.
- `Punta`: los dedos se quedan planos en el suelo al levantar el talón (`ToeBend`: hasta 55°; en el aire, rectos).

Los crea el generador: hay que regenerar la escena para tenerlos.

## Cojera
- El clip cojea de la izquierda; con la derecha va en espejo y medio ciclo después.
- Cuánto manda sale de la herida (`LimpClipWeight`: nada hasta 0,15, entero desde 0,6) y entra suavizado. De 1,2 a 2 m/s se pasa de *Injured Walk* a *Injured Run*.
- `LimpWeight` da a las piernas el clip entero aunque se vaya muy despacio: a 0,8 m/s el animador solo ponía el 70 % y los pies patinaban 23 cm. Ahora, 8 cm como mucho.

## Puerta del coche
Todo el cuerpo va con el clip (agarra, echa el peso atrás y da el paso); la mano izquierda sigue por IK en el tirador, que se mueve con la hoja.

## Los NPC en su sitio
- **Apoyarse:** quien espera o vende con una pared a menos de 1,5 m por detrás de su plaza se arrima a ella (`NpcBrain.WallSlot`, 0,45 m) y llega justo (`slotByWall`). El clip está hecho con la pared a 0,30 m de la raíz; el animador ajusta la pelvis a la distancia de verdad, hasta 0,62 m.
- **Fumar:** la calada es el clip *Smoking*, con el cigarro en la mano derecha.
- **Hablar:** en el corro, uno de los dos clips según el NPC; alguno se queda con los brazos cruzados.
