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

## Acabados

Solo aspecto. Metal: ninguno, `cromo` u `oro`; cinta: ninguna, `negra`, `blanca` o `roja` (`WeaponParts.Metals`/`Tapes`). Precio en el armero: `ShopCatalog.FinishPrice` (cinta 20, cromo 300, oro 1.000).

Tests: `WeaponPartsTests` (EditMode).
