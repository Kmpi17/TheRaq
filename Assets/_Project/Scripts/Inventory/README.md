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
  | `pollo_frito` | Pollo frito | 5 | +18 de vida, +35 de energía |
  | `porcion_pizza` | Porción de pizza | 5 | +12 de vida, +45 de energía |
  | `bebida_energetica` | Bebida energética | 5 | Energía llena y recuperación ×2.5 durante 20 s |
  | `chaleco` | Chaleco | 2 | +50 de chaleco (solo protege el tronco) |
  | `dinero` | (no es un objeto) | — | Va a `PlayerInventory.Money` |

Campos de arma en `ItemDef` (2026-11-22): `Automatic`, `Pellets`, `PelletSpread`, `TwoHanded`; de curación: `StopsBleeding`, `TreatsWounds`. Desde 2026-11-28: `JamChance` (se encasquilla), `Melee` (arma blanca: sin munición, `UsesAmmo` falso), `Cuts` (corta y hace sangrar), `BreaksInto` (la botella pasa a botella rota al pegar) y `Throwable` (se tira apuntando). Armas nuevas: `revolver` (munición `municion_38`), `ak_corta` (`municion_762`), `subfusil_barato`, `subfusil_bolsillo`, `bate`, `navaja`, `botella` y `botella_rota`; la tabla con los números está en `Scripts/Combat/README.md`. Se venden en la casa de empeños (la botella, en el súper); los NPC las sacan de `NpcMath.RollWeapon`. `PlayerInventory.Use` también deja usar la venda o el botiquín si solo sangras o estás herido.

- `Inventory`: casillas fijas. `Add` llena primero los montones abiertos y luego las casillas vacías, y devuelve cuántos han cabido. Además: `Remove` (empieza por las últimas casillas), `RemoveAt`, `Count`, `Has`, `SpaceFor`, `Weapons()` (tipos de arma sin repetir) y el evento `Changed`. Para las armas (2026-12-06): `AddStack` (una casilla entera con sus datos; dice en qué casilla ha ido), `SetWeaponState`, `WeaponSlots()` (cada arma, aunque se repita el tipo) y `FirstSlotOf`.

## `PlayerInventory.cs`
- Empieza con `startingItems` ("id:cantidad"; por defecto, la pistola cargada, 36 balas, un botiquín y 2 de alitas) y `startingMoney` (150 $).
- El arma equipada es **una casilla** (`EquippedSlot`, −1 = puños; `EquippedId` es su tipo). `Equip(id)` saca la de ese tipo que ya está en la mano o la primera; `EquipSlot(slot)` una concreta. Las balas van en la casilla de cada arma (`MagazineAt`, `SetMagazineAt`); `Magazine(id)`, `SetMagazine(id)` y `Reload(id)` usan la de la mano si es de ese tipo (`SlotOf`). Dos pistolas no comparten cargador.
- **Tab** abre el panel: 12 casillas con su icono y la cantidad, y al lado la ficha de lo elegido (`UI/InventoryView.cs`). Se elige una con el ratón y se usa, equipa o guarda, o se tira. Mientras está abierto, el tiempo va a 0.2× (`slowMotionScale`), el cursor queda libre y `GameUi.MenuOpen` bloquea movimiento, cámara y combate. En el coche no se abre.
- **Rueda del ratón / cruceta**: cambia entre puños y cada arma que se lleva (dos iguales son dos pasos).
- `Use(slot)`: los consumibles solo se gastan si hacen falta (vida, chaleco o energía no llenos).
- `Drop(slot)`: tira el montón entero al suelo (`ItemPickup.Spawn`). Las balas del cargador de un arma tirada vuelven al inventario; sus piezas y su suciedad se quedan en el arma del suelo.
- `Pickup(id, count)`: lo llama `ItemPickup`; devuelve lo que ha cabido. `Pickup(stack)` recoge una casilla entera (caja fuerte, almacén, botín, arma del suelo) y un arma conserva sus datos.
- `SpendMoney(amount)` y `AddMoney(amount)`.
- `UnloadForStorage(slot)`: antes de guardar o vender un arma, sus balas del cargador vuelven al inventario y deja de estar en la mano. Sus piezas siguen en ella.
- Con otro menú abierto (armario, caja fuerte) Tab no abre el inventario.
- Avisos (`Message`), que el HUD muestra.

