# Personajes en Blender

Personajes 3D hechos en Blender (vía Blender MCP) con la estética de `img/gang.png`: GTA San Andreas / PS2, ropa urbana ancha de 2000–2010, texturas pintadas sencillas, materiales mate. Desde la revisión del 2026-11-29 la forma (anatomía, caídas de la tela) está en la malla y la textura solo la acompaña. Ni hiperrealista, ni cartoon, ni genérico.

## `personaje_base.py` → `personaje_base.blend`
El `.blend` **se genera** con el script (no se edita a mano: se sobrescribe). En Blender: `exec(open(r"E:/gtachiraq/blender/personajes/personaje_base.py", encoding="utf-8").read())`, y luego guardar.

- **Esqueleto** `Esqueleto`: los 19 huesos de `BuildPlayerBody`/`AnimationBaker`, mismos nombres y posiciones (`Cuerpo` 0.92 m, `Columna` 0.97, `Pecho` 1.22, `Cuello` 1.47, `Craneo` 1.58, `Clavicula` a ±0.04 y 1.40 (de ella cuelgan hombro y hombrera), `Cadera`/`Rodilla`/`Tobillo` a ±0.10, `Hombro`/`Codo`/`Mano` a ±0.235, brazos colgando). En Blender el personaje mira a −Y y su izquierda (`Izq`) es +X: al exportar, comprobar en Unity que `Izq` sigue siendo la izquierda.
- **Cuerpo por piezas** (`Cuerpo_Torso`, `_Cuello`, `_Cabeza` con orejas, `_Brazos`, `_Manos`, `_Piernas`, `_Pies`) para ocultar lo que tapa la ropa (piernas y pies van ocultos con este conjunto; el torso se ve por el pico del cuello).
- **Ropa, una malla por prenda** (`Ropa_<prenda>`), con el mismo esqueleto: el conjunto de `img/gang.png` (2026-11-29, «más fiel a gang… con trenzas… que salga por defecto»): `Ropa_CamisetaXL` (+ `_Mangas`; cuello de pico con ribete oscuro hecho comprimiendo las columnas de delante, `v_neck`), `Ropa_VaqueroBaggy` (lavado a la piedra, con bigotes y desgaste), `Ropa_Zapatillas` y `Ropa_Gorra` (oculta, opcional).
- **Pelo:** `Pelo_Trenzas`, 13 trenzas pegadas (`build_braids`, tubos de 4 lados): hileras paralelas de la frente a la nuca por encima del cráneo, apoyadas en la cabeza con un rayo desde su centro (sin calva en la coronilla); en la nuca caen sueltas hasta los hombros, y las de los lados, detrás de las orejas (`Tex_Trenzas`). Debajo, el cráneo lleva trenzas pintadas (`Tex_Cara`).
- **Proporciones (2026-11-29):** hombros, brazos (cuelgan en x = 0.262, algo por fuera de la articulación, para no meterse en la camiseta), cuello y manos más fuertes que en la primera versión; cabeza de 20 lados con mandíbula cuadrada y la cara pintada con luz en frente y pómulos, cuencas, cejas gruesas, labios gruesos, bigote fino y perilla.
- **Mallas esculpidas por funciones (revisión «San Andreas», 2026-11-29):** `surface(rows, us, vs)` hace una malla de cuadriláteros con UV a partir de filas de puntos, y cada pieza tiene su función de punto por altura y ángulo (más columnas por delante, `front_angles`):
  - `head_point` + `face_relief`: tabla de anchura, delante y detrás por altura (`HEAD_*`), superelipse más cuadrada en la mandíbula, pómulos, y la nariz, cuencas, ceja, labios y barbilla sumados por delante. Orejas: `build_ear` (contorno inclinado, sale de la cabeza).
  - `arm_point`/`hand_point`: deltoides, bíceps, tríceps, punta del codo, antebrazo y muñeca plana; mano de rectángulo redondeado con nudillos, surcos entre los dedos, dedos recogidos y pulgar (`tube`). El hombro se mete bajo la manga.
  - `tee_point`/`build_sleeve`: camiseta (`TEE_T*`) con caídas que crecen hacia abajo (`cloth_folds`), bajo ondulado y mangas anchas con hombro caído.
  - Pantalones, vaqueros incluidos: `pants_point` de `vestuario.py` (ver *Piernas*).
  - `build_shoe`: suela con canto desde la huella (`shoe_outline`, arco por dentro) y empeine como Bézier de la huella a la boca del tobillo (puntera baja y redonda, talón alto).
  - UV: u alrededor (frente en u = 0.5), v de abajo a arriba. ~8.700 triángulos visibles (cabeza ~1.600, trenzas ~1.500).
  - La v1 (anillos redondos, nariz de pirámide, orejas y zapatillas de caja) queda en `personaje_v1_lofts.py`/`.blend`, solo de consulta.
