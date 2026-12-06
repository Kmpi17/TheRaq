# Reacciones, personalidades y casas que se defienden (2026-12-02)

Petición del usuario («MAJOR GAMEPLAY & AI IMPROVEMENT UPDATE», 2026-12-02): reacciones según la personalidad cuando el jugador apunta, enemigos que no salen todos por la puerta, peatones que no se tiran al suelo con el coche lejos. Código en `Scripts/NPC/` (README) y `Scripts/TrapHouses/`.

## Personalidad (`NpcPersonality`, `PersonalityMath`)
Cada NPC tira una al nacer (`PersonalityMath.Roll`):

| Personalidad | Civiles | Banda | Qué cambia |
|---|---|---|---|
| Cobarde | 38 % | 8 % | moral ×0.6, huye antes; no devuelve el golpe; sospecha poco |
| Nervioso | 34 % | 17 % | se queda helado; sospecha normal |
| Defensivo | 16 % | 25 % | se cubre y aguanta; no va hacia el jugador al encararle |
| Seguro | 12 % | 25 % | aguanta; desarmado solo pelea si le provocan |
| Agresivo | — | 25 % | moral ×1.25; sospecha ×1.5; desarmado ataca solo si lleva algo en la mano |

La policía es siempre *segura* y los de incursión, agresivos o seguros.

## Cuando le apuntas (`NpcBrain.Threat.cs`)
Vale para civiles y bandas (también los de las trap houses), no para dependientes, crew ni incursiones. Le apuntas con arma de fuego dentro del cono de la mira (12°, más ancho a menos de 6 m; hasta 18 m) y te ve: tira una reacción cada 5 s (`PersonalityMath.AimedAt`, tabla con pesos):
- **Desarmado**: manos arriba (más cuanto más cerca), retroceder mirándote, quedarse helado (mientras le apuntes) o huir (más cuanto más lejos). **Nunca ataca por que le apunten.**
- **Armado**: sacar el arma (más con aliados armados a 15 m), cubrirse y aguantar sin disparar (12–18 s; dispara si le vuelves a apuntar pasado un momento o le disparas) o, solo y de cerca, rendirse.
- A bocajarro (4.5 m), a quien se puede atracar, es un atraco (`NpcBrain.Mugging.cs`).

## Trap houses: no salen a la puerta (`NpcBrain.TrapHouse.cs`, `TrapHouse`)
El fallo: los de dentro usaban la percepción de calle (encararse → ir hacia ti) y la alarma mandaba a todos a por ti, así que salían en tropel por la puerta. Ahora:
- **Estados de la casa** (`HouseAwareness`): tranquila → sospecha (40 s) → alerta. Cada ocupante: patrulla entre puestos (algunos guardias), vigila (Hold, mirando a la amenaza), investiga (va a mirar y vuelve), encara (Stare) o pelea.
- **Detección gradual**: la sospecha sube con `TrapHouseMath.NoticeRate` (distancia, campo de visión de 120°, desde fuera ×0.6, agachado ×0.55, corriendo ×1.3, más en alerta) y la personalidad.
- **Desde fuera** te miran y avisan, pero **nadie sale**; solo pelean si entras (o si la casa ya está en alerta).
- **Ruido, puerta, tiros**: 1–2 (`TrapHouseMath.Hunters`: los del sofá, vendedores o guardias, nunca el jefe ni el que duerme) van a investigar la última posición conocida; el resto vuelve a su puesto y vigila.
- **Correa**: no salen más de 3 m de la casa (`HouseLeashBlocks`); pierden de vista 3 s → investigan dónde te vieron por última vez.

## Peatones y coches (`NpcBrain.Vehicles.cs`, `NpcMath.Evade`)
Antes, a 110 km/h reaccionaban a 40 m (horizonte fijo de 1.3 s). Ahora se mira la trayectoria (`NpcMath.CarApproach`: tiempo al punto más cercano y a cuánto pasa), la distancia (nada a más de 28 m), un tiempo de reacción por persona (0.12–0.4 s) y si hay algo sólido entre medias:
- pasa a más de 2.6 m → nada; pasa cerca sin dar → se echa atrás si ya está encima;
- le va a dar: con tiempo, se aparta andando; con menos o rápido, corriendo; con < 0.75 s, se tira (según la calma: habilidad, luz del día, personalidad) o se queda helado.

## El armero (2026-12-06)

El armero del oeste lejano es de los mayores de Crestline y no se deja atracar (decidido con el usuario en el issue «El armero: dónde está y cómo es»). Si le apuntas con un arma de fuego, disparas cerca de él o le pegas, saca la escopeta y pelea, y Crestline se pone en tu contra: enfado de 0.6 (`StreetRepMath.GunsmithAnger`), memoria de la banda y −0.05 de respeto. `NpcBrain.Gunsmith.cs`.
