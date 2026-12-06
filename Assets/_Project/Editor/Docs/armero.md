# Armero: `PrototypeSceneBuilder.Gunsmith.cs`
`BuildGunsmith` (objeto `Armero_Sotano`), llamado desde `FarWestStreetLife` (oeste lejano, territorio de Crestline). Va en la parcela de la calle D x −148…−134 (`GunsmithLot`, antes la fila `D_Norte_Solar`). Todo en coordenadas del mundo:
- **Casa** (`GunsmithHouseShell`, `Fila_Armero/CasaArmero`): ladrillo, 2 plantas, tejado a dos aguas, sin interior. La entrada está en la esquina oeste con escalinata; hay un camino de losas a la escalera del sótano, valla al callejón y cubos. Se registra como `casa` en `mapa/edificios_casas.json`.
- **Escalera**: `GunsmithStairwell` (x −138.6…−136, z 142–151.5). Baja hacia el norte desde el césped con peldaños macizos y `RampaEscalera` (pendiente `StairRunPerRise`, como el estudio). Lleva barandilla con `LimiteHueco` por tres lados y pasamanos con postes. Se recorta del `Suelo` (`BuildStreets`) y del césped (`BuildFarWest`, con `RectMinus`).
- **Sótano**: `GunsmithRoom` (x −147.5…−138.8, z 142–151.5), suelo a −3.2 y techo a −0.2 (el `Suelo`). La puerta (1.8 × 2.4 m) está en la pared que comparte con el hueco, sobre el rellano.
  - Hay dos hojas `HingedLeaf` con bisagras al norte. `PuertaCerrada` lleva el candado y corta la malla; `PuertaAbierta` está girada 95° hacia dentro. Las cambia `ShopHours` (`SetHours(14, 4)`, como la persiana de una tienda).
  - El mostrador va de norte a sur en x −144.5, con 2.6 m de paso por el norte para salir de detrás. `PuestoArmero` está en x −146, mirando a la puerta.
  - `ShopInterior` lleva `defends: true`: saca al armero con `NpcBrain.InitClerk`, y si le amenazas se defiende (`NpcBrain.Gunsmith.cs`).
  - `BancoArmero` (`GunsmithBench`, modo armero, con el horario y el interior) está delante del mostrador.
  - Banco de trabajo contra la pared norte, tablero con armas en la oeste y estantería en la sur. Dos bombillas a 1 m del techo. `IndoorVolume` en `Interior`.
- `MapBlip` (`MapIcon.Gunsmith`) arriba de la escalera; `NpcSpot` `PuertaArmero` (Crestline, habitual) en el césped junto a la barandilla (fuera, porque cerrado el sótano tiene candado).
- Capturas: elemento `oeste_lejano` (`06_armero_casa` … `09_armero_banco`). El plano lo dibuja en *Oeste lejano* de `generar_mapa.py` (`FW_GUNSMITH_*`). Tests: `GunsmithPlayTests`.
