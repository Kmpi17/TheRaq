# Policía (`PrototypeSceneBuilder.Police.cs`)

`BuildPolice(player)` va al final de `Build()`, después de `BuildCityTraffic` (usa su `TrafficNetwork`). Crea:

- **`Policia`** (fuera de `Mundo`), con `WantedSystem` configurado con las dos plantillas, la red de calles y el jugador. Las patrullas y el helicóptero salen como hijos o sueltos en juego.
- **`PlantillaPatrulla`** (inactiva): sedán (`CarModel`, `CarStyle.Sedan`, sin desgaste) pintado de blanco (`CarroceriaPolicia`), con una franja azul oscura a cada lado (`FranjaPolicia`, a 0,22 m bajo la línea de cintura y del 80 % del largo), barra de luces negra en el techo y una luz roja y otra azul (`LuzPoliciaRoja`, `LuzPoliciaAzul`, emisivas). Sin escudo, letras ni cuadros: no copia la policía real.
- **`PlantillaCamuflado`** (inactiva): el mismo sedán en negro (`CarroceriaNegra`) con las dos luces escondidas tras el parabrisas, sobre el salpicadero.

Las dos pasan por `MakeDrivable` (Rigidbody, `VehicleController`, ruedas, capa `Vehiculo`), sin `VehicleLock`, y llevan `PoliceCar` con sus luces (apagadas hasta que hay búsqueda) y dos luces puntuales sin sombras (`DestelloRojo`, `DestelloAzul`, 11 m) que iluminan alrededor.

Los agentes no tienen plantilla propia: salen de `PlantillaNPC` (`PrototypeSceneBuilder.Npc.cs`) con el uniforme de `FactionCatalog.PoliceOutfit`. Las prendas (`gorra_policia`, `camisa_policia`, `pantalon_policia`, `botas_negras`, `chaleco_tactico`) usan estilos que ya existen, así que no hace falta textura nueva.

Diseño y reglas: [`docs/npcs/policia.md`](../../../../docs/npcs/policia.md); código: [`Scripts/Police/README.md`](../../Scripts/Police/README.md).
