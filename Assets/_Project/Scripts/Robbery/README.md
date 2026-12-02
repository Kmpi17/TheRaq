# Atracos por la calle (`Scripts/Robbery/`)

Petición del usuario (2026-12-01): atracar a NPC con interacción contextual; que obedezcan, se resistan, huyan o pidan ayuda, que los demás reaccionen y que tenga consecuencias.

| Archivo | Qué hace |
|---|---|
| `MuggingMath.cs` | Lógica pura (tests en `EconomyTests`): probabilidades de cada reacción (`MugReaction`: obedecer, huir, resistirse, pedir ayuda) según si es civil o pandillero, si va armado, si le apuntas con un arma, el miedo del barrio, tu respeto y su valentía; y lo que lleva encima (`Loot`: dinero, móvil, reloj, joyas; los pandilleros, género y a veces su pistola con las balas). |
| `MugTarget.cs` | `MugTarget` (en cada NPC): de frente, a 2.2 m y de pie, F le atraca (con la pistola en la mano, a punta de pistola; sin ella, a lo bruto). Apuntarle de cerca también le para. Si obedece, levanta las manos y F otra vez abre lo que te da (`MugLoot`, el panel de `LootBox`); al cerrar se va corriendo. |

El NPC: `Scripts/NPC/NpcBrain.Mugging.cs` (estado `HeldUp`, aguanta 4 s si no le apuntas; si se resiste te ataca y su banda te recuerda; si pide ayuda grita, vienen los suyos y avisa a los de alrededor). **Consecuencias**: miedo en el barrio y enfado de su banda (`StreetRep`), y el civil puede llamar a la policía al irse (`Crime.Mugging`, nivel 2; con más miedo, menos llaman).

**Limitaciones**: no hay animación propia de atracar (el jugador apunta con la pose de siempre). No se puede atracar a policías, dependientes, tu crew ni a la gente de las trap houses.
