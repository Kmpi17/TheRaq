# Pies: IK (`FootIk`) y sonido de los pasos (`Footsteps`)

2026-11-30, fase 4 y extras de la segunda pasada de animación. Grabado en `ingame/animaciones/v15_pies_ik/` (antes y después; `AnimationCapturePlayTests.RecordFeet`: bordillo de 15 cm y tres escalones).

## IK de pies: `FootIk`
Clase normal, no componente. La crean `PlayerAnimator` y `NpcAnimator` con la raíz, la pelvis y las piernas.

Cada fotograma, después de poner las piernas y antes de los brazos:
1. **Un rayo por pie**, desde 0,6 m por encima de la base hacia abajo (`Mask`: todo menos el jugador y los NPC). La diferencia con la base es el desnivel de ese pie; más de `MaxOffset` (0,4 m) no se corrige, porque es un hueco o un muro, no un bordillo.
2. **Lo apoyado que va el pie** en la animación: con el tobillo a ras de suelo (`AnkleRest`, 8 cm) cuenta entero; levantado 20 cm, casi nada. El pie que va por el aire no baja la pelvis ni se pega a un peldaño que pasa por debajo. Así salía la primera prueba, con la otra rodilla en cuclillas.
3. **La pelvis baja** lo que haga falta para que llegue el pie apoyado más bajo, como mucho `MaxDrop` (0,2 m). Nunca sube: el CharacterController ya está encima de lo más alto.
4. **Cada pierna**, con un IK de dos huesos en el mundo (`SolveLeg`): dobla la rodilla en su propio plano lo justo y gira la cadera hacia el objetivo. El tobillo conserva su giro y se inclina con la cuesta, como mucho `MaxTilt` (25°).
5. Todo se suaviza (unos 70 ms) para que un bordillo no dé un salto.

Lo que toca se deshace al empezar el fotograma siguiente (`Restore`), porque los animadores suavizan desde la pose anterior y, si no, el IK se sumaría a sí mismo.

**Cuándo se aplica:**
- **Jugador:** en el suelo, sin escalar, sin estar muerto y sin clip de acción ni subir al coche.
- **NPC:** de pie, sin derribar, sin estar sentados ni en un clip, y a menos de `NpcAnimator.FootIkRange` (25 m) de la cámara.

Tests: `FootIkTests`. Comprueban que el tobillo llega al objetivo, que la rodilla sigue por delante y que, si el objetivo no se alcanza, la pierna se estira hacia él.

## Bloqueo de pies: `FootLock` (2026-12-13, fase 2b del plan de animaciones con Blender)
Medido en el juego (`AnimationCapturePlayTests.RecordTurns`), quieto los pies resbalaban 15–29 cm. Las causas:
- al girar en el sitio, las piernas giraban con la cápsula;
- en las mezclas entre la pose de apuntar y los clips de giro, cambiaba la separación de los pies.

**Qué hace:** con `FootIk.Apply(…, lockFeet: true)`, que pone `PlayerAnimator` por debajo de `LockSpeed` (0,3 m/s), fuera de la cobertura y fuera del coche:
- El pie que pisa (`planted` > 0,5) **se queda donde está en el mundo**. Solo se mueve en horizontal; la altura sigue siendo la del suelo y la animación.
- Si la pose se le aleja más de `FootLock.StepAt` (12 cm), **da un paso**: levanta el pie en arco (`StepHeight` 7 cm, `StepSeconds` 0,22 s) hasta donde lo quiere la pose. Así pasa, por ejemplo, al levantar el arma y abrir las piernas.
- Los pasos van de uno en uno: primero el que tiene la pose más lejos.
- Lo que levanta la animación lo sigue tal cual.
- Más de `SnapAt` (0,6 m) es un teletransporte: se pone directamente.
- El bloqueo entra y sale en 0,12 s.
- Los NPC no lo usan (`lockFeet` vale `false` por defecto).

**Giro de las piernas** (en `PlayerAnimator`, `legsYaw`): quieto, las piernas miran hacia donde pisan aunque el cuerpo gire. La pelvis gira hacia ellas y la columna lo deshace, así que el tronco y la mira siguen al cuerpo. Cuando el cuerpo les saca `TurnStepAngle` (35°), el clip de giro las lleva hasta él:
- la pelvis gira **1:1 con el clip**, de modo que el pie que pisa no se mueve (por eso los clips de giro van con los pies clavados desde Blender, `blender/animaciones/arreglos.py`);
- el clip se reproduce solo hasta que ha girado lo necesario (`TurnClipEnd`).

Las piernas no se tuercen más de `MaxLegTwist` (80°). Moviéndose (desde 0,6 m/s), alcanzan al cuerpo enseguida.

**Medido:** girando a 120°/s, el resbalón baja a 0,3–5 cm (antes 14–29); en la media vuelta, de 23 a 11 cm. Tests: `FootLockTests` (EditMode) y `TurnInPlacePlayTests` (PlayMode, escena real, explícito). Grabado en `ingame/animaciones/v19_pies_plantados/`.

## Pasos: `Footsteps`
Componente que añaden los animadores al jugador y a los NPC.
- **Cuándo suena:** cuando el tobillo animado baja a menos de `ContactHeight` (10,5 cm) sobre la base, después de haber subido por encima de `LiftHeight`, con una pausa mínima de 0,18 s por pie y andando a más de 0,4 m/s. No va con un temporizador: suena al pisar, sea cual sea el clip, y quieto o en el aire no suena.
- **Superficie** (`SurfaceFor`, por el nombre del material de lo que hay debajo):

  | Superficie | Palabras en el nombre |
  |---|---|
  | `Snow` | nieve |
  | `Wet` | charco, agua |
  | `Grass` | césped, hierba, barro, tierra, campo |
  | `Gravel` | balasto, grava, cascote, escombro |
  | `Soft` | alfombra, moqueta, colchón |
  | `Wood` | madera, porche, contrachapado, tarima |
  | `Metal` | acero, chapa, metal, reja, aluminio |
  | `Concrete` | todo lo demás |

- **Tiempo** (`WithWeather`), solo si no hay techo encima: con lluvia la acera y el asfalto suenan mojados; con nieve, todo lo que no sea metal o madera cruje.
- **Sonidos:** provisionales, generados en código (`ProceduralSfx.Step`, 3 variantes por superficie, con el tono algo al azar). Corriendo se añade un roce de la ropa (`ClothSwish`).
- **Volumen:** más fuerte cuanto más deprisa; los NPC, algo más bajos. Los de los NPC solo suenan a menos de `NpcRange` (22 m) de la cámara.
- Tests: `FootstepsTests` (superficie por material, tiempo y que cada clip suena).

Cuando haya audio de verdad, basta con cambiar `ProceduralSfx.Step` y `ClothSwish`.