- **Texturas** de 256 px pintadas con numpy (empaquetadas en el `.blend`): camiseta con caídas verticales, pliegues en diagonal bajo las axilas, dobladillo y canalé; vaquero con hebra, desgaste en muslo y rodilla, costuras y amontonado en el tobillo; cara con ojos, cejas, boca, barba corta y pelo rapado pintados; piel con el tono base (en el juego se tiñe con `TintSkin`).
- **Pesos e integración con las animaciones (2026-11-29):** `skin` da pesos por distancia a los huesos permitidos (codos, rodillas y mangas con `power=2.5`, para que doblen suave). Después, la ropa sigue a lo que tiene debajo:
  - `transfer_weights(prenda, debajo, cuánto)`: cada vértice toma los pesos medios de los vértices más cercanos de la malla de debajo. El faldón de la camiseta los toma del vaquero (sube con el muslo y no deja asomar el pantalón) y la parte alta de la manga, de la camiseta (la costura no se abre).
  - `blend_weights`: el hombro de la camiseta va a medias con el brazo, el hombro del brazo con la columna y las trenzas que cuelgan con la columna (al girar la cabeza no se meten en los hombros).
  - `cut_hidden`: se quita lo que siempre tapa la ropa (el brazo bajo la manga y el torso salvo la franja del pico del cuello), como en PS2: no puede asomar.
  - El vaquero es más estrecho por encima del bajo de la camiseta (no se ve).
  - **Comprobarlo:** `prueba_posturas.py` (en Blender, después de `personaje_base.py`: `exec(open(...).read()); print(run())`) pone posturas (agachado, zancada, apuntar, brazos arriba…) y cuenta los vértices que empiezan dentro de una prenda y acaban fuera. Luego, el grabador `AnimationCapturePlayTests` en la copia.
  - **Regla:** toda prenda nueva toma los pesos de lo que tiene debajo donde lo toca, y lo que tapa siempre se quita.

## Piernas (2026-12-14)
Queja del usuario: las animaciones de piernas se veían fatal. El pantalón era un tubo, y la rodilla se repartía en 40 cm: la pierna se curvaba como una manguera. Antes y después en `ingame/animaciones/v22_piernas_nuevas/`.
- **Forma** (`pants_point`, `pants_table`): muslo, rótula, corva con dos pliegues, gemelo hacia atrás (`LEG_Y`) y bajo amontonado que deja ver la zapatilla. Los cuatro pantalones salen de ahí; cada uno da sus tres radios (bajo, rodilla, muslo).
- **Pesos** (`skin_leg`): la rodilla dobla en ±6,5 cm y por debajo todo sigue a la espinilla; solo el bajo, por delante, va a medias con el pie.
- **Huesos auxiliares** (`Rotula*`, `Punta*`): no están en los clips, los mueve `BodyHelpers` en el juego. La rótula gira la mitad que la rodilla, así que el pantalón no se aplasta al agacharse. La punta dobla el pie por la bola (`TOE_Y`, `skin_foot`).
- **Regla:** un pantalón nuevo lleva `skin_leg` y anillos en la rodilla (z 0,39–0,53), y el calzado, `skin_foot`. Nunca pesos por distancia a lo largo de toda la pierna.

## Bajos y calzado (2026-12-20)
Fallo que vio el usuario: el empeine atravesaba el pantalón, en los pitillos asomaba el talón y el puño del chándal quedaba como una tira sobre la zapatilla. La pernera se hacía sin saber nada del calzado.
- **El bajo se apoya en el calzado** (`vestuario.py`): `shoe_reach` mide hasta dónde llega el que más abulta de los cuatro (`SHOE_SPECS`), `hem_line` baja el bajo hasta donde descansa en cada ángulo y `pants_point` no deja que la tela se meta dentro.
- **Cada corte, a su manera** (`hem`: altura delante, a los lados y detrás; `flare`: cuánto se puede abrir): vaquero, caqui y cargo se rompen sobre el empeine y tapan el talón; el pitillo se amontona en el tobillo, encima del calzado (`HEM_STACK`); el chándal cierra con el puño (`cuff`).
- **Pesos:** el bajo sigue al pie (`hem_follow` en `skin_leg`), porque descansa en él.
- **Calzado alto:** el empeine acaba en el tobillo (0,135 m) y la caña sube recta, para caber en cualquier pernera. La lengüeta de la bota sin atar sale por delante del bajo.
- **Regla:** un calzado nuevo va en `SHOE_SPECS` y un pantalón nuevo, con `make_pants`; después se pasa `prueba_bajos.py` (renders de cada combinación de pie, andando y agachado, y cuántas caras se cruzan) y se mira el elemento `bajos` de las capturas del juego.