## `WeaponState.cs` (datos de cada arma, 2026-12-06)
Mapa «personalizar las armas de fuego» (issues de GitHub). Cada arma lleva en su `ItemStack`: `Rounds` (balas del cargador), `Dirt` (suciedad 0–1), `Metal` y `Tape` (acabado; null = ninguno) y `Mods` (piezas). `WeaponSlot` son los huecos (cargador, boca, lateral, encima, atrás): `stack.Mod(slot)` y `stack.WithMod(slot, pieza)`, una pieza por hueco. Como texto (partida, caja fuerte, almacén): `id:cantidad` para lo normal y `id:cantidad:balas:suciedad:metal:cinta:piezas` para un arma (`Encode`, `TryDecode`; las piezas, `boca.silenciador+lateral.laser`). Lo de antes (`id:cantidad`) se lee como un arma de serie, limpia y descargada. La «Pistola con cargador largo» (`pistola_cargador_largo`) ya no existe desde el 2026-12-06: al leerse se convierte en la pistola 9 mm con el cargador largo montado (`WeaponState.Upgrade`; en las partidas de antes, `SaveData.UpgradeLegacyWeapons` le pone sus balas y la deja en la mano si lo estaba). La partida guarda los datos de cada arma en `armas=` y cuál va en la mano en `arma_n=` (`SaveData.WeaponStates`, `EquippedIndex`); de las partidas de antes se lee `cargadores=` (por tipo) y se da a la primera de ese tipo. Tests: `WeaponStateTests` (EditMode) y `PlayerInventoryPlayTests`.

## `ItemPickup.cs`
Objeto en el suelo que gira y flota. Se recoge al pasar por encima a pie (radio de 1.1 m); si no cabe entero, queda lo que sobra. Lo que se tira tarda 1.5 s en poder recogerse. `Spawn(stack, pos)` tira una casilla entera: un arma se recoge con sus piezas.

Tests: `Tests/EditMode/InventoryTests.cs`.

Tiendas: se compra y se vende en los mostradores de los locales (`Scripts/Shops/`, precios en `ShopCatalog`).

## Truco: dinero infinito (2026-11-29)
**F9** enciende y apaga `PlayerInventory.InfiniteMoney`: se ve $999 999 y comprar, multas y hospital no gastan; al apagarlo vuelves a tener lo de antes. La partida guarda `RealMoney` (sin el truco) y con él encendido no se mete dinero en la caja fuerte. Es para probar; falta quitarlo o esconderlo en una versión final.

## Pendiente
- Iconos de verdad en vez de recuadros de color.

## Género para vender (2026-11-29)

`ItemKind.Goods`: `ItemCatalog.Weed` (hierba) y `ItemCatalog.Pills` (pastillas), de 40 en 40. Se compran al proveedor por el móvil y se venden en tus esquinas (`Scripts/Street/README.md`); usarlas desde el inventario solo da una pista. La policía te las quita si te detiene.

**Paquete prensado** (2026-12-07): `ItemCatalog.Package` (`paquete`, 1.000 $), del piso trap almacén. No se apila: uno por casilla. «Abrir» en el inventario (`Inventory.OpenPackage`) lo cambia por 40 de hierba (`PackageWeed`); la hierba necesita su sitio con el paquete aún sin abrir y, si no cabe entera, no se abre.

## Objetos de valor y categorías (2026-12-01)

- `ItemKind.Valuable` y `ItemCategory` (armas, munición, suministros, mercancía, objetos de valor): la categoría sale del tipo (`ItemDef.Category`) y la usan el almacén y el perista.
- `ItemDef.Value` (valor base en $) y `ItemDef.Stolen` (robado: la casa de empeños paga menos). Objetos nuevos: reloj, joyas, móvil robado, portátil, consola, altavoz, báscula, caja de zapatillas y **fajo de billetes** (al usarlo se suma al dinero; no se vende).
- Usar un objeto de valor solo dice dónde venderlo.
- `ItemGridGui.cs`: la rejilla de casillas de los paneles (caja fuerte, almacén, botín), con el icono y la franja de color de cada objeto.
