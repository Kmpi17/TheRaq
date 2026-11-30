# v16: NPC en su sitio (2026-11-30, fase 5)

Grabado con `AnimationCapturePlayTests.RecordNpcs`: cinco civiles en el plató, con la malla de navegación hecha en el momento, repartidos entre un corro y una parada contra la pared. Se fuerza que dos fumen. La ropa sale al azar, así que no coincide entre las dos grabaciones.

En `antes` están apagados el clip de respirar, fumar y apoyarse. `despues` es como queda en el juego.
- **Reposo:** *Breathing Idle* por debajo al 75 %, cada NPC en su punto del clip y a su ritmo (0,8–1,2×). Encima siguen mirar alrededor, cargar el peso y lo que hagan las manos en su sitio.
- **Apoyarse:** si hay una pared justo detrás (a menos de 0,85 m), se echa contra ella con el pie derecho apoyado en la pared.
- **Fumar:** el 35 % lleva un cigarro (con la brasa) en la derecha y le da una calada cada 6–14 s.
- **Hablando en corro:** asiente con la cabeza mientras habla.
- **Desfase:** cada uno anda a su paso (andar ×0,85–1,15, correr ×0,93–1,07).
- **LOD de animación:** a más de 40 m se anima uno de cada 2 fotogramas, a más de 70 m uno de cada 4 y fuera de cámara uno de cada 8. El tiempo se acumula, así que no van más despacio.
