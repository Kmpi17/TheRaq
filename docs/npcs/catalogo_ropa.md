# Catálogo de ropa nuevo: piezas de calidad, no colores (propuesta del 2026-12-16)

Petición del usuario (2026-12-16): «céntrate en el Chicago de los 2010 y mediados… es importante que sea idéntico; prefiero piezas de calidad a repetidas de diferentes colores». Esto es la **fase de diseño** del catálogo. No hay nada construido todavía: las piezas se hacen en Blender (`blender/personajes/vestuario.py`, con las reglas de su README) **después** de que el usuario dé el OK a la fase del jugador de prueba ([guia_visual.md](guia_visual.md)), una a una, con su prueba de posturas y capturas.

«Idéntico» se entiende como **fiel a la época**: cortes, prendas, cómo se llevaban y cómo caen. No como copia de una persona. Las reglas del proyecto siguen igual: nada de marcas, logotipos, números ni el aspecto de raperos o personas reales (`CLAUDE.md`).

## Hecho (2026-12-17)
Primera tanda, en `blender/personajes/vestuario.py` (bloque «piezas de calidad») y `Clothing.cs`. Colores en la textura, sin tinte:
- **Chaqueta de cuero con parches** (`chaqueta_cuero`, estilo `LeatherJacket`): corta a la cadera, recta, cuero marrón con arrugas y brillo gastado en el pecho, cremallera dorada, cintura, puños y cuello de punto negro, parches bordados inventados (escudo, estrella, círculo con una «K» de bloque y un óvalo grande a la espalda).
- **Pantalón cargo de camuflaje** (`cargo_camuflaje`, `CamoCargo`): recto y holgado, camuflaje boscoso de manchas redondeadas (ruido suave sin costura), bolsillos de fuelle con solapa que abultan en el muslo, rodilla gastada.
- **Pasamontañas** (`pasamontanas`, `Balaclava`): punto negro, sigue nariz, barbilla y orejas, cuello hasta la clavícula y la abertura de los ojos recortada en la malla (se ven los ojos de la cara). Lo llevan el 60 % de los que van de incursión (`FactionCatalog.RaiderOutfit`).
- **Camiseta negra estampada** (`camiseta_estampada`, `TeeGraphic`): la XL con un estampado frontal grande de serigrafía cuarteada (círculo con bloques y vías del tren, dos barras de «letras» que no dicen nada); mangas lisas.
- **Segunda tanda:** polo blanco de piqué con un **emblema bordado grande inventado** (escudo azul marino con corona dorada y franjas rojas) en el pecho izquierdo (`polo_emblema`, `PoloEmblem`, malla del polo); **cortavientos de nailon** en bloques blanco, gris y negro con brillo a vetas, media cremallera con tirador y cordón en el bajo (`cortavientos`, `Windbreaker`); **pitillo gris con rodillas rotas** (hilos blancos y la rodilla a la vista, `pitillo_roto`, `SkinnyRipped`, malla del pitillo).
- **Sudadera con la capucha puesta** (`sudadera_capucha_negra` y `_gris`, `HoodieUp`): el cuerpo de la sudadera y una capucha holgada sobre la cabeza, con la cara al aire y la tela cayendo ancha hasta los hombros; tapa todo el pelo. Se tiñe (negra y gris). La llevan Crestline.
- **Gorra plana negra con la pegatina dorada** de la talla aún en la visera y una corona bordada inventada delante (`gorra_pegatina`, `CapSticker`; la visera lleva su propio material) y **botas trigo sin atar**, con la lengüeta fuera cayendo hacia delante, ojales de latón sin cordón arriba y el cordón suelto (`botas_sin_atar`, `BootsOpen`).
- **Chaleco táctico de verdad** (`chaleco_tactico`, `TacticalVest`): portaplacas verde oliva oscuro con filas de cinta MOLLE, tres portacargadores delante, un parche liso en el pecho (sin letras) y velcro a los lados, sobre camiseta azul marino de manga larga. Antes era el chaleco de plumas teñido. Lo llevan los agentes (uniforme); en la tienda, 85 $.
- **Camiseta de memorial** (`camiseta_rip`, `TeeMemorial`): blanca, con un retrato **inventado y borroso** (solo la silueta gris de una cabeza y unos hombros, sin cara) en un marco de cielo con dos alas, «RIP» en letras de palo y una franja de fechas que no se lee. No representa a nadie real (regla de contenido). La lleva Ash Block.
- Las bandas y los civiles ya las llevan (chaqueta en Crestline y civiles, estampada en Ash Block y civiles, camuflaje en todas las bandas). Precios en `ShopCatalog.ClothingPrice`.
- Triángulos: chaqueta 2.240 (con mangas y cuello; pasa de los 1.800 por prenda, pero tapa los brazos y el conjunto sigue por debajo de 9.500), cargo 1.224, pasamontañas 924, estampada como la XL.
- Capturas en el juego: `ingame/ropa/` (elemento `ropa` de `IngameScreenshots`: el jugador con cada conjunto, de frente, tres cuartos y espaldas). Renders de Blender en `blender/personajes/capturas/v06_piezas_de_calidad/`.
- **Referencias visuales:** la búsqueda en Google se cortó (2026-12-17); esta tanda sale de la investigación de [ropa_epoca.md](ropa_epoca.md). Si el usuario trae fotos, se ajustan.

