# Tiendas y mapa en el generador

## Mostradores (`PrototypeSceneBuilder.Npc.cs` → `ShopCounterAt`)

`ShopLife`, que ya ponía el horario (`ShopHours`) y el sitio de recado de cada local, añade un **mostrador** en la puerta de los que venden algo: un objeto `Mostrador` a 0,9 m de la fachada hacia la acera, con `ShopCounter` (lo que vende y su nombre) y `MapBlip` (su marca en el mapa). Qué vende cada `ShopKind`:

| `ShopKind` | Nombre | `ShopStock` |
|---|---|---|
| `Chicken` | Pollo frito | `Chicken` |
| `Wings` | Alitas | `Wings` |
| `Pizza` | Pizzería | `Pizza` |
| `Market`, `GasMart` | Food & Liquor, Tienda de la gasolinera | `Market` |
| `Pawn` | Casa de empeños | `Pawn` |
| `Dollar` | Todo a un dólar | `Clothes` |
| `Clothes` | City Fashions (tras un interruptor, [negocios.md](negocios.md)) | `Clothes` |
| `Beauty` | Tienda de belleza | `Accessories` |
| `Bar` | Bar | `Bar` |

La barbería tiene interior pero no vende ([interiores.md](interiores.md)). La iglesia, la lavandería, la de cheques, la de móviles, los neumáticos y la gestoría no venden nada. Un `ShopKind` nuevo que venda algo se añade en ese `switch`.

## Interiores (`PrototypeSceneBuilder.ShopInteriors.cs`)

`Storefront` hace hueco el local si `HasInterior(kind)` (los que venden algo, los de la tabla de arriba). Lo de abajo es el interior de cajas; si el local tiene su sala de Blender exportada, sale esa ([salas-de-tienda.md](salas-de-tienda.md)). El lado de la puerta es fijo por local (`ShopLocals`).

- **Cáscara** (`ShopShell`): los `Muros` con `ProceduralMeshes.Box(…, openBack: true)` (sin la cara de la fachada, sin collider), `MurosFrenteAlto` (la franja de ladrillo por encima de los 4.1 m del frente, con los UV que tendría la caja entera) y el `Frente` pintado en tres trozos alrededor del hueco de la puerta (1.4 × 2.45 m, `ShopDoorWidth`/`ShopDoorHeight`), con jambas y dintel. La puerta no tiene cristal: dentro va la hoja abierta (`PuertaAbierta`).
- **Los NPC no pueden entrar andando en las tiendas de cajas** (visto en la #80, 2026-12-19): la puerta mide 1,4 m y la malla de navegación (radio del agente 0,5 m, vóxel de 0,2) se corta en el umbral, también en el pollo y la de licores. El jugador sí entra. En las salas de Blender está resuelto desde la #82 con un enlace en la puerta (`PasoPuerta`, [salas-de-tienda.md](salas-de-tienda.md)).
- **Interior** (`BuildShopInterior`, objeto `Interior`): paredes de 20 cm con collider por dentro de la cáscara (la de la fachada en tres trozos), collider del tejado, suelo de baldosas en damero (`ProceduralTextures.FloorTiles`, color por tipo) a 0.17 m, techo a 3.3 m con fluorescentes emisivos y una o dos luces puntuales sin sombras (siempre encendidas: no llevan `NightLight`). **Mostrador** a lo ancho, con la cara de los clientes a 2.3 m del fondo, caja registradora, `PuestoDependiente` detrás (a 1.05 m del fondo, mirando a la tienda) y `PuntoMostrador` delante. En las de licores y comida, **mampara antibalas** (cristal `MamparaAntibalas`, `NoClimb` y `NoCover`) de la encimera al techo con ventanilla giratoria.
- **Género** según el tipo, con `ProceduralTextures.ShelfStock` (botellas, comestibles, nevera, belleza) en quads (`TiledQuad`) sobre cajas de metal: licores (botellas al fondo, góndola, neveras iluminadas, carteles NO LOITERING y LOTTERY), comida (freidoras u hornos, carta iluminada con precios, calentador, repisa con taburetes), empeños (vitrina de cristal con joyas, panel de fieltro con pistolas, guitarras, teles, estantería de cachivaches), todo a un dólar (estanterías al fondo y en un lateral, dos burras de ropa) y belleza (estanterías, góndola y cabezas con peluca). La góndola va en el lado contrario a la puerta, con pasillos de ~1.9 m. Los muebles altos llevan `NoClimb`.
- `ShopInterior` en la raíz del local (sala y puesto del dependiente); `ShopLife` le pone el horario, en la de licores añade `ShopRobbery`, y la `PersianaCerrada` lleva collider (tapa la puerta de verdad).

El contenido usa su propia semilla (por tipo y posición), así que no cambia el azar del resto del local.

## Mapa (`PrototypeSceneBuilder.Minimap.cs`, el último paso de `Build()`)

1. **Marcas fijas**: `Mapa_Home` dentro de `Ascensor_Vestibulo` (la casa, en T2) y `Mapa_Studio` dentro de `Micro_Grabacion` (el estudio, en el sótano de T1).
2. **Foto cenital**: cámara ortográfica a 400 m mirando abajo (con el norte, +Z, arriba de la imagen), mediodía en seco (`WeatherSystem.Preview`), **sin niebla** mientras hace la foto, sin la capa del jugador (2) ni la de la gente (7). Cubre de x −310 a 510 y de z −495 a 510 (`MapMin`, `MapSize`) a 4096 píxeles de alto (desde 2026-12-02; antes 2048), con MSAA 8×, filtro trilineal y anisotrópico 4. El generador también pasa al `Minimap` las calles con nombre (`NamedStreets()`, `ConfigureStreets`) para rotularlas. **Desde el 2026-12-17 es un mapa dibujado, no una foto** (`MapStyle.cs`): mientras se hace, cada `MeshRenderer` lleva el material plano de su capa (`MapStyle.LayerFor`: por palabras del nombre de sus materiales —calle, callejón, autopista, acera, césped, agua, hielo, vías, estructura del elevado, árboles, tejados— y por tamaño: alto y ancho es edificio; lo transparente, las luces, los rótulos, los postes, la nieve suelta y lo de menos de 2 m de planta no salen) y lo demás se apaga (`FlatMapMaterials`, que lo deja todo como estaba). Se hacen dos pasadas: colores con MSAA 8× y altura de cada píxel (shader `Hidden/GTAChiraq/MapaPlano`, `_Mode` 1, a `RFloat`). `MapStyle.Shade` añade la sombra al sureste (la mitad de la altura, hasta 12 m), el borde oscuro de cada salto de más de 1,2 m y aclara los tejados con la altura. Sin coches (capa 6). *GTAChiraq > Rehacer solo el mapa* lo rehace sin regenerar la escena. Se guarda en `Textures/Minimapa.png` (sin compresión de potencia de dos, con mipmaps, `Clamp`).
3. **`Minimap`** en el jugador con la foto y el marco (`Configure(texture, MapMin, MapSize)`). Desde 2026-11-28 no hay radar (ni su shader ni su material): solo el mapa grande con M.

Va después de `BuildStreaming` porque la foto tiene que ver el mundo entero ya hecho.

Código: [`Scripts/Map/README.md`](../../Scripts/Map/README.md) y [`Scripts/Shops/README.md`](../../Scripts/Shops/README.md).
