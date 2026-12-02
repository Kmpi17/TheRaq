# Inventory: objetos, dinero y armas

## Lógica pura (`Inventory.cs`)
- `ItemDef`: id, nombre, descripción, tipo (`Weapon`, `Ammo`, `Consumable`), máximo por montón y color del icono. Los consumibles llevan `Heal`, `Stamina`, `Armor` y `StaminaBoostSeconds`; las armas, sus datos de tiro.
- `ItemCatalog`: todos los objetos, en código.

  | id | Objeto | Montón | Efecto |
  |---|---|---|---|
  | `pistola` | Pistola 9 mm | 1 | 50 de daño en el pecho, cargador de 12, semiautomática |
  | `pistola_auto` | Pistola automática | 1 | 9 mm, 50, cargador de 30, automática (mantener el clic), muy imprecisa en ráfaga |
  | `subfusil` | Subfusil compacto | 1 | 9 mm, 45, cargador de 30, automático, a dos manos |
  | `escopeta` | Escopeta recortada | 1 | Cartuchos, 8 perdigones de 18, 2 tiros, 30 m, a dos manos |
  | `municion_9mm` | Munición 9 mm | 120 | Se usa al recargar |
  | `cartuchos` | Cartuchos | 30 | Munición de la escopeta |
  | `venda` | Venda | 6 | Corta el sangrado |
  | `botiquin` | Botiquín | 3 | +50 de vida, corta el sangrado y deja la cojera y el brazo herido a la mitad |
  | `alitas` | Alitas fritas | 5 | +15 de vida, +40 de energía |
  | `bebida_energetica` | Bebida energética | 5 | Energía llena y recuperación ×2.5 durante 20 s |
  | `chaleco` | Chaleco | 2 | +50 de chaleco (solo protege el tronco) |
  | `dinero` | (no es un objeto) | — | Va a `PlayerInventory.Money` |

Campos de arma en `ItemDef` (2026-11-22): `Automatic`, `Pellets`, `PelletSpread`, `TwoHanded`; de curación: `StopsBleeding`, `TreatsWounds`. Desde 2026-11-28: `JamChance` (se encasquilla), `Melee` (arma blanca: sin munición, `UsesAmmo` falso), `Cuts` (corta y hace sangrar), `BreaksInto` (la botella pasa a botella rota al pegar) y `Throwable` (se tira apuntando). Armas nuevas: `revolver` (munición `municion_38`), `ak_corta` (`municion_762`), `subfusil_barato`, `subfusil_bolsillo`, `pistola_cargador_largo` (9 mm), `bate`, `navaja`, `botella` y `botella_rota`; la tabla con los números está en `Scripts/Combat/README.md`. Se venden en la casa de empeños (la botella, en el súper); los NPC las sacan de `NpcMath.RollWeapon`. `PlayerInventory.Use` también deja usar la venda o el botiquín si solo sangras o estás herido.

- `Inventory`: casillas fijas. `Add` llena primero los montones abiertos y luego las casillas vacías, y devuelve cuántos han cabido. Además: `Remove` (empieza por las últimas casillas), `RemoveAt`, `Count`, `Has`, `SpaceFor`, `Weapons()` y el evento `Changed`.

## `PlayerInventory.cs`
- Empieza con `startingItems` ("id:cantidad"; por defecto, la pistola cargada, 36 balas, un botiquín y 2 de alitas) y `startingMoney` (150 $).
- Guarda el arma equipada (`EquippedId`; null = puños) y las balas del cargador de cada arma (`Magazine`, `Reload`).
- **Tab** abre el panel: 12 casillas con icono de color y cantidad. Se elige una con el ratón y se usa, equipa o guarda, o se tira. Mientras está abierto, el tiempo va a 0.2× (`slowMotionScale`), el cursor queda libre y `GameUi.MenuOpen` bloquea movimiento, cámara y combate. En el coche no se abre.
- **Rueda del ratón / cruceta**: cambia entre puños y las armas que se llevan.
- `Use(slot)`: los consumibles solo se gastan si hacen falta (vida, chaleco o energía no llenos).
- `Drop(slot)`: tira el montón entero al suelo (`ItemPickup.Spawn`). Las balas del cargador de un arma tirada vuelven al inventario.
- `Pickup(id, count)`: lo llama `ItemPickup`; devuelve lo que ha cabido.
- `SpendMoney(amount)` y `AddMoney(amount)`.
- `UnloadForStorage(slot)`: antes de guardar un arma en la caja fuerte de casa, sus balas del cargador vuelven al inventario y deja de estar en la mano.
- Con otro menú abierto (armario, caja fuerte) Tab no abre el inventario.
- Avisos (`Message`), que el HUD muestra.

## `ItemPickup.cs`
Objeto en el suelo que gira y flota. Se recoge al pasar por encima a pie (radio de 1.1 m); si no cabe entero, queda lo que sobra. Lo que se tira tarda 1.5 s en poder recogerse.

Tests: `Tests/EditMode/InventoryTests.cs`.

Tiendas: se compra y se vende en los mostradores de los locales (`Scripts/Shops/`, precios en `ShopCatalog`).

## Truco: dinero infinito (2026-11-29)
**F9** enciende y apaga `PlayerInventory.InfiniteMoney`: se ve $999 999 y comprar, multas y hospital no gastan; al apagarlo vuelves a tener lo de antes. La partida guarda `RealMoney` (sin el truco) y con él encendido no se mete dinero en la caja fuerte. Es para probar; falta quitarlo o esconderlo en una versión final.

## Pendiente
- Guardar el inventario entre partidas.
- Iconos de verdad en vez de recuadros de color.

## Género para vender (2026-11-29)

`ItemKind.Goods`: `ItemCatalog.Weed` (hierba) y `ItemCatalog.Pills` (pastillas), de 40 en 40. Se compran al proveedor por el móvil y se venden en tus esquinas (`Scripts/Street/README.md`); usarlas desde el inventario solo da una pista. La policía te las quita si te detiene.

## Objetos de valor y categorías (2026-12-01)

- `ItemKind.Valuable` y `ItemCategory` (armas, munición, suministros, mercancía, objetos de valor): la categoría sale del tipo (`ItemDef.Category`) y la usan el almacén y el perista.
- `ItemDef.Value` (valor base en $) y `ItemDef.Stolen` (robado: la casa de empeños paga menos). Objetos nuevos: reloj, joyas, móvil robado, portátil, consola, altavoz, báscula, caja de zapatillas y **fajo de billetes** (al usarlo se suma al dinero; no se vende).
- Usar un objeto de valor solo dice dónde venderlo.
- `ItemGridGui.cs`: la rejilla de casillas de los paneles (caja fuerte, almacén, botín), con su muestra de color por objeto.