**Bug pendiente (2026-12-17, el usuario lo probó en Unity):** la ropa nueva «aparentemente bien», salvo que **el bajo de algunos pantalones con las zapatillas queda raro** (el pantalón se mete o choca con la zapatilla). Revisar cada pantalón (vaqueros, pitillo, pitillo roto, cargo, camuflaje, chándal) con cada calzado (zapatillas, altas, botas, botas sin atar) de pie, andando y agachado, y arreglar el bajo (que caiga por encima de la zapatilla o se recoja sobre ella).

**Siguiente tanda** (por prioridad): fundas de oro. Y quitar las variantes que solo cambian de color cuando haya bastantes piezas.

## Lo que hay hoy (auditoría)
- `Clothing.cs` tiene **unas 80 prendas sobre 22 mallas**: 9 camisetas, 9 sudaderas y 9 gorras que solo cambian de color (`Add(id, nombre, hueco, estilo, color)`), 5 plumíferos, 5 gorros de lana, 4 chalecos y 4 gafas.
- El color se tiñe sobre una textura común, así que «sudadera granate» y «sudadera mostaza» son la misma prenda. Es justo lo que el usuario no quiere.
- Las 22 mallas en sí están bien hechas y siguen la guía (caídas, pesos de `skin_torso`/`skin_arm`/`skin_leg`). El problema es la variedad, no la calidad de cada una.

## Principios del catálogo nuevo
1. **Cada entrada del catálogo es una prenda distinta:** otra malla, u otra textura pintada con otra construcción (costuras, bolsillos, estampado, desgaste). Nunca la misma con otro tinte.
2. **Una o dos combinaciones de color por prenda**, las que se llevaban de verdad (el negro, el blanco roto y el vaquero lavado mandan). Las bandas se distinguen por **una sola pieza de acento** de su color (gorra, pañuelo o gorro), no por recolorear todo el armario (`FactionCatalog`).
3. **Silueta de 2011–2014:** arriba ancho y largo (camiseta XL, plumífero gordo), abajo estrecho y **amontonado en el tobillo** (pitillo «stacked») o vaquero recto ancho, según el personaje; calzado grande. Cada prenda tiene que reconocerse en negro a 20 m.
4. **El detalle va pintado** (256 px por prenda, mate, como en PS2): costuras gruesas de contraste, bolsillos con solapa, canalé, cremalleras y desgaste. La malla solo da la forma grande.
5. **Presupuesto:** cada prenda ≤ 1.800 triángulos (el conjunto entero sigue ≤ 9.500); un material por prenda.

