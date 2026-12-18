# El camino Blender → Unity (propuesto)

Generaliza lo que ya funciona con las armas y el personaje ([estado-actual.md](estado-actual.md)) a una **biblioteca de piezas**. La biblioteca no está construida; las salas de tienda ya siguen este camino con su propio exportador (2026-12-18, #77): los pasos para hacerlo a mano están en [blender/tiendas/README.md](../../blender/tiendas/README.md).

## Los pasos

1. **Referencias** — antes de modelar, se buscan fotos reales de la época ([referencias.md](referencias.md)) y se apunta qué se toma de cada una.
2. **Script de la familia** — cada familia de piezas tiene su script en `blender/kit/<familia>.py` (por ejemplo `fachada_ladrillo.py`, `mobiliario_tienda.py`). Construye todas sus piezas con funciones con parámetros (ancho, alto, número de peldaños) y guarda `blender/kit/<familia>.blend`. Se puede abrir y mirar; lo que vale es el script.
3. **Revisión en Blender** — capturas de prueba (`blender -b`) desde los ángulos que se verán en el juego, junto a una pieza de medida conocida (el personaje mide 1,8 m). Se miran antes de exportar.
4. **Exportar** — un exportador común (`blender/kit/exportar.py`, sacado de los dos que ya hay) escribe `Assets/_Project/Models/Kit/<familia>.json` (malla en ejes de Unity, UV, submallas por material, sus formas de colisión y su punto de apoyo) y `Tex_Kit_*.png`.
5. **Unity** — una sola clase del generador (`KitLibrary`, nueva) lee los JSON y guarda cada pieza como malla de Unity (`.asset`) en `Models/Kit/`. El generador de cada zona pide piezas por nombre (`Kit.Place("Fachada_Portal_Marquesina", posición, giro)`) y les añade los componentes del juego.
6. **Regenerar y comprobar** — *Construir escena prototipo*, capturas en `ingame/<elemento>/vNN_<cambio>/` y los tests que toquen.

## Por qué así y no con FBX

- **No rompe nada:** las referencias no dependen de un archivo importado que cambie de nombre. Si una pieza falta, el generador avisa y pone una caja (como hacen hoy las armas).
- **Materiales controlados:** el material lo crea el generador con el shader del proyecto (URP) a partir del nombre de la textura; nada llega con materiales raros de la exportación.
- **Físicas y funciones intactas:** los colliders y componentes los pone el generador, igual que ahora. El JSON solo propone las formas de colisión (cajas simples), no las impone.
- **Se puede repetir:** script → JSON siempre da lo mismo, y los cambios se ven en un diff.
- **Contra:** hay que mantener el exportador. Alternativa: FBX con el importador de Unity, más estándar pero menos controlado (materiales, escala, ejes). Es una **decisión difícil de deshacer**: se cierra con el usuario (y con un ADR si él lo quiere) antes de escribir el exportador.

## Hacerlo tú mismo (para aprender el flujo)

1. Abre Blender y el `.blend` de la familia (o un archivo vacío).
2. En la pestaña *Scripting*, abre `blender/kit/<familia>.py` y dale a *Run Script*: se construyen todas las piezas.
3. Cambia un parámetro en el script (por ejemplo el vuelo de una cornisa) y vuelve a ejecutarlo: verás la pieza nueva.
4. Ejecuta `blender/kit/exportar.py`: escribe el JSON y las texturas en `Assets/_Project/Models/Kit/`.
5. En Unity, *GTAChiraq > Construir escena prototipo* y pulsa Play.

También se puede modelar a mano en Blender una pieza puntual; para que entre en la biblioteca, se le pone el nombre de la convención ([biblioteca-modular.md](biblioteca-modular.md)) y el exportador la recoge igual. Lo que se haga a mano se documenta, porque el script no puede volver a hacerlo.
