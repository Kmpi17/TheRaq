# Estilo de la interfaz (`Scripts/UI/`)

Petición del usuario (2026-12-01): mejorar el diseño del HUD.

| Archivo | Qué hace |
|---|---|
| `GameSettings.cs` | Opciones del juego (2026-12-02), solo datos: gráficos (detalle, resolución de render 50–100 %, sombras, antialiasing, VSync, límite de FPS, pantalla completa, resolución), sonido (general, radio), control (sensibilidad de ratón y mando, invertir Y, campo de visión) e interfaz (tamaño del HUD). Se guardan en PlayerPrefs `opciones` como «clave=valor;…»; `Parse` acota todo. `GameSettings.Current` lo leen la cámara, la radio y el HUD. Con `Off` (tests: `Disabled` o `-runTests`) no se lee ni se escribe nada. |
| `PauseMenu.cs` | Menú de pausa (Esc o Start, si no hay otro menú abierto): para el tiempo y el sonido, suelta el ratón; Continuar, pestañas Gráficos / Sonido / Control / Interfaz, valores de fábrica y salir. Cada cambio se aplica y se guarda al momento. Se crea solo en cualquier escena con `PlayerHud` (no hace falta regenerar). La escala de render, las sombras y el MSAA son del asset de URP: se devuelven al salir (en el editor, para no cambiar el asset del proyecto). Lee Esc antes que nadie (`DefaultExecutionOrder(-200)`) y lo marca en `GameUi.EscapeHandledFrame` para que la cámara no suelte el ratón por él. |
| `UiTheme.cs` | Estilo común de todo lo OnGUI. `UiTheme.Use()` (primera línea de cada `OnGUI`) pone una piel con cajas y botones redondeados oscuros. Colores: acento naranja sodio (las farolas), dinero verde, peligro rojo, chaleco azul, energía amarilla. Ayudas: `Panel` (tarjeta con barra de acento y título), `Bar` (barra con texto), `Prompt` (tecla dibujada + texto, para los «F: …» y «Mantén F: …» de `SplitPrompt`), `Banner` (mensajes) y `Shadowed` (texto con sombra). |

El HUD (`Player/PlayerHud.cs`) lo usa: abajo a la izquierda, tarjeta de vida, chaleco y energía (la barra parpadea en rojo con poca vida) y las heridas encima; arriba a la derecha, el arma con el cargador en grande (color según lo lleno) y la reserva, el dinero, el tiempo, el territorio con su color y las estrellas de búsqueda; los avisos de NPC en ámbar y las órdenes de la policía en azul. Los paneles (`MenuInteractable`) usan sus estilos de título y texto.

**Regla**: todo `OnGUI` nuevo empieza con `UiTheme.Use()` y usa sus colores y ayudas, no estilos propios.

## Rediseño del HUD (2026-12-02)

Petición del usuario: «el hud lo intentaría mejorar más el diseño, fíjate en más juegos». Estilo propio de juego de calle de los 2010: limpio, la información agrupada en las esquinas y todo legible sobre la nieve.

- **Escala**: el HUD se dibuja en unidades de 1080 p (`UiTheme.HudScale`, 0.75–2) por el tamaño de las opciones (`GameHudScale`); `ScreenW`/`ScreenH` dan la pantalla en esas unidades.
- **Arriba a la derecha**, de arriba abajo: la hora y el tiempo; una tarjeta con el nombre del arma en naranja y el cargador en grande (rojo vacío, ámbar casi vacío), la reserva al lado y la recarga como barra fina; el dinero grande en verde; los cuatro rombos de búsqueda, más grandes y con hueco para los que faltan; el barrio como etiqueta (`Chip`) de su color.
- **Abajo a la izquierda**: chaleco (fino, azul), vida (gruesa, con «VIDA» y el número dentro) y energía (fina) en una tarjeta con franja naranja (roja y parpadeando con poca vida); las heridas, como etiquetas encima. Con poca vida, además, los bordes de la pantalla laten en rojo.
- **Avisos**: `PromptLine` dibuja varias teclas en una píldora («Espacio pasar por encima · F subir»), con la línea de acento debajo. Los mensajes (`Banner`) van en una línea con la línea de color abajo. Los textos llevan contorno (`Outlined`), no solo sombra.
- La mira lleva un punto en el centro.

Capturas: `ingame/hud/v01_antes/`, `v02_rediseno/` y `v03_mapa_y_pausa/` (test `HudCapturePlayTests`, se lanza **sin** `-batchmode`).