## Piezas propuestas
Por orden de prioridad, dentro de cada parte. ✔ = malla que ya existe y se mejora; ★ = malla nueva.

### Arriba
| Prenda | Qué la distingue (forma y textura) | Colores | Quién |
|---|---|---|---|
| ✔ Camiseta XL lisa | La del jugador de prueba. Cae recta hasta la entrepierna; ribete del cuello algo dado de sí; pliegue de doblado de tienda pintado. | blanco roto; negro | todos |
| ★ Camiseta XL estampada | La misma malla con un estampado frontal grande e inventado (foto serigrafiada desvaída, letras de un barrio ficticio) y el borde cuarteado. | negro; gris jaspeado | jóvenes, crew |
| ★ Camiseta «RIP» de memorial | Foto serigrafiada de una persona inventada, con fechas y alas pintadas: muy de la época y de la zona del memorial. Las caras de la foto, inventadas y borrosas. | blanco | civiles y bandas, cerca del memorial |
| ✔ Polo de punto con emblema | Polo de manga corta, cuello subido, tapeta de dos botones y un **emblema bordado grande inventado** en el pecho (forma propia: nada de jugadores de polo ni animales conocidos). Rayas anchas en una variante. | blanco; rayas azul marino y rojo | «preppy» de la época |
| ✔ Sudadera con capucha | Bolsillo canguro con costura doble, cordones con puntera metálica, puños de canalé fruncidos, capucha bajada con volumen. | gris jaspeado; negro | todos |
| ★ Sudadera con capucha subida | Variante con la capucha puesta sobre una gorra o un gorro (silueta propia). Se usa de noche y con nieve. | negro | noche, bandas |
| ✔ Plumífero acolchado | Cámaras horizontales anchas, cuello alto subido, brillo satinado algo más alto que el resto (el único). | negro; verde oliva | invierno |
| ★ Chaqueta de cuero con parches | Cuero marrón o negro, cuello de punto, **parches bordados inventados** (números, banderas genéricas, letras), cremallera dorada. | marrón; negro | los que van «bien» |
| ✔ Chaqueta universitaria | Cuerpo de paño y mangas de cuero claro con letra de chenilla inventada. | negro y crema; granate y crema | jóvenes |
| ★ Cortavientos de nailon | Anorak de colores en bloque, brillante y fino, con cremallera hasta media pecho. | negro y blanco | primavera y otoño |
| ★ Chaleco táctico / antibalas por fuera | Distinto del chaleco de plumas: placas, velcro, correas. Ya existe la regla del chaleco en el daño; esto es lo que se ve. | negro; oliva | bandas en incursión |
| ✔ Camiseta de baloncesto sobre camiseta | Malla de tirantes, ribete ancho, número genérico sin equipo. | blanco y rojo | verano |

### Abajo
| Prenda | Qué la distingue | Colores | Quién |
|---|---|---|---|
| ✔ Pitillo amontonado | El pantalón de 2012–2013: estrecho, con 4–6 pliegues apilados sobre la zapatilla; costura gruesa de contraste (hilo claro) y bolsillos traseros con solapa bordada inventada. | lavado claro; negro | jóvenes |
| ✔ Vaquero recto ancho | El de la referencia (`gang.png`): recto, lavado a la piedra, algo caído. | lavado claro | el jugador y los mayores |
| ★ Vaquero con rodillas rotas | Pitillo con rotos pintados en rodilla y muslo y algo de cuero o parche detrás. | gris lavado | 2014 en adelante |
| ✔ Pantalón de chándal con puño | Ajustado de tobillo, cintura de canalé y cordón, bolsillos de ojal. | gris; negro | todos |
| ★ Pantalón de camuflaje | Cargo de camuflaje boscoso, bolsillos de fuelle en el muslo. | camuflaje | bandas |

