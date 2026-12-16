# Player: el personaje a pie

Todo va en el objeto `Jugador` (lo monta `BuildPlayer` en el generador). El modelo visual está en el hijo `Modelo`, que la cobertura agacha y que se tumba al morir. El cuerpo (`BuildPlayerBody`) va por **articulaciones**, para animarlo, y por **piezas**, para vestirlo. Las piezas cuelgan hacia −Y de su articulación:

```
Modelo
└─ Cuerpo (pelvis, 0.92 m) ─ Pelvis, Cinturon, Hebilla
   ├─ CaderaIzq/Der ─ Muslo, BolsilloCargo · Rodilla ─ Espinilla, Bajo (del pantalón), Caña (botas) · Tobillo ─ Pie, Suela, Puntera
   └─ Columna (0.97 m)
      └─ Pecho (1.22 m)
         ├─ Tronco (vacío, en el sitio de la columna) ─ Torso, Faldon y CuelloCamiseta (camiseta XL), Capucha (capucha
         │         caída y bolsillo), Cordones, CuelloAlto, Chaleco, AberturaChaleco, CuelloCamisa, Botonera, Cadena
         ├─ Cuello (1.47 m) ─ PielCuello · Craneo ─ Cabeza (con la cara pintada), Nariz, PuntaNariz, Orejas,
         │                    Gorra, Gorro, Pescador, Panuelo, Gafas (cristales y Montura)
         └─ ClaviculaIzq/Der ─ HombroIzq/Der ─ Deltoide, Brazo, Manga · Codo ─ Antebrazo · Mano ─ Palma, Dedos, Pulgar
```

Pecho, cuello y clavículas (2026-12-16, petición del usuario: «más partes dentro del cuerpo»): las cifras están en `SkeletonLayout` y las comparten `BuildPlayerBody`, `AnimationBaker` y el esqueleto de Blender. Los clips de Mixamo traen esos huesos; el giro procedural del tronco (inclinación, giro al apuntar) se reparte entre columna y pecho (`ChestShare`) y el de la cabeza entre cuello y cráneo (`NeckShare`). Las clavículas siguen al clip salvo con el brazo por IK. El chaleco antibalas (`ArmorVisual`) cuelga del pecho.

La pinta sale de la referencia `img/gang.png` (solo la ropa y las proporciones, no las personas): camiseta blanca XL larga y ancha, vaqueros claros anchos amontonados en el tobillo, botas de trabajo color trigo, chaleco negro encima de la camiseta, polo de rayas, camisa vaquera, gorro de pescador, pañuelo de cabeza, gafas de sol y cadena.

La forma también sigue a la referencia: casi todas las piezas son **mallas facetadas por anillos** (`LoftMesh`, en `PrototypeSceneBuilder.Body.cs`), no cápsulas ni esferas: torso cuadrado y estrecho de cintura, faldón de la camiseta que cae recto hasta medio muslo, mangas anchas hasta el codo, brazos largos con la manga de la sudadera holgada recogida en el puño, hombros y pecho algo llenos, **manos grandes** (como en PS2; las pequeñas parecían de muñeco), gorra con la copa sobre la frente y por encima de las orejas, frente alto y visera larga algo caída (antes bajaba hasta las orejas y, en negro, parecía un casco), vaqueros rectos con el bajo amontonado en ondas, botas grandes y cabeza ovalada de 12 lados con mandíbula y barbilla adelantadas. La cara (ojos, cejas, labios, bigote, perilla, sombra de barba y pelo rapado) va **pintada** en la textura `CaraPersonaje` (`ProceduralTextures.Face`, sin teñir); solo la nariz y las orejas son de malla. Las mallas tienen U alrededor (0.5 = frente) y V de abajo arriba, como esperan las texturas. `Widen` sigue funcionando porque escala la pieza en X y Z.

La ropa lleva textura de tejido y la piel una textura con grano (ver *Ropa*). La pistola (`Pistola`) sigue colgando de `Modelo` y la mano derecha la agarra por IK.

## Documentación por tema (`Docs/`)

Este README es el índice; el detalle de cada sistema está en [`Docs/`](Docs/). Lo nuevo se escribe en el archivo del tema.

| Archivo | Qué explica |
|---|---|
| [movimiento.md](Docs/movimiento.md) | `PlayerMovement` (inercia, esprint, agacharse, caída) y `MovementMath` |
| [vida-y-hud.md](Docs/vida-y-hud.md) | `PlayerVitals` (energía, muerte y reaparición) y `PlayerHud` |
| [escalar-y-cobertura.md](Docs/escalar-y-cobertura.md) | `PlayerClimb` y `PlayerCover` |
| [ropa.md](Docs/ropa.md) | `Clothing` y `PlayerOutfit`: prendas, texturas y cómo se visten los NPC |
| [animacion.md](Docs/animacion.md) | `PlayerAnimator` y `AnimationMath`: animación procedural en código |
| [clips-blender.md](Docs/clips-blender.md) | Clips hechos o pulidos en Blender (2026-12-14): cojera, puerta del coche, apoyarse, fumar, hablar y las marchas |
| [manos.md](Docs/manos.md) | `HandPoser` (dedos con blend shapes) y `ArmRig` (IK con la mano orientada; agarres de las armas) |
| [coche-y-puertas.md](Docs/coche-y-puertas.md) | Poses de subir, bajar, conducir y forzar el coche, y la mano en el tirador de las puertas con bisagras (2026-12-03) |
| [pies-y-pasos.md](Docs/pies-y-pasos.md) | `FootIk` (pies en el suelo: bordillos, escalones, cuestas), `FootLock` (quieto, el pie que pisa no resbala y da un paso si hace falta) y `Footsteps` (sonido de los pasos según lo que se pisa) |

## Registrar, patada y HUD (2026-12-01)

- `PlayerAnimator`: mientras se registra (`PlayerSearch`), las dos manos van al punto del sitio rebuscando y no se balancean los brazos; con `PlayerKick`, la pierna derecha da la patada (pose procedural).
- `PlayerHud` (rediseñado el 2026-12-02, ver `Scripts/UI/README.md`) usa el estilo común (`Scripts/UI/UiTheme.cs`): tarjeta de vida, chaleco y energía abajo a la izquierda; arma, cargador, dinero, tiempo, territorio y búsqueda arriba a la derecha; los avisos con la tecla dibujada.
