# Interiores con gente: `PrototypeSceneBuilder.Interiors.cs`

Petición del usuario (2026-11-29): «más interiores (casas de vecinos, un bar, una barbería con gente)». Siguen la regla *Interiores dentro del edificio* (`docs/estructuras/reglas.md`). La gente sale de `NpcSpot` dentro (`Sit` en sillas y sofás, `Hangout` de pie).

## Barbería y bar (locales de `Storefront`)

`HasInterior` incluye `ShopKind.Barber` y `ShopKind.Bar`: tienen la cáscara, las paredes con collider, el suelo y la luz de `ShopInteriors.cs` ([tiendas-y-mapa.md](tiendas-y-mapa.md)).

- **Barbería** (`BarberRoom`, sin mostrador; las tres del mundo: franja de negocios, bulevar norte y la fila de Prescott): espejo corrido con repisa y botes en la pared lejos de la puerta, 1–3 sillones cromados de cuero rojo (sitio `Sit` mirando al espejo), el barbero (`PuestoDependiente`, lo saca `ShopInterior`) detrás del primero y un segundo barbero (`Hangout`) detrás del otro, banco de espera en la pared de la puerta (`Sit` de hasta 4) con mesita, tele en lo alto del fondo y cartel FADES / LINE UPS / BRAIDS. Suelo en damero blanco y negro.
- **Bar «LOUNGE»** (`ShopKind.Bar`, en el oeste lejano en x −173…−163, donde estaba la lavandería; `BarRoom`): la barra es el mostrador de madera con el camarero detrás y botellas al fondo (vende comida y bebida, `ShopStock.Food`, «Bar»), neón COLD BEER, taburetes con gente de pie acodada (`Hangout` de 2), billar con lámpara (dos mirando), mesa redonda con dos sillas (`Sit`) y gramola iluminada. Luz cálida y baja; abre siempre, como la de licores.
- Los sitios de dentro se llaman `SitioDentro_*`; `ShopLife` los ata al horario del local (`NpcSpot.SetShop`): con la persiana bajada no entra nadie.

## Casas de vecinos (`House` en `Houses.cs`)

`OpenHouse` abre ~12 % de las casas que no están tapiadas y tienen sitio (≥ 6.4 m de ancho y 7.5 de fondo), con su propia semilla por posición (no cambia el azar del barrio). La casa se llama `…_Abierta`.

- `OpenHouseShell`: muros sin la cara de delante y la fachada en cuatro trozos alrededor del hueco de la puerta (1.05 m × hasta 2.15), con los UV de la caja entera; sin collider.
- `HouseInterior`: marco en trozos, jambas, dintel y la hoja abierta hacia dentro; paredes de yeso con collider, suelo de parquet a la altura del rellano, techo a 2.75 m y la planta de arriba maciza (`PlantaAltaCollider`). Tabique con paso del lado de la puerta.
  - **Salón** (delante): sofá contra el tabique (`Sit` de 1–2, también de la banda del barrio), tele encendida en un mueble bajo contra la fachada, mesita, alfombra, lata y lámpara de pie.
  - **Cocina** (detrás): encimera con armarios y fogones, nevera en la esquina de la puerta y mesa con dos sillas (`Sit`, solo civiles).
  - Una luz cálida sin sombras (siempre encendida) y un plafón.
- Las ventanas de la textura siguen pintadas: desde dentro se ven las paredes.
