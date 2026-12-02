# Combate de los NPC (2026-11-22)

Petición del usuario: «mira cómo es el comportamiento de combate callejero para ver qué se puede mejorar». Código en `Assets/_Project/Scripts/NPC/NpcBrain.Fight.cs` (cerebro), `NpcMath` (números) y `NpcAnimator` (poses).

## Qué dice la realidad
- **Distancias cortas.** La mayoría de tiroteos con pistola son a menos de 7 m; casi nunca pasan de 20 m.
- **Se falla mucho.** La policía de Nueva York (informes SOP-9 / Rand 2008) acierta ~18 % de las balas cuando le disparan y ~30–37 % a menos de 7 m. Los pandilleros, sin entrenamiento, aún menos. Se dispara deprisa, sin apuntar, a una mano y moviéndose.
- **«Incapacitación psicológica».** Mucha gente deja de pelear al recibir un tiro aunque no sea grave: se cae, huye o se rinde. Ver caer a uno de los tuyos también. Un tiro en la cabeza incapacita; uno en un brazo o una pierna normalmente no, salvo que rompa el hueso (no se puede andar).
- **Ráfagas y supresión.** Las balas que pasan cerca hacen agacharse y fallar más. Con armas automáticas se vacía el cargador en ráfagas largas que se abren.
- **Cobertura improvisada.** Coches aparcados, esquinas y muros bajos; asomarse, disparar y volver. A veces se dispara a ciegas sin asomarse.
- **Pegar y largarse.** Las incursiones en coche o a pie duran poco: se dispara y se huye antes de que llegue la policía.

## Cómo está hecho
| Cosa | Comportamiento | Números |
|---|---|---|
| Arma (`NpcMath.RollWeapon`) | Pandillero armado: pistola 70 %, automática 15 % (25 % en incursión), escopeta 8 %, subfusil 7 %. Policía: pistola. El cargador, la cadencia, el daño y los perdigones salen del `ItemDef`. | Recarga = `ReloadSeconds` × 1.5 |
| Puntería (`NpcMath.ShotSpread`) | `(2.6 + 24/(d+0.5))°` × 1.6 moviéndose × pericia (1.35 malo, 0.75 bueno), × (1 + 1.2·supresión) × brazo herido × 1.8 desde el suelo × 3 a ciegas × ráfaga automática. | ~35 % a 5 m, ~22 % a 10 m, ~10 % a 20 m (test `NpcAccuracyMatchesRealStreetShootings`) |
| Ritmo | Pistola: ráfagas de 2–4 tiros y pausa. Automáticas: ráfagas de 3–8 a su cadencia. Escopeta: un tiro cada ~1 s. | |
| Supresión | Balas que pasan a menos de 2.2 m del pecho (`NpcAlerts.NearMisses`) +0.25 cada una; recibir, +0.35. Baja 0.45/s. | |
| Moral | Empieza en 0.45–0.85 según pericia (+0.1 en incursión), policía 0.9. Baja 0.22 con un tiro en el tronco, 0.14 en un miembro, 0.2 al ver caer a un aliado a menos de 25 m, 0.02 por bala cercana; sube 0.1 si cae su blanco y poco a poco sin presión. | Huye por debajo de 0.25 (policía 0.06) |
| Rendirse | Pandillero sin moral, encañonado por el jugador a menos de 14 m y cojo o hundido: de rodillas con las manos arriba. Se queda mientras le apunten; si dejan de apuntarle, huye. Si le disparan rendido, huye. La policía nunca se rinde. | |
| Cobertura | Busca sitios en la malla a 2.5, 5 y 8 m, pegados a paredes (`FindClosestEdge`), donde agachado algo le tape (rayo a 0.85 m) y mejor si de pie puede asomarse (1.55 m); sin compañeros encima. Alterna esconderse (recarga ahí) y asomarse; muy presionado, a veces dispara a ciegas. Si el blanco se mueve y ya no le tapa, busca otro. | Agachado: la cápsula baja al 70 % |
| Sin cobertura | Se mueve de lado mientras dispara, se aparta si está a menos de 4 m; la escopeta se acerca a menos de 8 m. | |
| Derribado | Con la pierna destrozada (cojera ≥ 0.85) o, con un tiro en el tronco y menos de 35 de vida, el 45 % de las veces: al suelo. Con arma y moral > 0.3 dispara sentado; si no, se arrastra lejos (0.35 m/s). Sigue sangrando. | Cápsula tumbada a ras de suelo |
| Incursión | Se va tras 12–20 s de tiroteo o al caer su blanco. | |

Los caídos (derribados o muertos) se avisan con `NpcAlerts.Fell`, que es lo que mira la moral de los demás.

## Fuentes
- Rand Corporation, *Evaluation of the New York City Police Department Firearm Training and Firearm-Discharge Review Process* (2008): aciertos del 18 % con fuego de vuelta y 30 % en total.
- NYPD, *Annual Firearms Discharge Report* (SOP-9): distancias (la mayoría a menos de 7 m).
- Estudios de «incapacitación psicológica» y eficacia de la munición de pistola (p. ej. Marshall y Sanow; FBI *Handgun Wounding Factors and Effectiveness*, 1989): la pistola mata poco al instante; la gente se para porque le han dado.

## Personalidad y amenazas (2026-12-02)
La moral inicial se multiplica por la personalidad (`PersonalityMath.MoraleFactor`) y el umbral para huir se mueve (`FleeMoraleOffset`). Un armado al que apuntas puede **cubrirse y aguantar sin disparar** (`DefensiveHold`) en vez de empezar el tiroteo. Ver [reacciones.md](reacciones.md).
