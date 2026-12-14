# Interfaz (`Scripts/UI/`)

Identidad «Bajo las vías» (2026-12-14): placas de acero con dos esquinas cortadas, como las de la estructura del tren elevado; la navegación es una línea con paradas; el **naranja de farola de sodio solo marca lo elegido**; los precios van a rotulador. Diseño en Figma: [GTAChiraq, interfaz](https://www.figma.com/design/E2KjCSdiVuBa9Z6PdDgelj) (páginas «Sistema visual» y «Pantallas»).

Dos técnicas conviven:
- **uGUI + TextMeshPro, montado en código** (sin prefabs ni escena): HUD, menú principal, pausa, inventario y tiendas. Todo lo nuevo va así, con `UiKit`.
- **OnGUI con `UiTheme`**: los paneles anteriores (caja fuerte, armario, almacén, armero, perista, móvil, botín, carteles de misión, radio). Misma letra, colores y chapa.

| Archivo | Qué hace |
|---|---|
| `UiKit.cs` | El juego de piezas: colores, letras (`Face`), iconos (`Icon`, `IconFor(ItemDef)`), lienzo a 1920 × 1080 (`Canvas`), colocación (`Place`, `Stretch`) y piezas (`Plate`, `Panel`, `Text`, `Button`, `Bar`, `Key`, `Hints`, `List`…). |
| `PlateGraphic.cs` | La placa: malla con las esquinas cortadas, borde y remaches. Sin texturas. |
| `UiButton.cs` | `UiButton` (ratón, flechas y mando; `Chosen` = elegido, en naranja), `PanelIn` (entrada lateral de 0.2 s), `UiStop` (parada de la línea), `ConfirmBox` (confirmar lo que no tiene vuelta atrás). |
| `HudView.cs` | Cómo se ve el HUD. Qué enseña lo decide `Player/PlayerHud.cs`. |
| `MainMenu.cs` | Menú principal sobre el propio juego, con la cámara bajo las vías: Continuar, Partida nueva, Opciones, Salir. Sale solo al empezar; **no** en los tests (`SaveGame.Off`). |
| `PauseMenu.cs` | Pausa (Esc o Start): para el tiempo y el sonido y aplica las opciones (la escala de render, las sombras y el MSAA son del asset de URP: se devuelven al salir). Lee Esc antes que nadie y lo marca en `GameUi.EscapeHandledFrame`. |
| `PauseMenu.Pages.cs` | Cómo se ve: Resumen, Propiedades, Gráficos, Sonido, Control, Interfaz (`PausePage`, `Show`). |
| `InventoryView.cs` | «Lo que llevas»: rejilla y ficha de lo elegido. La lógica está en `Inventory/PlayerInventory.cs`. |
| `ShopView.cs` | El panel de las tiendas: rótulo del local, género, comprar y vender. La lógica, en `Shops/ShopCounter.cs`. |
| `UiTheme.cs` | Estilo de lo OnGUI. `Use()` es la primera línea de todo `OnGUI`: pone la piel y la escala. `Fit(alto)` encoge un panel que no cabe. |
| `GameSettings.cs` | Las opciones, solo datos. PlayerPrefs `opciones`; con `Off` (tests) no se lee ni se escribe. |

## Reglas

- Naranja = elegido o activo, nada más. Verde = dinero. Rojo = peligro o gasto sin vuelta atrás.
- Un menú que tapa la pantalla pone `GameUi.Covered` (esconde el HUD y los carteles). Con un `MenuInteractable` abierto el HUD también se esconde.
- En OnGUI se coloca con `UiTheme.ScreenW`/`ScreenH`, nunca con `Screen.width`/`height`: va escalado.
- Un objeto nuevo necesita icono (`UiKit.IconFor`; lo comprueba `UiKitTests`). Los iconos se generan con `ui/iconos/generar_iconos.py`.
- Pasar el ratón por encima resalta; elegir es con clic, con las flechas o con el mando.

## Letras e iconos

`Resources/UI/Fuentes/`: Big Shoulders Stencil y Display, Barlow Condensed (OFL) y Permanent Marker (Apache), con su licencia al lado. Los `… SDF.asset` se hornean con *GTAChiraq > Interfaz > Preparar letras* (`Editor/UiAssets.cs`): un signo nuevo hay que añadirlo ahí y volver a hornear. Necesita `Assets/TextMesh Pro` (recursos básicos de TMP, versionados).

## Limitaciones

- Propiedades enseña lo que existe (piso, caja, almacén, esquinas, trap houses descubiertas). El juego no tiene compra de propiedades.
- *Partida nueva* aparta la anterior con el prefijo `anterior.` en PlayerPrefs (una sola copia); no hay botón para recuperarla.

Capturas: `ingame/hud/` (test `HudCapturePlayTests`, **sin** `-batchmode`; `GTACHIRAQ_CAPTURA` da el nombre de la carpeta).
