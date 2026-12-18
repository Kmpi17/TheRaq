# Qué sigue en código y qué pasa a Blender

Regla general propuesta: **Blender hace la forma; el generador decide dónde va y qué hace.** Lo que depende del plano, de las reglas del juego o de componentes se queda en código; lo que es geometría con detalle pasa a Blender.

## Se queda en el generador (código) o en Unity

| Qué | Por qué |
|---|---|
| Calles, aceras, terreno, trazado de manzanas, la red del tráfico | Salen del plano (`NamedStreets()`, `mapa/generar_mapa.py`) y el tráfico se construye de ellas |
| Dónde va cada edificio y cada pieza, y su variación (azar con semilla) | Así 28 locales o 40 bloques no salen iguales y el plano coincide siempre |
| Colliders, `NoClimb`, `NoCover`, `BreakableProp`, `SolidVisual`, capas | Son reglas del juego (escalar, cubrirse, romper) que no deben depender del modelo |
| Luces (`NightLight`), `IndoorVolume`, malla de navegación, `NpcSpot` | Funcionan por componentes y por la escena entera |
| Interfaz (`UiKit`), NPC, coches, sistemas | No son assets 3D |
| Texturas que se repiten en grande (ladrillo de fachada, asfalto, acera) | Ya existen en `ProceduralTextures` y deben seguir iguales en todo el mundo (armonía entre zonas) |

## Pasa a Blender

| Qué | Por qué |
|---|---|
| **Piezas de fachada**: marcos de ventana, alféizares y dinteles, cornisas y remates, portales con marquesina, escaleras exteriores, galerías con barandilla o malla | Es el detalle arquitectónico que el código no consigue y lo que más sube la calidad |
| **Edificios singulares** (los que solo hay uno: una iglesia, la caseta de calderas con chimenea del complejo) | Merece la pena modelarlos enteros |
| **Mobiliario e interiores**: mostradores, jaula blindada, neveras, estanterías, vitrinas, percheros, cocinas, sillones de barbería | Hoy son cajas con una textura encima |
| **Props de calle con forma**: bancos, cubos, papeleras, buzones, contadores, aparatos de aire, vallas especiales | Mejoran mucho de cerca |
| **Personajes y armas** | Ya están en Blender |

## Caso dudoso: edificios enteros que se repiten

Un bloque de viviendas que aparece 20 veces **no** se modela entero en Blender: se monta en el generador con **módulos** de Blender (tramo de fachada, esquina, portal, tejado) y la caja de ladrillo de siempre. Así cada bloque puede tener otro largo, otra altura u otro portal sin modelar variantes a mano. Ver [biblioteca-modular.md](biblioteca-modular.md).

## Decidido: interiores de tienda (2026-12-18, #69)

Aquí Blender hace la **sala entera** (paredes, suelo, techo y muebles), no solo las piezas: un script la monta con muebles comunes según la ficha de cada local. El generador sigue poniendo el local en su sitio, la fachada, el hueco de la puerta y todo lo que hace funcionar el juego (colliders, luces, malla de navegación, dependiente, puntos de F). Llega en **JSON**, sin FBX. Piloto: la tienda de licores de la franja de negocios. Detalle en el issue #69.
