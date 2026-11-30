# Manos: dedos (`HandPoser`) e IK con la mano orientada (`ArmRig`)

2026-11-30, petición del usuario: «no defines como tal la mano, lo suyo es que tuviese un movimiento natural con los dedos» y «revises y mejores completamente las animaciones de los personajes cuando tienen objetos equipados». Grabaciones: `ingame/animaciones/v11_manos_dedos_ik/` (antes y después, con vistas de cerca de las manos).

## Qué fallaba (diagnóstico)
1. La mano era una **manopla rígida** (palma y dedos fundidos) movida por un solo hueso: no podía cerrarse sobre nada.
2. El IK llevaba **la muñeca** al punto de agarre, y la palma quedaba unos 8 cm más allá, atravesando el arma.
3. Con IK, la mano iba **recta con el antebrazo** (`Quaternion.identity`) y el brazo se resolvía con `FromToRotation`, que deja el giro sobre su eje al azar: la palma miraba a cualquier lado.
4. Apuntando con pistola, la mano tenía que llegar a 0,625 m del hombro y la izquierda a 0,69 m, con brazos de 0,6 m: **brazos tiesos** y la izquierda a 9 cm del arma.
5. El arma y el brazo se suavizaban por separado, y la mano se quedaba atrás al moverse y al disparar.
6. Un único punto de agarre para todas las armas, sin orientación.

No hay Animator Controller ni Avatar Masks: la animación es procedural (`PlayerAnimator`, `NpcAnimator`) con clips horneados, y los pesos por zona (piernas, tronco, brazos y cada brazo) hacen de máscaras.

## Dedos: `HandPoser` (en `Modelo/CuerpoPS2`)
- La malla `Cuerpo_Manos` (Blender: `blender/personajes/manos.py`) tiene palma, índice suelto, los otros tres dedos juntos y pulgar. Las posturas son **blend shapes** por mano y grupo, no huesos: el esqueleto sigue siendo el de 15 y los dedos no se deforman.
  - Blend shapes: `Indice_<Izq|Der>`, `Dedos_…` y `Pulgar_…`, con fotogramas a 25/50/75/100 (0 reposo, 50 agarre de un mango de 3,6 cm, 100 puño), más `Abrir_…`.
  - Los fotogramas intermedios hacen que el dedo gire en arco al mezclar.
- `FingerPose` (Índice, Dedos, Pulgar, Abrir) y sus posturas:
  - `Relaxed`: en reposo;
  - `GunReady`: el índice estirado junto al gatillo, con el arma bajada;
  - `GunTrigger`: el índice en el gatillo, apuntando, y aprieta al disparar;
  - `Support`: la mano de apoyo;
  - `Handle`: bate, navaja, botella o una puerta;
  - `Fist`, `Edge` (agarrado a un borde) y `Flat`.
- Los animadores llaman cada fotograma a `Set(mano, postura)` y a `Apply(dt)`. La mano la alcanza en unos 0,1 s. En reposo los dedos se mueven un poco (ruido lento); corriendo, el puño va suelto.
- `GripCenter(mano)`: dónde queda el centro del mango en el agarre, en el espacio del hueso `Mano` (lo exporta Blender como `sockets`).

## IK: `ArmRig`
- `WristFor(agarre, giro, GripCenter)` pone la muñeca de modo que sea **la palma** la que quede en el mango.
- `Solve(...)`: dos huesos (`AnimationMath.SolveTwoBone`).
  - El hombro se gira para que el codo doble hacia donde va el antebrazo (con la punta del codo por detrás, como la malla).
  - El antebrazo se gira sobre su eje para que la palma mire hacia donde tiene que mirar (pronación).
  - A la muñeca solo le queda doblar.
  - Devuelve las rotaciones locales de hombro, codo y mano.
  - En reposo todas las articulaciones tienen rotación identidad (brazo hacia −Y, el codo dobla hacia +Z, la palma mira al cuerpo).
- Con el IK puesto, el brazo va **clavado** al objetivo; solo la entrada y la salida se suavizan (`ikW`, unos 0,15 s).
- Tests: `ArmRigTests` (alcanza el objetivo, la mano acaba con el giro pedido, el antebrazo se gira hacia la palma, el codo abajo y atrás, agarres).

## Agarres de las armas: `WeaponModels.GripPose` / `SupportPose`
Cada agarre es el centro del mango y el giro de la mano, en el espacio del arma, medidos sobre los modelos de `blender/armas/armas.py`:
- **Empuñaduras de pistola** (`PistolGrip(eje)`): el eje del mango en +Z de la mano, la palma por el lado y los dedos hacia delante, rodeando la parte delantera.
- **Guardamanos** (`UnderGuard`): la izquierda por debajo, con la palma arriba.
- **Mangos a lo largo** (bate, navaja, botella): con la rotación identidad.

Con las pistolas, la izquierda envuelve los dedos de la derecha. Con el arma bajada en una mano, el arma se coloca desde el agarre de la mano, con la muñeca doblada para que el cañón vaya adelante y abajo. Un arma nueva necesita su `GripPose` (y su `SupportPose` si es de dos manos).

## Si cambian la mano o el esqueleto
Vuelve a ejecutar `personaje_base.py` y `exportar_unity.py` en Blender y regenera la escena. El generador (`PrototypeSceneBuilder.SkinnedBody`) mete los blend shapes en la malla y monta `HandPoser` con los `sockets`. Si la malla no trae los blend shapes, avisa y las manos se quedan quietas (el IK sigue funcionando).