## Tronco y brazos (2026-12-14)
Petición del usuario: lo mismo que en las piernas, arriba. Antes y después en `ingame/animaciones/v23_tronco_y_brazos/`.
- **Forma:** el tronco (`TEE_T*`) tiene pecho y cintura; antes era un barril casi tan hondo como ancho. Las mangas llevan punta de codo, pliegue y rollos de tela (`elbow_shape`) y anillos en el codo.
- **Pesos:** `skin_arm` (el codo dobla en ±5,5 cm; el deltoides se reparte con el tronco) y `skin_torso` (la cintura se reparte en 26 cm). Valen para el brazo y para todas las prendas de arriba.
- **Huesos auxiliares**, que mueve `BodyHelpers`: `Codillo*`, `Hombrera*` y `Cintura` giran la mitad que codo, hombro y columna; `GiroBrazo*`, la mitad de lo que se retuerce la muñeca. No se llama «Antebrazo» porque esa pieza ya existe en el cuerpo antiguo.
- **Regla:** una prenda de arriba nueva lleva `skin_torso` y `skin_arm`, nunca pesos por distancia.

## Guía visual drill (2026-12-15, fase Blender del jugador)
Aplica la [guía visual](../../docs/npcs/guia_visual.md). Antes y después en `capturas/v05_guia_drill/`.
- **Cabeza un 8 % mayor** (`grow_head`, `HEAD_GROW`): crece alrededor de la articulación `Craneo`, sin moverla, y cada vértice según su peso en ese hueso; así crecen también orejas, peinados, gorros y gafas, y lo que va a medias (nuca de las trenzas, lo alto del cuello) no hace escalón.
- **Cara** (`tex_face_variant`, ahora a 512 px, `FACE_TEX`): más clara, con luz en frente, nariz y pómulos; ojos y blanco mayores, cejas gruesas, labios gruesos; la sombra bajo la mandíbula casi desaparece para que el cuello tenga el mismo tono. La barba de la cara 0 es una sombra suave, no un bloque.
- **Camiseta:** cae recta desde hombros naturales (`TEE_T*` sin cintura ni campana; vale para todas las prendas de arriba), el bajo sube a la entrepierna (`TEE_HEM` = 0,72) y la manga acaba encima del codo (`SLEEVE` de 1,15; menos ancha). El brazo se corta por encima de `ARM_CUT_Z` (1,20) y queda dentro de la manga.
- **Vaquero** más recto y ancho (`pants_table(0.116, 0.101, 0.112)`) y **zapatillas** algo más grandes (`SHOE_*` y la huella, también para el resto del calzado).
- **Comprobado:** 9.486 triángulos visibles (≤ 9.500). `prueba_posturas.py`: el brazo ya no se sale de la manga en ninguna postura (antes 28 vértices con los brazos abiertos); el vaquero bajo la camiseta al agacharse, 50 (antes 47). La prueba ya no cuenta el antebrazo, que va a la vista.
- En el juego (exportado y escena regenerada en la copia): `ingame/personaje/v10_guia_visual_drill/` y `ingame/animaciones/v25_guia_visual_drill/`. EditMode 359/359.

## Manos: `manos.py` (2026-11-30)
Lo ejecuta `personaje_base.py` (como `vestuario.py`); sustituye a la manopla de `build_hand`.
- **Forma:** palma (con el pulpejo del pulgar), índice suelto, los otros tres dedos juntos y pulgar, en estilo PS2. Unos 460 triángulos por mano. La palma empieza dentro del antebrazo, para que al doblar la muñeca no se abra hueco.
- **Posturas como shape keys, sin huesos de dedo** (el esqueleto sigue siendo de 15): `Indice_<lado>@25/50/75/100`, `Dedos_…`, `Pulgar_…` y `Abrir_<lado>@100`.
  - 0 es el reposo (algo doblada, en cascada), 50 el agarre y 100 el puño.
  - El agarre se calcula para que las falanges rodeen un mango de 3,6 cm (`grip_angles`: cada falange es una cuerda del círculo).
  - Los fotogramas intermedios hacen que el dedo gire en arco al mezclar en Unity.
  - `hand_pose(ob, "Izq", indice=…, dedos=…)` pone una postura para mirarla.
