# Home: la casa del personaje

El piso del jugador, en la planta 14 de T2, al que se sube en ascensor desde el vestíbulo de la torre. Lo construye `Editor/PrototypeSceneBuilder.Apartment.cs`. Todo se usa con **F** a pie, a través de `PlayerInteractor` (ver `Scripts/Interaction/`).

## `Elevator.cs`
Puerta de ascensor (`Interactable`). F lleva al jugador a `Destination` con un fundido a negro (`PlayerInteractor.Teleport`). Hay dos:
- `Ascensor_Vestibulo`, delante de los ascensores del vestíbulo de T2 (mundo (2.7, 0.25, 0.6)), radio 1.7: sube al piso (`LlegadaPiso`, mirando al este).
- `Ascensor_Piso`, delante de las puertas del ascensor del piso, radio 1.3: baja al vestíbulo (`LlegadaVestibulo`, mirando al portal).

`Configure(destination, prompt, radius)` lo usa el generador.

## `MenuInteractable.cs`
Base de los muebles con panel. Al abrir: `GameUi.MenuOpen` (bloquea movimiento, cámara, combate e inventario) y cursor libre; el tiempo no se frena. Se cierra con F, Esc o si el jugador se aleja. `LastClosedFrame` evita que el mismo F que cierra vuelva a abrir algo o suba a un coche. Los paneles son OnGUI provisional.

## `Wardrobe.cs` (armario)
Panel con la ropa que tiene el jugador, por partes: cabeza (o nada), torso, piernas y pies. Un clic se la pone al momento (`PlayerOutfit.Outfit.Equip`). Mientras está abierto, el personaje mira a la cámara para verse de frente.

## `SafeBox.cs` (caja fuerte) y `Stash.cs`
- `Stash` (lógica pura): 16 casillas (`Inventory`) y dinero. `Transfer(from, slot, to)` pasa un montón entero (lo que quepa). `Serialize` / `Deserialize`.
- `SafeBox`: panel con el inventario a la izquierda y la caja a la derecha. Un clic en una casilla la pasa al otro lado; las armas se guardan descargadas (`PlayerInventory.UnloadForStorage`: las balas del cargador vuelven al inventario). Botones para guardar o sacar 10 $, 100 $ o todo.
- Lo de la caja no se pierde al morir (la factura del hospital cobra lo que se lleva encima). Se guarda entre partidas en PlayerPrefs (`casa.caja`) al cerrar el panel.

## `Bed.cs` (cama) y `SaveGame.cs` (guardar la partida)

- **Toda clave nueva de PlayerPrefs que sea de la partida va en `SaveGame.TextKeys` o `NumberKeys`**: si no, *Partida nueva* (`SaveGame.StartOver`) la dejaría viva. Antes de borrar, copia lo guardado con el prefijo `anterior.`.
- La cama del piso (`Cama_Dormir`, la pone `PrototypeSceneBuilder.Apartment.cs`): F duerme 8 h con fundido, cura del todo y **guarda la partida**. Con la policía buscándote no se puede.
- `SaveData` (lógica pura): dinero, objetos que llevas, balas de cada cargador, arma en la mano, chaleco, hora y día. Texto `clave=valor`, una línea por campo; lo roto se ignora y se queda el valor por defecto. `WakeHour` da la hora al despertar y si pasa un día.
- `SaveGame`: lee y escribe en PlayerPrefs (`partida`). Al empezar, `Bed.Start` carga la partida si la hay (`Bed.Apply` → `PlayerInventory.Restore`, `WeatherSystem.SetHour`) y te despierta junto a la cama.
- Lo demás ya se guardaba solo: la ropa (`jugador.ropa`), la caja fuerte (`casa.caja`) y la carrera musical.
- **Tests:** `SaveGame.Disabled` (lo pone `Tests/PlayMode/PlayModeSetup.cs` para todos los PlayMode) y lanzar Unity con `-runTests` apagan el guardado: ni se lee ni se escribe, para no pisar la partida del usuario (PlayerPrefs es el registro de Windows).

## Limitaciones
- Solo se guarda al dormir (no hay guardado automático). No se guardan el nivel de búsqueda, los coches ni dónde estabas: siempre te despiertas en casa.
- No hay tiendas de ropa: el armario empieza con todo el catálogo (`ClothingCatalog`). El panel del armario va por partes (cabeza, torso, piernas, pies, cara y cuello), con las prendas en varias líneas si no caben y "Nada" en las partes que pueden ir vacías.
- Al morir se reaparece donde se empezó, no en casa.

Tests: `Tests/EditMode/HomeTests.cs`.

## Desde 2026-12-01

- `SafeBox` usa la rejilla común (`Inventory/ItemGridGui.cs`) y `MenuInteractable` el estilo común (`UI/UiTheme.cs`).
- La partida guarda también los estados de las trap houses (`trap=`) y la reputación (`rep=`); `Bed.Apply` los restaura.
- El almacén grande del jugador (48 casillas, por categorías) está en los trasteros del vestíbulo: `Scripts/Economy/Warehouse.cs`.
