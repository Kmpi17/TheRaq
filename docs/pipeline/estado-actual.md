# Estado actual (2026-12-17)

## Cómo se hace hoy el mundo

- **Todo el mundo sale de código.** La escena `Prototype.unity` la genera `PrototypeSceneBuilder` (58 archivos `.cs` en `Assets/_Project/Editor/`): calles, edificios, props, interiores, NPC, tráfico, luces y colliders. No se edita a mano: se regenera desde el menú *GTAChiraq > Construir escena prototipo*.
- **Geometría:** cajas y prismas de `ProceduralMeshes` (cajas con caras abiertas, `Prism` para formas en planta, `ArcStrip` para curvas) y alguna malla hecha a mano en código (montones de nieve, farolas).
- **Texturas:** pintadas por código en `ProceduralTextures.cs` (unas 2.000 líneas): ladrillo con ventanas, aceras, baldosas, estanterías con género, carteles. Baja resolución y algo gastadas.
- **Ventaja:** el mundo siempre coincide con el plano, las reglas (colliders, `NoClimb`, `NightLight`, malla de navegación) se aplican solas y cualquier cambio es un diff de texto.
- **Límite:** la geometría se queda en cajas. Cornisas, alféizares, marcos, escaleras exteriores, galerías y muebles con forma cuestan mucho de escribir a mano y se quedan simples. Es justo lo que el usuario quiere mejorar.

## Lo que ya sale de Blender (y funciona)

Tres caminos con el mismo patrón, que son la base de la propuesta:

| Qué | Script | Exporta | Lo lee |
|---|---|---|---|
| Armas y sus piezas | `blender/armas/armas.py` | `Models/Armas/armas.json` + `Tex_Arma_*.png` | `PrototypeSceneBuilder.Weapons.cs` |
| Personaje, ropa, pelo, manos | `blender/personajes/personaje_base.py` (+ `vestuario.py`, `peinados.py`, `manos.py`) y `exportar_unity.py` | `Models/PersonajeBase/personaje_base.json` + `Tex_*.png` | `PrototypeSceneBuilder.SkinnedBody.cs` |
| Salas de tienda (2026-12-18; de momento, solo una de prueba) | `blender/tiendas/tiendas.py` (+ `salas.py`, `exportar.py`) | `Models/Tiendas/<id>.json` + `Tex_Tienda_*.png` | `PrototypeSceneBuilder.ShopRooms.cs` |

El patrón:
1. **Un script de Python construye la pieza entera** en Blender (nada hecho a mano que no se pueda repetir) y guarda el `.blend`.
2. **Un exportador escribe un JSON** con vértices, normales, UV y submallas por material, ya en los ejes de Unity (`(x, y, z) → (-x, z, -y)` y triángulos al revés), y las texturas `Tex_*.png` pintadas por código (128 px, sRGB).
3. **El generador de la escena lee el JSON** (`JsonUtility`), crea las mallas y los materiales y añade lo que el juego necesita (colliders, componentes). Si falta el JSON, avisa y sale una versión de primitivas.

No hay FBX ni prefabs en el proyecto: lo de Blender entra como datos.

## Herramientas conectadas (MCP)

| Herramienta | Para qué sirve aquí |
|---|---|
| **MCP de Unity** (`com.coplaydev.unity-mcp`, en el editor del usuario) | Leer la consola, la escena y el estado; con permiso, ejecutar menús (regenerar la escena), refrescar y compilar. Incluye `blender_bridge`: hablar con Blender desde Unity, importar un modelo y comparar una captura de Blender con una de Unity. |
| **MCP de Blender** (`mcp__blender__*`) | Ejecutar Python en el Blender abierto del usuario, mirar la escena (`look`) y su información. También genera modelos con IA y trae assets de bibliotecas, pero eso **no se usa** sin pedirlo (cuesta créditos y rompe la estética). |
| **Blender en segundo plano** (`blender.exe -b --python`) | Lo que se usa hoy: construir, renderizar capturas de prueba y exportar sin abrir la ventana. |
| **Habilidad `kiln`** | Ayuda para modelar, optimizar (triángulos, LOD), revisar normales y exportar. |
| **Claude in Chrome** (y Google Maps cuando se conecte) | Buscar referencias reales antes de diseñar (regla de `CLAUDE.md`). |
