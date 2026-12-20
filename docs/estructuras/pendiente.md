# Pendiente e ideas

## Historia y misiones (anunciado por el usuario el 2026-12-19, sin planificar)
Habrá un mapa de planificación para la historia y las misiones. Ya le toca: la visita a la cárcel donde Avon te dice que te quedes la torre T2 (#70) y lo que haga Avon después. Cárcel inventada, sin nombre real. También el **encargo que enseña a disparar**, cuando Kai esté más curtido en la calle ([#102](https://github.com/Kmpi17/TheRaq/issues/102)). El **principio** de la historia (quién eres, la escena inicial y el primer encargo, que hace de tutorial) se decide antes, en el mapa [explicar las mecánicas dentro del juego](https://github.com/Kmpi17/TheRaq/issues/98); el resto parte de lo que salga ahí.

## Territorios de las bandas más grandes (pedido el 2026-12-20, sin planificar)
El usuario quiere zonas más grandes en vez de pequeñas y repartidas. Reparto de hoy en [facciones.md](../npcs/facciones.md). Al decidirlo, elegir también de qué banda es el que conducía el coche que mató a la madre de Kai ([#100](https://github.com/Kmpi17/TheRaq/issues/100)).

## Plan por fases (pedido el 2026-12-03)
Una fase cada vez; al acabar, informe y **esperar el OK del usuario** antes de la siguiente (ver `CLAUDE.md`, *Planes por fases*). Petición entera en [peticiones/2026-12.md](peticiones/2026-12.md).
1. ~~Animaciones e interacciones: puertas de las trap houses con bisagras, puertas de coche, subir, bajar y forzar.~~ Hecha (2026-12-03 a 06), pendiente del OK del usuario.
2. **Hecha el 2026-12-14, con el OK del usuario.** Pisos trap rediseñados (no las casas trap, 2026-12-07; decidido en el mapa de GitHub #27 y hecho en la épica #36 — Pisos trap más grandes y por tipos): más grandes (cuartos y pasillos), por tipos (plantación con lámparas de cultivo, almacén con paquetes y estanterías, vivienda normal limpia o deteriorada, de actividad con gente entrando y saliendo), sin repetir muebles, luz coherente y todo transitable.
3. Interiores de los bloques altos: pasillos anchos, puertas de pisos, luz de techo, escaleras y zonas comunes, con NPC hablando, apoyados, entrando y saliendo y vendiendo. **En planificación (2026-12-14): solo la torre T2**, con el piso del jugador ampliado; mapa de GitHub #47 (Mapa: interior de la torre del jugador, T2). Las otras torres, después.
4. Yonquis: sentados o apoyados, vagando, cerca de las trap houses, entrando y saliendo, que reaccionen al jugador; variedad y buen rendimiento.
5. Edificios: two-flats al nivel del resto (con vegetación de invierno), tejados a cuatro aguas, balcones de hormigón, porches de madera traseros y torre en chaflán (ya estaban abajo en esta lista).
6. Locales bajo el tren (acera oeste de la avenida) e interiores de la fábrica abandonada, la nave de las cocheras de autobuses y el gimnasio del instituto.
7. Calles: parches y grietas en las calzadas de barrio, textura en las rampas de la autopista, señales de aparcamiento, dirección única y zona escolar, y cables que crucen hasta las casas.
8. Fondo fuera del mundo: rascacielos lejanos, depósito de agua, campanario, antena y otros hitos.

- NPC ([NPCS.md](../../NPCS.md)): hecho lo básico (sitios y horario de tiendas). Faltan sitios en los porches traseros y más sitios a cubierto para la lluvia (marquesinas, portales de Kessler), y pasos de cebra en la malla para que los civiles crucen por ellos.
- Más detalle en las calzadas de los barrios de casas: ya tienen alcantarillas, sumideros, STOP y pasos de cebra en las bocas (2026-11-16), pero siguen con la textura `Road` sencilla, sin parches ni grietas selladas como las calles grandes.
- Detalle vial ([calles.md](calles.md)): NPC que crucen con el muñeco (el tráfico ya respeta los semáforos, 2026-11-17); postes con cables también en las calles de barrio que no tienen callejón; señales de aparcamiento (NO PARKING / TOW ZONE), de dirección única y de zona escolar junto al instituto; cables que crucen la calle hasta las casas.

- Pasar los two-flats de los alrededores al mismo nivel de texturas y detalle que el barrio de viviendas.
- Tejados a cuatro aguas en los bloques bajos, como en `oblock.png`.
- Balcones de hormigón en las fachadas (`gang.png`).
- Casa del jugador: comprar ropa en tiendas para el armario, reaparecer en casa al morir, más muebles que se usen (tele, cama para pasar la noche). El piso ampliado y sus mejoras por cuartos ya están decididos (#52, en el mapa #47).
- Llevar la vegetación de invierno (árboles variados, nieve y maleza) a los two-flats.
- Traseras de los bloques del barrio de viviendas con porches de madera como los del barrio de casas (`apartaments.jfif`).
- Torre con la esquina en chaflán (`projects.png`).
- Locales en la acera oeste de la avenida principal, bajo el tren (tienda de licores, comida rápida, peluquería; letreros sin marcas reales).
- Coches: más modelos (pickup, coche de policía genérico) y cristales rotos. El tráfico ya circula (2026-11-17).
- Sonido del tren al pasar y chispas en los raíles.
- Autopista: rampas de entrada y salida para poder circular, y coches que frenen y cambien de carril.
- Instituto: luces reales en las torres de focos de noche, interior del gimnasio, y peatones (alumnos) a la salida.
- Estudio: sonido del beat al grabar, mejoras compradas con la fama (micro, monitores) y misiones del rango siguiente.
- Personajes (NPC) en la zona de reunión y en el memorial.
- Cocheras: algún tren que entre o salga por la rampa, vigilante (NPC) en la caseta y misiones dentro (robar piezas, pintar un vagón).
- Manzana central: planta baja abierta con pilares en alguna torre, galerías exteriores y coches que entren y salgan de los aparcamientos.

## Profundidad y zonas nuevas (propuesta del 2026-11-16, sin elegir)
- **Huecos del plano:** suroeste (x −275…−120, z −90…−300) → zona industrial abandonada (naves, chatarrería, chimenea); sureste (x 120…300, z −90…−300) → parque grande con lago helado y caseta, o centro comercial pequeño con aparcamiento; borde este (x 250…300) → terraplén del tren de mercancías con puentes sobre las calles, que cierra el mapa.
- **Hitos que se ven de lejos** (uno por zona, para orientarse y dar escala): depósito de agua sobre un tejado, campanario de iglesia, chimenea de fábrica, vallas publicitarias junto a la autopista, antena de telefonía.
- **Fondo fuera del mundo** (x/z más allá de ±300, sin colliders ni scripts): silueta de rascacielos inventados al norte (de noche, ventanas encendidas), tejados bajos en cajas sin detalle y calles que siguen rectas con farolas hasta perderse en la niebla (que acaba a 260 m de día).
- **Sin sobrecargar:** densidad desigual (zonas llenas y respiros: solares, parques, aparcamientos), detalle pequeño solo donde se anda, LOD e impostores para lo lejano, y lo de fondo como estático sin luces reales.

## Ampliación a 1 km × 1 km (pedida el 2026-11-16, reparto propuesto)
- **Sur** (z −300…−500, y los huecos del suroeste): zona industrial con naves, chatarrería y chimenea, una vía de mercancías en terraplén (E–O) con ramales a las fábricas y enlace con las cocheras, y una estación nueva del elevado.
- **Este** (x 300…500): parque grande con lago helado; centro comercial con aparcamiento en el hueco del sureste, junto a la avenida.
- **Oeste** (x −500…−300, al otro lado de la autopista, por los puentes de z ±80) y **norte** (z 300…500): barrios nuevos de casas y bloques, con un parque de barrio.
- Fases: 1) infraestructura (límite del mundo en una constante, suelo, avenidas y elevado hasta el borde, autopista, plano); 2) sur industrial; 3) este; 4) norte y oeste.
- **Hecho (2026-11-16): el norte** (`barrio-norte.md`), hasta `WorldNorthZ` = 500. El terraplén del norte puede ser la misma vía de mercancías que baje por el este hasta la zona industrial del sur.
- **Hecho (2026-11-17): el sur industrial** (`sur-industrial.md`), hasta el canal (`SouthQuayZ` = −485). Quedan el este (x 300…500, y el descampado del sureste) y el oeste.

## Barrio norte: lo que queda (2026-11-16)
- Probar en el editor: abrir Unity, *GTAChiraq > Construir escena prototipo* y pasear por el norte (pasos inferiores, rotonda, aparcamiento del centro comercial, NPC en los sitios de paso nuevos).
- Opcional: facción para el barrio norte (ahora libre) y sus `HabitualSpots`.

## Polígono del sur: lo que queda (2026-11-17)
- Probar en el editor: la curva de S WHARF RD con el coche, los pasos a nivel, el puente levantado y la estación sur (subir por las escaleras).
- Unir la vía de mercancías con el terraplén del norte por el este (fase 3) y con las cocheras del elevado.
- Que el puente basculante baje y suba de vez en cuando (ahora siempre está levantado) y algún barco por el canal.
- Interiores: la fábrica abandonada (sitio de reunión o escondite) y la nave de las cocheras de autobuses.
- Facción para el polígono (ahora libre) y sus `HabitualSpots` (la fábrica abandonada es un buen sitio).

## Tests (2026-11-17)
- En batchmode sobre la copia fallan 4 tests PlayMode que usan `Tap()` con eventos en cola (`ClimbPlayTests` ×3 y `PlayerMovementPlayTests.C_CrouchesSlowerAndStandsBackUp`); ya fallaban antes del barrio norte y no tocan código cambiado. Revisar si es el entorno de batchmode o el input.

## Tráfico y lo que se mueve: lo que queda (2026-11-17)
- ~~Robar un coche del tráfico (sacar al conductor)~~ hecho el 2026-12-16 (parado o casi; ver `Scripts/Traffic/README.md`). Faltan conductores NPC visibles (los cristales son opacos), que el conductor salga arrastrado desde el asiento y coches que se paren a dejar cruzar a los peatones en los pasos de cebra.
- ~~Mapa del juego (M), petición del 2026-12-16: que se vea mejor y no sea una captura cenital sin más.~~ Hecho el 2026-12-17: mapa dibujado (`MapStyle`, ver `Scripts/Map/README.md`). De noche se oscurece (`MapMath.DaylightTint`) y el jugador pone su marca con clic derecho, con la ruta por las calles (GPS) dibujada en el mapa.
- Que los cruces sin semáforo se repartan el paso (ahora solo frena el que ve a otro delante) y adelantar a un coche parado.
- Policía patrullando y coches de las facciones por su barrio (con la música alta).
- La diagonal S HALDANE AVE en la red del tráfico; rampas de la autopista oeste para que el tráfico entre y salga (la del este ya las tiene).
- Más líneas de autobús (al sur, a la estación sur) y una marquesina con techo en alguna parada.
- Que el puente basculante baje y suba (ahora siempre arriba) y vapor también de los tejados.

## Zona este (hecha el 2026-11-30; lo que queda)
- Una facción para la zona este (ahora es de nadie) y sus esquinas de venta.
- Que los coches de la ciudad cambien de carril en la autopista (ahora el tráfico de la ciudad va solo por el carril derecho y los decorativos por los otros dos).
- Textura de calzada en las rampas (ahora asfalto liso).
