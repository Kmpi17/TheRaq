# Registrar y botín (`Scripts/Loot/`)

Petición del usuario (2026-12-01): robar dinero, mercancía, objetos de valor y recursos registrando cajones, colchones, armarios, cajas fuertes…, con el inventario limitado.

| Archivo | Qué hace |
|---|---|
| `LootTables.cs` | Lógica pura (tests en `EconomyTests`): tipos de sitio (`LootSpot`: cajón, armario, colchón, sofá, nevera, caja fuerte, escondite, mesa, caja, estante), cuánto se tarda (1–5 s, la caja fuerte lo que más), el ruido (radio que oyen los de la casa) y si es bajo (se registra agachado). `Roll(sitio, nivel, rng)`: qué hay; nivel 0 es una casa normal y 1–3 las trap houses (más dinero y armas con su munición cuanto más difícil). |
| `LootBox.cs` | Base de todo lo que se abre para coger cosas (panel de `MenuInteractable`): contenido (`Stash`), valor que queda, coger un montón, el dinero o todo lo que quepa, sonido. La usan `LootContainer`, `CorpseLoot` (cuerpos) y `MugLoot` (atracos). |
| `LootContainer.cs` | Un sitio que se registra: **mantener F** (barra de `PlayerSearch`). Mientras, hace ruido cada 0.8 s; en una trap house avisa a la casa (`NoticeSearch`), fuera, un civil que te vea a 12 m puede llamar a la policía (`Crime.Burglary`). Al acabar se abre el panel. Se llena al registrarlo (o todos a la vez en la casa, para saber el valor inicial) y se repone cuando la casa se rehace. |
| `PlayerSearch.cs` | En el jugador: bloquea el movimiento, se agacha si el sitio es bajo, mira hacia él y mueve las manos (`PlayerAnimator`: las dos manos al punto, rebuscando). Se corta al soltar F, al alejarse, al morir o al abrir un menú. |

**Limitaciones**: lo que no cabe se queda en el sitio (no se tira al suelo). Las casas normales de vecinos no tienen sitios que registrar todavía.

## Piezas de armas en el botín (2026-12-06)

En las trap houses y los pisos trap (no en las casas normales) salen piezas sueltas al azar: armario y cajas un 15 % (`LootTables.PartChance`), caja fuerte y escondite un 30 %. Además, uno de cada tres enemigos armados de trap houses, pisos trap y misiones lleva 1–2 piezas en el arma, sin acabado (`NpcMath.WithEnemyParts`, `NpcBrain.MaybeModWeapon`); se quedan en su cuerpo (`NpcLoot.Roll` con las piezas). Tests en `EconomyTests`.
