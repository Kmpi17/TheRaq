# NPC: diseño del comportamiento

Cuaderno de diseño de los personajes no jugadores: cómo deben comportarse, por qué y cómo se hace. El código está en [`Scripts/NPC/`](Assets/_Project/Scripts/NPC/README.md) (detalle, números y limitaciones en su README).

**Estado (2026-11-15): implementado por fases** en [`Scripts/NPC/`](Assets/_Project/Scripts/NPC/README.md). Ya funcionan la población por hora y tiempo, siete facciones (dos del barrio norte que van por libre, 2026-11-21), los sitios habituales y de paso (`NpcSpot`, el `ActivitySpot` de abajo), las tiendas que cierran, los territorios, la reacción de enemigos (mirar → encarar → disparar) y aliados (defienden su zona), los civiles que huyen y las incursiones nocturnas. Policía desde el 2026-11-21 ([policia.md](docs/npcs/policia.md)). Falta: coches con NPC, misiones de facción y la ropa como disfraz. Se lee antes de tocar cualquier NPC. Depende del sistema de hora y tiempo (`WeatherSystem`, `DayCycleMath`, `WeatherMath`; ver [World/README](Assets/_Project/Scripts/World/README.md)).

Todo es ficticio: grupos, bloques, personajes y lugares inventados, sin nombres de bandas reales ni parecidos con personas reales (ver `CLAUDE.md`).

Este archivo es solo el **índice**; el contenido está separado por tema en [`docs/npcs/`](docs/npcs/). Lo nuevo se escribe en el archivo del tema.

| Archivo | Qué tiene |
|---|---|
| [peticiones.md](docs/npcs/peticiones.md) | Lo que pide el usuario sobre los NPC, el personaje y las animaciones (con fecha), partido por fechas en `docs/npcs/peticiones/`. Cada petición nueva va al último archivo |
| [investigacion.md](docs/npcs/investigacion.md) | Qué dice la realidad (comportamiento, mercados al aire libre…) y fuentes |
| [diseno.md](docs/npcs/diseno.md) | Cómo se hace: población, aparición, sitios, utilidad, incursiones, tiendas, reacciones y orden de trabajo |
| [facciones.md](docs/npcs/facciones.md) | Facciones, territorios, alianzas, colores y esquinas habituales |
| [combate.md](docs/npcs/combate.md) | Combate (2026-11-22): cómo son los tiroteos callejeros reales, puntería, supresión, moral, cobertura, derribados y rendidos, armas |
| [ropa_epoca.md](docs/npcs/ropa_epoca.md) | Ropa, peinados y caras de la época (2011-2014): investigación con fuentes y qué hay en el juego |
| [catalogo_ropa.md](docs/npcs/catalogo_ropa.md) | Catálogo de ropa nuevo (propuesta del 2026-12-16): piezas distintas en vez de colores, prioridades, qué se quita y cómo se construye cada una |
| [guia_visual.md](docs/npcs/guia_visual.md) | Dirección artística de los personajes (2026-12-15): drill 2011-2014 + acabado PS2, qué se toma de `img/gang.png`, reglas de estilo y el personaje de prueba |
| [reacciones.md](docs/npcs/reacciones.md) | Personalidades, qué hacen cuando les apuntas, cómo se defienden las trap houses (sin salir a la puerta) y cómo esquivan los peatones los coches (2026-12-02) |
| [policia.md](docs/npcs/policia.md) | Policía: investigación de Chicago, decisiones del usuario, niveles de búsqueda, testigos, cárcel y relación con el barrio |
