# Franja de negocios: `PrototypeSceneBuilder.Shops.cs`
`BuildShopsStrip(world)`, llamado desde `BuildHousesDistrict` después de las dos copias (usa sus materiales). Zona: x ∈ [−30, 100], z ∈ [90, 102], entre la acera norte y el callejón de atrás de la copia oeste.

- **Suelo** (`BuildShopsGround`): acera ancha hasta la fachada (`ShopsFront` = 93), césped seco detrás, patio de servicio de `Callejon` tras cada local, el pasaje `ShopsAlleyLink` (x −26…−21) que une el callejón a5 de la copia oeste con la calle, y la **acera oeste de la avenida** (`AvenueWestSidewalk`, x 100–103, z 90–300), cortada con `StripMinus` donde entran A' y C1' (`HousesWestRect` pasa un rectángulo local de la copia al mundo).
- **Locales** (`Shops`, de oeste a este: tipo, x0, x1, plantas). `Storefront(parent, kind, x0, x1, floors, rng)`: caja de ladrillo de 7.5 m de fondo (4.6 o 7.4 m de alto) con pretil; en la planta baja un panel pintado tapa las ventanas de la textura y lleva escaparate (`EscaparateLuz`, emisivo), zócalo, puerta, caja de persiana, rejas o persiana bajada (`PersianaMetalica`), letrero luminoso y cartel OPEN de neón. Detalles por tipo: cruz y cartel de horario (iglesia), toldo (lavandería, barbería, pollo), poste de barbería con textura en espiral, extractor, grasa y mural (pollo), cartel de móviles (cheques), letrero lateral "GROCERY", carteles de ofertas y arcón de hielo (tienda). Detrás: puerta de chapa en un vano (`FacadeDoor`), contenedor o cubo y bolsas.
- **Interior**: los que venden algo (pollo, licores) son huecos y tienen tienda dentro: ver [tiendas-y-mapa.md](tiendas-y-mapa.md).
- **Letreros**: `SignMat(name, text, bg, ink, seed, glow)` crea un material con `ProceduralTextures.Sign` como textura y mapa de emisión; `SignQuad(parent, center, normal, width, height, mat)` lo pone en un quad que se lee bien desde el lado de `normal`. El alto sale del ancho del local y de la proporción de la textura.
- **Aparcamiento** (`BuildShopsLot`): `ShopsLot` (x 10–26) con entrada `ShopsLotDriveway` desde la calle norte, 6 plazas al fondo con topes, coches o nieve, malla, cartel y farola.
- **Solar**: `VacantLot` del barrio de casas en `ShopsVacant` (x 54–64).
- **Calle** (`BuildShopsStreetLife`): farolas de sodio en la acera norte y en la acera oeste de la avenida (entre pórticos), coches aparcados hacia el oeste, nieve en el bordillo, papeleras, basura y maleza en los huecos.
- Las huellas van a `mapa/edificios_casas.json` como `tienda`, `solar` y `aparcamiento`. `BuildSurroundings` ya no pone two-flats al norte con x > −37. `TrainCrossings` incluye z = 128 y 194 (calles C1' y A').

## CITY FASHIONS: `PrototypeSceneBuilder.ClothingStore.cs` (#80, 2026-12-19)

**Va tras un interruptor, apagado:** `ClothingStoreBuilt`. La tienda no abre hasta tener su sala; mientras, la calle sale como siempre. Para verla, se lanza Unity (sobre la copia) con `-cityfashions`:

```powershell
& $unity -batchmode -projectPath <copia> -executeMethod GTAChiraq.Editor.IngameScreenshots.BuildAndCapture -capturar city_fashions -cambio "..." -cityfashions -quit
```

Con el interruptor encendido, `Shops` pasa a `ShopsWithClothes`: entra `ShopKind.Clothes` (x 58…74, 2 plantas) y salen el solar y el CHECKS CASHED. Al abrirla: quitar el interruptor, `ShopsToday` y `ShopsVacant`, y poner al día `mapa/generar_mapa.py`.

- **Fachada** (`ClothingFront`, que sustituye al escaparate y al letrero de `Storefront`): escaparate de cristal que **sale 0,9 m a la acera**, del extremo oeste al hueco de la puerta, porque la sala ocupa todo el fondo del local. `ColisionEscaparate` lo cierra (`NoClimb`, `NoCover`). Franja azul con el letrero en dos líneas, `LuzLetrero` (`NightLight`) y cornisa con dentículos.
- **Maniquíes** (`Mannequins`, `MannequinDresser`): visten un cuerpo de personaje con `PlayerOutfit` y lo convierten en malla fija, sin cabeza y con la piel de plástico (`LODGroup`: de lejos, la malla ligera). La balda de zapatillas (`DisplayShoes`) sale igual. Cada color crea su material `Maniqui_<textura>_<color>`. Solo prendas que se venden dentro (test). Son de la fachada: no se apagan con la sala.
- **De noche** (`ClothingShutters`, el `PersianaCerrada` de `ShopHours`): una persiana abraza el escaparate y otra, con collider, cierra la puerta; con grafitis.
- **Pasillo** (x 54…58): maleza en las paredes (`BuildClothingStorePassage`) y el sitio de Dunmore `PasilloNegocios` (56, 97), de radio 1,2, en lugar de `SolarNegocios` (`CurrentHabitualSpots`).
- **Dentro**, de momento, el interior de cajas del todo a un dólar. Vende `ShopStock.Clothes` y tiene marca en el mapa.
- **Tests** (`ClothingStoreTests`, EditMode): `BuildShopsStripAlone(bool)` construye solo la franja, con la tienda o sin ella, sin cargar la escena.

Semilla: `System.Random(2010)`. Materiales nuevos: `EscaparateLuz`, `PersianaMetalica`, `Letrero_*`, `Neon_Open`, `PosteBarberia`, `Frente*`, `Toldo*`, `CortinaBlanca`, `CruzBlanca`, `Cartel*`, `ArconBlanco`, `ChapaGalvanizada`, `Cromado`, `AireAcondicionado`, `BasuraVaso`.
