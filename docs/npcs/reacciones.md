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
- **Ruido, puerta, tiros**: 1–2 (`TrapHouseMath.Hunters`: los del sofá, vendedores, guardias o los que trabajan en un piso; nunca el jefe, el que duerme ni el cultivador) van a investigar la última posición conocida; el resto vuelve a su puesto y vigila.
- **Correa**: no salen más de 3 m de la casa (`HouseLeashBlocks`); pierden de vista 3 s → investigan dónde te vieron por última vez.

### Los que trabajan en los pisos trap (2026-12-07)
- **Papeles**: cultivador, empaquetador, el que mueve cajas, el de carga y el que prepara. Cuántos hay por tipo de piso y cuántos van armados: `Scripts/TrapHouses/README.md`. Todos son adultos: **nunca hay niños como NPC**.
- **Tranquilos**: en su puesto; el cultivador y el que mueve cajas van de parada en parada (`WorkRound`) y vuelven.
- **Alarma**: dejan el trabajo en 0.4–1.2 s; uno o dos van a mirar y el resto aguanta en su puesto. Al acabar, vuelven a lo suyo.
- **Si te ven dentro**: el armado pelea con la misma correa. El desarmado que huye se esconde en otro cuarto del piso y se agacha; no sale al pasillo del edificio (vale para todos los de los pisos; en las casas de la calle pueden huir fuera, como antes).

### Los clientes de la ventanilla (2026-12-14)
- **Tranquilos**: suben por la escalera, hacen cola, compran unos segundos y se van. Contigo en el pasillo siguen comprando y te miran; si les apuntas, reaccionan como cualquiera en la calle.
- **Tiros o alarma**: corren a la escalera. El que tiene el peligro a menos de 2.5 m o en medio del camino se agacha y se queda hasta que pasa.
- **Durante la alarma no llega nadie**; tampoco con el piso saqueado, rehaciéndose o sin vendedor.

## Le sacan de su coche (2026-12-16, `NpcBrain.PullFromCar`)
El jugador asalta un coche del tráfico y saca al conductor a tirones. El conductor cae fuera (`Knocked`, sin daño) y, al levantarse:
- si se atreve (`CanFightPlayer` provocado: agresivos y seguros de sí, o armado), va a por el jugador;
- si no, huye y puede llamar a la policía (`Witness(Crime.CarTheft)`).

En territorio de una banda, uno de cada cinco conductores es de ella (la mitad, armados): ahí el asalto puede acabar a tiros.

## Peatones y coches (`NpcBrain.Vehicles.cs`, `NpcMath.Evade`)
Antes, a 110 km/h reaccionaban a 40 m (horizonte fijo de 1.3 s). Ahora se mira la trayectoria (`NpcMath.CarApproach`: tiempo al punto más cercano y a cuánto pasa), la distancia (nada a más de 28 m), un tiempo de reacción por persona (0.12–0.4 s) y si hay algo sólido entre medias:
- pasa a más de 2.6 m → nada; pasa cerca sin dar → se echa atrás si ya está encima;
- le va a dar: con tiempo, se aparta andando; con menos o rápido, corriendo; con < 0.75 s, se tira (según la calma: habilidad, luz del día, personalidad) o se queda helado.

## El armero (2026-12-06)

El armero del oeste lejano es de los mayores de Crestline y no se deja atracar (decidido con el usuario en el issue «El armero: dónde está y cómo es»). Si le apuntas con un arma de fuego, disparas cerca de él o le pegas, saca la escopeta y pelea, y Crestline se pone en tu contra: enfado de 0.6 (`StreetRepMath.GunsmithAnger`), memoria de la banda y −0.05 de respeto. `NpcBrain.Gunsmith.cs`.
