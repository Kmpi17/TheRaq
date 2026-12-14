# Móvil del jugador (`Scripts/Phone/`)

`PlayerPhone` (en el jugador; petición del usuario, 2026-11-29): sustituye al móvil fijo del estudio. **T** (mando: **Start**) lo saca y lo guarda; abierto pone `GameUi.MenuOpen` (no te mueves ni disparas) y suelta el ratón. Panel OnGUI abajo a la derecha.

| Página | Qué hay |
|---|---|
| Teddy | El siguiente encargo (`TeddySays`) y aceptarlo (`StartNextMission`): lo que antes hacía `MissionGiver`. |
| Nando (proveedor) | Comprar un lote de 10 de hierba (100 $) o pastillas (220 $). Vender los paquetes prensados que lleves (`SellPackages`, 800 $ cada uno: es el único que los compra). Sin tratos si te busca la policía; 20 s entre pedidos. |
| Crew | Quién va contigo; que te sigan, que esperen, llamarles (los que estén a más de 60 m aparecen a tu lado) y despedirles. |
| Esquinas | Las esquinas con su dueño y las que están atacadas. |
| Mensajes | Lo que llega con `PlayerPhone.Send(from, text)` (ataques, la crew, rivales, Teddy). En pantalla se ve cuántos sin leer hay. |

Todo lo nuevo que tenga que avisar al jugador por el móvil usa `PlayerPhone.Send`. `ClearInbox()` vacía los mensajes (tests).