### Calzado
| Prenda | Qué la distingue | Colores | Quién |
|---|---|---|---|
| ✔ Zapatilla de baloncesto alta | Caña alta con correa, suela gruesa con borde de color y panel de charol. Forma propia, sin parecer un modelo concreto. | blanca y roja; negra | jóvenes |
| ✔ Bota de trabajo color trigo | Nobuk color trigo, cuello acolchado, cordón dorado; con frecuencia sin atar y con la lengüeta fuera. | trigo | invierno, todos |
| ★ Zapatilla de correr de malla | Perfil bajo, suela de espuma gruesa con burbuja genérica y malla pintada. | negra; gris | civiles |
| ✔ Zapatilla baja de piel | La lisa de siempre, blanca, con arrugas en la puntera. | blanca | el jugador |

### Cabeza, cara y cuello
| Prenda | Qué la distingue | Colores | Quién |
|---|---|---|---|
| ✔ Gorra plana de visera recta | Visera plana y la pegatina dorada de la talla aún puesta (muy de la época); bordado inventado delante. | negra; color de la banda | bandas (acento) |
| ✔ Gorro de lana con pompón | Con vuelta y pompón, rayas en una variante. | negro; rayas de la banda | invierno |
| ✔ Pañuelo de cabeza | Atado con colas, estampado de cachemira pintado (no liso). | color de la banda | bandas (acento) |
| ★ Pasamontañas | Solo ojos o ojos y boca, de punto. Se pone en incursiones y atracos. | negro | incursiones |
| ✔ Gafas de sol | Montura grande y cuadrada o tipo careta envolvente; cristal oscuro. | negras | todos |
| ✔ Cadena | Eslabón grueso; colgante grande inventado (figura o letra). | oro | los que van «bien» |
| ★ Fundas de oro en los dientes | Parte de la textura de la cara (abajo o arriba), sin malla. | oro | algunos |

## Qué se quita
Cuando estén hechas las piezas de arriba, salen del catálogo las variantes que solo cambian de color (unas 45: casi todas las de las líneas 79–135 de `Clothing.cs`). Antes no, para no dejar a los NPC con menos variedad mientras tanto. Las bandas pasan a llevar su color solo en la pieza de acento.

## Cómo se construye cada pieza
1. Se hace en Blender con las funciones de `vestuario.py` y las reglas del [README de personajes](../../blender/personajes/README.md): `skin_torso`/`skin_arm` arriba, `skin_leg` abajo, `skin_foot` en el calzado, pesos de lo que tiene debajo y `cut_hidden`.
2. `prueba_posturas.py`: nada se sale en ninguna postura.
3. Textura pintada a 256 px con la construcción de la tabla.
4. Exportar, regenerar la escena en la copia, capturar de cerca y de lejos (`ingame/personaje/vNN_…`) y grabar con `AnimationCapturePlayTests`.
5. Entrada en `Clothing.cs` con su icono (`UiKit.IconFor`).

## Fuentes y supuestos
- [ropa_epoca.md](ropa_epoca.md) (investigación del 2026-11-29, con sus fuentes).
- [Complex, «Chicago rappers' fashion and style» (2013)](https://www.complex.com/style/2013/06/chicago-rappers-fashion-style): en Chicago mandaba la mezcla de lujo y calle, y no un único uniforme.
- [Wikipedia, «Drill music»](https://en.wikipedia.org/wiki/Drill_music) y [Mic, «10 years ago, Chief Keef launched drill music into the mainstream»](https://mic.com/culture/chief-keef-interscope-deal-anniversary-chicago): el salto de la escena en 2012. El aire «preppy» (polo con emblema bordado grande) sale de aquí y de [Rolling Stone](https://www.rollingstone.com/music/music-features/chicago-rap-polo-g-saba-king-louie-1243648/).
- **Supuestos sin fuente directa, de lo que se sabe de la moda urbana de 2011–2014:** el pitillo amontonado con costura gruesa, la pegatina de la gorra, la chaqueta de cuero con parches, la camiseta «RIP», el pasamontañas y la bota sin atar. El usuario puede corregir cualquiera.