- **Agarre:** `HAND_SOCKETS` dice dónde queda el centro del mango en el espacio del hueso `Mano`. Se guarda en la propiedad `hand_sockets` de `Cuerpo_Manos` y el exportador lo escribe como `sockets`; en el juego lo usa el IK para poner la palma en el arma.
- **Exportador:** las shape keys `Grupo@peso` salen como `blendShapes` con fotogramas (deltas de posición y normal). Las `_LOD1` no las llevan.
- **Comprobarlo:** renders de cerca con un mango de prueba en el agarre, en `capturas/v04_manos_dedos/`. Blender se puede lanzar en segundo plano (`blender.exe -b personaje_base.blend --python …`) si el MCP no conecta.

## Vestuario, peinados y caras: `vestuario.py`, `peinados.py` (2026-11-29)
Los ejecuta `personaje_base.py` en sus globales (usan sus funciones). Ropa de la época: [docs/npcs/ropa_epoca.md](../../docs/npcs/ropa_epoca.md).

**Nombres:** una malla por estilo del catálogo del juego (`ClothingStyle`), con el nombre `Ropa_<estilo>`; si tiene partes, `Ropa_<estilo>_<parte>`. Por ejemplo, `Ropa_Hoodie`, `Ropa_Hoodie_Mangas` y `Ropa_Hoodie_Capucha`; `Ropa_Vest_Camiseta` es la camiseta blanca de debajo del chaleco. El juego enseña las del estilo puesto.

**Constructores genéricos** (`vestuario.py`):
- `make_top`: prendas de arriba sobre las tablas de la camiseta, con:
  - `grow` (holgura) y `hem` (bajo);
  - `band` (puño elástico) y `quilt` (acolchado);
  - mangas cortas o largas (`LONG_SLEEVE`);
  - cuellos y capuchas (`ring_band`, `build_collar`, `build_hood`).
- `make_pants`: perneras por tabla (`pants_table`: radio abajo, en la rodilla y en el muslo), con amontonado y bolsillo.
- `make_shoes`: calzado desde la huella con alturas de caña, puntera y suela.
- Cabeza: `head_shell` (casquete sobre el cráneo), `flat_brim` (visera), `ring_brim` (ala) y `head_ring` (vuelta del gorro).
- Complementos: `build_glasses` y `build_chain`.
- Cada tejido tiene su textura (`tex_fleece`, `tex_puffer`, `tex_twill`, `tex_knit`, `tex_shirt`, `tex_jersey`, `tex_varsity`, `tex_boot`, `tex_hightop`…).
- Los colores con los que se pintan están en `CLOTH_BASE`; el exportador los divide para dejarlos en gris.

**Pesos:**
- Lo de arriba toma en el bajo los del pantalón (`Ropa_Jeans` hace de muestra).
- La parte alta de las mangas toma los de la prenda.
- Las mangas largas van con hombro, codo y mano.
- Las cañas altas van a medias con la rodilla.

**Lo que no se ve se quita:**
- la camiseta de debajo del chaleco solo deja el faldón;
- la de debajo de la de baloncesto, solo hombros y cuello.

**Peinados** (`peinados.py`):
- Cada uno tiene dos partes: `Pelo_<id>`, lo que cae (sigue viéndose con algo en la cabeza), y `Pelo_<id>_Cuero`, lo pegado al cráneo (se oculta con cualquier gorro).
- Hay trenzas pegadas, rastas (nacen en un anillo por debajo de donde llega una gorra y tienen las puntas teñidas), degradado y twists. La cabeza rapada no lleva malla.

**Caras:**
- `Tex_Cara` es la del jugador y `Tex_Cara1..3` son las demás, con barba, bigote y cejas distintas.
- Todas llevan el cráneo rapado pintado, así que valen con cualquier peinado.

