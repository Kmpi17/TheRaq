# Pipeline de assets: Blender → Unity (propuesta, 2026-12-17)

Petición del usuario (2026-12-17): Blender pasa a ser la herramienta principal para crear assets 3D y Unity sigue siendo el motor. Antes de tocar nada: **analizar, documentar y proponer**, sin rehacer el proyecto, sin modificar assets existentes, sin cambiar la dirección artística y sin generar modelos a lo loco. Y que el usuario **aprenda el flujo**, no solo delegarlo.

**Estado: propuesta,** salvo los interiores de tienda, ya decididos el 2026-12-18 (#69, ver [que-va-donde.md](que-va-donde.md)). De estos está construida la base (#77, [blender/tiendas/](../../blender/tiendas/README.md)), con una sala de prueba; lo demás, todavía no. Las decisiones difíciles de deshacer (formato de exportación, estructura de la biblioteca, dónde va el complejo) se cierran con el usuario en `/wayfinder` antes de escribir código.

Este archivo es el índice. Lee solo el tema que necesites:

| Archivo | Qué tiene | Cuándo leerlo |
|---|---|---|
| [estado-actual.md](estado-actual.md) | Cómo se hacen hoy los assets, qué ya sale de Blender y qué herramientas (MCP) hay | Para entender de dónde se parte |
| [que-va-donde.md](que-va-donde.md) | Qué sigue en código o en Unity y qué pasa a Blender | Antes de decidir cómo se hace algo nuevo |
| [blender-unity.md](blender-unity.md) | El camino propuesto, paso a paso, y cómo hacerlo tú mismo | Al crear o exportar una pieza |
| [biblioteca-modular.md](biblioteca-modular.md) | Reglas de la biblioteca de piezas reutilizables: medidas, nombres, texturas, triángulos | Al diseñar una pieza o una familia |
| [referencias.md](referencias.md) | Cómo se buscan y usan las referencias reales (Chrome, Google Maps) y lo encontrado | Antes de diseñar cualquier cosa |
| [complejo-ficticio.md](complejo-ficticio.md) | Primer caso: el complejo residencial ficticio (análisis, tipos de edificio, distribución, qué va en Blender) | Al trabajar en el complejo |

Relacionado: los interiores de tienda (mapa de GitHub #56) son el otro primer usuario de la biblioteca; su ticket #69 («Qué se hace en Blender y qué sigue en código en los interiores») ya está decidido.
