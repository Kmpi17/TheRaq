# Piezas y acabados de las armas de fuego

Mapa «personalizar las armas de fuego» (épica #15 en GitHub, 2026-12-06). Los datos de cada arma (piezas, acabado,
suciedad y balas) van en su casilla: `Scripts/Inventory/README.md`, `WeaponState`.

## Piezas (`WeaponParts.cs`, lógica pura)

Una pieza por hueco (`WeaponSlot`). Cada una mejora algo y empeora algo; los números se ajustan jugando (constantes
de `WeaponParts`).

| Pieza (id) | Hueco | Mejora | Pega | Precio |
|---|---|---|---|---|
| Cargador largo (`pieza_cargador_largo`) | cargador | 30 balas en la 9 mm; ×1.5 en las demás | recarga ×1.25 | 150 |
| Silenciador (`pieza_silenciador`) | boca | `Suppressed`: se oye poco, sin detector | alcance ×0.75 | 400 |
| Láser (`pieza_laser`) | lateral | dispersión sin apuntar ×0.7 | de noche se ve el haz (`PlayerCombat.UpdateLaser`) | 100 |
| Mira de punto rojo (`pieza_punto_rojo`) | encima | dispersión apuntando ×0.6, campo de visión ×0.85 | tarda 0.25 s más en asentar | 200 |
| Culata plegable (`pieza_culata`) | atrás | retroceso ×0.6, apertura en ráfaga ×0.75 | 0.35 s más para sacarla | 200 |

Qué acepta cada arma (`ItemDef.PartSlots`; un arma nueva declara los suyos):

| Arma | Boca | Cargador | Lateral | Encima | Atrás |
|---|---|---|---|---|---|
| Pistola 9 mm | ✓ | ✓ | ✓ | ✓ | |
| Pistola 9 mm automática | ✓ | | ✓ | ✓ | |
| Revólver .38 | | | ✓ | ✓ | |
| Subfusil compacto | ✓ | ✓ | ✓ | ✓ | ✓ |
| Subfusil barato | ✓ | ✓ | ✓ | | ✓ |
| Subfusil de bolsillo | ✓ | ✓ | ✓ | | |
| AK corta | | ✓ | ✓ | ✓ | ✓ |
| Escopeta recortada | | | ✓ | | |

- `WeaponParts.Effective(stack)` da una copia del `ItemDef` con las piezas aplicadas (mismo id). `PlayerInventory.EquippedWeapon` y `WeaponAt(slot)` ya la devuelven, así que `PlayerCombat` dispara con ella sin saber de piezas.
- `CombatMath.PartSpread`: dispersión con láser (sin apuntar) y mira (apuntando, una vez asentada).
- `PlayerCombat`: no dispara hasta `DrawSeconds` después de sacar el arma; la cámara se acerca con `AimFovScale` (`ThirdPersonCamera.SetAiming(on, fovScale)`).
- Las piezas sueltas son `ItemKind.Part` (categoría Armas): ocupan casilla, se guardan y se venden como un arma (35 % en la casa de empeños, 45 % el perista). Usarlas desde el inventario solo dice dónde se montan.

## Suciedad y encasquillamientos (2026-12-06)

- Cada disparo ensucia el arma 1/600 (`WeaponParts.AfterShot`, `PlayerInventory.SoilAt`): del todo sucia (1) en unos 600 tiros.
- Probabilidad de encasquillarse por disparo = `JamChance` del arma + 0.01 × suciedad (`WeaponParts.JamChance`, en `PlayerCombat.JamCheck`). El desatasco sigue siendo recargar (R).
- `WeaponParts.Clean` / `PlayerInventory.CleanAt` la dejan a 0: el armero cobra `WeaponParts.CleanPrice` ($25) y la mesa de trabajo nada.
- La ficha del arma en el inventario (Tab) enseña una barra con el % de suciedad y lo que suma a los atascos.

## Silenciador ante NPC y policía (2026-12-06)

- `NpcAlerts.Gunshot(..., suppressed)`: con silenciador el disparo se oye a 12 m (`SuppressedGunshotRadius`) en vez de 45.
- El detector de disparos no salta (`PoliceMath.DetectorTriggers`). Quien te ve disparar sigue llamando, y las balas cercanas suprimen igual.
- Suena apagado: `ProceduralSfx.GunshotFor(id, suppressed: true)`.
- Tests: `SuppressorTests` (EditMode).

## La «Pistola con cargador largo» (2026-12-06)

Ya no es un arma aparte: es la pistola 9 mm con el cargador largo. La casa de empeños la vende así (`ShopItem.Mods`, 450 + 150), sale en el botín de las trap houses (`LootTables`), la llevan algunos NPC (`NpcMath.RollWeaponStack`; las piezas del arma de un NPC, `NpcBrain.WeaponMods`, pasan a su cuerpo y al desarmarlo) y las partidas, cajas fuertes y almacenes que la tengan la convierten al cargar (`WeaponState.Upgrade`).

## Botín (2026-12-06)

Piezas sueltas en el botín de las trap houses y los pisos trap, y en el arma de uno de cada tres enemigos de trap houses, pisos trap y misiones (`Scripts/Loot/README.md`). Los NPC de la calle no llevan piezas.

## Acabados

Solo aspecto. Metal: ninguno, `cromo` u `oro`; cinta: ninguna, `negra`, `blanca` o `roja` (`WeaponParts.Metals`/`Tapes`). Precio en el armero: `ShopCatalog.FinishPrice` (cinta 20, cromo 300, oro 1.000).

## Cómo se ven (`WeaponLook.cs`, 2026-12-06)

Las piezas son modelos de Blender (`PARTS` en `blender/armas/armas.py`: 2–4 cajas o cilindros con las texturas del arma) que el generador deja apagados como `Pieza_<id>` dentro de `Pistola`. `WeaponLook.Apply(gun, muzzle, stack)` enciende y coloca las del arma en la mano según el hueco de cada arma (`WeaponLook.Placement`, medido sobre los modelos; un arma nueva con huecos necesita los suyos, y el test lo comprueba). Si falta el modelo de Blender, pone una primitiva.
- El silenciador lleva la boca del cañón a su punta (`WeaponLook.MuzzleLocal`): el fogonazo y la bala salen de ahí.
- Cromo y oro cambian el material de las partes de metal (pavonado, fosfatado, inoxidable, chapa) por uno liso con brillo.
- La cinta es una funda en la empuñadura (`cinta`), teñida de negro, blanco o rojo.
- Más de la mitad de sucia, el arma se ve más oscura y mate (`DirtDarkening`).

Lo llaman `PlayerCombat.UpdateVisuals` (se rehace cuando cambian piezas, acabado o suciedad) y los NPC al darles un arma (`NpcBrain.Fight`).

## Armero y mesa de trabajo

El panel para montarlas está en `Scripts/Gunsmith/` (ver su README).

Tests: `WeaponPartsTests` y `GunsmithTests` (EditMode).