## Piezas de calidad (2026-12-17)
Primera tanda del [catálogo nuevo](../../docs/npcs/catalogo_ropa.md), al final de `build_wardrobe`: `Ropa_LeatherJacket` (+ `_Mangas`, `_Cuello` de punto), `Ropa_CamoCargo`, `Ropa_Balaclava` y `Ropa_TeeGraphic` (+ `_Mangas`, copia de la XL con `copy_object`); segunda tanda: `Ropa_PoloEmblem` (copia del polo), `Ropa_Windbreaker` (+ `_Mangas`, `_Cuello`) y `Ropa_SkinnyRipped` (copia del pitillo); `Ropa_HoodieUp` (+ `_Mangas`, `_Capucha`: `build_raised_hood`, holgada, la cara recortada y por detrás tapando la nuca); `Ropa_CapSticker` (copa y visera con materiales distintos: la pegatina solo en la visera) `Ropa_BootsOpen` (`make_open_boots`: caña más abierta y `build_tongue`, la lengüeta fuera) `Ropa_TacticalVest` (+ `_Camiseta`, `_Camiseta_Mangas` en azul marino: `tex_plate_carrier`) y `Ropa_TeeMemorial` (copia de la camiseta; `tex_memorial_tee` con `block_letter` para rótulos cortos sin fuente). Sus texturas (`tex_leather_jacket`, `tex_camo`, `tex_balaclava`, `tex_graphic_tee`, `tex_rib`) llevan los colores de verdad y **no se tiñen** (no están en `CLOTH_BASE`).
- `smooth_field(ciclos)`: ruido suave y sin costura (pasa-bajos con la FFT), para manchas redondeadas (camuflaje). `blur_noise` da cuadros.
- **Pasamontañas:** casquete propio (no `head_shell`) con filas apretadas en nariz y labios (con filas sueltas la nariz asomaba entre dos) y bulto en las orejas; la abertura de los ojos se quita de la malla (caras entre z 1,690 y 1,728 delante). El cuello va a medias con `Cuello` y `Pecho`.
- **Regla:** una prenda que tape la cara sigue el relieve de `head_point` con filas a la altura de la nariz y los labios, y las orejas, que salen de la cabeza, necesitan su bulto.
- Renders en `capturas/v06_piezas_de_calidad/` (de frente, tres cuartos, espalda, brazos abiertos y agachado).

## Al juego: `exportar_unity.py`
Sin FBX: con la escena construida en Blender, `exec(open(r"E:/gtachiraq/blender/personajes/exportar_unity.py", encoding="utf-8").read())` escribe `Assets/_Project/Models/PersonajeBase/personaje_base.json` (cada malla con vértices y normales ya en ejes de Unity —`(x, y, z) → (−x, z, −y)`, triángulos al revés—, UV, una submalla por material y hasta 4 pesos por vértice) y las texturas `Tex_*.png`; las de ropa que se tiñen salen divididas por su color base (en gris), para que el juego les ponga el color de la prenda.

El exportador también escribe:
- **Por material, si se tiñe** (`tinted`: su textura está en `TINTED`). Las suelas, los cristales y la camiseta de debajo van tal cual.
- **Las texturas de las caras sueltas.**
- **Una versión ligera `<malla>_LOD1` de cada malla de más de 120 triángulos.** Se hace con Decimate por colapso al 35 %, conservando pesos y UV. Con el conjunto de inicio son 9.246 triángulos de cerca y 3.289 de lejos. Luego hay que regenerar la escena (*GTAChiraq > Construir escena prototipo*): `BuildSkinnedBody` monta la malla sobre las articulaciones del juego y `PlayerOutfit` la viste con cualquier ropa del catálogo. Detalle en `Assets/_Project/Scripts/Player/Docs/ropa.md` y `Assets/_Project/Editor/README.md`.

**Cambiar el personaje:** retocar `personaje_base.py`, ejecutarlo, ejecutar `exportar_unity.py` y regenerar la escena. Los huesos son los 15 de `BuildPlayerBody` y los 11 auxiliares (`AddBodyHelpers` en `PrototypeSceneBuilder.SkinnedBody.cs`); uno nuevo hay que crearlo también ahí.

## Limitaciones y pendiente
- Cada pernera sigue solo a su pierna (`side`). Con los brazos muy abiertos hacia los lados, la manga se separa un poco de la camiseta (no sale en las animaciones de ahora).
- Las trenzas no tienen física: siguen a la cabeza y, lo que cuelga, a medias a la columna.
- La cara pintada es algo más oscura que el cuello en el juego, y la cabeza y las trenzas se podrían aligerar si hace falta (~3.100 triángulos entre las dos).
- Falta de la época: fundas de oro, camisa de cuadros a la cintura, lavado al ácido y raya en el pelo.
- La camiseta de baloncesto y el chaleco no llevan la sisa recortada, porque recortar caras dejaba escalones. Tapan el arranque de la manga de la camiseta de debajo.
- Los twists son un casquete con textura (sin mechones en la malla).

Capturas de cada versión en `capturas/vNN_<cambio>/`.
