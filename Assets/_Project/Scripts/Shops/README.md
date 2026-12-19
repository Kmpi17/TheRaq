# Scripts/Shops — tiendas y economía

Los locales de la calle venden de verdad: se entra en la tienda y se compra en el mostrador (F), delante del dependiente, y el dinero sale de lo que llevas (`PlayerInventory.Money`). El dinero se gana registrando cuerpos (`CorpseLoot`) y vendiendo en la casa de empeños; se pierde en la cárcel (30 %) y en el hospital.

## Piezas

| Archivo | Qué hace |
|---|---|
| `ShopCatalog.cs` | Lógica pura. `ShopStock` (qué vende cada local), `Stock(stock)` (la lista, en orden de estantería), precios (`ItemPrice`, `ClothingPrice` por estilo de prenda), lo que paga la casa de empeños (`SellPrice`, el 35 %), balas de 12 en 12 (`AmmoPack`) y `CanBuy` (dinero, sitio en el inventario, ya la tienes). |
| | Desde 2026-12-01 lo que paga la casa de empeños sale de `MarketMath` (`Scripts/Economy/`): no compra mercancía y paga poco por lo robado; el perista paga más. |
| `ShopInterior.cs` | El interior de una tienda (en la raíz del local): sabe si el jugador está dentro (`Contains`, `PlayerInside`), saca al **dependiente** detrás del mostrador cuando el jugador se acerca a 45 m del centro de la sala (no del objeto: el sótano del armero está en coordenadas del mundo) con la tienda abierta y lo quita al alejarse (70 m), y no deja bajar la persiana con el jugador dentro (`ShopHours.HoldOpen`). Si matan al dependiente, no hay otro hasta pasados 10 min. **De lejos** (`ShowFor`) apaga el detalle y las luces: se encienden a 40 m del centro de la sala y se apagan a 44; quedan paredes, suelo y mostrador, y los colliders no se tocan. La luz del techo solo da sombra con el jugador dentro o a 3 m de la puerta. |
| `ShopRobbery.cs` | **Atraco** (solo la FOOD & LIQUOR). Dentro, apuntando con un arma de fuego al dependiente (a 10 m o menos y a menos de 14° de donde apunta la cámara): levanta las manos, pulsa la alarma (`Crime.Robbery`, búsqueda de nivel 2) y llena la bolsa mientras le apuntes (7 s, barra en pantalla). Si dejas de apuntarle 2,5 s, se agacha y te llevas lo que ya había metido; si sales de la tienda, nada. La caja tarda 20 min (un día) en rellenarse; durante 10 min no te atiende. `Step(threat, dt)` es público para los tests. Números en `RobberyMath`. |
| `ShopCounter.cs` | El mostrador (`MenuInteractable`): con F abre el panel (`UI/ShopView.cs`), clic para comprar. Cerrado según `ShopHours` (salvo con el jugador ya dentro), sin dependiente vivo, después de atracarla o con la policía buscándote no atiende (lo dice el aviso). En la casa de empeños, pestaña **Vender** (de una en una; un arma vendida devuelve sus balas del cargador). **Ropa y accesorios** (#81) van en otro panel, `UI/ClothesView.cs`: eliges una prenda y la ves puesta; la que no compras se quita al cambiar de pestaña, al salir y si el panel se cierra de golpe (un golpe o un tiro, la muerte, la policía buscándote). La comprada va al armario (`Outfit.Give`) y se queda puesta; la que ya tienes te la pones al elegirla. `StartSection`: la pestaña en la que se abre (para las secciones de CITY FASHIONS). `Buy` y `SellOne` son públicos para los tests. |

## Qué vende cada local

| `ShopStock` | Locales (`ShopKind` del generador) | Artículos |
|---|---|---|
| `Chicken` | Pollo frito | Pollo frito $9, bebida energética $4 |
| `Wings` | Alitas | Alitas $8, bebida |
| `Pizza` | Pizzería | Porción de pizza $7, bebida |
| `Bar` | Bar «LOUNGE» | Alitas, bebida (como siempre) |
| `Market` | Food & Liquor (24 h), tienda de la gasolinera | Alitas, bebida, venda $6, botiquín $45 |
| `Pawn` | Casa de empeños | Pistola $450, escopeta recortada $650, pistola automática $900, subfusil $1200, balas ×12 $12, cartuchos ×6 $12, chaleco $220; compra lo que lleves al 35 % |
| `Clothes` | Todo a un dólar | Torso, piernas y pies: camiseta $15 … plumífero $120, zapatillas $70, botas $90 |
| `Accessories` | Tienda de belleza | Cabeza, cara y cuello: gorra $18 … gafas $25 (doradas ×1,5), cadena $180 (oro $270), cadena con colgante $260 |
| `Dollar` | Ninguno todavía: será el todo a un dólar cuando la ropa pase a CITY FASHIONS | Venda $4, bebida $3, botella $2, navaja $19, bate $26 |

**Precio por tienda** (2026-12-19): `ItemPrice(stock, id)` es el normal (`ItemPrice(id)`) salvo en `Dollar`, que cobra el 75 % (`DollarShare`, redondeado al dólar). Nada comprado ahí se revende con ganancia, ni regateando (test). La escena guarda el número de `ShopStock`: lo nuevo va **al final** del enum, y un cambio en `ShopCounterAt` no se ve hasta regenerarla.

No se venden los uniformes de la policía. Se empieza con un armario básico (`ClothingCatalog.StarterWardrobe`: 3 o 4 prendas de cabeza, torso, piernas y pies, sin gafas ni cadenas); el resto se compra. Las partidas guardadas de antes de las tiendas conservan lo que tenían (todo).

Horario: de 8:00 a 21:00 (`NpcMath.ShopOpensAt`, `ShopClosesAt`); la de licores, siempre.

## Montaje

`PrototypeSceneBuilder.ShopInteriors.cs` hace el interior y `PrototypeSceneBuilder.Npc.cs` → `ShopLife` → `ShopCounterAt` pone el objeto `Mostrador` (radio 1,8 m) en `Interior/PuntoMostrador`, delante del dependiente, con `ShopCounter` y su `MapBlip` para el mapa. Hay 17, todas con interior (ver [`Editor/Docs/tiendas-y-mapa.md`](../../Editor/Docs/tiendas-y-mapa.md)). El dependiente es un NPC civil con `NpcBrain.Clerk.cs` (sin NavMeshAgent: no anda).

## Limitaciones

- El dependiente no habla ni regatea; tras la mampara (licores, comida) no se le puede disparar.
- Los civiles no entran a comprar (su sitio de recado sigue en la puerta).
- Solo se atraca la de licores.
- Una sola tienda de ropa (Todo a un dólar, en el barrio norte, junto a KINGSLEY PLAZA, que está en disputa).
- Precios fijos: no cambian por barrio ni por fama.
- El inventario y el dinero no se guardan entre partidas (la ropa sí).

## Tests

- EditMode `ClothingSectionTests`: todo lo que se vende cae en una sola pestaña y lo probado no se lleva ni se guarda. PlayMode `ClothesViewPlayTests`: lo probado se quita se cierre como se cierre, lo tuyo y lo comprado se queda, comprar con flechas e Intro y sin dinero.
- EditMode `ShopAndMapTests`: cada tienda vende algo con precio, los precios tienen sentido, la casa de empeños paga menos de lo que cobra, las tiendas de ropa venden solo lo suyo y sin uniformes, todo lo que no se tiene al empezar se puede comprar, `CanBuy`, horario, cada local de comida vende lo suyo y el bazar es más barato sin que se pueda revender con ganancia.
- PlayMode `ShopMapCapturePlayTests.InteriorsAndRobbery`: las 17 tiendas tienen interior, se entra **andando** por la puerta de la de licores, sale el dependiente detrás del mostrador, el atraco (manos arriba, nivel 2, dinero, después no atiende, la caja vacía no se atraca otra vez), dependiente en las otras cuatro clases de tienda y la persiana no baja con el jugador dentro. Capturas en `ingame/tiendas_interiores/`.
- PlayMode `ShopMapCapturePlayTests.ShopsAndMap` (`[Explicit]`, en la escena real): compra en la de licores, balas y venta de una pistola en la de empeños, ropa en el todo a un dólar, cerrado de noche, no atienden con la policía detrás, y capturas del HUD. **Se lanza sin `-batchmode`** (abre una ventana de Unity con la copia y se cierra sola): en batchmode no se dibuja OnGUI ni llega `WaitForEndOfFrame`, así que no hay capturas de pantalla (el resto del test sí se comprueba). Usa ropa que no se guarda (`PlayerOutfit.Wear`): **PlayerPrefs está en el registro de Windows y lo comparte el editor del usuario**.

## Barbería y bar (2026-11-29)

`ShopInterior` también lo llevan la barbería (sin `ShopCounter`: el «dependiente» es el barbero, detrás del primer sillón) y el bar «LOUNGE» (`ShopStock.Bar`, abierto siempre). La gente de dentro sale de `NpcSpot` atados al horario del local (`NpcSpot.SetShop`). Cómo se generan: `Editor/Docs/interiores.md`.

## Piezas de las armas (2026-12-06)

`ShopCatalog.ItemPrice` tiene las cinco piezas (láser 100, cargador largo 150, mira 200, culata 200, silenciador 400) y `FinishPrice` los acabados (cinta 20, cromo 300, oro 1.000). Las vende el armero (`Scripts/Combat/Docs/piezas.md`).
