# Economía: compradores y almacén (`Scripts/Economy/`)

Petición del usuario (2026-12-01): lo robado tiene valor, hay compradores con precios distintos y regateo sencillo, y un almacén propio aparte del inventario.

| Archivo | Qué hace |
|---|---|
| `MarketMath.cs` | Lógica pura (tests en `EconomyTests`). Valor base de cada objeto (`ItemDef.Value`) y la parte que paga cada comprador (`BuyerKind`): **casa de empeños** (no compra mercancía; objetos de valor robados al 30 %, sin robar al 40 %; lo demás al 35 %), **perista** (objetos y mercancía al 60 %, armas al 45 %, munición al 30 %) y **mensajero** del perista (un 20 % menos, sin moverte de casa). El fajo de billetes no se vende: se cuenta como dinero al usarlo. **Regateo**: pedir un 15 % o un 30 % más; la probabilidad de que acepte baja con lo que pides y con cada negativa y sube con el respeto (`StreetRep`); a la tercera se harta 3 min (`BuyerMood`). |
| `BuyerCounter.cs` | El perista (F, panel): lista lo que llevas con su oferta; Aceptar, +15 % o +30 %. Saca al NPC del perista al acercarte (fijo, `NpcBrain.InitStationary`). No trata con la policía detrás ni si lo matas (10 min). Vender da algo de respeto. Está en la entrada del desguace (icono «P» verde en el mapa). |
| `Warehouse.cs` | El almacén del jugador: 48 casillas en los trasteros del vestíbulo de T2 (icono «A» cian). Panel con lo que llevas, pestañas por categoría (`ItemCategory`), el valor de cada montón y del total, «Guardar el botín» (todo lo de valor y la mercancía de golpe), «Ordenar», el stock por objeto y **vender por el mensajero** la categoría a la vista (no con búsqueda). Se guarda en PlayerPrefs (`casa.almacen`) salvo en los tests. |

Las rejillas de objetos de los paneles (caja fuerte, almacén, botín) son `Inventory/ItemGridGui.cs`; el estilo, `UI/UiTheme.cs`.

**Limitaciones**: los precios no cambian con la oferta y la demanda; solo hay un perista.

## Armas con piezas (2026-12-06)

`MarketMath.BaseValue(ItemStack)` y `Offer`/`StackOffer` con la casilla: un arma vale lo suyo más el precio de sus piezas y de su metal (cromo 300, oro 1.000); la cinta no suma. Cada comprador paga su parte de siempre (casa de empeños 35 %, perista 45 %): pistola + silenciador + oro = 1.850, la casa de empeños paga 647. Las piezas sueltas (`ItemKind.Part`) se pagan como un arma. Lo usan la casa de empeños (`ShopCatalog.SellPrice(stack)`), el perista, el almacén y el botín.
